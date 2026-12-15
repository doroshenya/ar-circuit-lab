using System.Collections.Generic;
using NUnit.Framework;
using ArCircuitLab.Core;

namespace ArCircuitLab.Tests
{
    /// <summary>Модульные тесты расчётного ядра. Эталонные значения получены запуском эталонной Java-версии.</summary>
    public class CoreTests
    {
        private readonly CircuitAnalyzer an = new CircuitAnalyzer();
        private const double Eps = 1e-9;

        // ---------- фабрики цепей ----------
        private static Circuit Series(bool keyClosed = true)
        {
            return new Circuit().Add(new Source("S1", 6)).Add(new Switch("K1", keyClosed)).Add(new Ammeter("A1"))
                .Add(new Resistor("R1", 10)).Add(new Resistor("R2", 20)).Add(new Voltmeter("V1"))
                .Connect("S1.1", "K1.0").Connect("K1.1", "A1.0").Connect("A1.1", "R1.0")
                .Connect("R1.1", "R2.0").Connect("R2.1", "S1.0").Connect("V1.0", "R1.0").Connect("V1.1", "R1.1");
        }
        private static Circuit Parallel()
        {
            return new Circuit().Add(new Source("S1", 6)).Add(new Switch("K1", true)).Add(new Ammeter("A1"))
                .Add(new Resistor("R1", 10)).Add(new Resistor("R2", 30)).Add(new Voltmeter("V1"))
                .Connect("S1.1", "K1.0").Connect("K1.1", "A1.0").Connect("A1.1", "R1.0").Connect("A1.1", "R2.0")
                .Connect("R1.1", "S1.0").Connect("R2.1", "S1.0").Connect("V1.0", "R1.0").Connect("V1.1", "R1.1");
        }
        private static Circuit Simple(params double[] ohms)
        {
            Circuit c = new Circuit().Add(new Source("S1", 6));
            for (int i = 0; i < ohms.Length; i++) c.Add(new Resistor("R" + (i + 1), ohms[i]));
            return c;
        }
        private static Circuit SeriesN(params double[] ohms)
        {
            Circuit c = Simple(ohms);
            c.Connect("S1.1", "R1.0");
            for (int i = 1; i < ohms.Length; i++) c.Connect("R" + i + ".1", "R" + (i + 1) + ".0");
            return c.Connect("R" + ohms.Length + ".1", "S1.0");
        }
        private static Circuit ParallelN(params double[] ohms)
        {
            Circuit c = Simple(ohms);
            for (int i = 1; i <= ohms.Length; i++) c.Connect("S1.1", "R" + i + ".0").Connect("R" + i + ".1", "S1.0");
            return c;
        }
        private static ValidationCode FirstCode(Circuit c) { return new CircuitAnalyzer().Validate(c)[0].Code; }

        // ---------- А1: проверка сборки ----------
        [Test] public void A1_ValidSeries_NoErrors() { Assert.AreEqual(0, an.Validate(Series()).Count); }
        [Test] public void A1_ValidParallel_NoErrors() { Assert.AreEqual(0, an.Validate(Parallel()).Count); }
        [Test] public void A1_OpenKey_IsNotAssemblyError() { Assert.AreEqual(0, an.Validate(Series(false)).Count); }

        [Test]
        public void A1_AmmeterInParallel()
        {
            Circuit c = new Circuit().Add(new Source("S1", 6)).Add(new Switch("K1", true)).Add(new Resistor("R1", 10)).Add(new Ammeter("A1"))
                .Connect("S1.1", "K1.0").Connect("K1.1", "R1.0").Connect("R1.1", "S1.0").Connect("A1.0", "R1.0").Connect("A1.1", "R1.1");
            List<ValidationError> e = an.Validate(c);
            Assert.AreEqual(ValidationCode.SHORT_CIRCUIT, e[0].Code);
            Assert.AreEqual(ValidationCode.AMMETER_IN_PARALLEL, e[1].Code);
        }
        [Test]
        public void A1_VoltmeterInSeries()
        {
            Circuit c = new Circuit().Add(new Source("S1", 6)).Add(new Resistor("R1", 10)).Add(new Voltmeter("V1"))
                .Connect("S1.1", "V1.0").Connect("V1.1", "R1.0").Connect("R1.1", "S1.0");
            Assert.AreEqual(ValidationCode.VOLTMETER_IN_SERIES, FirstCode(c));
        }
        [Test]
        public void A1_ShortCircuit()
        {
            Circuit c = Simple(10).Connect("S1.1", "S1.0").Connect("R1.0", "R1.1");
            Assert.AreEqual(ValidationCode.SHORT_CIRCUIT, FirstCode(c));
        }
        [Test]
        public void A1_UnconnectedTerminals()
        {
            List<ValidationError> e = an.Validate(Simple(10).Connect("S1.1", "R1.0"));
            Assert.AreEqual(2, e.Count);
            Assert.AreEqual(ValidationCode.UNCONNECTED_TERMINAL, e[0].Code);
            Assert.AreEqual("Клемма S1.0 не подключена", e[0].Message);
        }
        [Test]
        public void A1_NoResistor()
        {
            Circuit c = new Circuit().Add(new Source("S1", 6)).Add(new Switch("K1", true)).Connect("S1.1", "K1.0").Connect("K1.1", "S1.0");
            Assert.AreEqual(ValidationCode.NO_RESISTOR, FirstCode(c));
        }
        [Test]
        public void A1_NoSource()
        {
            Circuit c = new Circuit().Add(new Resistor("R1", 10)).Connect("R1.0", "R1.1");
            Assert.AreEqual(ValidationCode.SOURCE_COUNT, FirstCode(c));
        }
        [Test]
        public void A1_ElementShorted()
        {
            Circuit c = SeriesN(10, 20).Connect("R2.0", "R2.1");
            Assert.AreEqual(ValidationCode.ELEMENT_SHORTED, FirstCode(c));
        }
        [Test]
        public void A1_ZeroResistance()
        {
            Assert.AreEqual(ValidationCode.INVALID_VALUE, FirstCode(SeriesN(10, 0)));
        }
        [Test]
        public void A1_NegativeResistance()
        {
            Assert.AreEqual(ValidationCode.INVALID_VALUE, FirstCode(SeriesN(10, -5)));
        }
        [Test]
        public void A1_UnknownTerminal()
        {
            Circuit c = SeriesN(10, 20).Connect("R1.0", "X9.0");
            Assert.AreEqual(ValidationCode.UNKNOWN_TERMINAL, FirstCode(c));
        }
        [Test]
        public void A1_DuplicateId()
        {
            Circuit c = SeriesN(10, 20).Add(new Resistor("R1", 5));
            Assert.AreEqual(ValidationCode.DUPLICATE_ID, FirstCode(c));
        }

        // ---------- А2: тип соединения ----------
        [Test] public void A2_Single() { Assert.AreEqual(ConnectionKind.Single, an.Classify(SeriesN(10))); }
        [Test] public void A2_Series() { Assert.AreEqual(ConnectionKind.Series, an.Classify(Series())); }
        [Test] public void A2_Parallel() { Assert.AreEqual(ConnectionKind.Parallel, an.Classify(Parallel())); }
        [Test]
        public void A2_Mixed()
        {
            Circuit c = Simple(10, 20, 30).Connect("S1.1", "R1.0").Connect("R1.1", "R2.0").Connect("R1.1", "R3.0")
                .Connect("R2.1", "S1.0").Connect("R3.1", "S1.0");
            Assert.AreEqual(ConnectionKind.Mixed, an.Classify(c));
        }

        // ---------- А3: расчёт ----------
        [Test]
        public void A3_Series_Values()
        {
            CalcResult r = an.Calculate(Series());
            Assert.AreEqual(30, r.RTotal, Eps); Assert.AreEqual(0.2, r.ITotal, Eps);
            Assert.AreEqual(2, r.Resistors[0].Voltage, Eps); Assert.AreEqual(4, r.Resistors[1].Voltage, Eps);
            Assert.AreEqual(2, r.Readings["V1"], Eps); Assert.AreEqual(0.2, r.Readings["A1"], Eps);
        }
        [Test]
        public void A3_Parallel_Values()
        {
            CalcResult r = an.Calculate(Parallel());
            Assert.AreEqual(7.5, r.RTotal, Eps); Assert.AreEqual(0.8, r.ITotal, Eps);
            Assert.AreEqual(0.6, r.Resistors[0].Current, Eps); Assert.AreEqual(0.2, r.Resistors[1].Current, Eps);
            Assert.AreEqual(6, r.Readings["V1"], Eps); Assert.AreEqual(0.8, r.Readings["A1"], Eps);
        }
        [Test]
        public void A3_Series_FourResistors()
        {
            CalcResult r = an.Calculate(SeriesN(10, 20, 30, 40));
            Assert.AreEqual(100, r.RTotal, Eps); Assert.AreEqual(0.06, r.ITotal, Eps);
            Assert.AreEqual(2.4, r.Resistors[3].Voltage, Eps);
        }
        [Test]
        public void A3_Parallel_ThreeResistors()
        {
            CalcResult r = an.Calculate(ParallelN(10, 20, 30));
            Assert.AreEqual(5.4545454545, r.RTotal, 1e-6); Assert.AreEqual(1.1, r.ITotal, 1e-9);
        }
        [Test]
        public void A3_OpenKey_Series_NoCurrent_VoltmeterOnKey()
        {
            Circuit c = new Circuit().Add(new Source("S1", 6)).Add(new Switch("K1", false)).Add(new Ammeter("A1"))
                .Add(new Resistor("R1", 10)).Add(new Resistor("R2", 20)).Add(new Voltmeter("V1"))
                .Connect("S1.1", "K1.0").Connect("K1.1", "A1.0").Connect("A1.1", "R1.0").Connect("R1.1", "R2.0")
                .Connect("R2.1", "S1.0").Connect("V1.0", "K1.0").Connect("V1.1", "K1.1");
            CalcResult r = an.Calculate(c);
            Assert.AreEqual(0, r.ITotal, Eps); Assert.AreEqual(6, r.Readings["V1"], Eps); Assert.AreEqual(0, r.Readings["A1"], Eps);
        }
        [Test]
        public void A3_OpenKey_InParallelBranch()
        {
            Circuit c = new Circuit().Add(new Source("S1", 6)).Add(new Resistor("R1", 10)).Add(new Resistor("R2", 20)).Add(new Switch("K1", false))
                .Connect("S1.1", "R1.0").Connect("S1.1", "R2.0").Connect("R1.1", "S1.0").Connect("R2.1", "K1.0").Connect("K1.1", "S1.0");
            CalcResult r = an.Calculate(c);
            Assert.AreEqual(10, r.RTotal, Eps); Assert.AreEqual(0.6, r.ITotal, Eps);
            Assert.AreEqual(0, r.Resistors[1].Current, Eps); Assert.AreEqual(0.6, r.Resistors[0].Current, Eps);
        }
        [Test]
        public void A3_Mixed_IsRejected()
        {
            Circuit c = Simple(10, 20, 30).Connect("S1.1", "R1.0").Connect("R1.1", "R2.0").Connect("R1.1", "R3.0")
                .Connect("R2.1", "S1.0").Connect("R3.1", "S1.0");
            Assert.Throws<UnsupportedConnectionException>(() => an.Calculate(c));
        }
        [Test]
        public void A3_InvalidCircuit_IsRejected()
        {
            Assert.Throws<System.ArgumentException>(() => an.Calculate(Simple(10).Connect("S1.1", "R1.0")));
        }
        [Test]
        public void A3_Formulas_WithSubstitution()
        {
            CalcResult r = an.Calculate(Series());
            Assert.AreEqual("R = R₁ + R₂ = 10 + 20 = 30 Ом", r.Formulas[0]);
            Assert.AreEqual("I = U / R = 6 / 30 = 0,2 А", r.Formulas[1]);
            Assert.AreEqual("U₁ = I · R₁ = 0,2 · 10 = 2 В", r.Formulas[2]);
        }
        [Test]
        public void Fmt_KeepsIntegerPart()
        {
            Assert.AreEqual("12365", Fmt.Num(12365)); Assert.AreEqual("0,000485", Fmt.Num(0.000485));
            Assert.AreEqual("5,45", Fmt.Num(5.4545454)); Assert.AreEqual("0", Fmt.Num(0)); Assert.AreEqual("7,5", Fmt.Num(7.5));
        }
    }
}
