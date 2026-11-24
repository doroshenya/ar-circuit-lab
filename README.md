# AR-лаборатория: расчётное ядро (процедурная и объектная версии)

Требуется JDK 17 или новее. Команды выполняются из каталога, где лежат `proc`, `oo`, `samples`.

## Процедурная версия (главы 11–12)

    javac -encoding UTF-8 -d out_proc proc/*.java
    java -cp out_proc Tests samples            # 36 тестов
    java -cp out_proc Demo samples/series_ok.json
    java -cp out_proc Bench                    # замеры времени (А3 без проверки сборки)

## Объектная версия (глава 13)

    javac -encoding UTF-8 -d out_oo $(find oo/src -name "*.java") oo/ref/CircuitCore.java
    java -cp out_oo OoTests samples            # те же 36 тестов
    java -cp out_oo app.Demo samples/series_ok.json
    java -cp out_oo Compare 30000              # сравнение с процедурной версией на случайных цепях
    java -cp out_oo BenchOo                    # время обеих версий

`oo/ref/CircuitCore.java` - процедурная версия, нужна только для `Compare` и `BenchOo`
(она совпадает с `proc/CircuitCore.java`).

## Примеры (samples, 15 файлов)

Верные цепи: series_ok, parallel_ok, big_resistance; разомкнутый ключ: series_key_open,
parallel_branch_open; смешанное соединение: mixed_unsupported; ошибки сборки и описания:
error_ammeter_parallel, error_voltmeter_series, error_not_connected, error_element_shorted,
error_zero_resistance, error_negative_resistance, error_unknown_terminal, error_unknown_type,
error_duplicate_id.

## experiment

Две правки, добавляющие проверку INSTRUMENT_LIMIT (не более одного амперметра и одного вольтметра)
в процедурную и объектную версии (раздел 13.8 отчёта). В проект не входят.
