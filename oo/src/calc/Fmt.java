package calc;

import java.math.BigDecimal;
import java.math.MathContext;

/** Оформление чисел для формул. */
public final class Fmt {
    private Fmt() { }

    /** Число в текст: 3 значащие цифры (целая часть - полностью), десятичная запятая. */
    public static String number(double x) {
        if (x == 0) return "0";
        if (Double.isNaN(x)) return "не число";
        if (Double.isInfinite(x)) return x > 0 ? "∞" : "-∞";
        BigDecimal exact = new BigDecimal(Double.toString(x));
        // три значащие цифры, но целая часть выводится полностью
        int intDigits = exact.precision() - exact.scale();
        BigDecimal b = exact.round(new MathContext(Math.max(3, intDigits))).stripTrailingZeros();
        return b.toPlainString().replace('.', ',');
    }

    /** Нижний индекс из цифр. */
    public static String subscript(int i) {
        StringBuilder sb = new StringBuilder();
        for (char c : Integer.toString(i).toCharArray()) sb.append("₀₁₂₃₄₅₆₇₈₉".charAt(c - '0'));
        return sb.toString();
    }
}
