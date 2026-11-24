package topology;

import model.Circuit;
import model.Element;
import model.Terminal;
import model.Wire;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.Map;

/** Объединяет клеммы в узлы. Сложность O((T + W) a(T)). */
public final class NodeBuilder {
    public NodeMap build(Circuit c, Contraction rule) {
        DisjointSets sets = new DisjointSets();
        for (Terminal t : c.terminals()) sets.add(t);
        for (Wire w : c.wires()) {
            if (!sets.contains(w.a()) || !sets.contains(w.b()))
                throw new IllegalArgumentException("неизвестная клемма в проводе: " + w.a() + " - " + w.b());
            sets.union(w.a(), w.b());
        }
        for (Element e : c.elements())
            if (rule.contracts(e)) sets.union(e.terminal(0), e.terminal(1));
        Map<Terminal, Integer> roots = new HashMap<>();
        Map<Terminal, Integer> nodeOf = new LinkedHashMap<>();
        for (Terminal t : sets.terminals()) {
            Terminal r = sets.find(t);
            Integer n = roots.get(r);
            if (n == null) { n = roots.size(); roots.put(r, n); }
            nodeOf.put(t, n);
        }
        return new NodeMap(nodeOf);
    }
}
