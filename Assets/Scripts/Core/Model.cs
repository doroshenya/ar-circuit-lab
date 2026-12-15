using System;
using System.Collections.Generic;

namespace ArCircuitLab.Core
{
    /// <summary>Вид элемента; Code совпадает с element_type.code в базе данных.</summary>
    public enum ElementKind { Source, Resistor, Ammeter, Voltmeter, Switch }

    public static class ElementKinds
    {
        public static string Code(ElementKind k)
        {
            switch (k)
            {
                case ElementKind.Source: return "source";
                case ElementKind.Resistor: return "resistor";
                case ElementKind.Ammeter: return "ammeter";
                case ElementKind.Voltmeter: return "voltmeter";
                default: return "switch";
            }
        }
        public static ElementKind FromCode(string code)
        {
            switch (code)
            {
                case "source": return ElementKind.Source;
                case "resistor": return ElementKind.Resistor;
                case "ammeter": return ElementKind.Ammeter;
                case "voltmeter": return ElementKind.Voltmeter;
                case "switch": return ElementKind.Switch;
            }
            throw new ArgumentException("Неизвестный тип элемента: " + code);
        }
        public static string Prefix(ElementKind k)
        {
            switch (k)
            {
                case ElementKind.Source: return "S";
                case ElementKind.Resistor: return "R";
                case ElementKind.Ammeter: return "A";
                case ElementKind.Voltmeter: return "V";
                default: return "K";
            }
        }
    }

    /// <summary>Клемма «E1.0» — клемма 0 элемента E1. У источника клемма 1 — «+».</summary>
    public sealed class Terminal
    {
        public readonly string ElementId;
        public readonly int Index;
        public Terminal(string elementId, int index) { ElementId = elementId; Index = index; }
        public string Key { get { return ElementId + "." + Index; } }
        public override string ToString() { return Key; }
    }

    public sealed class Wire
    {
        public readonly Terminal A;
        public readonly Terminal B;
        public Wire(Terminal a, Terminal b) { A = a; B = b; }
    }

    public abstract class Element
    {
        public readonly string Id;
        protected Element(string id) { Id = id; }
        public abstract ElementKind Kind { get; }
        /// <summary>Считается ли элемент проводом при построении узлов.</summary>
        public virtual bool IdealWire(bool respectKey) { return false; }
        /// <summary>Пропускает ли элемент ток как участок цепи.</summary>
        public virtual bool ConductsCurrent { get { return false; } }
        public Terminal T0 { get { return new Terminal(Id, 0); } }
        public Terminal T1 { get { return new Terminal(Id, 1); } }
    }

    public sealed class Source : Element
    {
        public readonly double Voltage;
        public Source(string id, double voltage) : base(id) { Voltage = voltage; }
        public override ElementKind Kind { get { return ElementKind.Source; } }
    }

    public sealed class Resistor : Element
    {
        public readonly double Ohms;
        public Resistor(string id, double ohms) : base(id) { Ohms = ohms; }
        public override ElementKind Kind { get { return ElementKind.Resistor; } }
        public override bool ConductsCurrent { get { return true; } }
    }

    public sealed class Switch : Element
    {
        public readonly bool Closed;
        public Switch(string id, bool closed) : base(id) { Closed = closed; }
        public override ElementKind Kind { get { return ElementKind.Switch; } }
        public override bool IdealWire(bool respectKey) { return respectKey ? Closed : true; }
        public override bool ConductsCurrent { get { return true; } }
    }

    public sealed class Ammeter : Element
    {
        public Ammeter(string id) : base(id) { }
        public override ElementKind Kind { get { return ElementKind.Ammeter; } }
        public override bool IdealWire(bool respectKey) { return true; }
        public override bool ConductsCurrent { get { return true; } }
    }

    public sealed class Voltmeter : Element
    {
        public Voltmeter(string id) : base(id) { }
        public override ElementKind Kind { get { return ElementKind.Voltmeter; } }
    }

    public sealed class Circuit
    {
        public readonly List<Element> Elements = new List<Element>();
        public readonly List<Wire> Wires = new List<Wire>();

        public Circuit Add(Element e) { Elements.Add(e); return this; }
        public Circuit Connect(string a, string b)
        {
            Wires.Add(new Wire(ParseTerminal(a), ParseTerminal(b)));
            return this;
        }
        public static Terminal ParseTerminal(string s)
        {
            int dot = s.LastIndexOf('.');
            if (dot <= 0 || dot == s.Length - 1) throw new ArgumentException("Неверная клемма: " + s);
            return new Terminal(s.Substring(0, dot), int.Parse(s.Substring(dot + 1)));
        }
        public Source FindSource()
        {
            foreach (Element e in Elements) { Source s = e as Source; if (s != null) return s; }
            return null;
        }
        public List<T> Of<T>() where T : Element
        {
            List<T> r = new List<T>();
            foreach (Element e in Elements) { T t = e as T; if (t != null) r.Add(t); }
            return r;
        }
        public List<string> TerminalKeys()
        {
            List<string> r = new List<string>();
            foreach (Element e in Elements) { r.Add(e.T0.Key); r.Add(e.T1.Key); }
            return r;
        }
    }
}
