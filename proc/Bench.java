import java.io.PrintStream;
import java.util.*;

/** Эмпирическая проверка линейной сложности: java -cp out Bench */
public final class Bench {
    static CircuitCore.Circuit series(int n) {
        CircuitCore.Circuit c = new CircuitCore.Circuit();
        c.elements.add(new CircuitCore.Element("E1", "source", 10.0, true));
        String prev = "E1.1";
        for (int i = 1; i <= n; i++) {
            c.elements.add(new CircuitCore.Element("R" + i, "resistor", 1.0, true));
            c.wires.add(new String[]{prev, "R" + i + ".0"});
            prev = "R" + i + ".1";
        }
        c.wires.add(new String[]{prev, "E1.0"});
        return c;
    }

    static CircuitCore.Circuit parallel(int n) {
        CircuitCore.Circuit c = new CircuitCore.Circuit();
        c.elements.add(new CircuitCore.Element("E1", "source", 10.0, true));
        for (int i = 1; i <= n; i++) {
            c.elements.add(new CircuitCore.Element("R" + i, "resistor", 1.0, true));
            c.wires.add(new String[]{"E1.1", "R" + i + ".0"});
            c.wires.add(new String[]{"R" + i + ".1", "E1.0"});
        }
        return c;
    }

    interface Task { void run(CircuitCore.Circuit c); }

    static double timeMs(Task t, CircuitCore.Circuit c) {
        for (int i = 0; i < 200; i++) t.run(c);                    // прогрев JIT
        double best = Double.MAX_VALUE;
        for (int r = 0; r < 40; r++) {
            long t0 = System.nanoTime();
            t.run(c);
            best = Math.min(best, (System.nanoTime() - t0) / 1e6);
        }
        return best;
    }

    public static void main(String[] args) throws Exception {
        System.setOut(new PrintStream(System.out, true, "UTF-8"));
        System.out.printf("%6s | %-9s | %10s %10s %10s%n", "n", "схема", "А1, мс", "А2, мс", "А3, мс");
        for (int n : new int[]{500, 1000, 2000, 4000}) {
            for (String name : new String[]{"series", "parallel"}) {
                CircuitCore.Circuit c = name.equals("series") ? series(n) : parallel(n);
                System.out.printf("%6d | %-9s | %10.3f %10.3f %10.3f%n", n, name,
                        timeMs(x -> CircuitCore.validateCircuit(x), c),
                        timeMs(x -> CircuitCore.classifyConnection(x), c),
                        timeMs(x -> CircuitCore.calculateUnchecked(x), c));
            }
        }
    }
}
