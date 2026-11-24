package model;

/** Резистор, Ом. */
public final class Resistor extends Element {
    private final double resistance;
    public Resistor(String id, double resistance) { super(id); this.resistance = resistance; }
    public double resistance() { return resistance; }
    @Override public boolean conductsCurrent() { return true; }
}
