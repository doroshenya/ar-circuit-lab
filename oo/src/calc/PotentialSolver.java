package calc;

import model.Circuit;
import model.Resistor;
import model.Source;
import topology.NodeMap;
import java.util.*;

/**
 * Потенциалы узлов. φ(«−») = 0, φ(«+») = U; остальные узлы получают значение от ближайшей
 * клеммы источника по резисторам: от «+» потенциал убывает на Iᵢ·Rᵢ, от «−» растёт.
 * Узел за разомкнутым ключом связан резисторами без тока и получает потенциал клеммы. O(n).
 */
public final class PotentialSolver {
    public Map<Integer, Double> solve(Circuit c, NodeMap map, Solution s) {
        Source src = c.source();
        int P = map.nodeOf(src, 1), N = map.nodeOf(src, 0);
        Map<Integer, Double> phi = new HashMap<>();
        phi.put(N, 0.0);
        phi.put(P, s.sourceVoltage);
        Map<Integer, List<double[]>> adj = new HashMap<>();   // узел -> [(сосед, падение I·R)]
        for (Resistor r : c.elementsOf(Resistor.class)) {
            int u = map.nodeOf(r, 0), v = map.nodeOf(r, 1);
            double drop = s.states.get(r.id()).current() * r.resistance();
            adj.computeIfAbsent(u, k -> new ArrayList<>()).add(new double[]{v, drop});
            adj.computeIfAbsent(v, k -> new ArrayList<>()).add(new double[]{u, drop});
        }
        spread(phi, adj, P, N, -1);
        spread(phi, adj, N, P, +1);
        return phi;
    }

    /** Поиск в ширину от клеммы from; через противоположную клемму stop не идём. */
    private static void spread(Map<Integer, Double> phi, Map<Integer, List<double[]>> adj, int from, int stop, int sign) {
        Set<Integer> seen = new HashSet<>(Collections.singleton(from));
        Deque<Integer> queue = new ArrayDeque<>(Collections.singleton(from));
        while (!queue.isEmpty()) {
            int x = queue.pollFirst();
            for (double[] e : adj.getOrDefault(x, Collections.emptyList())) {
                int y = (int) e[0];
                if (!seen.add(y)) continue;
                phi.putIfAbsent(y, phi.get(x) + sign * e[1]);
                if (y != stop) queue.addLast(y);
            }
        }
    }
}
