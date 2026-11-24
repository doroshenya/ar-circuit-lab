package validation;

import model.Circuit;
import topology.NodeBuilder;
import java.util.ArrayList;
import java.util.List;

/**
 * А1. Проверка правильности сборки. Правила разбиты на этапы; этап, давший ошибки,
 * завершает проверку (топологию имеет смысл строить, только если структура корректна).
 * Состояние ключа не учитывается (проверка до подачи напряжения).
 */
public final class CircuitValidator {
    private final List<List<AssemblyRule>> stages;
    private final NodeBuilder nodes = new NodeBuilder();

    public CircuitValidator() {
        this(List.of(
                List.of(new SourceCountRule()),
                List.of(new NoResistorRule(), new DuplicateIdRule(), new InvalidValueRule(), new UnknownTerminalRule(),
                        new UnconnectedTerminalRule()),
                List.of(new ShortCircuitRule(), new ElementShortedRule(), new AmmeterInParallelRule(), new ClosedLoopRule())));
    }

    public CircuitValidator(List<List<AssemblyRule>> stages) { this.stages = stages; }

    public List<ValidationError> validate(Circuit c) {
        for (List<AssemblyRule> stage : stages) {
            List<ValidationError> errors = new ArrayList<>();
            for (AssemblyRule rule : stage) errors.addAll(rule.check(c, nodes));
            if (!errors.isEmpty()) return errors;
        }
        return List.of();
    }
}
