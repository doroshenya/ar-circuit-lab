// Файл создан из db/schema.sql (не править вручную: изменения вносятся в schema.sql и переносятся сюда).
namespace ArCircuitLab.Data
{
    public static class Schema
    {
        public const string Sql = @"-- Физическая модель данных AR-лаборатории (SQLite 3). Соответствует логической модели (рисунок 2).
-- Каждая инструкция отделена строкой --# (так схема читается и из Unity-приложения).
CREATE TABLE IF NOT EXISTS teacher (
    id   INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL CHECK (length(trim(name)) > 0)
);
--#
CREATE TABLE IF NOT EXISTS student (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    display_name TEXT NOT NULL CHECK (length(trim(display_name)) > 0),
    class_name   TEXT,
    UNIQUE (display_name, class_name)
);
--#
CREATE TABLE IF NOT EXISTS element_type (
    code     TEXT PRIMARY KEY CHECK (code IN ('source','resistor','ammeter','voltmeter','switch')),
    title_ru TEXT NOT NULL,
    unit     TEXT
);
--#
CREATE TABLE IF NOT EXISTS error_type (
    code       TEXT PRIMARY KEY,
    message_ru TEXT NOT NULL
);
--#
CREATE TABLE IF NOT EXISTS task (
    id             INTEGER PRIMARY KEY AUTOINCREMENT,
    title          TEXT NOT NULL,
    connection     TEXT NOT NULL CHECK (connection IN ('series','parallel')),
    source_voltage REAL NOT NULL CHECK (source_voltage > 0),
    teacher_id     INTEGER NOT NULL REFERENCES teacher(id) ON DELETE RESTRICT
);
--#
CREATE TABLE IF NOT EXISTS task_element_set (
    task_id      INTEGER NOT NULL REFERENCES task(id) ON DELETE CASCADE,
    element_type TEXT    NOT NULL REFERENCES element_type(code),
    nominal      REAL    NOT NULL DEFAULT 0 CHECK (nominal >= 0),
    quantity     INTEGER NOT NULL CHECK (quantity > 0),
    PRIMARY KEY (task_id, element_type, nominal)
);
--#
CREATE TABLE IF NOT EXISTS attempt (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    student_id      INTEGER NOT NULL REFERENCES student(id) ON DELETE CASCADE,
    task_id         INTEGER NOT NULL REFERENCES task(id)    ON DELETE RESTRICT,
    started_at      TEXT NOT NULL,
    finished_at     TEXT,
    status          TEXT NOT NULL DEFAULT 'in_progress' CHECK (status IN ('in_progress','completed','abandoned')),
    assembly_errors INTEGER NOT NULL DEFAULT 0 CHECK (assembly_errors >= 0),
    CHECK (finished_at IS NULL OR finished_at >= started_at),
    CHECK (status = 'in_progress' OR finished_at IS NOT NULL)
);
--#
CREATE TABLE IF NOT EXISTS circuit_element (
    attempt_id    INTEGER NOT NULL REFERENCES attempt(id) ON DELETE CASCADE,
    element_id    TEXT    NOT NULL CHECK (length(element_id) > 0),
    type_code     TEXT    NOT NULL REFERENCES element_type(code),
    value         REAL    NOT NULL DEFAULT 0 CHECK (value >= 0),
    switch_closed INTEGER NOT NULL DEFAULT 1 CHECK (switch_closed IN (0,1)),
    pos_x         REAL    NOT NULL DEFAULT 0,
    pos_z         REAL    NOT NULL DEFAULT 0,
    PRIMARY KEY (attempt_id, element_id)
);
--#
CREATE TABLE IF NOT EXISTS wire (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    attempt_id      INTEGER NOT NULL,
    from_element_id TEXT    NOT NULL,
    from_terminal   INTEGER NOT NULL CHECK (from_terminal IN (0,1)),
    to_element_id   TEXT    NOT NULL,
    to_terminal     INTEGER NOT NULL CHECK (to_terminal IN (0,1)),
    CHECK (NOT (from_element_id = to_element_id AND from_terminal = to_terminal)),
    FOREIGN KEY (attempt_id, from_element_id) REFERENCES circuit_element(attempt_id, element_id) ON DELETE CASCADE,
    FOREIGN KEY (attempt_id, to_element_id)   REFERENCES circuit_element(attempt_id, element_id) ON DELETE CASCADE
);
--#
CREATE TABLE IF NOT EXISTS assembly_error (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    attempt_id  INTEGER NOT NULL REFERENCES attempt(id) ON DELETE CASCADE,
    error_code  TEXT    NOT NULL REFERENCES error_type(code),
    element_id  TEXT,
    detected_at TEXT    NOT NULL
);
--#
CREATE INDEX IF NOT EXISTS idx_attempt_student ON attempt(student_id, started_at);
--#
CREATE INDEX IF NOT EXISTS idx_attempt_task ON attempt(task_id);
--#
CREATE INDEX IF NOT EXISTS idx_wire_attempt ON wire(attempt_id);
--#
CREATE INDEX IF NOT EXISTS idx_error_attempt ON assembly_error(attempt_id);
--#
CREATE INDEX IF NOT EXISTS idx_error_code ON assembly_error(error_code);
--#
CREATE TRIGGER IF NOT EXISTS trg_error_count AFTER INSERT ON assembly_error
BEGIN
    UPDATE attempt SET assembly_errors = assembly_errors + 1 WHERE id = NEW.attempt_id;
END;
--#
CREATE VIEW IF NOT EXISTS v_error_stats AS
    SELECT e.error_code AS error_code, t.message_ru AS message_ru, COUNT(*) AS cnt
    FROM assembly_error e JOIN error_type t ON t.code = e.error_code
    GROUP BY e.error_code, t.message_ru ORDER BY cnt DESC;
--#
INSERT OR IGNORE INTO element_type(code,title_ru,unit) VALUES
 ('source','Источник напряжения','В'),('resistor','Резистор','Ом'),('ammeter','Амперметр','А'),
 ('voltmeter','Вольтметр','В'),('switch','Ключ',NULL);
--#
INSERT OR IGNORE INTO error_type(code,message_ru) VALUES
 ('SOURCE_COUNT','В цепи должен быть ровно один источник тока'),
 ('NO_RESISTOR','В цепи нет резисторов'),
 ('UNKNOWN_ELEMENT_TYPE','Неизвестный тип элемента'),
 ('DUPLICATE_ID','Повторяющийся идентификатор элемента'),
 ('INVALID_VALUE','Значение элемента должно быть положительным числом'),
 ('UNKNOWN_TERMINAL','Провод ведёт к несуществующей клемме'),
 ('UNCONNECTED_TERMINAL','Клемма не подключена'),
 ('SHORT_CIRCUIT','Короткое замыкание: клеммы источника соединены без резистора'),
 ('ELEMENT_SHORTED','Резистор закорочен проводом или ключом'),
 ('AMMETER_IN_PARALLEL','Амперметр включён параллельно; его нужно включать последовательно'),
 ('VOLTMETER_IN_SERIES','Вольтметр включён последовательно; его нужно включать параллельно участку цепи'),
 ('OPEN_CIRCUIT','Цепь не замкнута');
--#
INSERT OR IGNORE INTO teacher(id,name) VALUES (1,'Учитель (по умолчанию)');
--#
INSERT OR IGNORE INTO task(id,title,connection,source_voltage,teacher_id) VALUES
 (1,'Последовательное соединение резисторов, 6 В','series',6,1),
 (2,'Параллельное соединение резисторов, 6 В','parallel',6,1);
--#
INSERT OR IGNORE INTO task_element_set(task_id,element_type,nominal,quantity) VALUES
 (1,'source',6,1),(1,'switch',0,1),(1,'resistor',10,1),(1,'resistor',20,1),(1,'ammeter',0,1),(1,'voltmeter',0,1),
 (2,'source',6,1),(2,'switch',0,1),(2,'resistor',10,1),(2,'resistor',30,1),(2,'ammeter',0,1),(2,'voltmeter',0,1);
";
    }
}
