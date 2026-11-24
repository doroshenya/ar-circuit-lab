package calc;

import model.Circuit;
import model.Resistor;
import topology.NodeMap;
import java.util.List;

/**
 * Параллельное соединение. Ветвь с током - та, что не разорвана ключом: оба вывода
 * резистора подключены к узлам «+» и «−» источника. Ветвь за разомкнутым ключом тока не имеет.
 */
public final class ParallelCalculator implements ConnectionCalculator {
    @Override public Solution solve(Circuit c, NodeMap map) {
        double U = c.source().voltage();
        List<Resistor> res = c.elementsOf(Resistor.class);
        Solution s = new Solution(U, Solution.anyKeyOpen(c), map);
        int P = map.nodeOf(c.source(), 1), N = map.nodeOf(c.source(), 0);
        boolean[] act = new boolean[res.size()];
        int nAct = 0;
        for (int i = 0; i < res.size(); i++) {
            act[i] = map.spans(res.get(i), P, N);
            if (act[i]) nAct++;
        }
        double inv = 0;
        StringBuilder a = new StringBuilder(), b = new StringBuilder();
        for (int i = 0; i < res.size(); i++) {
            if (nAct > 0 && !act[i]) continue;               // ветвь за разомкнутым ключом не участвует
            inv += 1.0 / res.get(i).resistance();
            if (a.length() > 0) { a.append(" + "); b.append(" + "); }
            a.append("1/R").append(Fmt.subscript(i + 1));
            b.append("1/").append(Fmt.number(res.get(i).resistance()));
        }
        double R = 1.0 / inv;
        s.formulas.add("1/R = " + a + " = " + b + " = " + Fmt.number(inv) + " 1/Ом;  R = " + Fmt.number(R) + " Ом");
        double I = nAct > 0 ? U / R : 0.0;
        if (nAct > 0) s.formulas.add("I = U / R = " + Fmt.number(U) + " / " + Fmt.number(R) + " = " + Fmt.number(I) + " А");
        double sumI = 0;
        for (int i = 0; i < res.size(); i++) {
            Resistor r = res.get(i);
            double Ui = act[i] ? U : 0.0, Ii = act[i] ? U / r.resistance() : 0.0;
            if (act[i]) s.formulas.add("I" + Fmt.subscript(i + 1) + " = U / R" + Fmt.subscript(i + 1) + " = "
                    + Fmt.number(U) + " / " + Fmt.number(r.resistance()) + " = " + Fmt.number(Ii) + " А");
            s.states.put(r.id(), new ResistorState(r.resistance(), Ii, Ui));
            sumI += Ii;
        }
        if (nAct > 0) {
            StringBuilder sum = new StringBuilder();
            for (int i = 0; i < res.size(); i++)
                if (act[i]) sum.append(sum.length() > 0 ? " + " : "").append("I").append(Fmt.subscript(i + 1));
            s.formulas.add("I = " + sum + " = " + Fmt.number(sumI) + " А");
        }
        s.resistance = R;
        s.current = I;
        return s;
    }
}
