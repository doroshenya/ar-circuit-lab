import java.io.PrintStream;
import java.util.*;

/** Демонстрация: java -cp out Demo samples/series_ok.json */
public final class Demo {
    public static void main(String[] args) throws Exception {
        System.setOut(new PrintStream(System.out, true, "UTF-8"));
        System.setErr(new PrintStream(System.err, true, "UTF-8"));
        if (args.length < 1) {
            System.out.println("Использование: java -cp out Demo <цепь.json>");
            System.exit(2);
        }
        CircuitCore.Circuit circuit;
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
        System.out.println("Файл цепи: " + args[0]);
        List<CircuitCore.ValidationError> errors = CircuitCore.validateCircuit(circuit);
        if (!errors.isEmpty()) {
            System.out.println("Проверка сборки: ОШИБКИ");
            for (CircuitCore.ValidationError e : errors) System.out.println("  [" + e.code + "] " + e.message);
            System.exit(1);
        }
        System.out.println("Проверка сборки: цепь собрана верно");
        System.out.println("Тип соединения: " + CircuitCore.classifyConnection(circuit));
        CircuitCore.CalcResult calc;
        try {
            calc = CircuitCore.calculateCircuit(circuit);
        } catch (IllegalArgumentException ex) {
            System.out.println("Расчёт невозможен: " + ex.getMessage());
            System.exit(1);
            return;
        }
        System.out.println("R общее = " + CircuitCore.fmt(calc.rTotal) + " Ом, I общий = " + CircuitCore.fmt(calc.iTotal) + " А");
        for (Map.Entry<String, double[]> r : calc.resistors.entrySet())
            System.out.println("  " + r.getKey() + ": R=" + CircuitCore.fmt(r.getValue()[0]) + " Ом, I="
                    + CircuitCore.fmt(r.getValue()[1]) + " А, U=" + CircuitCore.fmt(r.getValue()[2]) + " В");
        for (Map.Entry<String, Double> r : calc.readings.entrySet())
            System.out.println("  показание " + r.getKey() + " = " + CircuitCore.fmt(r.getValue()) + " " + unit(circuit, r.getKey()));
        System.out.println("Формулы:");
        for (String f : calc.formulas) System.out.println("  " + f);
    }

    /** Единица измерения показания: А для амперметра, В для вольтметра. */
    private static String unit(CircuitCore.Circuit c, String id) {
        for (CircuitCore.Element e : c.elements)
            if (e.id.equals(id)) return e.type.equals(CircuitCore.AMMETER) ? "А" : "В";
        return "";
    }
}
