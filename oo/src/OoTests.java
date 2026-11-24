import calc.*;
import io.CircuitIO;
import model.*;
import calc.Fmt;
import validation.ValidationCode;
import validation.ValidationError;
import java.io.PrintStream;
import java.util.*;

/**
 * Модульные тесты объектно-ориентированного ядра (те же 36 проверок, что в Tests.java). Без внешних библиотек: java -cp out OoTests [каталог samples].
 * При переходе на JUnit каждый test(...) становится методом с @Test.
 */
public final class OoTests {
    static String dir = "samples";
    static int passed = 0, failed = 0;
    static final CircuitAnalyzer analyzer = new CircuitAnalyzer();

    interface Body { void run() throws Exception; }

    static Circuit load(String name) throws Exception { return CircuitIO.loadCircuit(dir + "/" + name + ".json"); }

    static List<ValidationCode> codes(Circuit c) {
        List<ValidationCode> r = new ArrayList<>();
        for (ValidationError e : analyzer.validate(c)) r.add(e.code());
        return r;
    }

    static void check(boolean cond, String msg) { if (!cond) throw new AssertionError(msg); }
    static void eq(Object a, Object b) { check(a.equals(b), "ожидалось " + b + ", получено " + a); }
    static void near(double a, double b) { check(Math.abs(a - b) < 1e-9, "ожидалось " + b + ", получено " + a); }

    static void test(String name, Body b) {
        try { b.run(); passed++; System.out.println("  ok    " + name); }
        catch (Throwable t) { failed++; System.out.println("  FAIL  " + name + " : " + t); }
    }

    static String temp(String text) throws Exception {
        java.nio.file.Path p = java.nio.file.Files.createTempFile("circuit", ".json");
        java.nio.file.Files.write(p, text.getBytes(java.nio.charset.StandardCharsets.UTF_8));
        p.toFile().deleteOnExit();
        return p.toString();
    }

    static void setWires(Circuit c, String... pairs) {
        c.clearWires();
        for (String p : pairs) { String[] t = p.split(" "); c.connect(t[0], t[1]); }
    }

    public static void main(String[] args) throws Exception {
        System.setOut(new PrintStream(System.out, true, "UTF-8"));
        if (args.length > 0) dir = args[0];
        ValidationCode.valueOf("SOURCE_COUNT");

        System.out.println("А1 (проверка сборки)");
        test("series_ok", () -> eq(codes(load("series_ok")), List.of()));
        test("parallel_ok", () -> eq(codes(load("parallel_ok")), List.of()));
        test("ammeter_in_parallel", () -> eq(codes(load("error_ammeter_parallel")), List.of(ValidationCode.AMMETER_IN_PARALLEL)));
        test("voltmeter_in_series", () -> eq(codes(load("error_voltmeter_series")), List.of(ValidationCode.VOLTMETER_IN_SERIES)));
        test("unconnected_terminals", () -> eq(codes(load("error_not_connected")),
                List.of(ValidationCode.UNCONNECTED_TERMINAL, ValidationCode.UNCONNECTED_TERMINAL)));
        test("short_circuit_by_ammeter_across_source", () -> {
            Circuit c = load("series_ok");
            c.connect("A1.0", "E1.1");
            c.connect("A1.1", "E1.0");
            check(codes(c).contains(ValidationCode.SHORT_CIRCUIT), "нет SHORT_CIRCUIT");
        });
        test("no_source", () -> {
            Circuit c = load("series_ok");
            c.remove(c.find("E1"));
            c.removeWiresOf("E1");
            eq(codes(c), List.of(ValidationCode.SOURCE_COUNT));
        });
        test("open_key_is_not_assembly_error", () -> {
            Circuit c = load("series_ok");
            ((Switch) c.find("K1")).setClosed(false);
            eq(codes(c), List.of());
        });

        System.out.println("А2 (тип соединения)");
        test("series", () -> eq(analyzer.classify(load("series_ok")), ConnectionKind.SERIES));
        test("parallel", () -> eq(analyzer.classify(load("parallel_ok")), ConnectionKind.PARALLEL));
        test("mixed", () -> eq(analyzer.classify(load("mixed_unsupported")), ConnectionKind.MIXED));
        test("single", () -> {
            Circuit c = load("series_ok");
            c.remove(c.find("R2"));
            setWires(c, "E1.1 K1.0", "K1.1 A1.0", "A1.1 R1.0", "R1.1 E1.0", "V1.0 R1.0", "V1.1 R1.1");
            eq(analyzer.classify(c), ConnectionKind.SINGLE);
        });

        System.out.println("А3 (расчёт)");
        test("series_values", () -> {
            CalcResult r = analyzer.calculate(load("series_ok"));
            near(r.solution().resistance, 30.0); near(r.solution().current, 0.2);
            near(r.solution().states.get("R1").voltage(), 2.0); near(r.solution().states.get("R2").voltage(), 4.0);
            near(r.readings().get("A1"), 0.2); near(r.readings().get("V1"), 2.0);
        });
        test("parallel_values", () -> {
            CalcResult r = analyzer.calculate(load("parallel_ok"));
            near(r.solution().resistance, 7.5); near(r.solution().current, 0.8);
            near(r.solution().states.get("R1").current(), 0.6); near(r.solution().states.get("R2").current(), 0.2);
            near(r.readings().get("A1"), 0.2); near(r.readings().get("V1"), 6.0);
        });
        test("ammeter_in_main_line_of_parallel", () -> {
            Circuit c = load("parallel_ok");
            setWires(c, "E1.1 K1.0", "K1.1 A1.0", "A1.1 R1.0", "A1.1 R2.0", "R1.1 E1.0", "R2.1 E1.0",
                    "V1.0 R2.0", "V1.1 R2.1");
            near(analyzer.calculate(c).readings().get("A1"), 0.8);
        });
        test("voltmeter_across_two_series_resistors", () -> {
            Circuit c = load("series_ok");
            setWires(c, "E1.1 K1.0", "K1.1 A1.0", "A1.1 R1.0", "R1.1 R2.0", "R2.1 E1.0", "V1.0 R1.0", "V1.1 R2.1");
            near(analyzer.calculate(c).readings().get("V1"), 6.0);
        });
        test("open_key_gives_zero", () -> {
            Circuit c = load("series_ok");
            ((Switch) c.find("K1")).setClosed(false);
            CalcResult r = analyzer.calculate(c);
            near(r.solution().current, 0.0); near(r.readings().get("A1"), 0.0);
        });
        test("mixed_rejected", () -> {
            try { analyzer.calculate(load("mixed_unsupported")); check(false, "нет исключения"); }
            catch (UnsupportedConnectionException expected) { /* так и должно быть */ }
        });
        test("formulas_have_substitution", () ->
                check(analyzer.calculate(load("series_ok")).solution().formulas.contains("R = R₁ + R₂ = 10 + 20 = 30 Ом"),
                        "нет формулы с подстановкой"));

        System.out.println("Открытый ключ (новые)");
        test("open_key_voltmeter_across_key_shows_source_voltage", () -> {
            CalcResult r = analyzer.calculate(load("series_key_open"));
            near(r.readings().get("V1"), 6.0); near(r.readings().get("A1"), 0.0); near(r.solution().current, 0.0);
        });
        test("open_key_voltmeter_across_source_and_resistor", () -> {
            Circuit c = load("series_key_open");
            setWires(c, "E1.1 K1.0", "K1.1 A1.0", "A1.1 R1.0", "R1.1 R2.0", "R2.1 E1.0", "V1.0 E1.1", "V1.1 E1.0");
            near(analyzer.calculate(c).readings().get("V1"), 6.0);
            setWires(c, "E1.1 K1.0", "K1.1 A1.0", "A1.1 R1.0", "R1.1 R2.0", "R2.1 E1.0", "V1.0 R1.0", "V1.1 R1.1");
            near(analyzer.calculate(c).readings().get("V1"), 0.0);
        });
        test("open_key_in_parallel_branch_keeps_other_branch", () -> {
            CalcResult r = analyzer.calculate(load("parallel_branch_open"));
            near(r.solution().current, 0.6); near(r.solution().resistance, 10.0);
            near(r.solution().states.get("R1").current(), 0.6); near(r.solution().states.get("R2").current(), 0.0);
            near(r.readings().get("A1"), 0.0); near(r.readings().get("V1"), 0.0);
        });
        test("open_key_in_main_line_of_parallel_zeroes_all", () -> {
            Circuit c = load("parallel_ok");
            ((Switch) c.find("K1")).setClosed(false);
            CalcResult r = analyzer.calculate(c);
            near(r.solution().current, 0.0); near(r.readings().get("A1"), 0.0); near(r.readings().get("V1"), 0.0);
        });


        System.out.println("А1 (дополнительные проверки)");
        test("no_resistor", () -> {
            Circuit c = new Circuit();
            c.add(new Source("E1", 6.0)); c.add(new Switch("K1", true));
            setWires(c, "E1.1 K1.0", "K1.1 E1.0");
            eq(codes(c), List.of(ValidationCode.NO_RESISTOR));
        });
        test("open_circuit", () -> {
            Circuit c = new Circuit();
            c.add(new Source("E1", 6.0)); c.add(new Resistor("R1", 10.0));
            setWires(c, "E1.1 R1.0", "R1.1 R1.1", "E1.0 E1.0");
            eq(codes(c), List.of(ValidationCode.OPEN_CIRCUIT));
        });
        test("short_circuit_by_wire", () -> {
            Circuit c = new Circuit();
            c.add(new Source("E1", 6.0)); c.add(new Resistor("R1", 10.0));
            setWires(c, "E1.1 E1.0", "R1.0 R1.1");
            eq(codes(c), List.of(ValidationCode.SHORT_CIRCUIT));
        });
        test("element_shorted_by_wire", () -> eq(codes(load("error_element_shorted")), List.of(ValidationCode.ELEMENT_SHORTED)));
        test("zero_resistance", () -> eq(codes(load("error_zero_resistance")), List.of(ValidationCode.INVALID_VALUE)));
        test("negative_resistance", () -> eq(codes(load("error_negative_resistance")), List.of(ValidationCode.INVALID_VALUE)));
        test("unknown_terminal_in_wire", () -> eq(codes(load("error_unknown_terminal")), List.of(ValidationCode.UNKNOWN_TERMINAL)));
        test("duplicate_id", () -> eq(codes(load("error_duplicate_id")), List.of(ValidationCode.DUPLICATE_ID)));
        test("unknown_element_type_rejected_by_loader", () -> {
            try { load("error_unknown_type"); check(false, "нет исключения"); }
            catch (IllegalArgumentException e) { check(e.getMessage().contains("lamp"), "нет названия типа: " + e.getMessage()); }
        });

        System.out.println("А3 (предусловие, формат чисел)");
        test("calculate_rejects_wrong_assembly", () -> {
            try { analyzer.calculate(load("error_zero_resistance")); check(false, "нет исключения"); }
            catch (IllegalArgumentException expected) { /* предусловие проверяется внутри расчёта */ }
        });
        test("fmt_keeps_integer_part", () -> {
            eq(Fmt.number(12345), "12345"); eq(Fmt.number(12365), "12365");
            eq(Fmt.number(7.5), "7,5"); eq(Fmt.number(6.6667), "6,67"); eq(Fmt.number(0.000485), "0,000485");
        });

        System.out.println("Чтение файлов (CircuitIO, Json)");
        test("broken_json_has_position", () -> {
            try { CircuitIO.loadCircuit(temp("{\"elements\": [ {\"id\": \"E1\"")); check(false, "нет исключения"); }
            catch (IllegalArgumentException e) { check(e.getMessage().contains("позиции"), "нет позиции в сообщении: " + e.getMessage()); }
        });
        test("missing_elements_list", () -> {
            try { CircuitIO.loadCircuit(temp("{\"wires\": []}")); check(false, "нет исключения"); }
            catch (IllegalArgumentException e) { check(e.getMessage().contains("elements"), "нет имени поля: " + e.getMessage()); }
        });

        System.out.println("Выполнено тестов: " + (passed + failed) + ", успешно: " + passed + ", ошибок: " + failed);
        System.out.println(failed == 0 ? "OK" : "FAILED");
        System.exit(failed == 0 ? 0 : 1);
    }
}
