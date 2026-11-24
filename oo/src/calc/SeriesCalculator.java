package calc;

import model.Circuit;
import model.Resistor;
import topology.NodeMap;
import java.util.List;

/** Одиночный резистор и последовательное соединение. Разомкнутый ключ рвёт цепь: токов нет. */
public final class SeriesCalculator implements ConnectionCalculator {
    @Override public Solution solve(Circuit c, NodeMap map) {
        double U = c.source().voltage();
        List<Resistor> res = c.elementsOf(Resistor.class);
        Solution s = new Solution(U, Solution.anyKeyOpen(c), map);
        double R = 0;
        for (Resistor r : res) R += r.resistance();
        boolean several = res.size() > 1;
        if (several) {
            StringBuilder a = new StringBuilder(), b = new StringBuilder();
            for (int i = 0; i < res.size(); i++) {
                if (i > 0) { a.append(" + "); b.append(" + "); }
                a.append("R").append(Fmt.subscript(i + 1));
                b.append(Fmt.number(res.get(i).resistance()));
            }
            s.formulas.add("R = " + a + " = " + b + " = " + Fmt.number(R) + " Ом");
        }
        boolean live = !s.keyOpen;
        double I = live ? U / R : 0.0;
        if (live) s.formulas.add("I = U / R = " + Fmt.number(U) + " / " + Fmt.number(R) + " = " + Fmt.number(I) + " А");
        double sumU = 0;
        for (int i = 0; i < res.size(); i++) {
            Resistor r = res.get(i);
            double Ui = I * r.resistance();
            if (live && several) s.formulas.add("U" + Fmt.subscript(i + 1) + " = I · R" + Fmt.subscript(i + 1) + " = "
                    + Fmt.number(I) + " · " + Fmt.number(r.resistance()) + " = " + Fmt.number(Ui) + " В");
            s.states.put(r.id(), new ResistorState(r.resistance(), I, Ui));
            sumU += Ui;
        }
        if (live && several) {
            StringBuilder a = new StringBuilder();
            for (int i = 0; i < res.size(); i++) a.append(i > 0 ? " + " : "").append("U").append(Fmt.subscript(i + 1));
            s.formulas.add("U = " + a + " = " + Fmt.number(sumU) + " В");
        }
        s.resistance = R;
        s.current = I;
        return s;
    }
}
