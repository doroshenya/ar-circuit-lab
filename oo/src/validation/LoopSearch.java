package validation;

import model.Circuit;
import model.Element;
import model.Source;
import topology.NodeMap;
import java.util.*;

/** Поиск в ширину: есть ли путь от «+» до «−» источника по элементам, пропускающим ток. O(n + W). */
public final class LoopSearch {
    private LoopSearch() { }

    public static boolean isClosed(Circuit c, NodeMap map) {
        Source src = c.source();
        int start = map.nodeOf(src, 1), goal = map.nodeOf(src, 0);
        Map<Integer, List<Integer>> adj = new HashMap<>();
        for (Element e : c.elements()) {
            if (!e.conductsCurrent()) continue;
            int u = map.nodeOf(e, 0), v = map.nodeOf(e, 1);
            adj.computeIfAbsent(u, k -> new ArrayList<>()).add(v);
            adj.computeIfAbsent(v, k -> new ArrayList<>()).add(u);
        }
        Set<Integer> seen = new HashSet<>(Collections.singleton(start));
        Deque<Integer> queue = new ArrayDeque<>(Collections.singleton(start));
        while (!queue.isEmpty()) {
            int x = queue.pollFirst();
            if (x == goal) return true;
            for (int y : adj.getOrDefault(x, Collections.emptyList()))
                if (seen.add(y)) queue.addLast(y);
        }
        return false;
    }
}
