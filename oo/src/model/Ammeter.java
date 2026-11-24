package model;

/** Идеальный амперметр: сопротивление 0. */
public final class Ammeter extends Element {
    public Ammeter(String id) { super(id); }
    @Override public boolean idealWire(boolean respectKey) { return true; }
    @Override public boolean conductsCurrent() { return true; }
}
