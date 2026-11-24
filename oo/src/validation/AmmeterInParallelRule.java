package validation;

import model.*;
import topology.Contraction;
import topology.NodeBuilder;
import topology.NodeMap;
import java.util.ArrayList;
import java.util.List;

/** Амперметр подключён к тем же двум узлам, что резистор или источник. */
public final class AmmeterInParallelRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        NodeMap wiresOnly = nodes.build(c, Contraction.none());
        List<ValidationError> errors = new ArrayList<>();
        for (Ammeter a : c.elementsOf(Ammeter.class)) {
            int a0 = wiresOnly.nodeOf(a, 0), a1 = wiresOnly.nodeOf(a, 1);
            for (Element x : c.elements()) {
                if (x == a || !(x instanceof Resistor || x instanceof Source)) continue;
                if (wiresOnly.spans(x, a0, a1)) {
                    errors.add(new ValidationError(ValidationCode.AMMETER_IN_PARALLEL, "Амперметр " + a.id()
                            + " включён параллельно элементу " + x.id() + "; его нужно включать последовательно", a.id()));
                    break;
                }
            }
        }
        return errors;
    }
}
