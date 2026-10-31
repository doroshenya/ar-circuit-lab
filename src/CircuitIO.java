import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.util.*;

/** Чтение описания цепи из JSON-файла. */
public final class CircuitIO {
    private CircuitIO() { }

    @SuppressWarnings("unchecked")
    public static CircuitCore.Circuit loadCircuit(String path) throws IOException {
        Map<String, Object> root = (Map<String, Object>) Json.parse(read(path));
        CircuitCore.Circuit c = new CircuitCore.Circuit();
        for (Object o : (List<Object>) root.get("elements")) {
            Map<String, Object> m = (Map<String, Object>) o;
            double value = m.containsKey("value") ? (Double) m.get("value") : 0.0;
            boolean closed = m.containsKey("closed") ? (Boolean) m.get("closed") : true;
            c.elements.add(new CircuitCore.Element((String) m.get("id"), (String) m.get("type"), value, closed));
        }
        for (Object o : (List<Object>) root.get("wires")) {
            List<Object> w = (List<Object>) o;
            c.wires.add(new String[]{(String) w.get(0), (String) w.get(1)});
        }
        return c;
    }

    private static String read(String path) throws IOException {
        return new String(Files.readAllBytes(Paths.get(path)), StandardCharsets.UTF_8);
    }
}
