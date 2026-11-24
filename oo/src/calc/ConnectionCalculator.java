package calc;

import model.Circuit;
import topology.NodeMap;

/** Расчёт R, I, Uᵢ, Iᵢ и формул для одного типа соединения. map - узлы с учётом состояния ключа. */
public interface ConnectionCalculator {
    Solution solve(Circuit c, NodeMap map);
}
