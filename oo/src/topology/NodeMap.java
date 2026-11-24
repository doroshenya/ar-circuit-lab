package topology;

import model.Element;
import model.Terminal;
import java.util.LinkedHashMap;
import java.util.Map;

/** Результат построения узлов: клемма -> номер узла. */
public final class NodeMap {
    private final Map<Terminal, Integer> nodeOf;

    NodeMap(Map<Terminal, Integer> nodeOf) { this.nodeOf = nodeOf; }

    public int nodeOf(Terminal t) { return nodeOf.get(t); }
    public int nodeOf(Element e, int index) { return nodeOf.get(e.terminal(index)); }
    public boolean sameNode(Terminal a, Terminal b) { return nodeOf(a) == nodeOf(b); }

    /** Клеммы элемента e подключены к узлам x и y (в любом порядке). */
    public boolean spans(Element e, int x, int y) {
        int a = nodeOf(e, 0), b = nodeOf(e, 1);
        return (a == x && b == y) || (a == y && b == x);
    }

    /** Копия, в которой узлы клемм элемента e слиты. */
    public NodeMap merged(Element e) {
        int a = nodeOf(e, 0), b = nodeOf(e, 1);
        Map<Terminal, Integer> r = new LinkedHashMap<>();
        for (Map.Entry<Terminal, Integer> en : nodeOf.entrySet()) r.put(en.getKey(), en.getValue() == b ? a : en.getValue());
        return new NodeMap(r);
    }
}
