package validation;

import model.Circuit;
import model.Source;
import topology.NodeBuilder;
import java.util.List;

public final class SourceCountRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        if (c.elementsOf(Source.class).size() == 1) return List.of();
        return List.of(new ValidationError(ValidationCode.SOURCE_COUNT,
                "В цепи должен быть ровно один источник тока", null));
    }
}
