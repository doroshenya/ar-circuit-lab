package calc;

import java.util.Map;

/** Итог расчёта: тип соединения, решение, показания приборов. */
public record CalcResult(ConnectionKind kind, Solution solution, Map<String, Double> readings) { }
