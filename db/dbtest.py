# -*- coding: utf-8 -*-
"""Проверка физической модели данных (db/schema.sql). Результаты соответствуют таблице 54 отчёта (Д1–Д22).
Запуск из папки db:  python -X utf8 dbtest.py > db_test_output.txt
"""
import os, re, sqlite3, sys

try:
    sys.stdout.reconfigure(encoding='utf-8')
except Exception:
    pass

HERE = os.path.dirname(os.path.abspath(__file__))
SQL = open(os.path.join(HERE, 'schema.sql'), encoding='utf-8').read()


def apply_schema(db):
    """Выполняет инструкции schema.sql (разделитель --#), как это делает приложение."""
    for part in re.split(r'\r?\n--#\r?\n', SQL):
        stmt = part.strip()
        if stmt:
            db.executescript(stmt)
    db.commit()


db = sqlite3.connect(':memory:')
db.execute('PRAGMA foreign_keys = ON')
q = lambda s, *a: db.execute(s, a).fetchall()
failed = []


def report(num, title, ok, actual):
    print('%s | %s | %s | %s' % (num, title, 'Успешно' if ok else 'ОШИБКА', actual))
    if not ok:
        failed.append(num)


def must_reject(num, title, sql, *args):
    """Ошибочные данные должны быть отклонены ограничением целостности."""
    try:
        db.execute(sql, args)
        report(num, title, False, 'данные ПРИНЯТЫ, а должны были быть отклонены')
    except sqlite3.IntegrityError as e:
        report(num, title, True, str(e))


def objects():
    return q("SELECT COUNT(*) FROM sqlite_master WHERE name NOT LIKE 'sqlite_%'")[0][0]


def counts():
    return tuple(q('SELECT COUNT(*) FROM ' + n)[0][0]
                 for n in ('element_type', 'error_type', 'task', 'task_element_set', 'teacher'))


print('SQLite', sqlite3.sqlite_version)

# Д1 схема и справочники
apply_schema(db)
tables = q("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'")[0][0]
indexes = q("SELECT COUNT(*) FROM sqlite_master WHERE type='index' AND name LIKE 'idx_%'")[0][0]
triggers = q("SELECT COUNT(*) FROM sqlite_master WHERE type='trigger'")[0][0]
views = q("SELECT COUNT(*) FROM sqlite_master WHERE type='view'")[0][0]
first = counts()
report('Д1', 'Создание схемы и справочников',
       (tables, indexes, triggers, views) == (10, 5, 1, 1) and first[:4] == (5, 12, 2, 12),
       'таблиц %d, индексов %d, триггеров %d, представлений %d (всего объектов %d); записей %s' %
       (tables, indexes, triggers, views, objects(), first))

# Д2 повторное применение схемы
n1 = objects()
apply_schema(db); apply_schema(db)
report('Д2', 'Повторное применение схемы', objects() == n1 and counts() == first,
       '%d объектов; записей %s – без изменений' % (objects(), counts()))

# Д3 ученик и попытка
db.execute("INSERT INTO student(display_name, class_name) VALUES ('Иванов И.', '8А')")
db.execute("INSERT INTO attempt(student_id, task_id, started_at) VALUES (1, 1, '2026-12-10T10:00:00')")
r = q('SELECT status, assembly_errors FROM attempt WHERE id = 1')[0]
report('Д3', 'Запись ученика и попытки', r == ('in_progress', 0), 'status = %s; assembly_errors = %d' % r)

# Д4 сохранение схемы
for e in [('S1', 'source', 6, 1), ('K1', 'switch', 0, 1), ('R1', 'resistor', 10, 1), ('R2', 'resistor', 20, 1)]:
    db.execute('INSERT INTO circuit_element(attempt_id, element_id, type_code, value, switch_closed) VALUES (1,?,?,?,?)', e)
for w in [('S1', 1, 'K1', 0), ('K1', 1, 'R1', 0), ('R1', 1, 'R2', 0), ('R2', 1, 'S1', 0)]:
    db.execute('INSERT INTO wire(attempt_id, from_element_id, from_terminal, to_element_id, to_terminal) VALUES (1,?,?,?,?)', w)
ne, nw = q('SELECT COUNT(*) FROM circuit_element')[0][0], q('SELECT COUNT(*) FROM wire')[0][0]
report('Д4', 'Сохранение схемы', (ne, nw) == (4, 4), '%d элемента, %d провода' % (ne, nw))

# Д5 триггер
for c, el in [('AMMETER_IN_PARALLEL', 'A1'), ('SHORT_CIRCUIT', 'S1')]:
    db.execute("INSERT INTO assembly_error(attempt_id, error_code, element_id, detected_at) VALUES (1,?,?,'2026-12-10T10:05:00')", (c, el))
cnt = q('SELECT assembly_errors FROM attempt WHERE id = 1')[0][0]
report('Д5', 'Триггер подсчёта ошибок', cnt == 2, 'assembly_errors = %d' % cnt)

# Д6 представление
st = q('SELECT error_code, cnt FROM v_error_stats ORDER BY error_code')
report('Д6', 'Представление v_error_stats', st == [('AMMETER_IN_PARALLEL', 1), ('SHORT_CIRCUIT', 1)],
       '; '.join('%s – %d' % x for x in st))

# Д7–Д8 внешние ключи проводов
must_reject('Д7', 'Провод к несуществующему элементу',
            "INSERT INTO wire(attempt_id, from_element_id, from_terminal, to_element_id, to_terminal) VALUES (1,'R1',0,'X9',0)")
db.execute("INSERT INTO attempt(student_id, task_id, started_at) VALUES (1, 2, '2026-12-10T11:00:00')")
must_reject('Д8', 'Провод к элементу другой попытки',
            "INSERT INTO wire(attempt_id, from_element_id, from_terminal, to_element_id, to_terminal) VALUES (2,'R1',0,'R2',0)")

# Д9–Д17 ограничения
must_reject('Д9', 'Повтор обозначения элемента',
            "INSERT INTO circuit_element(attempt_id, element_id, type_code, value) VALUES (1,'R1','resistor',5)")
must_reject('Д10', 'Отрицательное значение элемента',
            "INSERT INTO circuit_element(attempt_id, element_id, type_code, value) VALUES (1,'R9','resistor',-5)")
must_reject('Д11', 'Неверный номер клеммы',
            "INSERT INTO wire(attempt_id, from_element_id, from_terminal, to_element_id, to_terminal) VALUES (1,'R1',2,'R2',0)")
must_reject('Д12', 'Провод на ту же клемму',
            "INSERT INTO wire(attempt_id, from_element_id, from_terminal, to_element_id, to_terminal) VALUES (1,'R1',0,'R1',0)")
must_reject('Д13', 'Неизвестный код ошибки',
            "INSERT INTO assembly_error(attempt_id, error_code, element_id, detected_at) VALUES (1,'BOGUS',NULL,'2026-12-10T10:06:00')")
must_reject('Д14', 'Завершённая попытка без времени окончания',
            "UPDATE attempt SET status = 'completed' WHERE id = 2")
must_reject('Д15', 'Нулевое напряжение задания',
            "INSERT INTO task(title, connection, source_voltage, teacher_id) VALUES ('x','series',0,1)")
must_reject('Д16', 'Попытка несуществующего ученика',
            "INSERT INTO attempt(student_id, task_id, started_at) VALUES (99, 1, '2026-12-10T11:00:00')")
must_reject('Д17', 'Удаление задания, у которого есть попытки', "DELETE FROM task WHERE id = 1")

# Д18 завершение попытки
db.execute("UPDATE attempt SET status='completed', finished_at='2026-12-10T10:09:00' WHERE id = 1")
r = q('SELECT status, finished_at, assembly_errors FROM attempt WHERE id = 1')[0]
report('Д18', 'Завершение попытки', r == ('completed', '2026-12-10T10:09:00', 2), '%s; %s; %d' % r)

# Д19 история попыток (третья попытка с другим временем, чтобы порядок был однозначным)
db.execute("INSERT INTO attempt(student_id, task_id, started_at) VALUES (1, 2, '2026-12-10T12:00:00')")
rows = q("SELECT a.id, s.display_name, t.title, a.status, a.assembly_errors FROM attempt a "
         "JOIN student s ON s.id = a.student_id JOIN task t ON t.id = a.task_id ORDER BY a.started_at DESC, a.id DESC")
report('Д19', 'История попыток', [x[0] for x in rows] == [3, 2, 1],
       '%d строки, порядок по убыванию времени начала: №%s' % (len(rows), ', №'.join(str(x[0]) for x in rows)))

# Д20 каскад
db.execute('DELETE FROM attempt WHERE id = 1')
left = [q('SELECT COUNT(*) FROM ' + n)[0][0] for n in ('circuit_element', 'wire', 'assembly_error')]
report('Д20', 'Каскадное удаление попытки', left == [0, 0, 0],
       '%d элементов, %d проводов, %d ошибок' % tuple(left))

# Д21 целостность
fk = q('PRAGMA foreign_key_check')
report('Д21', 'Целостность базы (PRAGMA foreign_key_check)', fk == [], 'пустой результат' if not fk else str(fk))

# Д22 индексы
p1 = q('EXPLAIN QUERY PLAN SELECT * FROM attempt WHERE student_id = 1 ORDER BY started_at')[0][3]
p2 = q("EXPLAIN QUERY PLAN SELECT * FROM assembly_error WHERE error_code = 'SHORT_CIRCUIT'")[0][3]
report('Д22', 'Использование индексов', 'idx_attempt_student' in p1 and 'idx_error_code' in p2, '%s; %s' % (p1, p2))

print()
print('ИТОГО: %d из 22 проверок успешно' % (22 - len(failed)) + ('' if not failed else '; не прошли: ' + ', '.join(failed)))
