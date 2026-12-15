using System;
using System.Collections.Generic;
using SQLite;

namespace ArCircuitLab.Data
{
    // ---- строки результатов запросов (имена столбцов задаются атрибутом Column) ----
    public class TaskRow
    {
        [Column("id")] public int Id { get; set; }
        [Column("title")] public string Title { get; set; }
        [Column("connection")] public string Connection { get; set; }
        [Column("source_voltage")] public double SourceVoltage { get; set; }
    }
    public class AttemptRow
    {
        [Column("id")] public int Id { get; set; }
        [Column("task_id")] public int TaskId { get; set; }
        [Column("student")] public string Student { get; set; }
        [Column("title")] public string Title { get; set; }
        [Column("started_at")] public string StartedAt { get; set; }
        [Column("status")] public string Status { get; set; }
        [Column("assembly_errors")] public int AssemblyErrors { get; set; }
    }
    public class ElementRecord
    {
        [Column("element_id")] public string ElementId { get; set; }
        [Column("type_code")] public string TypeCode { get; set; }
        [Column("value")] public double Value { get; set; }
        [Column("switch_closed")] public int SwitchClosed { get; set; }
        [Column("pos_x")] public double PosX { get; set; }
        [Column("pos_z")] public double PosZ { get; set; }
    }
    public class WireRecord
    {
        [Column("from_element_id")] public string FromElementId { get; set; }
        [Column("from_terminal")] public int FromTerminal { get; set; }
        [Column("to_element_id")] public string ToElementId { get; set; }
        [Column("to_terminal")] public int ToTerminal { get; set; }
    }
    public class ErrorStatRow
    {
        [Column("error_code")] public string ErrorCode { get; set; }
        [Column("message_ru")] public string MessageRu { get; set; }
        [Column("cnt")] public int Count { get; set; }
    }

    /// <summary>Схема цепи для сохранения/загрузки.</summary>
    public class CircuitSnapshot
    {
        public List<ElementRecord> Elements = new List<ElementRecord>();
        public List<WireRecord> Wires = new List<WireRecord>();
    }

    /// <summary>Доступ к физической модели данных (SQLite). Все операции приложения — через этот класс.</summary>
    public sealed class LabDatabase : IDisposable
    {
        private readonly SQLiteConnection db;
        private static string Now() { return DateTime.Now.ToString("yyyy-MM-dd'T'HH:mm:ss"); }

        public LabDatabase(string path)
        {
            db = new SQLiteConnection(path);
            db.ExecuteScalar<string>("PRAGMA foreign_keys = ON");   // внешние ключи в SQLite включаются на каждое соединение
            string[] separators = { "\n--#\n", "\r\n--#\r\n" };
            foreach (string part in Schema.Sql.Split(separators, StringSplitOptions.RemoveEmptyEntries))
            {
                string stmt = part.Trim();
                if (stmt.Length > 0) db.Execute(stmt);
            }
        }

        public int EnsureStudent(string name, string className)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) throw new ArgumentException("Введите имя ученика");
            string cls = string.IsNullOrWhiteSpace(className) ? "" : className.Trim();
            int id = db.ExecuteScalar<int>("SELECT COALESCE(MAX(id),0) FROM student WHERE display_name = ? AND COALESCE(class_name,'') = ?", name, cls);
            if (id != 0) return id;
            db.Execute("INSERT INTO student(display_name, class_name) VALUES (?, ?)", name, cls);
            return db.ExecuteScalar<int>("SELECT last_insert_rowid()");
        }

        public List<TaskRow> GetTasks()
        {
            return db.Query<TaskRow>("SELECT id, title, connection, source_voltage FROM task ORDER BY id");
        }

        public int StartAttempt(int studentId, int taskId)
        {
            db.Execute("INSERT INTO attempt(student_id, task_id, started_at) VALUES (?, ?, ?)", studentId, taskId, Now());
            return db.ExecuteScalar<int>("SELECT last_insert_rowid()");
        }

        /// <summary>Заменяет сохранённую схему попытки текущей (в одной транзакции).</summary>
        public void SaveCircuit(int attemptId, CircuitSnapshot snap)
        {
            db.RunInTransaction(() =>
            {
                db.Execute("DELETE FROM wire WHERE attempt_id = ?", attemptId);
                db.Execute("DELETE FROM circuit_element WHERE attempt_id = ?", attemptId);
                foreach (ElementRecord e in snap.Elements)
                    db.Execute("INSERT INTO circuit_element(attempt_id, element_id, type_code, value, switch_closed, pos_x, pos_z) VALUES (?,?,?,?,?,?,?)",
                        attemptId, e.ElementId, e.TypeCode, e.Value, e.SwitchClosed, e.PosX, e.PosZ);
                foreach (WireRecord w in snap.Wires)
                    db.Execute("INSERT INTO wire(attempt_id, from_element_id, from_terminal, to_element_id, to_terminal) VALUES (?,?,?,?,?)",
                        attemptId, w.FromElementId, w.FromTerminal, w.ToElementId, w.ToTerminal);
            });
        }

        public void AddError(int attemptId, string errorCode, string elementId)
        {
            db.Execute("INSERT INTO assembly_error(attempt_id, error_code, element_id, detected_at) VALUES (?,?,?,?)",
                attemptId, errorCode, elementId, Now());
        }

        public void FinishAttempt(int attemptId, string status)
        {
            db.Execute("UPDATE attempt SET status = ?, finished_at = ? WHERE id = ? AND status = 'in_progress'", status, Now(), attemptId);
        }

        public List<AttemptRow> ListAttempts(int limit)
        {
            return db.Query<AttemptRow>(
                "SELECT a.id AS id, a.task_id AS task_id, s.display_name AS student, t.title AS title, a.started_at AS started_at, a.status AS status, a.assembly_errors AS assembly_errors " +
                "FROM attempt a JOIN student s ON s.id = a.student_id JOIN task t ON t.id = a.task_id ORDER BY a.started_at DESC, a.id DESC LIMIT ?", limit);
        }

        public CircuitSnapshot LoadCircuit(int attemptId)
        {
            CircuitSnapshot s = new CircuitSnapshot();
            s.Elements = db.Query<ElementRecord>("SELECT element_id, type_code, value, switch_closed, pos_x, pos_z FROM circuit_element WHERE attempt_id = ? ORDER BY element_id", attemptId);
            s.Wires = db.Query<WireRecord>("SELECT from_element_id, from_terminal, to_element_id, to_terminal FROM wire WHERE attempt_id = ? ORDER BY id", attemptId);
            return s;
        }

        public List<ErrorStatRow> ErrorStats()
        {
            return db.Query<ErrorStatRow>("SELECT error_code, message_ru, cnt FROM v_error_stats");
        }

        public void Dispose() { db.Dispose(); }
    }
}
