package calc;

import model.*;
import topology.Contraction;
import topology.NodeBuilder;
import topology.NodeMap;
import validation.CircuitValidator;
import validation.ValidationError;
import java.util.*;

/** Точка входа расчётного ядра: А1 (validate), А2 (classify), А3 (calculate). */
public final class CircuitAnalyzer {
    private final CircuitValidator validator = new CircuitValidator();
    private final ConnectionClassifier classifier = new ConnectionClassifier();
    private final NodeBuilder nodes = new NodeBuilder();
    private final PotentialSolver potentials = new PotentialSolver();
    private final Map<ConnectionKind, ConnectionCalculator> calculators = new EnumMap<>(ConnectionKind.class);
    private final Map<Class<? extends Element>, InstrumentReader> readers = new LinkedHashMap<>();

    public CircuitAnalyzer() {
        ConnectionCalculator series = new SeriesCalculator();
        calculators.put(ConnectionKind.SINGLE, series);
        calculators.put(ConnectionKind.SERIES, series);
        calculators.put(ConnectionKind.PARALLEL, new ParallelCalculator());
        readers.put(Voltmeter.class, new VoltmeterReader());
        readers.put(Ammeter.class, new AmmeterReader());
    }

    public List<ValidationError> validate(Circuit c) { return validator.validate(c); }

    public ConnectionKind classify(Circuit c) { return classifier.classify(c); }

    /**
     * Расчёт с проверкой предусловия: при ошибках сборки выбрасывается IllegalArgumentException
     * с текстом первой ошибки; смешанное соединение отклоняется.
     */
    public CalcResult calculate(Circuit c) {
        List<ValidationError> errors = validate(c);
        if (!errors.isEmpty()) throw new IllegalArgumentException("Цепь собрана неверно: " + errors.get(0).message());
        return solve(c);
    }

    /** Расчёт без проверки сборки (предусловие: validate вернул пустой список); нужен для замеров. */
    public CalcResult solve(Circuit c) {
        ConnectionKind kind = classify(c);
        ConnectionCalculator calculator = calculators.get(kind);
        if (calculator == null) throw new UnsupportedConnectionException(kind);
        NodeMap map = nodes.build(c, Contraction.byKeyState());
        Solution s = calculator.solve(c, map);
        s.potentials = potentials.solve(c, map, s);
        Map<String, Double> readings = new LinkedHashMap<>();
        for (Map.Entry<Class<? extends Element>, InstrumentReader> r : readers.entrySet())
            for (Element e : c.elementsOf(r.getKey())) readings.put(e.id(), r.getValue().read(e, c, s));
        return new CalcResult(kind, s, readings);
    }
}
