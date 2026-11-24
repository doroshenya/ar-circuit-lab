package calc;

import model.Circuit;
import model.Switch;
import topology.NodeMap;
import java.util.*;

/** Результат расчёта цепи без показаний приборов. */
public final class Solution {
    public final double sourceVoltage;
    public final boolean keyOpen;
    public final NodeMap map;
    public final Map<String, ResistorState> states = new LinkedHashMap<>();
    public final List<String> formulas = new ArrayList<>();
    public Map<Integer, Double> potentials = new HashMap<>();
    public double resistance, current;

    public Solution(double sourceVoltage, boolean keyOpen, NodeMap map) {
        this.sourceVoltage = sourceVoltage; this.keyOpen = keyOpen; this.map = map;
    }

    public static boolean anyKeyOpen(Circuit c) {
        for (Switch k : c.elementsOf(Switch.class)) if (!k.isClosed()) return true;
        return false;
    }
}
