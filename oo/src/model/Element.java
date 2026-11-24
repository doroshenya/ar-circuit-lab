package model;

import java.util.List;

/**
 * Элемент цепи. Различия в поведении вынесены в методы, чтобы алгоритмы не проверяли
 * тип элемента по строке: idealWire - считается ли элемент проводом при построении узлов,
 * conductsCurrent - пропускает ли элемент ток (вольтметр и источник не пропускают).
 */
public abstract class Element {
    private final String id;

    protected Element(String id) { this.id = id; }

    public String id() { return id; }
    public Terminal terminal(int index) { return new Terminal(id, index); }
    public List<Terminal> terminals() { return List.of(terminal(0), terminal(1)); }

    /** respectKey = true: разомкнутый ключ - разрыв; false: ключ всегда считается проводом. */
    public boolean idealWire(boolean respectKey) { return false; }

    public boolean conductsCurrent() { return false; }
}
