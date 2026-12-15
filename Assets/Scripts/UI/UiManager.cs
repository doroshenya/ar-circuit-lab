using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ArCircuitLab.Core;
using ArCircuitLab.Data;

namespace ArCircuitLab.UI
{
    /// <summary>Интерфейс, создаваемый кодом при запуске: меню, панель лабораторной работы, результат, история.
    /// Тёмная тема, скруглённые карточки, значки схемных символов. Публичный интерфейс класса не менялся.</summary>
    public sealed class UiManager
    {
        // обратные вызовы, назначаются контроллером приложения
        public Action<int> OnTaskShift;
        public Action<bool> OnStart;              // true — режим AR
        public Action OnHistory, OnMenu, OnConnect, OnDelete, OnEdit, OnAssemble, OnReset, OnSave, OnCloseResult, OnCloseHistory;
        public Action<ElementKind> OnPalette;
        public Action<AttemptRow> OnOpenAttempt;

        public InputField NameField, ClassField;
        public Button ArButton;

        private Text taskText, menuStatus, hudStatus, resultTitle, resultSub, resultBody, historyHint;
        private Image resultBadge;
        private Image resultBadgeIcon;
        private GameObject menu, hud, resultPanel, historyPanel;
        private RectTransform historyContent, statsHolder;
        private readonly Dictionary<string, Image> toolBg = new Dictionary<string, Image>();
        private Font font;
        private Transform canvasT;

        private Sprite Card { get { return Gfx.Rounded(36); } }
        private Sprite Pill { get { return Gfx.Rounded(64); } }
        private Sprite FieldSprite { get { return Gfx.Rounded(20); } }

        public UiManager(Font font) { this.font = font; Build(); }

        // ================= помощники =================
        private static RectTransform Rt(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)g.transform;
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            return r;
        }

        private static RectTransform Fixed(string name, Transform parent, float cx, float cy, float w, float h)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)g.transform;
            r.anchorMin = new Vector2(cx, cy); r.anchorMax = new Vector2(cx, cy);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(w, h); r.anchoredPosition = Vector2.zero;
            return r;
        }

        private Image Box(Transform p, string name, float x0, float y0, float x1, float y1, Color c, Sprite sp, bool raycast)
        {
            RectTransform r = Rt(name, p, x0, y0, x1, y1);
            Image im = r.gameObject.AddComponent<Image>();
            im.color = c; im.raycastTarget = raycast;
            if (sp != null) { im.sprite = sp; if (sp.border != Vector4.zero) im.type = Image.Type.Sliced; }
            return im;
        }

        private Text Label(Transform p, string s, int size, Color c, TextAnchor a, float x0, float y0, float x1, float y1,
                           FontStyle style = FontStyle.Normal, bool fit = false)
        {
            RectTransform r = Rt("Text", p, x0, y0, x1, y1);
            Text t = r.gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.alignment = a; t.color = c; t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            if (fit) { t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(12, size / 2); t.resizeTextMaxSize = size; }
            return t;
        }

        private Image Ico(Transform p, string icon, Color c, float x0, float y0, float x1, float y1)
        {
            RectTransform r = Rt("Icon", p, x0, y0, x1, y1);
            Image im = r.gameObject.AddComponent<Image>();
            im.sprite = Gfx.Icon(icon); im.color = c; im.raycastTarget = false; im.preserveAspect = true;
            return im;
        }

        private Button Btn(Transform p, string name, float x0, float y0, float x1, float y1, Color fill, Sprite sp, Action onClick)
        {
            Image im = Box(p, name, x0, y0, x1, y1, fill, sp, true);
            Button b = im.gameObject.AddComponent<Button>();
            b.targetGraphic = im; b.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.85f);
            cb.colorMultiplier = 1f; cb.fadeDuration = 0.06f;
            b.colors = cb;
            b.onClick.AddListener(() => { if (onClick != null) onClick(); });
            return b;
        }

        /// <summary>Широкая кнопка: значок слева, подпись по центру.</summary>
        private Button WideBtn(Transform p, string name, float x0, float y0, float x1, float y1, Color fill, string icon, string text, int size, Action onClick)
        {
            Button b = Btn(p, name, x0, y0, x1, y1, fill, Pill, onClick);
            Ico(b.transform, icon, Color.white, 0.04f, 0.18f, 0.17f, 0.82f);
            Label(b.transform, text, size, Color.white, TextAnchor.MiddleCenter, 0.16f, 0.05f, 0.94f, 0.95f, FontStyle.Bold, true);
            return b;
        }

        /// <summary>Кнопка панели: значок сверху, подпись снизу. Запоминается для подсветки активного инструмента.</summary>
        private Button ToolBtn(Transform p, string id, string icon, string caption, float x0, float y0, float x1, float y1,
                               int capSize, float icoBottom, Action onClick, bool track)
        {
            Button b = Btn(p, "Tool_" + id, x0, y0, x1, y1, Theme.Idle, Card, onClick);
            Ico(b.transform, icon, Color.white, 0.18f, icoBottom, 0.82f, 0.94f);
            Label(b.transform, caption, capSize, Theme.Ink, TextAnchor.MiddleCenter, 0.0f, 0.02f, 1.0f, icoBottom - 0.02f, FontStyle.Normal, true);
            if (track) toolBg[id] = b.GetComponent<Image>();
            return b;
        }

        private RectTransform SafeArea(Transform parent)
        {
            Rect sa = Screen.safeArea;
            float w = Mathf.Max(1f, Screen.width), h = Mathf.Max(1f, Screen.height);
            return Rt("Safe", parent, sa.xMin / w, sa.yMin / h, sa.xMax / w, sa.yMax / h);
        }

        private RectTransform NewScreen(string name, bool gradient)
        {
            RectTransform r = Rt(name, canvasT, 0f, 0f, 1f, 1f);
            r.gameObject.AddComponent<CanvasGroup>();
            r.gameObject.AddComponent<UiFade>();
            if (gradient) Box(r, "Bg", 0f, 0f, 1f, 1f, Color.white, Gfx.Gradient(Theme.BgTop, Theme.BgBottom), true);
            return r;
        }

        private InputField MakeInput(Transform p, string placeholder, float x0, float y0, float x1, float y1)
        {
            Image bg = Box(p, "Input", x0, y0, x1, y1, Theme.Field, FieldSprite, true);
            bg.gameObject.AddComponent<RectMask2D>();
            InputField f = bg.gameObject.AddComponent<InputField>();
            Text txt = Label(bg.transform, "", 36, Theme.Ink, TextAnchor.MiddleLeft, 0.04f, 0.05f, 0.96f, 0.95f);
            Text ph = Label(bg.transform, placeholder, 36, new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleLeft, 0.04f, 0.05f, 0.96f, 0.95f);
            ph.fontStyle = FontStyle.Italic;
            txt.supportRichText = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow; txt.verticalOverflow = VerticalWrapMode.Overflow;
            f.textComponent = txt; f.placeholder = ph; f.targetGraphic = bg;
            f.lineType = InputField.LineType.SingleLine; f.characterLimit = 32;
            f.customCaretColor = true; f.caretColor = Theme.Accent;
            f.selectionColor = new Color(0.08f, 0.72f, 0.65f, 0.35f);
            return f;
        }

        /// <summary>Прокручиваемая область. Возвращает контейнер содержимого.</summary>
        private RectTransform MakeScroll(Transform parent, float x0, float y0, float x1, float y1)
        {
            RectTransform viewport = Rt("Viewport", parent, x0, y0, x1, y1);
            viewport.gameObject.AddComponent<RectMask2D>();
            Image vi = viewport.gameObject.AddComponent<Image>();
            vi.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = Rt("Content", viewport, 0f, 1f, 1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            ScrollRect sr = viewport.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport; sr.content = content;
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 30f; sr.inertia = true;
            return content;
        }

        // ================= построение экранов =================
        private void Build()
        {
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            GameObject cg = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = cg.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler sc = cg.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080, 1920); sc.matchWidthOrHeight = 0.5f;
            canvasT = cg.transform;
            BuildMenu(); BuildHud(); BuildResult(); BuildHistory();
            ShowMenu();
        }

        private void BuildMenu()
        {
            RectTransform root = NewScreen("Menu", true);
            menu = root.gameObject;
            RectTransform s = SafeArea(root);

            // заголовок
            RectTransform badge = Fixed("Logo", s, 0.5f, 0.915f, 150f, 150f);
            Image bi = badge.gameObject.AddComponent<Image>();
            bi.sprite = Pill; bi.type = Image.Type.Sliced; bi.color = new Color(0.08f, 0.72f, 0.65f, 0.16f); bi.raycastTarget = false;
            Ico(badge, "resistor", Theme.Accent, 0.12f, 0.12f, 0.88f, 0.88f);
            Label(s, "AR-лаборатория", 62, Theme.Ink, TextAnchor.MiddleCenter, 0.04f, 0.81f, 0.96f, 0.865f, FontStyle.Bold, true);
            Label(s, "Соединение резисторов", 34, Theme.InkDim, TextAnchor.MiddleCenter, 0.04f, 0.775f, 0.96f, 0.815f);

            // карточка с полями
            Image card1 = Box(s, "FieldsCard", 0.05f, 0.545f, 0.95f, 0.755f, Theme.Card, Card, true);
            Label(card1.transform, "ИМЯ УЧЕНИКА", 24, Theme.InkDim, TextAnchor.LowerLeft, 0.05f, 0.80f, 0.95f, 0.97f, FontStyle.Bold);
            NameField = MakeInput(card1.transform, "Например: Иванов И.", 0.04f, 0.55f, 0.96f, 0.80f);
            Label(card1.transform, "КЛАСС", 24, Theme.InkDim, TextAnchor.LowerLeft, 0.05f, 0.39f, 0.95f, 0.53f, FontStyle.Bold);
            ClassField = MakeInput(card1.transform, "Например: 8А", 0.04f, 0.13f, 0.96f, 0.38f);

            // выбор задания
            Image card2 = Box(s, "TaskCard", 0.05f, 0.43f, 0.95f, 0.525f, Theme.Card, Card, true);
            Button prev = Btn(card2.transform, "Prev", 0.02f, 0.14f, 0.15f, 0.86f, Theme.CardLight, Pill, () => { if (OnTaskShift != null) OnTaskShift(-1); });
            Ico(prev.transform, "left", Color.white, 0.2f, 0.2f, 0.8f, 0.8f);
            Label(card2.transform, "ЗАДАНИЕ", 22, Theme.Accent, TextAnchor.MiddleCenter, 0.18f, 0.66f, 0.82f, 0.95f, FontStyle.Bold);
            taskText = Label(card2.transform, "", 30, Theme.Ink, TextAnchor.MiddleCenter, 0.17f, 0.05f, 0.83f, 0.68f, FontStyle.Normal, true);
            Button next = Btn(card2.transform, "Next", 0.85f, 0.14f, 0.98f, 0.86f, Theme.CardLight, Pill, () => { if (OnTaskShift != null) OnTaskShift(1); });
            Ico(next.transform, "right", Color.white, 0.2f, 0.2f, 0.8f, 0.8f);

            // кнопки
            ArButton = WideBtn(s, "ArStart", 0.05f, 0.325f, 0.95f, 0.41f, new Color32(13, 148, 136, 255), "camera", "Начать в AR", 40,
                               () => { if (OnStart != null) OnStart(true); });
            WideBtn(s, "NoArStart", 0.05f, 0.23f, 0.95f, 0.31f, Theme.CardLight, "cube", "Без AR · виртуальный стол", 34,
                    () => { if (OnStart != null) OnStart(false); });
            WideBtn(s, "History", 0.05f, 0.145f, 0.95f, 0.215f, new Color(1f, 1f, 1f, 0.07f), "history", "История попыток", 32,
                    () => { if (OnHistory != null) OnHistory(); });

            // строка состояния
            Image st = Box(s, "StatusBg", 0.05f, 0.04f, 0.95f, 0.125f, new Color(1f, 0.75f, 0.25f, 0.10f), Card, false);
            menuStatus = Label(st.transform, "", 26, Theme.Amber, TextAnchor.MiddleCenter, 0.04f, 0.05f, 0.96f, 0.95f, FontStyle.Normal, true);
        }

        private void BuildHud()
        {
            RectTransform root = NewScreen("Hud", false);
            hud = root.gameObject;
            RectTransform s = SafeArea(root);

            Image top = Box(s, "StatusBg", 0.02f, 0.905f, 0.80f, 0.99f, Theme.Glass, Card, true);
            hudStatus = Label(top.transform, "", 28, Theme.Ink, TextAnchor.MiddleLeft, 0.04f, 0.05f, 0.96f, 0.95f, FontStyle.Normal, true);
            Button menuBtn = Btn(s, "MenuBtn", 0.82f, 0.905f, 0.98f, 0.99f, Theme.Glass, Card, () => { if (OnMenu != null) OnMenu(); });
            Ico(menuBtn.transform, "menu", Color.white, 0.25f, 0.40f, 0.75f, 0.92f);
            Label(menuBtn.transform, "Меню", 22, Theme.Ink, TextAnchor.MiddleCenter, 0f, 0.04f, 1f, 0.40f);

            // палитра элементов
            Image dock = Box(s, "Dock", 0.015f, 0.095f, 0.985f, 0.205f, Theme.Glass, Card, true);
            string[] ids = { "Source", "Resistor", "Ammeter", "Voltmeter", "Switch" };
            string[] caps = { "Источник", "Резистор", "Амперметр", "Вольтметр", "Ключ" };
            ElementKind[] kinds = { ElementKind.Source, ElementKind.Resistor, ElementKind.Ammeter, ElementKind.Voltmeter, ElementKind.Switch };
            for (int i = 0; i < 5; i++)
            {
                ElementKind k = kinds[i];
                ToolBtn(dock.transform, ids[i], ids[i].ToLowerInvariant(), caps[i],
                        i / 5f + 0.006f, 0.07f, (i + 1) / 5f - 0.006f, 0.93f, 24, 0.38f,
                        () => { if (OnPalette != null) OnPalette(k); }, true);
            }

            // действия
            Image bar = Box(s, "Actions", 0.015f, 0.01f, 0.985f, 0.085f, Theme.Glass, Card, true);
            string[] aid = { "Connect", "Delete", "Edit", "Reset", "Save" };
            string[] aic = { "connect", "delete", "edit", "reset", "save" };
            string[] acap = { "Соединить", "Удалить", "Изменить", "Сброс", "Сохранить" };
            Action[] acb = {
                () => { if (OnConnect != null) OnConnect(); }, () => { if (OnDelete != null) OnDelete(); },
                () => { if (OnEdit != null) OnEdit(); }, () => { if (OnReset != null) OnReset(); }, () => { if (OnSave != null) OnSave(); } };
            for (int i = 0; i < 5; i++)
                ToolBtn(bar.transform, aid[i], aic[i], acap[i], i * 0.126f + 0.004f, 0.08f, (i + 1) * 0.126f - 0.004f, 0.92f,
                        20, 0.42f, acb[i], i < 2);
            WideBtn(bar.transform, "Assemble", 0.645f, 0.12f, 0.99f, 0.88f, Theme.Green, "check", "Собрать", 34,
                    () => { if (OnAssemble != null) OnAssemble(); });
        }

        private void BuildResult()
        {
            RectTransform root = NewScreen("Result", false);
            resultPanel = root.gameObject;
            Box(root, "Dim", 0f, 0f, 1f, 1f, Theme.Overlay, null, true);
            RectTransform s = SafeArea(root);
            Image sheet = Box(s, "Sheet", 0.04f, 0.19f, 0.96f, 0.89f, Theme.Card, Card, true);
            Transform sh = sheet.transform;

            RectTransform badge = Fixed("Badge", sh, 0.095f, 0.91f, 104f, 104f);
            resultBadge = badge.gameObject.AddComponent<Image>();
            resultBadge.sprite = Pill; resultBadge.type = Image.Type.Sliced; resultBadge.raycastTarget = false;
            resultBadgeIcon = Ico(badge, "check", Color.white, 0.2f, 0.2f, 0.8f, 0.8f);
            resultTitle = Label(sh, "", 42, Theme.Ink, TextAnchor.LowerLeft, 0.19f, 0.905f, 0.96f, 0.975f, FontStyle.Bold, true);
            resultSub = Label(sh, "", 26, Theme.InkDim, TextAnchor.UpperLeft, 0.19f, 0.855f, 0.96f, 0.905f, FontStyle.Normal, true);
            Box(sh, "Line", 0.05f, 0.845f, 0.95f, 0.8465f, new Color(1f, 1f, 1f, 0.10f), null, false);

            RectTransform content = MakeScroll(sh, 0.05f, 0.14f, 0.95f, 0.835f);
            ContentSizeFitter fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            resultBody = content.gameObject.AddComponent<Text>();
            resultBody.font = font; resultBody.fontSize = 30; resultBody.color = Theme.Ink; resultBody.alignment = TextAnchor.UpperLeft;
            resultBody.lineSpacing = 1.2f; resultBody.supportRichText = true; resultBody.raycastTarget = false;
            resultBody.horizontalOverflow = HorizontalWrapMode.Wrap; resultBody.verticalOverflow = VerticalWrapMode.Overflow;

            Button close = Btn(sh, "Close", 0.2f, 0.03f, 0.8f, 0.115f, new Color32(13, 148, 136, 255), Pill, () => { if (OnCloseResult != null) OnCloseResult(); });
            Label(close.transform, "Закрыть", 34, Color.white, TextAnchor.MiddleCenter, 0f, 0f, 1f, 1f, FontStyle.Bold);
        }

        private void BuildHistory()
        {
            RectTransform root = NewScreen("History", true);
            historyPanel = root.gameObject;
            RectTransform s = SafeArea(root);

            Button back = Btn(s, "Back", 0.03f, 0.915f, 0.17f, 0.985f, Theme.CardLight, Pill, () => { if (OnCloseHistory != null) OnCloseHistory(); });
            Ico(back.transform, "left", Color.white, 0.2f, 0.2f, 0.8f, 0.8f);
            Label(s, "История попыток", 48, Theme.Ink, TextAnchor.MiddleCenter, 0.18f, 0.915f, 0.82f, 0.985f, FontStyle.Bold, true);
            historyHint = Label(s, "", 24, Theme.InkDim, TextAnchor.MiddleCenter, 0.04f, 0.885f, 0.96f, 0.915f);

            historyContent = MakeScroll(s, 0.03f, 0.34f, 0.97f, 0.88f);
            VerticalLayoutGroup vl = historyContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 14f; vl.padding = new RectOffset(0, 0, 4, 12);
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            ContentSizeFitter fit = historyContent.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image stats = Box(s, "StatsCard", 0.03f, 0.025f, 0.97f, 0.325f, Theme.Card, Card, true);
            Label(stats.transform, "Статистика ошибок сборки", 28, Theme.Ink, TextAnchor.MiddleLeft, 0.04f, 0.86f, 0.96f, 0.98f, FontStyle.Bold, true);
            statsHolder = Rt("Rows", stats.transform, 0f, 0f, 1f, 1f);
        }

        // ================= показ экранов =================
        private void HideAll() { menu.SetActive(false); hud.SetActive(false); resultPanel.SetActive(false); historyPanel.SetActive(false); }
        public void ShowMenu() { HideAll(); menu.SetActive(true); }
        public void ShowHud() { HideAll(); hud.SetActive(true); SetActiveTool(null); }
        public void HideResult() { resultPanel.SetActive(false); }
        public void SetTask(string t) { taskText.text = t; }
        public void SetMenuStatus(string t) { menuStatus.text = t; }
        public void SetStatus(string t) { hudStatus.text = t; }

        /// <summary>Подсвечивает выбранный инструмент (Source, Resistor, Ammeter, Voltmeter, Switch, Connect, Delete). null — снять подсветку.</summary>
        public void SetActiveTool(string id)
        {
            foreach (KeyValuePair<string, Image> kv in toolBg)
                kv.Value.color = kv.Key == id ? (kv.Key == "Delete" ? Theme.Red : Theme.Accent) : Theme.Idle;
        }

        private static string Decorate(string line)
        {
            if (line.StartsWith("Формулы")) return "<b><color=#2DD4BF>" + line + "</color></b>";
            if (line.StartsWith("Задание выполнено")) return "<b><color=#4ADE80>" + line + "</color></b>";
            if (line.StartsWith("Тип соединения не совпадает")) return "<color=#FBBF24>" + line + "</color>";
            if (line.StartsWith("Тип соединения:") || line.StartsWith("R = ")) return "<b>" + line + "</b>";
            if (line.StartsWith("• ")) return "<color=#F87171>•</color> " + line.Substring(2);
            return line;
        }

        public void ShowResult(string text)
        {
            text = text ?? "";
            string[] lines = text.Replace("\r", "").Split('\n');
            string first = lines.Length > 0 ? lines[0].Trim() : "";
            string kind = first.StartsWith("Цепь собрана неверно") ? "error" : first.Contains("смешанное") ? "warn" : "ok";
            string title = first, sub = "";
            int dot = first.IndexOf(". ", StringComparison.Ordinal);
            if (dot > 0) { title = first.Substring(0, dot); sub = first.Substring(dot + 2).Trim(); }
            else title = first.TrimEnd('.');

            List<string> body = new List<string>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (body.Count == 0 && lines[i].Trim().Length == 0) continue;
                body.Add(Decorate(lines[i]));
            }

            resultTitle.text = title; resultSub.text = sub;
            resultBody.text = string.Join("\n", body.ToArray());
            resultBadge.color = kind == "error" ? Theme.Red : kind == "warn" ? Theme.Amber : Theme.Green;
            resultBadgeIcon.sprite = Gfx.Icon(kind == "error" ? "delete" : kind == "warn" ? "warn" : "check");
            resultPanel.SetActive(true);
        }

        private static string ShortMessage(ErrorStatRow e)
        {
            string m = e.MessageRu ?? "";
            int cut = m.IndexOfAny(new char[] { ';', ':' });
            if (cut > 0) m = m.Substring(0, cut);
            return m.Length > 0 ? m : e.ErrorCode;
        }

        public void ShowHistory(List<AttemptRow> rows, List<ErrorStatRow> stats)
        {
            HideAll(); historyPanel.SetActive(true);
            historyHint.text = rows.Count == 0 ? "Попыток пока нет" : "Коснитесь попытки, чтобы открыть её схему";

            foreach (Transform c in historyContent) { c.gameObject.SetActive(false); UnityEngine.Object.Destroy(c.gameObject); }
            foreach (Transform c in statsHolder) { c.gameObject.SetActive(false); UnityEngine.Object.Destroy(c.gameObject); }

            int n = Math.Min(rows.Count, 8);
            for (int i = 0; i < n; i++)
            {
                AttemptRow r = rows[i];
                Color sc = r.Status == "completed" ? Theme.Green : r.Status == "abandoned" ? Theme.InkDim : Theme.Amber;
                string st = r.Status == "completed" ? "выполнено" : r.Status == "abandoned" ? "прервано" : "в процессе";
                string when = r.StartedAt ?? "";
                DateTime dt;
                if (DateTime.TryParse(when, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) when = dt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
                string kindRu = (r.Title ?? "").StartsWith("Послед") ? "последовательное" : (r.Title ?? "").StartsWith("Паралл") ? "параллельное" : (r.Title ?? "");

                Button b = Btn(historyContent, "Row", 0f, 0f, 1f, 1f, Theme.Card, Card, () => { if (OnOpenAttempt != null) OnOpenAttempt(r); });
                LayoutElement le = b.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 170f;
                Image num = Box(b.transform, "Badge", 0.03f, 0.2f, 0.18f, 0.8f, Theme.CardLight, Pill, false);
                Label(num.transform, "№" + r.Id, 30, Theme.Ink, TextAnchor.MiddleCenter, 0f, 0f, 1f, 1f, FontStyle.Bold, true);
                Label(b.transform, r.Student, 34, Theme.Ink, TextAnchor.MiddleLeft, 0.21f, 0.52f, 0.67f, 0.92f, FontStyle.Bold, true);
                Label(b.transform, when + " · " + kindRu, 22, Theme.InkDim, TextAnchor.MiddleLeft, 0.21f, 0.10f, 0.69f, 0.52f, FontStyle.Normal, true);
                Image chip = Box(b.transform, "Chip", 0.70f, 0.54f, 0.97f, 0.90f, new Color(sc.r, sc.g, sc.b, 0.20f), Pill, false);
                Label(chip.transform, st, 22, sc, TextAnchor.MiddleCenter, 0.05f, 0f, 0.95f, 1f, FontStyle.Bold, true);
                Label(b.transform, "ошибок: " + r.AssemblyErrors, 24, r.AssemblyErrors > 0 ? Theme.Amber : Theme.InkDim,
                      TextAnchor.MiddleCenter, 0.70f, 0.10f, 0.97f, 0.50f, FontStyle.Normal, true);
            }

            if (stats.Count == 0)
            {
                Label(statsHolder, "Ошибок не зафиксировано", 28, Theme.InkDim, TextAnchor.MiddleCenter, 0.04f, 0.15f, 0.96f, 0.80f);
                return;
            }
            int max = 1;
            foreach (ErrorStatRow e in stats) if (e.Count > max) max = e.Count;
            int m = Math.Min(stats.Count, 5);
            for (int i = 0; i < m; i++)
            {
                ErrorStatRow e = stats[i];
                float top = 0.83f - i * 0.158f, bot = top - 0.15f;
                RectTransform row = Rt("StatRow", statsHolder, 0.04f, bot, 0.96f, top);
                Label(row, ShortMessage(e), 22, Theme.Ink, TextAnchor.MiddleLeft, 0f, 0.42f, 0.86f, 1f, FontStyle.Normal, true);
                Label(row, e.Count.ToString(), 26, Theme.Accent, TextAnchor.MiddleRight, 0.86f, 0.42f, 1f, 1f, FontStyle.Bold);
                Box(row, "BarBg", 0f, 0.08f, 1f, 0.28f, new Color(1f, 1f, 1f, 0.08f), Pill, false);
                Box(row, "Bar", 0f, 0.08f, Mathf.Max(0.03f, e.Count / (float)max), 0.28f, Theme.Accent, Pill, false);
            }
        }
    }
}
