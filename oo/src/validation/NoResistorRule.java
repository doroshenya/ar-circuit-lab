package validation;

import model.Circuit;
import model.Resistor;
import topology.NodeBuilder;
import java.util.List;

public final class NoResistorRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        if (!c.elementsOf(Resistor.class).isEmpty()) return List.of();
        return List.of(new ValidationError(ValidationCode.NO_RESISTOR, "В цепи нет резисторов", null));
    }
}
