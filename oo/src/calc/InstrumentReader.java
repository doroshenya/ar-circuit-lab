package calc;

import model.Circuit;
import model.Element;

/** Показание прибора определённого типа. */
public interface InstrumentReader {
    double read(Element instrument, Circuit c, Solution s);
}
