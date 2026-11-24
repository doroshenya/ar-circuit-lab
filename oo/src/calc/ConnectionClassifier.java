package calc;

import model.Circuit;
import model.Resistor;
import model.Source;
import topology.Contraction;
import topology.NodeBuilder;
import topology.NodeMap;
import java.util.*;

/**
 * А2. Тип соединения резисторов. Амперметры и ключи считаются проводами,
 * вольтметры на цепь не влияют. Сложность O(n + W).
 */
public final class ConnectionClassifier {
    private final NodeBuilder nodes = new NodeBuilder();

    public ConnectionKind classify(Circuit c) {
        NodeMap map = nodes.build(c, Contraction.idealWires());
        Source src = c.source();
        int P = map.nodeOf(src, 1), N = map.nodeOf(src, 0);
        List<Resistor> res = c.elementsOf(Resistor.class);
        int n = res.size();
        if (n == 1) return ConnectionKind.SINGLE;
        boolean allPN = true;
        for (Resistor r : res) if (!map.spans(r, P, N)) { allPN = false; break; }
        if (allPN) return ConnectionKind.PARALLEL;
        Map<Integer, Integer> degree = new HashMap<>();
        Map<Integer, List<Integer>> adj = new HashMap<>();
        for (Resistor r : res) {
            int u = map.nodeOf(r, 0), v = map.nodeOf(r, 1);
            degree.merge(u, 1, Integer::sum);
            degree.merge(v, 1, Integer::sum);
            adj.computeIfAbsent(u, k -> new ArrayList<>()).add(v);
            adj.computeIfAbsent(v, k -> new ArrayList<>()).add(u);
        }
        boolean ok = degree.getOrDefault(P, 0) == 1 && degree.getOrDefault(N, 0) == 1;
        for (Map.Entry<Integer, Integer> d : degree.entrySet())
            if (d.getKey() != P && d.getKey() != N && d.getValue() != 2) ok = false;
        if (ok) {                                    // обход цепочки от P до N
            int prev = -1, cur = P, steps = 0;
            while (cur != N && steps <= n) {
                int next = -1;
                for (int y : adj.get(cur)) if (y != prev) { next = y; break; }
                if (next < 0) break;
                prev = cur; cur = next; steps++;
            }
            if (cur == N && steps == n) return ConnectionKind.SERIES;
        }
        return ConnectionKind.MIXED;
    }
}
