package model;

/** Клемма элемента: «E1.1» - клемма 1 элемента E1 (у источника клемма 1 - «плюс»). */
public record Terminal(String elementId, int index) {
    public static Terminal parse(String text) {
        int dot = text.lastIndexOf('.');
        if (dot < 0) throw new IllegalArgumentException("неверная клемма: " + text);
        return new Terminal(text.substring(0, dot), Integer.parseInt(text.substring(dot + 1)));
    }

    @Override public String toString() { return elementId + "." + index; }
}
