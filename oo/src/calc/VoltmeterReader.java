package calc;

import model.Circuit;
import model.Element;

/** Модуль разности потенциалов на клеммах вольтметра. */
public final class VoltmeterReader implements InstrumentReader {
    @Override public double read(Element v, Circuit c, Solution s) {
        double a = s.potentials.getOrDefault(s.map.nodeOf(v, 0), 0.0);
        double b = s.potentials.getOrDefault(s.map.nodeOf(v, 1), 0.0);
        return Math.abs(a - b);
    }
}
