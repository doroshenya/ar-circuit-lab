package validation;

import model.Circuit;
import model.Voltmeter;
import topology.Contraction;
import topology.NodeBuilder;
import topology.NodeMap;
import java.util.ArrayList;
import java.util.List;

/** Цепь должна быть замкнута; если разрыв создаёт вольтметр, включённый последовательно, - сказать об этом. */
public final class ClosedLoopRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        NodeMap wiresOnly = nodes.build(c, Contraction.none());
        List<ValidationError> errors = new ArrayList<>();
        if (LoopSearch.isClosed(c, wiresOnly)) return errors;
        boolean flagged = false;
        for (Voltmeter v : c.elementsOf(Voltmeter.class)) {
            if (LoopSearch.isClosed(c, wiresOnly.merged(v))) {
                errors.add(new ValidationError(ValidationCode.VOLTMETER_IN_SERIES, "Вольтметр " + v.id()
                        + " включён последовательно; его нужно включать параллельно участку цепи", v.id()));
                flagged = true;
            }
        }
        if (!flagged) errors.add(new ValidationError(ValidationCode.OPEN_CIRCUIT, "Цепь не замкнута", null));
        return errors;
    }
}
