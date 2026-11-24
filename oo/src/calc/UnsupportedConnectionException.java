package calc;

/** Смешанное соединение расчёт не поддерживает. */
public final class UnsupportedConnectionException extends IllegalArgumentException {
    public UnsupportedConnectionException(ConnectionKind kind) {
        super(kind == ConnectionKind.MIXED ? "Смешанное соединение не поддерживается"
                : "Соединение не поддерживается: " + kind.label());
    }
}
