import java.io.PrintStream;
import java.util.*;

/**
 * Модульные тесты расчётного ядра (19 тестов) без внешних библиотек:
 * java -cp out Tests [каталог samples]. На объектно-ориентированном этапе тесты
 * переносятся на JUnit.
 */
public final class Tests {
    static String dir = "samples";
    static int passed = 0, failed = 0;

    interface Body { void run() throws Exception; }

    static CircuitCore.Circuit load(String name) throws Exception {
        return CircuitIO.loadCircuit(dir + "/" + name + ".json");
    }

    static List<String> codes(CircuitCore.Circuit c) {
        List<String> r = new ArrayList<>();
        for (CircuitCore.ValidationError e : CircuitCore.validateCircuit(c)) r.add(e.code);
        return r;
    }

    static void check(boolean cond, String msg) { if (!cond) throw new AssertionError(msg); }
    static void eq(Object a, Object b) { check(a.equals(b), "ожидалось " + b + ", получено " + a); }
    static void near(double a, double b) { check(Math.abs(a - b) < 1e-9, "ожидалось " + b + ", получено " + a); }

    static void test(String name, Body b) {
        try { b.run(); passed++; System.out.println("  ok    " + name); }
        catch (Throwable t) { failed++; System.out.println("  FAIL  " + name + " : " + t.getMessage()); }
    }

    static CircuitCore.Element el(CircuitCore.Circuit c, String id) {
        for (CircuitCore.Element e : c.elements) if (e.id.equals(id)) return e;
        return null;
    }

    static void setWires(CircuitCore.Circuit c, String... pairs) {
        c.wires = new ArrayList<>();
        for (String p : pairs) c.wires.add(p.split(" "));
    }

    public static void main(String[] args) throws Exception {
        System.setOut(new PrintStream(System.out, true, "UTF-8"));
        if (args.length > 0) dir = args[0];

        System.out.println("А1 (проверка сборки)");
        test("series_ok", () -> eq(codes(load("series_ok")), Arrays.asList()));
        test("parallel_ok", () -> eq(codes(load("parallel_ok")), Arrays.asList()));
        test("ammeter_in_parallel", () -> eq(codes(load("error_ammeter_parallel")), Arrays.asList("AMMETER_IN_PARALLEL")));
        test("voltmeter_in_series", () -> eq(codes(load("error_voltmeter_series")), Arrays.asList("VOLTMETER_IN_SERIES")));
        test("unconnected_terminals", () -> eq(codes(load("error_not_connected")),
                Arrays.asList("UNCONNECTED_TERMINAL", "UNCONNECTED_TERMINAL")));
        test("short_circuit_by_ammeter_across_source", () -> {
            CircuitCore.Circuit c = load("series_ok");
            c.wires.add(new String[]{"A1.0", "E1.1"});
            c.wires.add(new String[]{"A1.1", "E1.0"});
            check(codes(c).contains("SHORT_CIRCUIT"), "нет SHORT_CIRCUIT");
        });
        test("no_source", () -> {
            CircuitCore.Circuit c = load("series_ok");
            c.elements.remove(el(c, "E1"));
            List<String[]> w = new ArrayList<>();
            for (String[] p : c.wires) if (!p[0].startsWith("E1.") && !p[1].startsWith("E1.")) w.add(p);
            c.wires = w;
            eq(codes(c), Arrays.asList("SOURCE_COUNT"));
        });
        test("open_key_is_not_assembly_error", () -> {
            CircuitCore.Circuit c = load("series_ok");
            el(c, "K1").closed = false;
            eq(codes(c), Arrays.asList());
        });

        System.out.println("А2 (тип соединения)");
        test("series", () -> eq(CircuitCore.classifyConnection(load("series_ok")), "series"));
        test("parallel", () -> eq(CircuitCore.classifyConnection(load("parallel_ok")), "parallel"));
        test("mixed", () -> eq(CircuitCore.classifyConnection(load("mixed_unsupported")), "mixed"));
        test("single", () -> {
            CircuitCore.Circuit c = load("series_ok");
            c.elements.remove(el(c, "R2"));
            setWires(c, "E1.1 K1.0", "K1.1 A1.0", "A1.1 R1.0", "R1.1 E1.0", "V1.0 R1.0", "V1.1 R1.1");
            eq(CircuitCore.classifyConnection(c), "single");
        });

        System.out.println("А3 (расчёт)");
        test("series_values", () -> {
            CircuitCore.CalcResult r = CircuitCore.calculateCircuit(load("series_ok"));
            near(r.rTotal, 30.0); near(r.iTotal, 0.2);
            near(r.resistors.get("R1")[2], 2.0); near(r.resistors.get("R2")[2], 4.0);
            near(r.readings.get("A1"), 0.2); near(r.readings.get("V1"), 2.0);
        });
        test("parallel_values", () -> {
            CircuitCore.CalcResult r = CircuitCore.calculateCircuit(load("parallel_ok"));
            near(r.rTotal, 7.5); near(r.iTotal, 0.8);
            near(r.resistors.get("R1")[1], 0.6); near(r.resistors.get("R2")[1], 0.2);
            near(r.readings.get("A1"), 0.2); near(r.readings.get("V1"), 6.0);
        });
        test("ammeter_in_main_line_of_parallel", () -> {
            CircuitCore.Circuit c = load("parallel_ok");
            setWires(c, "E1.1 K1.0", "K1.1 A1.0", "A1.1 R1.0", "A1.1 R2.0", "R1.1 E1.0", "R2.1 E1.0",
                    "V1.0 R2.0", "V1.1 R2.1");
            near(CircuitCore.calculateCircuit(c).readings.get("A1"), 0.8);
        });
        test("voltmeter_across_two_series_resistors", () -> {
            CircuitCore.Circuit c = load("series_ok");
            setWires(c, "E1.1 K1.0", "K1.1 A1.0", "A1.1 R1.0", "R1.1 R2.0", "R2.1 E1.0", "V1.0 R1.0", "V1.1 R2.1");
            near(CircuitCore.calculateCircuit(c).readings.get("V1"), 6.0);
        });
        test("open_key_gives_zero", () -> {
            CircuitCore.Circuit c = load("series_ok");
            el(c, "K1").closed = false;
            CircuitCore.CalcResult r = CircuitCore.calculateCircuit(c);
            near(r.iTotal, 0.0); near(r.readings.get("A1"), 0.0);
        });
        test("mixed_rejected", () -> {
            try { CircuitCore.calculateCircuit(load("mixed_unsupported")); check(false, "нет исключения"); }
            catch (IllegalArgumentException expected) { /* так и должно быть */ }
        });
        test("formulas_have_substitution", () ->
                check(CircuitCore.calculateCircuit(load("series_ok")).formulas.contains("R = R₁ + R₂ = 10 + 20 = 30 Ом"),
                        "нет формулы с подстановкой"));

        System.out.println("Выполнено тестов: " + (passed + failed) + ", успешно: " + passed + ", ошибок: " + failed);
        System.out.println(failed == 0 ? "OK" : "FAILED");
        System.exit(failed == 0 ? 0 : 1);
    }
}
