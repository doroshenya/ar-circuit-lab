package io;

import model.*;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.util.List;
import java.util.Map;

/** Чтение описания цепи из JSON-файла. Ошибки формата - IllegalArgumentException с указанием места. */
public final class CircuitIO {
    private CircuitIO() { }

    @SuppressWarnings("unchecked")
    public static Circuit loadCircuit(String path) throws IOException {
        Object parsed = Json.parse(new String(Files.readAllBytes(Paths.get(path)), StandardCharsets.UTF_8));
        if (!(parsed instanceof Map)) throw bad("корень файла должен быть объектом {...}");
        Map<String, Object> root = (Map<String, Object>) parsed;
        Circuit c = new Circuit();
        for (Object o : list(root, "elements")) {
            if (!(o instanceof Map)) throw bad("элемент в списке elements должен быть объектом");
            c.add(createElement((Map<String, Object>) o));
        }
        for (Object o : list(root, "wires")) {
            List<Object> w = o instanceof List ? (List<Object>) o : null;
            if (w == null || w.size() != 2 || !(w.get(0) instanceof String) || !(w.get(1) instanceof String))
                throw bad("провод должен быть парой клемм вида [\"R1.0\", \"E1.1\"]");
            try {
                c.connect((String) w.get(0), (String) w.get(1));
            } catch (IllegalArgumentException | StringIndexOutOfBoundsException e) {
                throw bad("неверная клемма в проводе " + w);
            }
        }
        return c;
    }

    @SuppressWarnings("unchecked")
    private static List<Object> list(Map<String, Object> m, String key) {
        if (!(m.get(key) instanceof List)) throw bad("в файле нет списка " + key);
        return (List<Object>) m.get(key);
    }

    static Element createElement(Map<String, Object> m) {
        if (!(m.get("id") instanceof String)) throw bad("у элемента нет текстового поля id");
        if (!(m.get("type") instanceof String)) throw bad("у элемента " + m.get("id") + " нет текстового поля type");
        String id = (String) m.get("id"), type = (String) m.get("type");
        double value = 0.0;
        if (m.containsKey("value")) {
            if (!(m.get("value") instanceof Double)) throw bad("поле value элемента " + id + " должно быть числом");
            value = (Double) m.get("value");
        }
        boolean closed = true;
        if (m.containsKey("closed")) {
            if (!(m.get("closed") instanceof Boolean)) throw bad("поле closed элемента " + id + " должно быть true или false");
            closed = (Boolean) m.get("closed");
        }
        switch (type) {
            case "source":    return new Source(id, value);
            case "resistor":  return new Resistor(id, value);
            case "switch":    return new Switch(id, closed);
            case "ammeter":   return new Ammeter(id);
            case "voltmeter": return new Voltmeter(id);
            default: throw bad("неизвестный тип элемента " + id + ": " + type);
        }
    }

    private static IllegalArgumentException bad(String msg) { return new IllegalArgumentException("ошибка в файле цепи: " + msg); }
}
