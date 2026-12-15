using UnityEngine;
using ArCircuitLab.Core;

namespace ArCircuitLab.AR
{
    /// <summary>
    /// Создаёт 3D-объект элемента. Если в Assets/Resources/Prefabs есть префаб с именем вида
    /// (Source, Resistor, Ammeter, Voltmeter, Switch) и дочерними объектами Terminal0 и Terminal1 — берётся он,
    /// иначе элемент собирается из примитивов Unity.
    /// </summary>
    public static class ElementFactory
    {
        public static Font UiFont;

        public static ElementView Create(ElementKind kind, string id, Transform parent)
        {
            GameObject root;
            GameObject prefab = Resources.Load<GameObject>("Prefabs/" + kind);
            ElementView view;
            if (prefab != null) { root = Object.Instantiate(prefab, parent); view = root.AddComponent<ElementView>(); }
            else { root = new GameObject(); root.transform.SetParent(parent, false); view = root.AddComponent<ElementView>(); BuildPrimitive(view, kind); }
            root.name = id;
            view.Id = id; view.Kind = kind;
            switch (kind)
            {
                case ElementKind.Source: view.Value = 6; break;
                case ElementKind.Resistor: view.Value = 10; break;
            }
            if (prefab != null) BindPrefab(view, root);
            AddLabels(view, kind);
            view.ApplyKeyState();
            return view;
        }

        private static void BindPrefab(ElementView v, GameObject root)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) v.RegisterBody(r);
            v.Lever = root.transform.Find("LeverPivot");   // необязательный рычаг ключа
            for (int i = 0; i < 2; i++)
            {
                Transform t = root.transform.Find("Terminal" + i);
                if (t == null) { Debug.LogError("В префабе " + root.name + " нет дочернего объекта Terminal" + i); continue; }
                if (t.GetComponent<Collider>() == null) { SphereCollider sc = t.gameObject.AddComponent<SphereCollider>(); sc.radius = 0.012f; }
                TerminalView tv = t.gameObject.AddComponent<TerminalView>();
                tv.Init(v, i, new Color(0.75f, 0.75f, 0.2f)); v.Terminals[i] = tv;
            }
        }

        private static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().material.color = color;
            return g;
        }

        private static void BuildPrimitive(ElementView v, ElementKind kind)
        {
            Transform t = v.transform;
            Color body; Vector3 size; float tx = 0.04f; float ty;
            switch (kind)
            {
                case ElementKind.Source: body = new Color(0.15f, 0.3f, 0.75f); size = new Vector3(0.07f, 0.03f, 0.035f); tx = 0.05f; break;
                case ElementKind.Resistor: body = new Color(0.85f, 0.7f, 0.5f); size = new Vector3(0.06f, 0.012f, 0.018f); break;
                case ElementKind.Switch: body = new Color(0.45f, 0.45f, 0.5f); size = new Vector3(0.06f, 0.008f, 0.02f); break;
                case ElementKind.Ammeter: body = new Color(0.95f, 0.6f, 0.15f); size = new Vector3(0.05f, 0.01f, 0.05f); break;
                default: body = new Color(0.2f, 0.7f, 0.4f); size = new Vector3(0.05f, 0.01f, 0.05f); break;
            }
            bool round = kind == ElementKind.Ammeter || kind == ElementKind.Voltmeter;
            float height = round ? size.y * 2f : size.y;
            ty = height * 0.5f;
            GameObject b = Prim(round ? PrimitiveType.Cylinder : PrimitiveType.Cube, t, new Vector3(0, ty, 0), size, body);
            v.RegisterBody(b.GetComponent<Renderer>());
            if (kind == ElementKind.Resistor)
                for (int i = -1; i <= 1; i++)
                {
                    GameObject band = Prim(PrimitiveType.Cube, t, new Vector3(i * 0.014f, ty, 0), new Vector3(0.004f, height + 0.002f, 0.019f), new Color(0.35f, 0.15f, 0.1f));
                    Object.Destroy(band.GetComponent<Collider>());
                }
            if (kind == ElementKind.Switch)
            {
                GameObject pivot = new GameObject("LeverPivot");
                pivot.transform.SetParent(t, false); pivot.transform.localPosition = new Vector3(-0.025f, height + 0.004f, 0);
                GameObject lever = Prim(PrimitiveType.Cube, pivot.transform, new Vector3(0.02f, 0, 0), new Vector3(0.045f, 0.004f, 0.006f), new Color(0.9f, 0.9f, 0.9f));
                Object.Destroy(lever.GetComponent<Collider>());
                v.Lever = pivot.transform;
            }
            for (int i = 0; i < 2; i++)
            {
                Color tc = (kind == ElementKind.Source) ? (i == 1 ? new Color(0.9f, 0.15f, 0.15f) : new Color(0.1f, 0.1f, 0.1f)) : new Color(0.75f, 0.75f, 0.2f);
                GameObject term = Prim(PrimitiveType.Sphere, t, new Vector3(i == 0 ? -tx : tx, ty, 0), Vector3.one * 0.014f, tc);
                term.name = "Terminal" + i;
                TerminalView tv = term.AddComponent<TerminalView>();
                tv.Init(v, i, tc); v.Terminals[i] = tv;
            }
        }

        private static TextMesh MakeText(Transform parent, string text, Vector3 localPos, float charSize, Color color, bool billboard)
        {
            GameObject g = new GameObject("Text");
            g.transform.SetParent(parent, false); g.transform.localPosition = localPos;
            TextMesh tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.characterSize = charSize; tm.fontSize = 64; tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center; tm.color = color;
            if (UiFont != null) { tm.font = UiFont; g.GetComponent<MeshRenderer>().sharedMaterial = UiFont.material; }
            if (billboard) g.AddComponent<Billboard>();
            return tm;
        }

        private static void AddLabels(ElementView v, ElementKind kind)
        {
            MakeText(v.transform, v.Id, new Vector3(0, 0.06f, 0), 0.004f, Color.white, true);
            if (kind == ElementKind.Ammeter || kind == ElementKind.Voltmeter)
            {
                v.Reading = MakeText(v.transform, "", new Vector3(0, 0.095f, 0), 0.005f, new Color(1f, 0.95f, 0.3f), true);
                v.Reading.gameObject.SetActive(false);
            }
        }
    }
}
