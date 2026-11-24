package app;

import calc.*;
import io.CircuitIO;
import model.Ammeter;
import model.Circuit;
import model.Element;
import validation.ValidationError;
import java.io.PrintStream;
import java.util.List;
import java.util.Map;

/** Демонстрация: java -cp out app.Demo samples/series_ok.json */
public final class Demo {
    public static void main(String[] args) throws Exception {
        System.setOut(new PrintStream(System.out, true, "UTF-8"));
        System.setErr(new PrintStream(System.err, true, "UTF-8"));
        if (args.length < 1) {
            System.out.println("Использование: java -cp out app.Demo <цепь.json>");
            System.exit(2);
        }
        Circuit circuit;
        try {
            circuit = CircuitIO.loadCircuit(args[0]);
        } catch (java.nio.file.NoSuchFileException ex) {
            System.out.println("Файл не найден: " + args[0]);
            System.exit(2);
            return;
        } catch (IllegalArgumentException ex) {
            System.out.println("Ошибка входных данных: " + ex.getMessage());
            System.exit(2);
            return;
        }
        CircuitAnalyzer analyzer = new CircuitAnalyzer();
        System.out.println("Файл цепи: " + args[0]);
        List<ValidationError> errors = analyzer.validate(circuit);
        if (!errors.isEmpty()) {
            System.out.println("Проверка сборки: ОШИБКИ");
            for (ValidationError e : errors) System.out.println("  [" + e.code() + "] " + e.message());
            System.exit(1);
        }
        System.out.println("Проверка сборки: цепь собрана верно");
        System.out.println("Тип соединения: " + analyzer.classify(circuit).label());
        CalcResult calc;
        try {
            calc = analyzer.calculate(circuit);
        } catch (IllegalArgumentException ex) {
            System.out.println("Расчёт невозможен: " + ex.getMessage());
            System.exit(1);
            return;
        }
        Solution s = calc.solution();
        System.out.println("R общее = " + Fmt.number(s.resistance) + " Ом, I общий = " + Fmt.number(s.current) + " А");
        for (Map.Entry<String, ResistorState> r : s.states.entrySet())
            System.out.println("  " + r.getKey() + ": R=" + Fmt.number(r.getValue().resistance()) + " Ом, I="
                    + Fmt.number(r.getValue().current()) + " А, U=" + Fmt.number(r.getValue().voltage()) + " В");
        for (Map.Entry<String, Double> r : calc.readings().entrySet()) {
            Element e = circuit.find(r.getKey());
            System.out.println("  показание " + r.getKey() + " = " + Fmt.number(r.getValue()) + " " + (e instanceof Ammeter ? "А" : "В"));
        }
        System.out.println("Формулы:");
        for (String f : s.formulas) System.out.println("  " + f);
    }
}
