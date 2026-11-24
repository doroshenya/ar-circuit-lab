package validation;

import model.Circuit;
import topology.NodeBuilder;
import java.util.List;

/** Одна проверка правильности сборки. Новая проверка - новый класс, валидатор не меняется. */
public interface AssemblyRule {
    List<ValidationError> check(Circuit c, NodeBuilder nodes);
}
