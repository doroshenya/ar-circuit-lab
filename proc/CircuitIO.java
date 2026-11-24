import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.util.*;

/** Чтение описания цепи из JSON-файла. Ошибки формата - IllegalArgumentException с указанием места. */
public final class CircuitIO {
    private CircuitIO() { }

    @SuppressWarnings("unchecked")
    public static CircuitCore.Circuit loadCircuit(String path) throws IOException {
        Object parsed = Json.parse(read(path));
        if (!(parsed instanceof Map)) throw bad("корень файла должен быть объектом {...}");
        Map<String, Object> root = (Map<String, Object>) parsed;
        CircuitCore.Circuit c = new CircuitCore.Circuit();
        for (Object o : list(root, "elements")) {
            if (!(o instanceof Map)) throw bad("элемент в списке elements должен быть объектом");
            Map<String, Object> m = (Map<String, Object>) o;
            String id = text(m, "id", "элемента"), type = text(m, "type", "элемента " + id);
            double value = m.containsKey("value") ? number(m, "value", id) : 0.0;
            boolean closed = true;
            if (m.containsKey("closed")) {
                if (!(m.get("closed") instanceof Boolean)) throw bad("поле closed элемента " + id + " должно быть true или false");
                closed = (Boolean) m.get("closed");
            }
            c.elements.add(new CircuitCore.Element(id, type, value, closed));
        }
        for (Object o : list(root, "wires")) {
            if (!(o instanceof List) || ((List<Object>) o).size() != 2
                    || !(((List<Object>) o).get(0) instanceof String) || !(((List<Object>) o).get(1) instanceof String))
                throw bad("провод должен быть парой клемм вида [\"R1.0\", \"E1.1\"]");
            List<Object> w = (List<Object>) o;
            c.wires.add(new String[]{(String) w.get(0), (String) w.get(1)});
        }
        return c;
    }

    @SuppressWarnings("unchecked")
    private static List<Object> list(Map<String, Object> m, String key) {
        if (!(m.get(key) instanceof List)) throw bad("в файле нет списка " + key);
        return (List<Object>) m.get(key);
    }

    private static String text(Map<String, Object> m, String key, String what) {
        if (!(m.get(key) instanceof String)) throw bad("у " + what + " нет текстового поля " + key);
        return (String) m.get(key);
    }

    private static double number(Map<String, Object> m, String key, String id) {
        if (!(m.get(key) instanceof Double)) throw bad("поле " + key + " элемента " + id + " должно быть числом");
        return (Double) m.get(key);
    }

    private static IllegalArgumentException bad(String msg) { return new IllegalArgumentException("ошибка в файле цепи: " + msg); }

    private static String read(String path) throws IOException {
        return new String(Files.readAllBytes(Paths.get(path)), StandardCharsets.UTF_8);
    }
}
