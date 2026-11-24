package validation;

import model.Circuit;
import model.Source;
import topology.Contraction;
import topology.NodeBuilder;
import topology.NodeMap;
import java.util.List;

/** Клеммы источника соединены проводами, амперметрами и ключами без резистора. */
public final class ShortCircuitRule implements AssemblyRule {
    @Override public List<ValidationError> check(Circuit c, NodeBuilder nodes) {
        Source src = c.source();
        NodeMap zeroR = nodes.build(c, Contraction.idealWires());
        if (!zeroR.sameNode(src.terminal(0), src.terminal(1))) return List.of();
        return List.of(new ValidationError(ValidationCode.SHORT_CIRCUIT,
                "Короткое замыкание: клеммы источника соединены без резистора", src.id()));
    }
}
