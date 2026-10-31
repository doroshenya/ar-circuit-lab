import java.math.BigDecimal;
import java.math.MathContext;
import java.util.*;

/**
 * CircuitCore - процедурная реализация алгоритмов расчётного ядра приложения
 * «AR-лаборатория: последовательное и параллельное соединение резисторов».
 *
 * Ядро не зависит от AR и графики: оно получает описание собранной цепи
 * (элементы и провода) и возвращает результат проверки и расчёта.
 * Реализация процедурная: данные хранятся в простых структурах без поведения,
 * алгоритмы - статические методы. Объектно-ориентированная версия - следующий этап.
 *
 * Алгоритмы (номера соответствуют главе 11 отчёта):
 *   А1  validateCircuit     - проверка правильности сборки цепи
 *   А2  classifyConnection  - определение типа соединения резисторов
 *   А3  calculateCircuit    - расчёт параметров, показаний приборов, формул
 * Вспомогательный алгоритм: buildNodes (система непересекающихся множеств).
 *
 * Клемма записывается как "id.0" или "id.1"; у источника клемма 1 - «+».
 */
public final class CircuitCore {
    private CircuitCore() { }

    public static final String SOURCE = "source", RESISTOR = "resistor", AMMETER = "ammeter",
            VOLTMETER = "voltmeter", SWITCH = "switch";

    // ----------------------------------------------------------- структуры данных
    public static class Element {
        public String id;
        public String type;
        public double value;       // В для источника, Ом для резистора
        public boolean closed;     // для ключа
        public Element(String id, String type, double value, boolean closed) {
            this.id = id; this.type = type; this.value = value; this.closed = closed;
        }
    }

    public static class Circuit {
        public List<Element> elements = new ArrayList<>();
        public List<String[]> wires = new ArrayList<>();
    }

    public static class ValidationError {
        public String code, message, elementId;
        public ValidationError(String code, String message, String elementId) {
            this.code = code; this.message = message; this.elementId = elementId;
        }
    }

    public static class CalcResult {
        public String connection;
        public double rTotal, iTotal, uSource;
        public boolean keyOpen;
        public Map<String, double[]> resistors = new LinkedHashMap<>();   // id -> {R, I, U}
        public Map<String, Double> readings = new LinkedHashMap<>();
        public List<String> formulas = new ArrayList<>();
    }

    // ----------------------------------------------------------------- служебные
    /** Число в текст: 3 значащие цифры, десятичная запятая. */
    public static String fmt(double x) {
        if (x == 0) return "0";
        BigDecimal b = new BigDecimal(Double.toString(x)).round(new MathContext(3)).stripTrailingZeros();
        return b.toPlainString().replace('.', ',');
    }

    /** Нижний индекс из цифр. */
    public static String sub(int i) {
        StringBuilder sb = new StringBuilder();
        for (char c : Integer.toString(i).toCharArray()) sb.append("₀₁₂₃₄₅₆₇₈₉".charAt(c - '0'));
        return sb.toString();
    }

    static List<String> terminalsOf(Circuit c) {
        List<String> t = new ArrayList<>();
        for (Element e : c.elements) { t.add(e.id + ".0"); t.add(e.id + ".1"); }
        return t;
    }

    static Element findSource(Circuit c) {
        for (Element e : c.elements) if (e.type.equals(SOURCE)) return e;
        return null;
    }

    static List<Element> ofType(Circuit c, String type) {
        List<Element> r = new ArrayList<>();
        for (Element e : c.elements) if (e.type.equals(type)) r.add(e);
        return r;
    }

    // -------------------------------------------------- вспомогательный: узлы цепи
    static String find(Map<String, String> parent, String t) {
        while (!parent.get(t).equals(t)) {
            parent.put(t, parent.get(parent.get(t)));      // сжатие путей
            t = parent.get(t);
        }
        return t;
    }

    static void union(Map<String, String> parent, String a, String b) {
        String ra = find(parent, a), rb = find(parent, b);
        if (!ra.equals(rb)) parent.put(ra, rb);
    }

    /**
     * Объединяет клеммы в узлы. Клеммы, соединённые проводом, образуют один узел;
     * у элементов типов из contract обе клеммы также объединяются (сопротивление 0).
     * Элемент excludeId не объединяется. Сложность O((T+W) a(T)).
     */
    public static Map<String, Integer> buildNodes(Circuit c, Set<String> contract, String excludeId) {
        Map<String, String> parent = new LinkedHashMap<>();
        for (String t : terminalsOf(c)) parent.put(t, t);
        for (String[] w : c.wires) {
            if (!parent.containsKey(w[0]) || !parent.containsKey(w[1]))
                throw new IllegalArgumentException("неизвестная клемма в проводе: " + w[0] + " - " + w[1]);
            union(parent, w[0], w[1]);
        }
        for (Element e : c.elements)
            if (contract.contains(e.type) && !e.id.equals(excludeId)) union(parent, e.id + ".0", e.id + ".1");
        Map<String, Integer> roots = new HashMap<>();
        Map<String, Integer> nodeOf = new LinkedHashMap<>();
        for (String t : parent.keySet()) {
            String r = find(parent, t);
            Integer n = roots.get(r);
            if (n == null) { n = roots.size(); roots.put(r, n); }
            nodeOf.put(t, n);
        }
        return nodeOf;
    }

    static boolean loopClosed(Circuit c, Map<String, Integer> nodeOf, Set<String> conduct) {
        Element src = findSource(c);
        int start = nodeOf.get(src.id + ".1"), goal = nodeOf.get(src.id + ".0");
        Map<Integer, List<Integer>> adj = new HashMap<>();
        for (Element e : c.elements) {
            if (!conduct.contains(e.type)) continue;
            int u = nodeOf.get(e.id + ".0"), v = nodeOf.get(e.id + ".1");
            adj.computeIfAbsent(u, k -> new ArrayList<>()).add(v);
            adj.computeIfAbsent(v, k -> new ArrayList<>()).add(u);
        }
        Set<Integer> seen = new HashSet<>(Collections.singleton(start));
        Deque<Integer> queue = new ArrayDeque<>(Collections.singleton(start));
        while (!queue.isEmpty()) {
            int x = queue.pollFirst();
            if (x == goal) return true;
            for (int y : adj.getOrDefault(x, Collections.emptyList()))
                if (seen.add(y)) queue.addLast(y);
        }
        return false;
    }

    /** Копия отображения «клемма -> узел», где клеммы элемента elemId слиты. */
    static Map<String, Integer> contractOne(Map<String, Integer> nodeOf, String elemId) {
        int a = nodeOf.get(elemId + ".0"), b = nodeOf.get(elemId + ".1");
        Map<String, Integer> r = new LinkedHashMap<>();
        for (Map.Entry<String, Integer> e : nodeOf.entrySet()) r.put(e.getKey(), e.getValue() == b ? a : e.getValue());
        return r;
    }

    static boolean samePair(int a, int b, int x, int y) {
        return (a == x && b == y) || (a == y && b == x);
    }

    // ===================================================================== А1
    /**
     * А1. Проверка правильности сборки. Возвращает список ошибок; пустой список -
     * цепь собрана верно. Состояние ключа не учитывается (проверка до подачи напряжения).
     */
    public static List<ValidationError> validateCircuit(Circuit c) {
        List<ValidationError> errors = new ArrayList<>();
        List<Element> sources = ofType(c, SOURCE);
        if (sources.size() != 1) {
            errors.add(new ValidationError("SOURCE_COUNT", "В цепи должен быть ровно один источник тока", null));
            return errors;
        }
        if (ofType(c, RESISTOR).isEmpty())
            errors.add(new ValidationError("NO_RESISTOR", "В цепи нет резисторов", null));

        Set<String> used = new HashSet<>();
        for (String[] w : c.wires) { used.add(w[0]); used.add(w[1]); }
        for (String t : terminalsOf(c))
            if (!used.contains(t))
                errors.add(new ValidationError("UNCONNECTED_TERMINAL", "Клемма " + t + " не подключена", t.split("\\.")[0]));
        if (!errors.isEmpty()) return errors;

        Map<String, Integer> wiresOnly = buildNodes(c, Collections.emptySet(), null);
        Map<String, Integer> zeroR = buildNodes(c, new HashSet<>(Arrays.asList(AMMETER, SWITCH)), null);
        Element src = sources.get(0);
        if (zeroR.get(src.id + ".0").equals(zeroR.get(src.id + ".1")))
            errors.add(new ValidationError("SHORT_CIRCUIT",
                    "Короткое замыкание: клеммы источника соединены без резистора", src.id));

        // амперметр не должен быть включён параллельно элементу
        for (Element a : ofType(c, AMMETER)) {
            int a0 = wiresOnly.get(a.id + ".0"), a1 = wiresOnly.get(a.id + ".1");
            for (Element x : c.elements) {
                if (x == a || !(x.type.equals(RESISTOR) || x.type.equals(SOURCE))) continue;
                if (samePair(a0, a1, wiresOnly.get(x.id + ".0"), wiresOnly.get(x.id + ".1"))) {
                    errors.add(new ValidationError("AMMETER_IN_PARALLEL", "Амперметр " + a.id
                            + " включён параллельно элементу " + x.id + "; его нужно включать последовательно", a.id));
                    break;
                }
            }
        }

        // цепь должна быть замкнута (вольтметры ток не пропускают)
        Set<String> conduct = new HashSet<>(Arrays.asList(RESISTOR, AMMETER, SWITCH));
        if (!loopClosed(c, wiresOnly, conduct)) {
            boolean flagged = false;
            for (Element v : ofType(c, VOLTMETER)) {
                if (loopClosed(c, contractOne(wiresOnly, v.id), conduct)) {
                    errors.add(new ValidationError("VOLTMETER_IN_SERIES", "Вольтметр " + v.id
                            + " включён последовательно; его нужно включать параллельно участку цепи", v.id));
                    flagged = true;
                }
            }
            if (!flagged) errors.add(new ValidationError("OPEN_CIRCUIT", "Цепь не замкнута", null));
        }
        return errors;
    }

    // ===================================================================== А2
    /**
     * А2. Тип соединения резисторов: "single", "series", "parallel" или "mixed".
     * Амперметры и замкнутые ключи считаются проводами, вольтметры не влияют на цепь.
     * Сложность O(n+W).
     */
    public static String classifyConnection(Circuit c) {
        Map<String, Integer> nodeOf = buildNodes(c, new HashSet<>(Arrays.asList(AMMETER, SWITCH)), null);
        Element src = findSource(c);
        int P = nodeOf.get(src.id + ".1"), N = nodeOf.get(src.id + ".0");
        List<int[]> edges = new ArrayList<>();
        for (Element r : ofType(c, RESISTOR)) edges.add(new int[]{nodeOf.get(r.id + ".0"), nodeOf.get(r.id + ".1")});
        int n = edges.size();
        if (n == 1) return "single";
        boolean allPN = true;
        for (int[] e : edges) if (!samePair(e[0], e[1], P, N)) { allPN = false; break; }
        if (allPN) return "parallel";
        Map<Integer, Integer> degree = new HashMap<>();
        Map<Integer, List<Integer>> adj = new HashMap<>();
        for (int[] e : edges) {
            degree.merge(e[0], 1, Integer::sum);
            degree.merge(e[1], 1, Integer::sum);
            adj.computeIfAbsent(e[0], k -> new ArrayList<>()).add(e[1]);
            adj.computeIfAbsent(e[1], k -> new ArrayList<>()).add(e[0]);
        }
        boolean ok = degree.getOrDefault(P, 0) == 1 && degree.getOrDefault(N, 0) == 1;
        for (Map.Entry<Integer, Integer> d : degree.entrySet())
            if (d.getKey() != P && d.getKey() != N && d.getValue() != 2) ok = false;
        if (ok) {                                    // обход цепочки от P до N
            int prev = -1, cur = P, steps = 0;
            while (cur != N && steps <= n) {
                int next = -1;
                for (int y : adj.get(cur)) if (y != prev) { next = y; break; }
                if (next < 0) break;
                prev = cur; cur = next; steps++;
            }
            if (cur == N && steps == n) return "series";
        }
        return "mixed";
    }

    // ===================================================================== А3
    static Map<Integer, Double> potentials(Circuit c, Map<String, Integer> nodeOf, String kind, double U, double I) {
        Element src = findSource(c);
        int P = nodeOf.get(src.id + ".1"), N = nodeOf.get(src.id + ".0");
        Map<Integer, Double> phi = new HashMap<>();
        phi.put(N, 0.0);
        phi.put(P, U);
        if (kind.equals("series")) {
            Map<Integer, List<double[]>> adj = new HashMap<>();      // узел -> [(сосед, R)]
            for (Element r : ofType(c, RESISTOR)) {
                int u = nodeOf.get(r.id + ".0"), v = nodeOf.get(r.id + ".1");
                adj.computeIfAbsent(u, k -> new ArrayList<>()).add(new double[]{v, r.value});
                adj.computeIfAbsent(v, k -> new ArrayList<>()).add(new double[]{u, r.value});
            }
            int prev = -1, cur = P, guard = 0;
            while (cur != N && guard++ <= c.elements.size()) {       // обход цепочки, O(n)
                double[] nxt = null;
                for (double[] e : adj.get(cur)) if ((int) e[0] != prev) { nxt = e; break; }
                int y = (int) nxt[0];
                phi.put(y, phi.get(cur) - I * nxt[1]);
                prev = cur; cur = y;
            }
        }
        return phi;
    }

    /**
     * А3. Расчёт цепи методом эквивалентных преобразований. Возвращает тип соединения,
     * R, I, значения на резисторах, показания приборов и формулы с подстановкой.
     */
    public static CalcResult calculateCircuit(Circuit c) {
        String kind = classifyConnection(c);
        if (kind.equals("mixed")) throw new IllegalArgumentException("Смешанное соединение не поддерживается");
        Element src = findSource(c);
        double U = src.value;
        List<Element> res = ofType(c, RESISTOR);
        boolean open = false;
        for (Element e : c.elements) if (e.type.equals(SWITCH) && !e.closed) open = true;
        CalcResult out = new CalcResult();
        List<String> forms = out.formulas;
        double R;
        if (kind.equals("single") || kind.equals("series")) {
            R = 0;
            for (Element r : res) R += r.value;
            if (res.size() > 1) {
                StringBuilder a = new StringBuilder(), b = new StringBuilder();
                for (int i = 0; i < res.size(); i++) {
                    if (i > 0) { a.append(" + "); b.append(" + "); }
                    a.append("R").append(sub(i + 1));
                    b.append(fmt(res.get(i).value));
                }
                forms.add("R = " + a + " = " + b + " = " + fmt(R) + " Ом");
            }
        } else {
            double inv = 0;
            for (Element r : res) inv += 1.0 / r.value;
            R = 1.0 / inv;
            StringBuilder a = new StringBuilder(), b = new StringBuilder();
            for (int i = 0; i < res.size(); i++) {
                if (i > 0) { a.append(" + "); b.append(" + "); }
                a.append("1/R").append(sub(i + 1));
                b.append("1/").append(fmt(res.get(i).value));
            }
            forms.add("1/R = " + a + " = " + b + " = " + fmt(inv) + " 1/Ом;  R = " + fmt(R) + " Ом");
        }
        double I = open ? 0.0 : U / R;
        if (!open) forms.add("I = U / R = " + fmt(U) + " / " + fmt(R) + " = " + fmt(I) + " А");
        double sumU = 0, sumI = 0;
        for (int i = 0; i < res.size(); i++) {
            Element r = res.get(i);
            double Ui, Ii;
            if (kind.equals("parallel")) {
                Ui = open ? 0.0 : U;
                Ii = open ? 0.0 : U / r.value;
                if (!open) forms.add("I" + sub(i + 1) + " = U / R" + sub(i + 1) + " = " + fmt(U) + " / "
                        + fmt(r.value) + " = " + fmt(Ii) + " А");
            } else {
                Ui = I * r.value;
                Ii = I;
                if (!open && kind.equals("series")) forms.add("U" + sub(i + 1) + " = I · R" + sub(i + 1) + " = "
                        + fmt(I) + " · " + fmt(r.value) + " = " + fmt(Ui) + " В");
            }
            out.resistors.put(r.id, new double[]{r.value, Ii, Ui});
            sumU += Ui; sumI += Ii;
        }
        if (kind.equals("series") && !open && res.size() > 1) {
            StringBuilder a = new StringBuilder();
            for (int i = 0; i < res.size(); i++) a.append(i > 0 ? " + " : "").append("U").append(sub(i + 1));
            forms.add("U = " + a + " = " + fmt(sumU) + " В");
        }
        if (kind.equals("parallel") && !open) {
            StringBuilder a = new StringBuilder();
            for (int i = 0; i < res.size(); i++) a.append(i > 0 ? " + " : "").append("I").append(sub(i + 1));
            forms.add("I = " + a + " = " + fmt(sumI) + " А");
        }

        // показания приборов
        Set<String> contract = new HashSet<>(Arrays.asList(AMMETER, SWITCH));
        Map<String, Integer> full = buildNodes(c, contract, null);
        Map<Integer, Double> phi = potentials(c, full, kind, U, I);
        for (Element v : ofType(c, VOLTMETER)) {
            int a = full.get(v.id + ".0"), b = full.get(v.id + ".1");
            out.readings.put(v.id, Math.abs(phi.getOrDefault(a, 0.0) - phi.getOrDefault(b, 0.0)));
        }
        for (Element a : ofType(c, AMMETER)) {
            // ток через амперметр = баланс токов в узле его клеммы 0 (закон Кирхгофа)
            Map<String, Integer> part = buildNodes(c, contract, a.id);
            int x = part.get(a.id + ".0");
            double inj = 0;
            if (part.get(src.id + ".1") == x) inj += I;
            if (part.get(src.id + ".0") == x) inj -= I;
            double outFlow = 0;
            for (Element r : res)
                for (int k = 0; k < 2; k++)
                    if (part.get(r.id + "." + k) == x) {
                        int mine = full.get(r.id + "." + k), other = full.get(r.id + "." + (1 - k));
                        outFlow += (phi.getOrDefault(mine, 0.0) - phi.getOrDefault(other, 0.0)) / r.value;
                    }
            out.readings.put(a.id, Math.abs(inj - outFlow));
        }
        out.connection = kind; out.rTotal = R; out.iTotal = I; out.uSource = U; out.keyOpen = open;
        return out;
    }
}
