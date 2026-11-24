package topology;

import model.Element;
import model.Switch;

/** Какие элементы при построении узлов считаются проводами (обе клеммы - один узел). */
@FunctionalInterface
public interface Contraction {
    boolean contracts(Element e);

    /** Только провода: ничего не сливается. */
    static Contraction none() { return e -> false; }

    /** Амперметры и ключи - провода, состояние ключа не учитывается (проверка сборки, тип соединения). */
    static Contraction idealWires() { return e -> e.idealWire(false); }

    /** Амперметры и замкнутые ключи - провода; разомкнутый ключ - разрыв (расчёт). */
    static Contraction byKeyState() { return e -> e.idealWire(true); }

    /** Только ключи (состояние не учитывается). */
    static Contraction switchesOnly() { return e -> e instanceof Switch; }

    default Contraction excluding(Element x) { return e -> e != x && contracts(e); }
}
