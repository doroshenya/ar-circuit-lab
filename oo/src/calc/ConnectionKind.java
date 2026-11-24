package calc;

/** Тип соединения резисторов. */
public enum ConnectionKind {
    SINGLE("single"), SERIES("series"), PARALLEL("parallel"), MIXED("mixed");

    private final String label;
    ConnectionKind(String label) { this.label = label; }
    public String label() { return label; }
}
