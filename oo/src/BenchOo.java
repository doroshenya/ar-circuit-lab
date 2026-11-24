import calc.*;
import model.*;

/** Сравнение времени процедурной и объектной версий: java -cp out BenchOo */
public final class BenchOo {
    static CircuitCore.Circuit seriesOld(int n) {
        CircuitCore.Circuit c = new CircuitCore.Circuit();
        c.elements.add(new CircuitCore.Element("E1", "source", 10.0, true));
        String prev = "E1.1";
        for (int i = 1; i <= n; i++) {
            c.elements.add(new CircuitCore.Element("R" + i, "resistor", 1.0, true));
            c.wires.add(new String[]{prev, "R" + i + ".0"}); prev = "R" + i + ".1";
        }
        c.wires.add(new String[]{prev, "E1.0"});
        return c;
    }
    static CircuitCore.Circuit parallelOld(int n) {
        CircuitCore.Circuit c = new CircuitCore.Circuit();
        c.elements.add(new CircuitCore.Element("E1", "source", 10.0, true));
        for (int i = 1; i <= n; i++) {
            c.elements.add(new CircuitCore.Element("R" + i, "resistor", 1.0, true));
            c.wires.add(new String[]{"E1.1", "R" + i + ".0"}); c.wires.add(new String[]{"R" + i + ".1", "E1.0"});
        }
        return c;
    }
    static double best(Runnable r) {
        for (int i = 0; i < 200; i++) r.run();
        double b = Double.MAX_VALUE;
        for (int k = 0; k < 40; k++) { long t = System.nanoTime(); r.run(); b = Math.min(b, (System.nanoTime() - t) / 1e6); }
        return b;
    }
    /** А3 замеряется без проверки сборки (solve и calculateUnchecked), как в Bench. */
    public static void main(String[] a) {
        CircuitAnalyzer an = new CircuitAnalyzer();
        System.out.printf("%6s | %-8s | %9s %9s | %9s %9s | %9s %9s%n", "n", "схема", "А1 проц", "А1 ООП", "А2 проц", "А2 ООП", "А3 проц", "А3 ООП");
        for (int n : new int[]{1000, 4000}) for (String name : new String[]{"series", "parallel"}) {
            CircuitCore.Circuit o = name.equals("series") ? seriesOld(n) : parallelOld(n);
            Circuit c = Compare.convert(o);
            System.out.printf("%6d | %-8s | %9.3f %9.3f | %9.3f %9.3f | %9.3f %9.3f%n", n, name,
                best(() -> CircuitCore.validateCircuit(o)), best(() -> an.validate(c)),
                best(() -> CircuitCore.classifyConnection(o)), best(() -> an.classify(c)),
                best(() -> CircuitCore.calculateUnchecked(o)), best(() -> an.solve(c)));
        }
    }
}
