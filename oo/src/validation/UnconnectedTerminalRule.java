package validation;

import model.Circuit;
import model.Terminal;
import model.Wire;
import topology.NodeBuilder;
import java.util.*;

public final class UnconnectedTerminalRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        Set<Terminal> used = new HashSet<>();
        for (Wire w : c.wires()) { used.add(w.a()); used.add(w.b()); }
        List<ValidationError> errors = new ArrayList<>();
        for (Terminal t : c.terminals())
            if (!used.contains(t))
                errors.add(new ValidationError(ValidationCode.UNCONNECTED_TERMINAL,
                        "Клемма " + t + " не подключена", t.elementId()));
        return errors;
    }
}
