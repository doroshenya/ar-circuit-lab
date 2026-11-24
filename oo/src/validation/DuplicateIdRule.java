package validation;

import model.Circuit;
import model.Element;
import topology.NodeBuilder;
import java.util.*;

/** Идентификаторы элементов не повторяются. */
public final class DuplicateIdRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        Set<String> ids = new HashSet<>();
        List<ValidationError> errors = new ArrayList<>();
        for (Element e : c.elements())
            if (!ids.add(e.id()))
                errors.add(new ValidationError(ValidationCode.DUPLICATE_ID, "Повторяющийся идентификатор элемента: " + e.id(), e.id()));
        return errors;
    }
}
