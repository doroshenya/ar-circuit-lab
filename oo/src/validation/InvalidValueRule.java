package validation;

import model.*;
import topology.NodeBuilder;
import java.util.*;

/** Напряжение источника и сопротивления резисторов - положительные конечные числа. */
public final class InvalidValueRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        List<ValidationError> errors = new ArrayList<>();
        for (Element e : c.elements()) {
            double v;
            if (e instanceof Source s) v = s.voltage();
            else if (e instanceof Resistor r) v = r.resistance();
            else continue;
            if (!(v > 0 && !Double.isInfinite(v)))
                errors.add(new ValidationError(ValidationCode.INVALID_VALUE,
                        "Значение элемента " + e.id() + " должно быть положительным числом", e.id()));
        }
        return errors;
    }
}
