package topology;

import model.Terminal;
import java.util.*;

/** Система непересекающихся множеств клемм: сжатие путей и объединение по размеру. */
public final class DisjointSets {
    private final Map<Terminal, Terminal> parent = new LinkedHashMap<>();
    private final Map<Terminal, Integer> size = new HashMap<>();

    public void add(Terminal t) { parent.put(t, t); size.put(t, 1); }
    public boolean contains(Terminal t) { return parent.containsKey(t); }
    public Set<Terminal> terminals() { return parent.keySet(); }

    public Terminal find(Terminal t) {
        while (!parent.get(t).equals(t)) {
            parent.put(t, parent.get(parent.get(t)));      // сжатие путей
            t = parent.get(t);
        }
        return t;
    }

    public void union(Terminal a, Terminal b) {
        Terminal ra = find(a), rb = find(b);
        if (ra.equals(rb)) return;
        if (size.get(ra) < size.get(rb)) { Terminal t = ra; ra = rb; rb = t; }
        parent.put(rb, ra);                                // меньшее дерево к большему
        size.put(ra, size.get(ra) + size.get(rb));
    }
}
