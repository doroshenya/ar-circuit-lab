using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ArCircuitLab.Core;
using ArCircuitLab.Data;

namespace ArCircuitLab.AR
{
    public enum InteractionMode { Place, Connect, Delete }

    /// <summary>Обрабатывает касания: размещение, выбор, соединение клемм и удаление.</summary>
    public sealed class InteractionController : MonoBehaviour
    {
        public CircuitSession Session;
        public IPlacementSurface Surface;
        public Camera Cam;
        public InteractionMode Mode = InteractionMode.Place;
        public ElementKind? PaletteKind;
        public ElementView Selected;
        public CircuitSnapshot PendingLoad;          // схема, ожидающая размещения
        public Action<string> OnMessage;
        public Action OnCircuitChanged;
        public Action OnSelectionChanged;
        private TerminalView firstTerminal;
        private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        public void ResetState()
        {
            Mode = InteractionMode.Place; PaletteKind = null; SelectElement(null); ClearFirst();
        }

        public void SetMode(InteractionMode m)
        {
            Mode = m; ClearFirst();
            if (m != InteractionMode.Place) PaletteKind = null;
            OnMessage?.Invoke(m == InteractionMode.Connect ? "Режим «Соединить»: коснитесь двух клемм" :
                              m == InteractionMode.Delete ? "Режим «Удалить»: коснитесь элемента или провода" : "Режим размещения");
        }

        public void SetPalette(ElementKind k)
        {
            Mode = InteractionMode.Place; ClearFirst(); PaletteKind = k;
            OnMessage?.Invoke("Коснитесь поверхности, чтобы поставить элемент");
        }

        private void ClearFirst() { if (firstTerminal != null) firstTerminal.Highlight(false); firstTerminal = null; }

        public void SelectElement(ElementView e)
        {
            if (Selected != null) Selected.SetSelected(false);
            Selected = e;
            if (e != null) e.SetSelected(true);
            OnSelectionChanged?.Invoke();
        }

        private static bool IsOverUi(Vector2 pos)
        {
            if (EventSystem.current == null) return false;
            PointerEventData d = new PointerEventData(EventSystem.current) { position = pos };
            uiHits.Clear();
            EventSystem.current.RaycastAll(d, uiHits);
            return uiHits.Count > 0;
        }

        private void Update()
        {
            if (Session == null || Cam == null) return;
            Pointer p = Pointer.current;
            if (p == null || !p.press.wasPressedThisFrame) return;
            Vector2 pos = p.position.ReadValue();
            if (IsOverUi(pos)) return;
            HandleTap(pos);
        }

        private void HandleTap(Vector2 pos)
        {
            Ray ray = Cam.ScreenPointToRay(pos);
            RaycastHit[] hits = Physics.RaycastAll(ray, 20f);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            TerminalView term = null; ElementView elem = null; WireView wire = null;
            foreach (RaycastHit h in hits)
            {
                if (term == null) term = h.collider.GetComponent<TerminalView>();
                if (wire == null) wire = h.collider.GetComponent<WireView>();
                if (elem == null) elem = h.collider.GetComponentInParent<ElementView>();
            }

            if (Mode == InteractionMode.Connect) { HandleConnect(term); return; }
            if (Mode == InteractionMode.Delete) { HandleDelete(elem, wire); return; }

            // режим размещения
            if (PendingLoad != null)
            {
                Vector3 centre;
                if (Surface.TryGetPoint(pos, out centre))
                {
                    Session.LoadSnapshot(PendingLoad, centre); PendingLoad = null;
                    OnMessage?.Invoke("Сохранённая схема загружена"); OnCircuitChanged?.Invoke();
                }
                else OnMessage?.Invoke("Наведите камеру на поверхность и коснитесь её");
                return;
            }
            if (elem != null && PaletteKind == null) { SelectElement(elem); OnMessage?.Invoke(elem.Caption()); return; }
            if (PaletteKind.HasValue)
            {
                ElementKind k = PaletteKind.Value;
                if (!Session.CanAdd(k)) { OnMessage?.Invoke("Достигнут предел числа элементов этого вида (" + CircuitSession.Limit(k) + ")"); return; }
                Vector3 point;
                if (!Surface.TryGetPoint(pos, out point)) { OnMessage?.Invoke("Поверхность не найдена: медленно проведите камерой над столом"); return; }
                ElementView v = Session.Add(k, point);
                SelectElement(v);
                OnMessage?.Invoke("Добавлен " + v.Caption());
                OnCircuitChanged?.Invoke();
            }
            else if (elem == null) OnMessage?.Invoke("Выберите элемент в нижней панели");
        }

        private void HandleConnect(TerminalView term)
        {
            if (term == null) { OnMessage?.Invoke("Коснитесь клеммы (маленького шарика на элементе)"); return; }
            if (firstTerminal == null) { firstTerminal = term; term.Highlight(true); OnMessage?.Invoke("Выбрана клемма " + term.Key + ". Коснитесь второй клеммы"); return; }
            if (firstTerminal == term) { ClearFirst(); OnMessage?.Invoke("Выбор отменён"); return; }
            if (Session.AreConnected(firstTerminal, term)) { ClearFirst(); OnMessage?.Invoke("Эти клеммы уже соединены"); return; }
            string a = firstTerminal.Key, b = term.Key;
            Session.Connect(firstTerminal, term);
            ClearFirst();
            OnMessage?.Invoke("Провод " + a + " — " + b);
            OnCircuitChanged?.Invoke();
        }

        private void HandleDelete(ElementView elem, WireView wire)
        {
            if (wire != null) { Session.Remove(wire); OnMessage?.Invoke("Провод удалён"); OnCircuitChanged?.Invoke(); return; }
            if (elem != null)
            {
                if (elem == Selected) SelectElement(null);
                string id = elem.Id;
                Session.Remove(elem);
                OnMessage?.Invoke("Элемент " + id + " удалён вместе с проводами"); OnCircuitChanged?.Invoke();
            }
            else OnMessage?.Invoke("Коснитесь элемента или провода");
        }
    }
}
