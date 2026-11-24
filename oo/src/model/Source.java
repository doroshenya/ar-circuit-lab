package model;

/** Источник постоянного напряжения, В. Клемма 1 - «плюс». */
public final class Source extends Element {
    private final double voltage;
    public Source(String id, double voltage) { super(id); this.voltage = voltage; }
    public double voltage() { return voltage; }
}
