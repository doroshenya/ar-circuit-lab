package validation;

import model.*;
import topology.Contraction;
import topology.NodeBuilder;
import topology.NodeMap;
import java.util.*;

/**
 * Резистор с закороченными выводами (проводом или ключом). Амперметр параллельно резистору
 * диагностирует AmmeterInParallelRule, а при коротком замыкании источника следствие уже названо.
 */
public final class ElementShortedRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        Source src = c.source();
        NodeMap zeroR = nodes.build(c, Contraction.idealWires());
        List<ValidationError> errors = new ArrayList<>();
        if (zeroR.sameNode(src.terminal(0), src.terminal(1))) return errors;
        NodeMap byWiresAndKeys = nodes.build(c, Contraction.switchesOnly());
        for (Resistor r : c.elementsOf(Resistor.class))
            if (byWiresAndKeys.nodeOf(r, 0) == byWiresAndKeys.nodeOf(r, 1))
                errors.add(new ValidationError(ValidationCode.ELEMENT_SHORTED,
                        "Резистор " + r.id() + " закорочен: его клеммы соединены проводом или ключом", r.id()));
        return errors;
    }
}
