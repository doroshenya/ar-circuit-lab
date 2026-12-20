using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using ArCircuitLab.AR;
using ArCircuitLab.Core;
using ArCircuitLab.Data;
using ArCircuitLab.UI;

namespace ArCircuitLab.App
{
    /// <summary>
    /// Главный контроллер: связывает интерфейс, AR-сцену, расчётное ядро и базу данных.
    /// Вешается на пустой объект App. Поля заполняются в Inspector (см. инструкцию, шаг 6).
    /// </summary>
    public sealed class AppController : MonoBehaviour
    {
        [Header("AR-сцена")]
        public GameObject arRig;                 // XR Origin (Mobile AR)
        public Camera arCamera;                  // камера внутри XR Origin
        public ARSession arSession;
        public ARRaycastManager raycastManager;
        [Header("Режим без AR")]
        public GameObject virtualRig;            // объект с обычной камерой
        public Camera virtualCamera;

        private LabDatabase db;
        private UiManager ui;
        private CircuitSession session;
        private InteractionController input;
        private readonly CircuitAnalyzer analyzer = new CircuitAnalyzer();
        private List<TaskRow> tasks;
        private int taskIndex, studentId, attemptId;
        private bool arSupported, inLab, attemptDone, changedAfterDone;
        private GameObject circuitRoot, virtualTable;

        private TaskRow CurrentTask { get { return tasks[taskIndex]; } }

        private IEnumerator Start()
        {
            ElementFactory.UiFont = Resources.Load<Font>("UIFont");
            if (ElementFactory.UiFont == null) ElementFactory.UiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            db = new LabDatabase(Path.Combine(Application.persistentDataPath, "arcircuitlab.db"));
            tasks = db.GetTasks();

            ui = new UiManager(ElementFactory.UiFont);
            ui.OnTaskShift = d => { taskIndex = (taskIndex + d + tasks.Count) % tasks.Count; ui.SetTask(CurrentTask.Title); };
            ui.OnStart = StartLab;
            ui.OnHistory = ShowHistory;
            ui.OnMenu = BackToMenu;
            ui.OnPalette = k => { input.SetPalette(k); ui.SetActiveTool(k.ToString()); };
            ui.OnConnect = () => { input.SetMode(InteractionMode.Connect); ui.SetActiveTool("Connect"); };
            ui.OnDelete = () => { input.SetMode(InteractionMode.Delete); ui.SetActiveTool("Delete"); };
            ui.OnEdit = EditSelected;
            ui.OnAssemble = Assemble;
            ui.OnReset = ResetCircuit;
            ui.OnSave = SaveScheme;
            ui.OnCloseResult = () => ui.HideResult();
            ui.OnCloseHistory = () => ui.ShowMenu();
            ui.OnOpenAttempt = OpenAttempt;
            ui.SetTask(CurrentTask.Title);

            circuitRoot = new GameObject("CircuitRoot");
            session = new CircuitSession(circuitRoot.transform);
            input = gameObject.AddComponent<InteractionController>();
            input.Session = session;
            input.OnMessage = m => ui.SetStatus(m);
            input.OnCircuitChanged = OnCircuitChanged;
            input.OnSelectionChanged = () => { if (input.Selected != null) ui.SetStatus(input.Selected.Caption()); };

            BuildVirtualTable();
            arRig.SetActive(false); virtualRig.SetActive(false);
            if (arSession != null) arSession.gameObject.SetActive(true);

            // проверка поддержки AR
            if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
                yield return ARSession.CheckAvailability();
            arSupported = ARSession.state != ARSessionState.Unsupported;
            ui.ArButton.interactable = arSupported;
            ui.SetMenuStatus(arSupported ? "AR доступен." : "На этом устройстве AR недоступен — используйте режим без AR.");
        }

        private void BuildVirtualTable()
        {
            virtualTable = GameObject.CreatePrimitive(PrimitiveType.Cube);
            virtualTable.name = "VirtualTable";
            virtualTable.transform.position = new Vector3(0, -0.01f, 0.4f);
            virtualTable.transform.localScale = new Vector3(0.8f, 0.02f, 0.6f);
            Material tm = virtualTable.GetComponent<Renderer>().material;
            tm.color = Color.white; tm.mainTexture = Gfx.Grid(); tm.mainTextureScale = new Vector2(16f, 12f);
            virtualCamera.clearFlags = CameraClearFlags.SolidColor;
            virtualCamera.backgroundColor = new Color(0.04f, 0.07f, 0.13f);
            virtualTable.AddComponent<VirtualTable>();
            virtualTable.SetActive(false);
            virtualCamera.transform.position = new Vector3(0, 0.55f, -0.15f);
            virtualCamera.transform.LookAt(new Vector3(0, 0, 0.4f));
        }

        // ---------- запуск и выход ----------
        private void StartLab(bool ar)
        {
            string name = ui.NameField.text;
            try { studentId = db.EnsureStudent(name, ui.ClassField.text); }
            catch (ArgumentException ex) { ui.SetMenuStatus(ex.Message); return; }
            BeginAttempt(CurrentTask.Id, ar);
        }

        private void BeginAttempt(int taskId, bool ar)
        {
            attemptId = db.StartAttempt(studentId, taskId); attemptDone = false; changedAfterDone = false;
            session.Clear(); input.ResetState();
            arRig.SetActive(ar); virtualRig.SetActive(!ar); virtualTable.SetActive(!ar);
            Camera cam = ar ? arCamera : virtualCamera;
            input.Cam = cam; Billboard.Cam = cam;
            input.Surface = ar ? (IPlacementSurface)new ArPlacementSurface(raycastManager) : new VirtualPlacementSurface(cam);
            inLab = true;
            ui.ShowHud();
            ui.SetStatus("Попытка №" + attemptId + ". " + CurrentTask.Title + ". Выберите элемент внизу и коснитесь поверхности.");
        }

        private void BackToMenu()
        {
            if (inLab && !attemptDone) db.FinishAttempt(attemptId, "abandoned");
            inLab = false;
            session.Clear(); input.ResetState();
            arRig.SetActive(false); virtualRig.SetActive(false); virtualTable.SetActive(false);
            ui.ShowMenu();
        }

        private void OnApplicationQuit() { if (inLab && !attemptDone) db.FinishAttempt(attemptId, "abandoned"); if (db != null) db.Dispose(); }

        // ---------- действия ----------
        private void OnCircuitChanged() { session.ClearMarks(); if (attemptDone) changedAfterDone = true; }

        private static readonly double[] ResistorValues = { 10, 20, 30, 40, 50, 100 };

        private void EditSelected()
        {
            ElementView e = input.Selected;
            if (e == null) { ui.SetStatus("Сначала выберите элемент касанием"); return; }
            switch (e.Kind)
            {
                case ElementKind.Resistor:
                    int i = Array.IndexOf(ResistorValues, e.Value);
                    e.Value = ResistorValues[(i + 1) % ResistorValues.Length];
                    break;
                case ElementKind.Switch:
                    e.Closed = !e.Closed; e.ApplyKeyState();
                    break;
                default:
                    ui.SetStatus("У этого элемента нет изменяемого значения"); return;
            }
            session.ClearMarks();
            if (attemptDone) changedAfterDone = true;
            ui.SetStatus(e.Caption());
        }

        private void ResetCircuit()
        {
            session.Clear(); input.ResetState(); ui.SetActiveTool(null);
            if (attemptDone) changedAfterDone = true;
            ui.HideResult(); ui.SetStatus("Цепь сброшена. Соберите её заново.");
        }

        /// <summary>Выполненная попытка не перезаписывается: если после неё схему изменили или сбросили, следующая запись идёт в новую попытку.</summary>
        private bool AttemptIsStale { get { return attemptDone && changedAfterDone; } }

        private void EnsureOpenAttempt()
        {
            if (!AttemptIsStale) return;
            attemptId = db.StartAttempt(studentId, CurrentTask.Id);
            attemptDone = false; changedAfterDone = false;
        }

        /// <summary>Сохраняет схему; при отказе записи показывает сообщение и возвращает false.</summary>
        private bool TrySaveSnapshot()
        {
            try { EnsureOpenAttempt(); db.SaveCircuit(attemptId, session.ToSnapshot()); return true; }
            catch (Exception ex) { Debug.LogError("Ошибка сохранения схемы: " + ex.Message); ui.SetStatus("Не удалось сохранить схему: " + ex.Message); return false; }
        }

        private void SaveScheme()
        {
            if (session.Elements.Count == 0) { ui.SetStatus("Схема пуста — сохранять нечего"); return; }
            if (TrySaveSnapshot()) ui.SetStatus("Схема сохранена (попытка №" + attemptId + ")");
        }

        /// <summary>Кнопка «Собрать»: проверка (А1), при успехе — тип соединения (А2), расчёт и формулы (А3), показания приборов.</summary>
        private void Assemble()
        {
            session.ClearMarks();
            if (session.Elements.Count == 0) { ui.SetStatus("Цепь пуста"); return; }
            Circuit c = session.BuildCircuit();
            TrySaveSnapshot();   // при необходимости открывает новую попытку; отказ записи показывается в строке состояния

            List<ValidationError> errors = analyzer.Validate(c);
            if (errors.Count > 0)
            {
                StringBuilder sb = new StringBuilder("Цепь собрана неверно. Напряжение не подано.\n\n");
                foreach (ValidationError er in errors)
                {
                    sb.AppendLine("• " + er.Message);
                    if (er.ElementId != null) { ElementView v = session.Find(er.ElementId); if (v != null) v.SetError(true); }
                    if (AttemptIsStale) continue;   // новая попытка не создана: ошибки не пишем в чужую выполненную попытку
                    try { db.AddError(attemptId, er.Code.ToString(), er.ElementId); }
                    catch (Exception ex) { Debug.LogError("Ошибка записи в журнал: " + ex.Message); }
                }
                ui.ShowResult(sb.ToString());
                ui.SetStatus("Найдено ошибок сборки: " + errors.Count + " (попытка №" + attemptId + ")");
                return;
            }

            ConnectionKind kind = analyzer.Classify(c);
            if (kind == ConnectionKind.Mixed)
            {
                ui.ShowResult("Цепь собрана верно, но соединение смешанное.\nРасчёт для смешанного соединения не поддерживается (раздел 1.7.3). Соберите чисто последовательную или чисто параллельную цепь.");
                return;
            }

            CalcResult r = analyzer.Solve(c);
            foreach (KeyValuePair<string, double> kv in r.Readings)
            {
                ElementView v = session.Find(kv.Key);
                if (v != null) v.SetReading(Fmt.Num(kv.Value) + (v.Kind == ElementKind.Ammeter ? " А" : " В"));
            }

            string kindRu = kind == ConnectionKind.Series ? "последовательное" : kind == ConnectionKind.Parallel ? "параллельное" : "один резистор";
            StringBuilder o = new StringBuilder();
            o.AppendLine("Цепь собрана верно. Напряжение подано.");
            if (r.KeyNote != null) o.AppendLine(r.KeyNote);
            o.AppendLine("Тип соединения: " + kindRu);
            o.AppendLine("R = " + Fmt.Num(r.RTotal) + " Ом;  I = " + Fmt.Num(r.ITotal) + " А;  U = " + Fmt.Num(r.USource) + " В");
            foreach (ResistorState s in r.Resistors)
                o.AppendLine(s.Id + ": R = " + Fmt.Num(s.Ohms) + " Ом, I = " + Fmt.Num(s.Current) + " А, U = " + Fmt.Num(s.Voltage) + " В");
            foreach (KeyValuePair<string, double> kv in r.Readings)
                o.AppendLine("Прибор " + kv.Key + ": " + Fmt.Num(kv.Value));
            o.AppendLine("\nФормулы:");
            foreach (string f in r.Formulas) o.AppendLine(f);

            bool matches = (CurrentTask.Connection == "series" && kind == ConnectionKind.Series) ||
                           (CurrentTask.Connection == "parallel" && kind == ConnectionKind.Parallel);
            if (matches && !r.KeyOpen && !attemptDone)
            {
                db.FinishAttempt(attemptId, "completed"); attemptDone = true;
                o.AppendLine("\nЗадание выполнено: тип соединения совпадает с заданием.");
            }
            else if (!matches) o.AppendLine("\nТип соединения не совпадает с заданием: " + CurrentTask.Title);
            ui.ShowResult(o.ToString());
            ui.SetStatus("Расчёт выполнен (попытка №" + attemptId + ")");
        }

        // ---------- история ----------
        private void ShowHistory() { ui.ShowHistory(db.ListAttempts(8), db.ErrorStats()); }

        private void OpenAttempt(AttemptRow row)
        {
            try { studentId = db.EnsureStudent(string.IsNullOrWhiteSpace(ui.NameField.text) ? row.Student : ui.NameField.text, ui.ClassField.text); }
            catch (ArgumentException ex) { ui.SetMenuStatus(ex.Message); return; }
            for (int i = 0; i < tasks.Count; i++) if (tasks[i].Id == row.TaskId) taskIndex = i;
            CircuitSnapshot snap = db.LoadCircuit(row.Id);
            BeginAttempt(row.TaskId, arSupported);
            input.PendingLoad = snap;
            ui.SetStatus("Схема из попытки №" + row.Id + ": коснитесь поверхности, чтобы разместить её");
        }
    }
}
