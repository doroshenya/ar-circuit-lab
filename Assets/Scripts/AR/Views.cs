using System;
using System.Collections.Generic;
using UnityEngine;
using ArCircuitLab.Core;

namespace ArCircuitLab.AR
{
    /// <summary>Клемма на экране: по ней пользователь тапает при соединении элементов.</summary>
    public class TerminalView : MonoBehaviour
    {
        public ElementView Owner;
        public int Index;
        public string Key { get { return Owner.Id + "." + Index; } }
        private Renderer rend;
        private Color baseColor;
        public void Init(ElementView owner, int index, Color color)
        { Owner = owner; Index = index; rend = GetComponent<Renderer>(); baseColor = color; if (rend != null) rend.material.color = color; }
        public void Highlight(bool on) { if (rend != null) rend.material.color = on ? Color.yellow : baseColor; }
    }

    /// <summary>Элемент цепи в сцене: данные (вид, значение, состояние ключа) и внешний вид.</summary>
    public class ElementView : MonoBehaviour
    {
        public string Id;
        public ElementKind Kind;
        public double Value;          // В для источника, Ом для резистора
        public bool Closed = true;    // для ключа
        public TerminalView[] Terminals = new TerminalView[2];
        public TextMesh Reading;      // показание прибора
        public Transform Lever;       // рычаг ключа
        private readonly List<Renderer> bodies = new List<Renderer>();
        private readonly List<Color> baseColors = new List<Color>();
        private bool selected, error;

        public void RegisterBody(Renderer r) { bodies.Add(r); baseColors.Add(r.material.color); }

        public void SetSelected(bool on) { selected = on; Repaint(); }
        public void SetError(bool on) { error = on; Repaint(); }

        private void Repaint()
        {
            for (int i = 0; i < bodies.Count; i++)
                bodies[i].material.color = error ? new Color(0.9f, 0.2f, 0.2f) : selected ? Color.Lerp(baseColors[i], Color.yellow, 0.6f) : baseColors[i];
        }

        public void ApplyKeyState()
        {
            if (Lever != null) Lever.localRotation = Closed ? Quaternion.identity : Quaternion.Euler(0, 0, 35f);
        }

        public void SetReading(string text)
        {
            if (Reading != null) { Reading.text = text; Reading.gameObject.SetActive(!string.IsNullOrEmpty(text)); }
        }

        public Element ToCore()
        {
            switch (Kind)
            {
                case ElementKind.Source: return new Source(Id, Value);
                case ElementKind.Resistor: return new Resistor(Id, Value);
                case ElementKind.Ammeter: return new Ammeter(Id);
                case ElementKind.Voltmeter: return new Voltmeter(Id);
                default: return new Switch(Id, Closed);
            }
        }

        public string Caption()
        {
            switch (Kind)
            {
                case ElementKind.Source: return Id + ": источник " + Fmt.Num(Value) + " В";
                case ElementKind.Resistor: return Id + ": резистор " + Fmt.Num(Value) + " Ом";
                case ElementKind.Ammeter: return Id + ": амперметр";
                case ElementKind.Voltmeter: return Id + ": вольтметр";
                default: return Id + ": ключ (" + (Closed ? "замкнут" : "разомкнут") + ")";
            }
        }
    }

    /// <summary>Провод между двумя клеммами; рисуется линией, у середины есть маленький коллайдер для удаления.</summary>
    public class WireView : MonoBehaviour
    {
        public TerminalView A, B;
        private LineRenderer line;
        private SphereCollider handle;

        public void Init(TerminalView a, TerminalView b)
        {
            A = a; B = b;
            line = gameObject.AddComponent<LineRenderer>();
            line.positionCount = 2; line.useWorldSpace = true;
            line.startWidth = 0.006f; line.endWidth = 0.006f;
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = new Color(0.98f, 0.62f, 0.2f); line.endColor = new Color(0.98f, 0.62f, 0.2f);
            handle = gameObject.AddComponent<SphereCollider>(); handle.radius = 0.012f;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (A == null || B == null) return;
            Vector3 p = A.transform.position, q = B.transform.position;
            line.SetPosition(0, p); line.SetPosition(1, q);
            transform.position = (p + q) * 0.5f;
        }

        public bool Connects(TerminalView x, TerminalView y) { return (A == x && B == y) || (A == y && B == x); }
    }

    /// <summary>Поворачивает подпись к камере.</summary>
    public class Billboard : MonoBehaviour
    {
        public static Camera Cam;
        private void LateUpdate()
        {
            if (Cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - Cam.transform.position);
        }
    }
}
