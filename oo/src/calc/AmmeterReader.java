package calc;

import model.Circuit;
import model.Element;
import model.Resistor;
import model.Source;
import topology.Contraction;
import topology.NodeBuilder;
import topology.NodeMap;

/** Ток через амперметр = баланс токов в узле его клеммы 0 (закон Кирхгофа для токов). */
public final class AmmeterReader implements InstrumentReader {
    private final NodeBuilder nodes = new NodeBuilder();

    @Override public double read(Element a, Circuit c, Solution s) {
        NodeMap part = nodes.build(c, Contraction.byKeyState().excluding(a));   // узлы без этого амперметра
        int x = part.nodeOf(a, 0);
        Source src = c.source();
        double inj = 0;
        if (part.nodeOf(src, 1) == x) inj += s.current;
        if (part.nodeOf(src, 0) == x) inj -= s.current;
        double outFlow = 0;
        for (Resistor r : c.elementsOf(Resistor.class))
            for (int k = 0; k < 2; k++)
                if (part.nodeOf(r, k) == x) {
                    double mine = s.potentials.getOrDefault(s.map.nodeOf(r, k), 0.0);
                    double other = s.potentials.getOrDefault(s.map.nodeOf(r, 1 - k), 0.0);
                    outFlow += (mine - other) / r.resistance();
                }
        return Math.abs(inj - outFlow);
    }
}
