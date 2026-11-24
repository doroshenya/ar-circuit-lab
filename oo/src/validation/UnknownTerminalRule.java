package validation;

import model.Circuit;
import model.Terminal;
import model.Wire;
import topology.NodeBuilder;
import java.util.*;

/** Провод не ведёт к несуществующей клемме. */
public final class UnknownTerminalRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        Set<Terminal> existing = new HashSet<>(c.terminals());
        Set<Terminal> reported = new HashSet<>();
        List<ValidationError> errors = new ArrayList<>();
        for (Wire w : c.wires())
            for (Terminal t : List.of(w.a(), w.b()))
                if (!existing.contains(t) && reported.add(t))
                    errors.add(new ValidationError(ValidationCode.UNKNOWN_TERMINAL,
                            "Провод ведёт к несуществующей клемме: " + t, t.elementId()));
        return errors;
    }
}
