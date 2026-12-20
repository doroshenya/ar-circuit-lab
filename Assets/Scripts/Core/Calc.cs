using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ArCircuitLab.Core
{
    public enum ConnectionKind { Single, Series, Parallel, Mixed }

    public sealed class UnsupportedConnectionException : Exception
    {
        public UnsupportedConnectionException(string message) : base(message) { }
    }

    public sealed class ResistorState
    {
        public readonly string Id;
        public readonly double Ohms, Current, Voltage;
        public ResistorState(string id, double ohms, double current, double voltage)
        { Id = id; Ohms = ohms; Current = current; Voltage = voltage; }
    }

    public sealed class CalcResult
    {
        public ConnectionKind Connection;
        public double RTotal, ITotal, USource;
        public bool KeyOpen;
        /// <summary>Пояснение к разомкнутому ключу (null, если ключ замкнут или ключа нет).</summary>
        public string KeyNote;
        public readonly List<ResistorState> Resistors = new List<ResistorState>();
        public readonly Dictionary<string, double> Readings = new Dictionary<string, double>();
        public readonly List<string> Formulas = new List<string>();
    }

    /// <summary>Оформление чисел: три значащие цифры, целая часть полностью, десятичная запятая.</summary>
    public static class Fmt
    {
        private const string Sub = "₀₁₂₃₄₅₆₇₈₉";
        public static string Num(double x)
        {
            if (x == 0) return "0";
            if (double.IsNaN(x)) return "не число";
            if (double.IsInfinity(x)) return x > 0 ? "∞" : "-∞";
            decimal d;
            try { d = (decimal)x; } catch (OverflowException) { return x.ToString("R", CultureInfo.InvariantCulture).Replace('.', ','); }
            double ax = Math.Abs(x);
            int intDigits = (int)Math.Floor(Math.Log10(ax)) + 1;
            int sig = Math.Max(3, intDigits);
            int decimals = Math.Max(0, Math.Min(28, sig - intDigits));
            decimal r = Math.Round(d, decimals, MidpointRounding.AwayFromZero);
            string s = r.ToString("0.############################", CultureInfo.InvariantCulture);
            return s.Replace('.', ',');
        }
        /// <summary>Нижний индекс из числа в обозначении элемента («R3» даёт «₃»). Формулы получают те же индексы, что стоят на схеме, даже если элемент удалён и номера идут с пропуском.</summary>
        public static string SbId(string id)
        {
            StringBuilder digits = new StringBuilder();
            foreach (char c in id ?? "") if (c >= '0' && c <= '9') digits.Append(c);
            int n;
            return int.TryParse(digits.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out n) ? Sb(n) : "";
        }
        public static string Sb(int i)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in i.ToString(CultureInfo.InvariantCulture)) sb.Append(Sub[c - '0']);
            return sb.ToString();
        }
    }

    /// <summary>Вход расчёта: цепь, узлы с учётом ключа и признак «ветвь с током».</summary>
    public sealed class CalcContext
    {
        public Circuit Circuit;
        public NodeMap Full;
        public List<Resistor> Res;
        public bool[] Active;
        public int ActiveCount;
        public bool KeyOpen;
        public double U;
    }

    public sealed class Solution
    {
        public double R, I;
        public readonly List<ResistorState> States = new List<ResistorState>();
        public readonly List<string> Formulas = new List<string>();
        public double[] Currents;
    }

    public interface IConnectionCalculator { Solution Solve(CalcContext cx); }

    public sealed class SeriesCalculator : IConnectionCalculator
    {
        public Solution Solve(CalcContext cx)
        {
            Solution s = new Solution();
            int n = cx.Res.Count;
            double R = 0;
            foreach (Resistor r in cx.Res) R += r.Ohms;
            if (n > 1)
            {
                StringBuilder a = new StringBuilder(), b = new StringBuilder();
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) { a.Append(" + "); b.Append(" + "); }
                    a.Append("R").Append(Fmt.SbId(cx.Res[i].Id));
                    b.Append(Fmt.Num(cx.Res[i].Ohms));
                }
                s.Formulas.Add("R = " + a + " = " + b + " = " + Fmt.Num(R) + " Ом");
            }
            bool flow = cx.ActiveCount > 0;
            double I = flow ? cx.U / R : 0.0;
            if (flow) s.Formulas.Add("I = U / R = " + Fmt.Num(cx.U) + " / " + Fmt.Num(R) + " = " + Fmt.Num(I) + " А");
            s.Currents = new double[n];
            double sumU = 0;
            for (int i = 0; i < n; i++)
            {
                Resistor r = cx.Res[i];
                double Ui = I * r.Ohms;
                if (flow) s.Formulas.Add("U" + Fmt.SbId(r.Id) + " = I · R" + Fmt.SbId(r.Id) + " = " + Fmt.Num(I) + " · "
                    + Fmt.Num(r.Ohms) + " = " + Fmt.Num(Ui) + " В");
                s.States.Add(new ResistorState(r.Id, r.Ohms, I, Ui));
                s.Currents[i] = I; sumU += Ui;
            }
            if (flow && n > 1)
            {
                StringBuilder a = new StringBuilder();
                for (int i = 0; i < n; i++) a.Append(i > 0 ? " + " : "").Append("U").Append(Fmt.SbId(cx.Res[i].Id));
                s.Formulas.Add("U = " + a + " = " + Fmt.Num(sumU) + " В");
            }
            s.R = R; s.I = I;
            return s;
        }
    }

    public sealed class ParallelCalculator : IConnectionCalculator
    {
        public Solution Solve(CalcContext cx)
        {
            Solution s = new Solution();
            int n = cx.Res.Count;
            double inv = 0;
            StringBuilder a = new StringBuilder(), b = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                if (cx.ActiveCount > 0 && !cx.Active[i]) continue;   // ветвь за разомкнутым ключом не участвует
                inv += 1.0 / cx.Res[i].Ohms;
                if (a.Length > 0) { a.Append(" + "); b.Append(" + "); }
                a.Append("1/R").Append(Fmt.SbId(cx.Res[i].Id));
                b.Append("1/").Append(Fmt.Num(cx.Res[i].Ohms));
            }
            double R = 1.0 / inv;
            s.Formulas.Add("1/R = " + a + " = " + b + " = " + Fmt.Num(inv) + " 1/Ом;  R = " + Fmt.Num(R) + " Ом");
            bool flow = cx.ActiveCount > 0;
            double I = flow ? cx.U / R : 0.0;
            if (flow) s.Formulas.Add("I = U / R = " + Fmt.Num(cx.U) + " / " + Fmt.Num(R) + " = " + Fmt.Num(I) + " А");
            s.Currents = new double[n];
            double sumI = 0;
            for (int i = 0; i < n; i++)
            {
                Resistor r = cx.Res[i];
                double Ui = cx.Active[i] ? cx.U : 0.0;
                double Ii = cx.Active[i] ? cx.U / r.Ohms : 0.0;
                if (cx.Active[i]) s.Formulas.Add("I" + Fmt.SbId(r.Id) + " = U / R" + Fmt.SbId(r.Id) + " = " + Fmt.Num(cx.U) + " / "
                    + Fmt.Num(r.Ohms) + " = " + Fmt.Num(Ii) + " А");
                s.States.Add(new ResistorState(r.Id, r.Ohms, Ii, Ui));
                s.Currents[i] = Ii; sumI += Ii;
            }
            if (flow)
            {
                StringBuilder f = new StringBuilder();
                for (int i = 0; i < n; i++)
                    if (cx.Active[i]) f.Append(f.Length > 0 ? " + " : "").Append("I").Append(Fmt.SbId(cx.Res[i].Id));
                s.Formulas.Add("I = " + f + " = " + Fmt.Num(sumI) + " А");
            }
            s.R = R; s.I = I;
            return s;
        }
    }

    /// <summary>Потенциалы узлов: φ(«−») = 0, φ(«+») = U, остальные — поиском в ширину от клемм источника.</summary>
    public static class PotentialSolver
    {
        public static Dictionary<int, double> Solve(CalcContext cx, double[] cur)
        {
            Source src = cx.Circuit.FindSource();
            int P = cx.Full.Of(src.T1), N = cx.Full.Of(src.T0);
            Dictionary<int, double> phi = new Dictionary<int, double>();
            phi[N] = 0.0; phi[P] = cx.U;
            Dictionary<int, List<double[]>> adj = new Dictionary<int, List<double[]>>();
            for (int i = 0; i < cx.Res.Count; i++)
            {
                int u = cx.Full.Of(cx.Res[i].T0), v = cx.Full.Of(cx.Res[i].T1);
                double d = cur[i] * cx.Res[i].Ohms;
                if (!adj.ContainsKey(u)) adj[u] = new List<double[]>();
                if (!adj.ContainsKey(v)) adj[v] = new List<double[]>();
                adj[u].Add(new double[] { v, d });
                adj[v].Add(new double[] { u, d });
            }
            Spread(phi, adj, P, N, -1);
            Spread(phi, adj, N, P, +1);
            return phi;
        }

        private static void Spread(Dictionary<int, double> phi, Dictionary<int, List<double[]>> adj, int from, int stop, int sign)
        {
            HashSet<int> seen = new HashSet<int>(); seen.Add(from);
            Queue<int> q = new Queue<int>(); q.Enqueue(from);
            while (q.Count > 0)
            {
                int x = q.Dequeue();
                List<double[]> list;
                if (!adj.TryGetValue(x, out list)) continue;
                foreach (double[] e in list)
                {
                    int y = (int)e[0];
                    if (!seen.Add(y)) continue;
                    if (!phi.ContainsKey(y)) phi[y] = phi[x] + sign * e[1];
                    if (y != stop) q.Enqueue(y);
                }
            }
        }
    }

    public interface IInstrumentReader
    {
        void Read(CalcContext cx, Solution sol, Dictionary<int, double> phi, Dictionary<string, double> readings);
    }

    public sealed class VoltmeterReader : IInstrumentReader
    {
        public void Read(CalcContext cx, Solution sol, Dictionary<int, double> phi, Dictionary<string, double> readings)
        {
            foreach (Voltmeter v in cx.Circuit.Of<Voltmeter>())
            {
                double pa, pb;
                if (!phi.TryGetValue(cx.Full.Of(v.T0), out pa)) pa = 0;
                if (!phi.TryGetValue(cx.Full.Of(v.T1), out pb)) pb = 0;
                readings[v.Id] = Math.Abs(pa - pb);
            }
        }
    }

    public sealed class AmmeterReader : IInstrumentReader
    {
        public void Read(CalcContext cx, Solution sol, Dictionary<int, double> phi, Dictionary<string, double> readings)
        {
            Source src = cx.Circuit.FindSource();
            foreach (Ammeter a in cx.Circuit.Of<Ammeter>())
            {
                NodeMap part = NodeBuilder.Build(cx.Circuit, Contractions.Excluding(Contractions.ByKeyState, a.Id));
                int x = part.Of(a.T0);
                double inj = 0;
                if (part.Of(src.T1) == x) inj += sol.I;
                if (part.Of(src.T0) == x) inj -= sol.I;
                double outFlow = 0;
                foreach (Resistor r in cx.Res)
                    for (int k = 0; k < 2; k++)
                    {
                        Terminal mine = new Terminal(r.Id, k), other = new Terminal(r.Id, 1 - k);
                        if (part.Of(mine) == x)
                        {
                            double pm, po;
                            if (!phi.TryGetValue(cx.Full.Of(mine), out pm)) pm = 0;
                            if (!phi.TryGetValue(cx.Full.Of(other), out po)) po = 0;
                            outFlow += (pm - po) / r.Ohms;
                        }
                    }
                readings[a.Id] = Math.Abs(inj - outFlow);
            }
        }
    }

    /// <summary>А2: определение типа соединения резисторов.</summary>
    public static class ConnectionClassifier
    {
        public static ConnectionKind Classify(Circuit c)
        {
            NodeMap nodes = NodeBuilder.Build(c, Contractions.IdealWires);
            Source src = c.FindSource();
            int P = nodes.Of(src.T1), N = nodes.Of(src.T0);
            List<Resistor> res = c.Of<Resistor>();
            int n = res.Count;
            if (n == 1) return ConnectionKind.Single;
            bool allPN = true;
            foreach (Resistor r in res) if (!nodes.Spans(r, P, N)) { allPN = false; break; }
            if (allPN) return ConnectionKind.Parallel;
            Dictionary<int, int> degree = new Dictionary<int, int>();
            Dictionary<int, List<int>> adj = new Dictionary<int, List<int>>();
            foreach (Resistor r in res)
            {
                int a = nodes.Of(r.T0), b = nodes.Of(r.T1);
                Inc(degree, a); Inc(degree, b);
                if (!adj.ContainsKey(a)) adj[a] = new List<int>();
                if (!adj.ContainsKey(b)) adj[b] = new List<int>();
                adj[a].Add(b); adj[b].Add(a);
            }
            bool ok = Deg(degree, P) == 1 && Deg(degree, N) == 1;
            foreach (KeyValuePair<int, int> d in degree)
                if (d.Key != P && d.Key != N && d.Value != 2) ok = false;
            if (ok)
            {
                int prev = -1, cur = P, steps = 0;
                while (cur != N && steps <= n)
                {
                    int next = -1;
                    foreach (int y in adj[cur]) if (y != prev) { next = y; break; }
                    if (next < 0) break;
                    prev = cur; cur = next; steps++;
                }
                if (cur == N && steps == n) return ConnectionKind.Series;
            }
            return ConnectionKind.Mixed;
        }
        private static void Inc(Dictionary<int, int> d, int k) { int v; d.TryGetValue(k, out v); d[k] = v + 1; }
        private static int Deg(Dictionary<int, int> d, int k) { int v; return d.TryGetValue(k, out v) ? v : 0; }
    }

    /// <summary>Точка входа ядра: Validate (А1), Classify (А2), Calculate (А3 с проверкой), Solve (А3 без проверки).</summary>
    public sealed class CircuitAnalyzer
    {
        private readonly CircuitValidator validator;
        private readonly Dictionary<ConnectionKind, IConnectionCalculator> calculators;
        private readonly List<IInstrumentReader> readers;

        public CircuitAnalyzer()
        {
            validator = CircuitValidator.Default();
            calculators = new Dictionary<ConnectionKind, IConnectionCalculator>();
            IConnectionCalculator series = new SeriesCalculator();
            calculators[ConnectionKind.Single] = series;
            calculators[ConnectionKind.Series] = series;
            calculators[ConnectionKind.Parallel] = new ParallelCalculator();
            readers = new List<IInstrumentReader> { new VoltmeterReader(), new AmmeterReader() };
        }

        public List<ValidationError> Validate(Circuit c) { return validator.Validate(c); }
        public ConnectionKind Classify(Circuit c) { return ConnectionClassifier.Classify(c); }

        public CalcResult Calculate(Circuit c)
        {
            List<ValidationError> errors = Validate(c);
            if (errors.Count > 0) throw new ArgumentException("Цепь собрана неверно: " + errors[0].Message);
            return Solve(c);
        }

        /// <summary>Пояснение при разомкнутом ключе по результату расчёта: тока нет во всей цепи или только в отключённых ветвях.</summary>
        private static string KeyNote(CalcContext cx, CalcResult res)
        {
            if (!res.KeyOpen) return null;
            if (res.ITotal == 0) return "Ключ разомкнут: ток в цепи не идёт.";
            List<string> off = new List<string>();
            for (int i = 0; i < cx.Res.Count; i++) if (!cx.Active[i]) off.Add(cx.Res[i].Id);
            string where = off.Count == 1 ? "в резисторе " : "в резисторах ";
            return "Ключ разомкнут: тока нет " + where + string.Join(", ", off.ToArray())
                + ", остальные ветви работают, общий ток I = " + Fmt.Num(res.ITotal) + " А.";
        }

        public CalcResult Solve(Circuit c)
        {
            ConnectionKind kind = Classify(c);
            if (kind == ConnectionKind.Mixed) throw new UnsupportedConnectionException("Смешанное соединение не поддерживается");
            Source src = c.FindSource();
            CalcContext cx = new CalcContext();
            cx.Circuit = c; cx.U = src.Voltage; cx.Res = c.Of<Resistor>();
            foreach (Switch k in c.Of<Switch>()) if (!k.Closed) cx.KeyOpen = true;
            cx.Full = NodeBuilder.Build(c, Contractions.ByKeyState);
            int P = cx.Full.Of(src.T1), N = cx.Full.Of(src.T0);
            cx.Active = new bool[cx.Res.Count];
            for (int i = 0; i < cx.Res.Count; i++)
            {
                cx.Active[i] = kind == ConnectionKind.Parallel ? cx.Full.Spans(cx.Res[i], P, N) : !cx.KeyOpen;
                if (cx.Active[i]) cx.ActiveCount++;
            }
            Solution sol = calculators[kind].Solve(cx);
            Dictionary<int, double> phi = PotentialSolver.Solve(cx, sol.Currents);
            CalcResult res = new CalcResult();
            res.Connection = kind; res.RTotal = sol.R; res.ITotal = sol.I; res.USource = cx.U; res.KeyOpen = cx.KeyOpen;
            res.KeyNote = KeyNote(cx, res);
            res.Resistors.AddRange(sol.States); res.Formulas.AddRange(sol.Formulas);
            foreach (IInstrumentReader rd in readers) rd.Read(cx, sol, phi, res.Readings);
            return res;
        }
    }
}
