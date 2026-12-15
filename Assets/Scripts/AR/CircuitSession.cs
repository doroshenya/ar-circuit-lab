using System.Collections.Generic;
using UnityEngine;
using ArCircuitLab.Core;
using ArCircuitLab.Data;

namespace ArCircuitLab.AR
{
    /// <summary>Собранная пользователем схема в сцене: элементы, провода, ограничения и перевод в описание цепи для ядра.</summary>
    public sealed class CircuitSession
    {
        public readonly List<ElementView> Elements = new List<ElementView>();
        public readonly List<WireView> Wires = new List<WireView>();
        private readonly Transform root;

        /// <summary>Допустимое число элементов каждого вида (границы исследования).</summary>
        public static int Limit(ElementKind k)
        {
            switch (k)
            {
                case ElementKind.Resistor: return 4;
                default: return 1;
            }
        }

        public CircuitSession(Transform root) { this.root = root; }

        public int Count(ElementKind k) { int n = 0; foreach (ElementView e in Elements) if (e.Kind == k) n++; return n; }
        public bool CanAdd(ElementKind k) { return Count(k) < Limit(k); }

        private string NextId(ElementKind k)
        {
            string p = ElementKinds.Prefix(k);
            for (int i = 1; ; i++)
            {
                string id = p + i;
                if (!Elements.Exists(e => e.Id == id)) return id;
            }
        }

        public ElementView Add(ElementKind k, Vector3 worldPos, double? value = null, bool? closed = null, string id = null)
        {
            ElementView v = ElementFactory.Create(k, id ?? NextId(k), root);
            v.transform.position = worldPos;
            Camera cam = Billboard.Cam;
            float yaw = cam != null ? cam.transform.eulerAngles.y : 0f;
            v.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (value.HasValue) v.Value = value.Value;
            if (closed.HasValue) v.Closed = closed.Value;
            v.ApplyKeyState();
            Elements.Add(v);
            return v;
        }

        public bool AreConnected(TerminalView a, TerminalView b) { return Wires.Exists(w => w.Connects(a, b)); }

        public WireView Connect(TerminalView a, TerminalView b)
        {
            GameObject g = new GameObject("Wire");
            g.transform.SetParent(root, false);
            WireView w = g.AddComponent<WireView>();
            w.Init(a, b);
            Wires.Add(w);
            return w;
        }

        public void Remove(WireView w) { Wires.Remove(w); Object.Destroy(w.gameObject); }

        public void Remove(ElementView e)
        {
            foreach (WireView w in Wires.FindAll(x => x.A.Owner == e || x.B.Owner == e)) Remove(w);
            Elements.Remove(e);
            Object.Destroy(e.gameObject);
        }

        public void Clear()
        {
            foreach (WireView w in Wires) Object.Destroy(w.gameObject);
            foreach (ElementView e in Elements) Object.Destroy(e.gameObject);
            Wires.Clear(); Elements.Clear();
        }

        public void ClearMarks()
        {
            foreach (ElementView e in Elements) { e.SetError(false); e.SetReading(null); }
        }

        public ElementView Find(string id) { return Elements.Find(e => e.Id == id); }

        /// <summary>Описание цепи для расчётного ядра.</summary>
        public Circuit BuildCircuit()
        {
            Circuit c = new Circuit();
            foreach (ElementView e in Elements) c.Add(e.ToCore());
            foreach (WireView w in Wires) c.Wires.Add(new Wire(new Terminal(w.A.Owner.Id, w.A.Index), new Terminal(w.B.Owner.Id, w.B.Index)));
            return c;
        }

        /// <summary>Описание для сохранения в базе; координаты — смещения от центра схемы.</summary>
        public CircuitSnapshot ToSnapshot()
        {
            CircuitSnapshot s = new CircuitSnapshot();
            Vector3 centre = Vector3.zero;
            foreach (ElementView e in Elements) centre += e.transform.position;
            if (Elements.Count > 0) centre /= Elements.Count;
            foreach (ElementView e in Elements)
            {
                Vector3 d = e.transform.position - centre;
                s.Elements.Add(new ElementRecord { ElementId = e.Id, TypeCode = ElementKinds.Code(e.Kind), Value = e.Value,
                    SwitchClosed = e.Closed ? 1 : 0, PosX = d.x, PosZ = d.z });
            }
            foreach (WireView w in Wires)
                s.Wires.Add(new WireRecord { FromElementId = w.A.Owner.Id, FromTerminal = w.A.Index, ToElementId = w.B.Owner.Id, ToTerminal = w.B.Index });
            return s;
        }

        public void LoadSnapshot(CircuitSnapshot s, Vector3 centre)
        {
            Clear();
            foreach (ElementRecord r in s.Elements)
                Add(ElementKinds.FromCode(r.TypeCode), centre + new Vector3((float)r.PosX, 0, (float)r.PosZ), r.Value, r.SwitchClosed == 1, r.ElementId);
            foreach (WireRecord w in s.Wires)
            {
                ElementView a = Find(w.FromElementId), b = Find(w.ToElementId);
                if (a != null && b != null) Connect(a.Terminals[w.FromTerminal], b.Terminals[w.ToTerminal]);
            }
        }
    }
}
