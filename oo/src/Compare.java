import calc.*;
import model.*;
import validation.ValidationError;
import java.util.*;

/** Сравнение процедурного ядра (CircuitCore) и объектно-ориентированного на случайных цепях. */
public final class Compare {
    static Random rnd;
    static int cases = 0, validated = 0, calculated = 0, mixed = 0, errorsSeen = 0, openKey = 0, diffs = 0;

    static CircuitCore.Circuit gen() {
        CircuitCore.Circuit c = new CircuitCore.Circuit();
        c.elements.add(new CircuitCore.Element("E1", "source", 1 + rnd.nextInt(24), true));
        int n = 1 + rnd.nextInt(5);
        for (int i = 1; i <= n; i++) c.elements.add(new CircuitCore.Element("R" + i, "resistor", 1 + rnd.nextInt(90), true));
        boolean hasKey = rnd.nextInt(10) < 8, hasAmm = rnd.nextInt(10) < 7, hasVolt = rnd.nextInt(10) < 8;
        boolean open = hasKey && rnd.nextInt(3) == 0;
        if (hasKey) c.elements.add(new CircuitCore.Element("K1", "switch", 0, !open));
        if (hasAmm) c.elements.add(new CircuitCore.Element("A1", "ammeter", 0, true));
        if (hasVolt) c.elements.add(new CircuitCore.Element("V1", "voltmeter", 0, true));
        boolean parallel = n > 1 && rnd.nextBoolean();
        int branches = parallel ? n : 1;
        // куда поставить ключ и амперметр: -1 общая часть, иначе номер ветви
        int keyAt = parallel && rnd.nextBoolean() ? rnd.nextInt(branches) : -1;
        int ammAt = parallel && rnd.nextBoolean() ? rnd.nextInt(branches) : -1;
        List<String> common = new ArrayList<>();
        if (hasKey && keyAt < 0) common.add("K1");
        if (hasAmm && ammAt < 0) common.add("A1");
        Collections.shuffle(common, rnd);
        String prev = "E1.1";
        for (String e : common) { c.wires.add(new String[]{prev, e + ".0"}); prev = e + ".1"; }
        if (!parallel) {
            for (int i = 1; i <= n; i++) { c.wires.add(new String[]{prev, "R" + i + ".0"}); prev = "R" + i + ".1"; }
            c.wires.add(new String[]{prev, "E1.0"});
        } else {
            for (int b = 0; b < branches; b++) {
                List<String> chain = new ArrayList<>(List.of("R" + (b + 1)));
                if (hasKey && keyAt == b) chain.add("K1");
                if (hasAmm && ammAt == b) chain.add("A1");
                Collections.shuffle(chain, rnd);
                String p = prev;
                for (String e : chain) { c.wires.add(new String[]{p, e + ".0"}); p = e + ".1"; }
                c.wires.add(new String[]{p, "E1.0"});
            }
        }
        if (hasVolt) {
            List<String> terms = new ArrayList<>();
            for (CircuitCore.Element e : c.elements) if (!e.id.equals("V1")) { terms.add(e.id + ".0"); terms.add(e.id + ".1"); }
            String a, b;
            if (rnd.nextInt(3) > 0) { String r = "R" + (1 + rnd.nextInt(n)); a = r + ".0"; b = r + ".1"; }
            else { a = terms.get(rnd.nextInt(terms.size())); b = terms.get(rnd.nextInt(terms.size())); }
            c.wires.add(new String[]{"V1.0", a});
            c.wires.add(new String[]{"V1.1", b});
        }
        // повреждения сборки
        if (rnd.nextInt(10) < 3) {
            int k = rnd.nextInt(9);
            if (k >= 4) {
                List<CircuitCore.Element> rs = new ArrayList<>();
                for (CircuitCore.Element e : c.elements) if (e.type.equals("resistor")) rs.add(e);
                CircuitCore.Element r = rs.get(rnd.nextInt(rs.size()));
                if (k == 4) c.wires.add(new String[]{r.id + ".0", r.id + ".1"});                              // резистор закорочен
                else if (k == 5) r.value = rnd.nextBoolean() ? 0 : -5;                                        // неверное значение
                else if (k == 6) c.wires.add(new String[]{"X9.1", r.id + ".0"});                              // неизвестная клемма
                else if (k == 7) c.elements.add(new CircuitCore.Element(r.id, "resistor", 7, true));          // повторный id
                else c.wires.add(new String[]{"E1.1", "E1.0"});                                              // короткое замыкание проводом
            } else
            if (k == 0 && !c.wires.isEmpty()) c.wires.remove(rnd.nextInt(c.wires.size()));
            else if (k == 1) {
                List<String> terms = new ArrayList<>();
                for (CircuitCore.Element e : c.elements) { terms.add(e.id + ".0"); terms.add(e.id + ".1"); }
                c.wires.add(new String[]{terms.get(rnd.nextInt(terms.size())), terms.get(rnd.nextInt(terms.size()))});
            } else if (k == 2) c.elements.removeIf(e -> e.id.equals("E1"));
            else c.elements.add(new CircuitCore.Element("E2", "source", 5, true));
        }
        return c;
    }

    static Circuit convert(CircuitCore.Circuit old) {
        Circuit c = new Circuit();
        for (CircuitCore.Element e : old.elements) {
            switch (e.type) {
                case "source": c.add(new Source(e.id, e.value)); break;
                case "resistor": c.add(new Resistor(e.id, e.value)); break;
                case "switch": c.add(new Switch(e.id, e.closed)); break;
                case "ammeter": c.add(new Ammeter(e.id)); break;
                default: c.add(new Voltmeter(e.id));
            }
        }
        for (String[] w : old.wires) c.connect(w[0], w[1]);
        return c;
    }

    static void diff(int i, String what, Object a, Object b) {
        diffs++;
        if (diffs <= 10) System.out.println("РАСХОЖДЕНИЕ в случае " + i + ": " + what + "\n  процедурное: " + a + "\n  ООП:         " + b);
    }

    static boolean same(double a, double b) { return a == b || Math.abs(a - b) < 1e-12; }

    public static void main(String[] args) {
        int total = args.length > 0 ? Integer.parseInt(args[0]) : 20000;
        rnd = new Random(2026);
        CircuitAnalyzer an = new CircuitAnalyzer();
        for (int i = 0; i < total; i++) {
            CircuitCore.Circuit old = gen();
            Circuit oo = convert(old);
            cases++;
            List<String> va = new ArrayList<>(), vb = new ArrayList<>();
            for (CircuitCore.ValidationError e : CircuitCore.validateCircuit(old)) va.add(e.code + "|" + e.message + "|" + e.elementId);
            for (ValidationError e : an.validate(oo)) vb.add(e.code().name() + "|" + e.message() + "|" + e.elementId());
            if (!va.equals(vb)) { diff(i, "проверка сборки", va, vb); continue; }
            if (!va.isEmpty()) { errorsSeen++; continue; }
            validated++;
            String ka = CircuitCore.classifyConnection(old), kb = an.classify(oo).label();
            if (!ka.equals(kb)) { diff(i, "тип соединения", ka, kb); continue; }
            CircuitCore.CalcResult ra = null; CalcResult rb = null; String ea = null, eb = null;
            try { ra = CircuitCore.calculateCircuit(old); } catch (IllegalArgumentException e) { ea = e.getMessage(); }
            try { rb = an.calculate(oo); } catch (IllegalArgumentException e) { eb = e.getMessage(); }
            if (!Objects.equals(ea, eb)) { diff(i, "исключение", ea, eb); continue; }
            if (ea != null) { mixed++; continue; }
            calculated++;
            if (ra.keyOpen) openKey++;
            Solution s = rb.solution();
            boolean ok = same(ra.rTotal, s.resistance) && same(ra.iTotal, s.current) && ra.keyOpen == s.keyOpen
                    && ra.formulas.equals(s.formulas) && ra.readings.keySet().equals(rb.readings().keySet())
                    && ra.resistors.keySet().equals(s.states.keySet());
            if (ok) for (Map.Entry<String, double[]> e : ra.resistors.entrySet()) {
                ResistorState st = s.states.get(e.getKey());
                ok &= same(e.getValue()[0], st.resistance()) && same(e.getValue()[1], st.current()) && same(e.getValue()[2], st.voltage());
            }
            if (ok) for (Map.Entry<String, Double> e : ra.readings.entrySet()) ok &= same(e.getValue(), rb.readings().get(e.getKey()));
            if (!ok) diff(i, "расчёт", ra.readings + " " + ra.formulas, rb.readings() + " " + s.formulas);
        }
        System.out.println("Случаев: " + cases + "; с ошибками сборки: " + errorsSeen + "; собрано верно: " + validated
                + " (из них смешанных: " + mixed + ", рассчитано: " + calculated + ", с разомкнутым ключом: " + openKey + ")");
        System.out.println("Расхождений: " + diffs);
        System.exit(diffs == 0 ? 0 : 1);
    }
}
