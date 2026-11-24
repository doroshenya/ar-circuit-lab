package model;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;

/** Описание собранной цепи: элементы и провода. */
public final class Circuit {
    private final List<Element> elements = new ArrayList<>();
    private final List<Wire> wires = new ArrayList<>();

    public void add(Element e) { elements.add(e); }
    public boolean remove(Element e) { return elements.remove(e); }
    public void connect(Terminal a, Terminal b) { wires.add(new Wire(a, b)); }
    public void connect(String a, String b) { connect(Terminal.parse(a), Terminal.parse(b)); }
    public void removeWiresOf(String elementId) {
        wires.removeIf(w -> w.a().elementId().equals(elementId) || w.b().elementId().equals(elementId));
    }
    public void clearWires() { wires.clear(); }

    public List<Element> elements() { return Collections.unmodifiableList(elements); }
    public List<Wire> wires() { return Collections.unmodifiableList(wires); }

    public Element find(String id) {
        for (Element e : elements) if (e.id().equals(id)) return e;
        return null;
    }

    public <T extends Element> List<T> elementsOf(Class<T> kind) {
        List<T> r = new ArrayList<>();
        for (Element e : elements) if (kind.isInstance(e)) r.add(kind.cast(e));
        return r;
    }

    /** Первый источник или null. */
    public Source source() {
        for (Element e : elements) if (e instanceof Source s) return s;
        return null;
    }

    public List<Terminal> terminals() {
        List<Terminal> t = new ArrayList<>();
        for (Element e : elements) t.addAll(e.terminals());
        return t;
    }
}
