using System;
using System.Collections.Generic;

namespace ArCircuitLab.Core
{
    /// <summary>Система непересекающихся множеств: сжатие путей и объединение по размеру.</summary>
    public sealed class DisjointSets
    {
        private readonly Dictionary<string, string> parent = new Dictionary<string, string>();
        private readonly Dictionary<string, int> size = new Dictionary<string, int>();
        public void Add(string t) { parent[t] = t; size[t] = 1; }
        public bool Contains(string t) { return parent.ContainsKey(t); }
        public string Find(string t)
        {
            while (parent[t] != t) { parent[t] = parent[parent[t]]; t = parent[t]; }
            return t;
        }
        public void Union(string a, string b)
        {
            string ra = Find(a), rb = Find(b);
            if (ra == rb) return;
            if (size[ra] < size[rb]) { string x = ra; ra = rb; rb = x; }
            parent[rb] = ra;
            size[ra] += size[rb];
        }
    }

    /// <summary>Политика: какие элементы считать проводом при построении узлов.</summary>
    public delegate bool Contraction(Element e);

    public static class Contractions
    {
        public static readonly Contraction None = e => false;
        public static readonly Contraction IdealWires = e => e.IdealWire(false);   // амперметры и ключи
        public static readonly Contraction ByKeyState = e => e.IdealWire(true);    // разомкнутый ключ — разрыв
        public static readonly Contraction SwitchesOnly = e => e.Kind == ElementKind.Switch;
        public static Contraction Excluding(Contraction inner, string id) { return e => e.Id != id && inner(e); }
    }

    /// <summary>Отображение «клемма → номер узла».</summary>
    public sealed class NodeMap
    {
        private readonly Dictionary<string, int> map;
        public NodeMap(Dictionary<string, int> map) { this.map = map; }
        public int Of(Terminal t) { return map[t.Key]; }
        public int Of(string key) { return map[key]; }
        public bool Same(Terminal a, Terminal b) { return map[a.Key] == map[b.Key]; }
        /// <summary>Подключён ли элемент к двум заданным узлам (в любом порядке).</summary>
        public bool Spans(Element e, int x, int y)
        {
            int a = map[e.T0.Key], b = map[e.T1.Key];
            return (a == x && b == y) || (a == y && b == x);
        }
        /// <summary>Копия, где клеммы элемента слиты в один узел.</summary>
        public NodeMap Merged(string elementId)
        {
            int a = map[elementId + ".0"], b = map[elementId + ".1"];
            Dictionary<string, int> r = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> kv in map) r[kv.Key] = kv.Value == b ? a : kv.Value;
            return new NodeMap(r);
        }
    }

    public static class NodeBuilder
    {
        public static NodeMap Build(Circuit c, Contraction contraction, string excludeId = null)
        {
            DisjointSets ds = new DisjointSets();
            List<string> keys = c.TerminalKeys();
            foreach (string k in keys) ds.Add(k);
            foreach (Wire w in c.Wires)
            {
                if (!ds.Contains(w.A.Key) || !ds.Contains(w.B.Key))
                    throw new ArgumentException("Неизвестная клемма в проводе: " + w.A.Key + " - " + w.B.Key);
                ds.Union(w.A.Key, w.B.Key);
            }
            foreach (Element e in c.Elements)
                if (e.Id != excludeId && contraction(e)) ds.Union(e.T0.Key, e.T1.Key);
            Dictionary<string, int> roots = new Dictionary<string, int>();
            Dictionary<string, int> nodeOf = new Dictionary<string, int>();
            foreach (string k in keys)
            {
                string r = ds.Find(k);
                int n;
                if (!roots.TryGetValue(r, out n)) { n = roots.Count; roots[r] = n; }
                nodeOf[k] = n;
            }
            return new NodeMap(nodeOf);
        }

        /// <summary>Есть ли путь от «+» к «−» источника по элементам, пропускающим ток (поиск в ширину).</summary>
        public static bool LoopClosed(Circuit c, NodeMap nodes)
        {
            Source src = c.FindSource();
            int start = nodes.Of(src.T1), goal = nodes.Of(src.T0);
            Dictionary<int, List<int>> adj = new Dictionary<int, List<int>>();
            foreach (Element e in c.Elements)
            {
                if (!e.ConductsCurrent) continue;
                int u = nodes.Of(e.T0), v = nodes.Of(e.T1);
                if (!adj.ContainsKey(u)) adj[u] = new List<int>();
                if (!adj.ContainsKey(v)) adj[v] = new List<int>();
                adj[u].Add(v); adj[v].Add(u);
            }
            HashSet<int> seen = new HashSet<int>(); seen.Add(start);
            Queue<int> q = new Queue<int>(); q.Enqueue(start);
            while (q.Count > 0)
            {
                int x = q.Dequeue();
                if (x == goal) return true;
                List<int> list;
                if (adj.TryGetValue(x, out list))
                    foreach (int y in list) if (seen.Add(y)) q.Enqueue(y);
            }
            return false;
        }
    }
}
