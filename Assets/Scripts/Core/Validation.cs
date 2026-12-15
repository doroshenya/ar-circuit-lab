using System;
using System.Collections.Generic;

namespace ArCircuitLab.Core
{
    public enum ValidationCode
    {
        SOURCE_COUNT, NO_RESISTOR, UNKNOWN_ELEMENT_TYPE, DUPLICATE_ID, INVALID_VALUE, UNKNOWN_TERMINAL,
        UNCONNECTED_TERMINAL, SHORT_CIRCUIT, ELEMENT_SHORTED, AMMETER_IN_PARALLEL, VOLTMETER_IN_SERIES, OPEN_CIRCUIT
    }

    public sealed class ValidationError
    {
        public readonly ValidationCode Code;
        public readonly string Message;
        public readonly string ElementId;   // может быть null
        public ValidationError(ValidationCode code, string message, string elementId)
        { Code = code; Message = message; ElementId = elementId; }
    }

    /// <summary>Одна проверка правильности сборки (алгоритм А1). Новая проверка — новый класс.</summary>
    public interface IAssemblyRule
    {
        void Check(Circuit c, List<ValidationError> errors);
    }

    public sealed class SourceCountRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            if (c.Of<Source>().Count != 1)
                errors.Add(new ValidationError(ValidationCode.SOURCE_COUNT, "В цепи должен быть ровно один источник тока", null));
        }
    }

    public sealed class NoResistorRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            if (c.Of<Resistor>().Count == 0)
                errors.Add(new ValidationError(ValidationCode.NO_RESISTOR, "В цепи нет резисторов", null));
        }
    }

    public sealed class DuplicateIdRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (Element e in c.Elements)
                if (!ids.Add(e.Id))
                    errors.Add(new ValidationError(ValidationCode.DUPLICATE_ID, "Повторяющийся идентификатор элемента: " + e.Id, e.Id));
        }
    }

    public sealed class InvalidValueRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            foreach (Element e in c.Elements)
            {
                double v;
                if (e is Source) v = ((Source)e).Voltage;
                else if (e is Resistor) v = ((Resistor)e).Ohms;
                else continue;
                if (!(v > 0 && !double.IsInfinity(v)))
                    errors.Add(new ValidationError(ValidationCode.INVALID_VALUE,
                        "Значение элемента " + e.Id + " должно быть положительным числом", e.Id));
            }
        }
    }

    public sealed class UnknownTerminalRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            HashSet<string> existing = new HashSet<string>(c.TerminalKeys());
            HashSet<string> reported = new HashSet<string>();
            foreach (Wire w in c.Wires)
                foreach (Terminal t in new[] { w.A, w.B })
                    if (!existing.Contains(t.Key) && reported.Add(t.Key))
                        errors.Add(new ValidationError(ValidationCode.UNKNOWN_TERMINAL,
                            "Провод ведёт к несуществующей клемме: " + t.Key, t.ElementId));
        }
    }

    public sealed class UnconnectedTerminalRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            HashSet<string> used = new HashSet<string>();
            foreach (Wire w in c.Wires) { used.Add(w.A.Key); used.Add(w.B.Key); }
            foreach (Element e in c.Elements)
                foreach (Terminal t in new[] { e.T0, e.T1 })
                    if (!used.Contains(t.Key))
                        errors.Add(new ValidationError(ValidationCode.UNCONNECTED_TERMINAL,
                            "Клемма " + t.Key + " не подключена", e.Id));
        }
    }

    public sealed class ShortCircuitRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            NodeMap zeroR = NodeBuilder.Build(c, Contractions.IdealWires);
            Source s = c.FindSource();
            if (zeroR.Same(s.T0, s.T1))
                errors.Add(new ValidationError(ValidationCode.SHORT_CIRCUIT,
                    "Короткое замыкание: клеммы источника соединены без резистора", s.Id));
        }
    }

    public sealed class ElementShortedRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            if (errors.Count > 0) return;   // при коротком замыкании источника следствие не дублируется
            NodeMap byKeys = NodeBuilder.Build(c, Contractions.SwitchesOnly);
            foreach (Resistor r in c.Of<Resistor>())
                if (byKeys.Same(r.T0, r.T1))
                    errors.Add(new ValidationError(ValidationCode.ELEMENT_SHORTED,
                        "Резистор " + r.Id + " закорочен: его клеммы соединены проводом или ключом", r.Id));
        }
    }

    public sealed class AmmeterInParallelRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            NodeMap wires = NodeBuilder.Build(c, Contractions.None);
            foreach (Ammeter a in c.Of<Ammeter>())
            {
                int a0 = wires.Of(a.T0), a1 = wires.Of(a.T1);
                foreach (Element x in c.Elements)
                {
                    if (x == a || !(x is Resistor || x is Source)) continue;
                    if (wires.Spans(x, a0, a1))
                    {
                        errors.Add(new ValidationError(ValidationCode.AMMETER_IN_PARALLEL,
                            "Амперметр " + a.Id + " включён параллельно элементу " + x.Id + "; его нужно включать последовательно", a.Id));
                        break;
                    }
                }
            }
        }
    }

    public sealed class ClosedLoopRule : IAssemblyRule
    {
        public void Check(Circuit c, List<ValidationError> errors)
        {
            NodeMap wires = NodeBuilder.Build(c, Contractions.None);
            if (NodeBuilder.LoopClosed(c, wires)) return;
            bool flagged = false;
            foreach (Voltmeter v in c.Of<Voltmeter>())
            {
                if (NodeBuilder.LoopClosed(c, wires.Merged(v.Id)))
                {
                    errors.Add(new ValidationError(ValidationCode.VOLTMETER_IN_SERIES,
                        "Вольтметр " + v.Id + " включён последовательно; его нужно включать параллельно участку цепи", v.Id));
                    flagged = true;
                }
            }
            if (!flagged) errors.Add(new ValidationError(ValidationCode.OPEN_CIRCUIT, "Цепь не замкнута", null));
        }
    }

    /// <summary>Запускает правила по этапам; этап, давший ошибки, завершает проверку.</summary>
    public sealed class CircuitValidator
    {
        private readonly List<List<IAssemblyRule>> stages;

        public CircuitValidator(List<List<IAssemblyRule>> stages)
        {
            this.stages = new List<List<IAssemblyRule>>();
            foreach (List<IAssemblyRule> s in stages) this.stages.Add(new List<IAssemblyRule>(s));   // защитная копия
        }

        public static CircuitValidator Default()
        {
            List<List<IAssemblyRule>> st = new List<List<IAssemblyRule>>();
            st.Add(new List<IAssemblyRule> { new SourceCountRule() });
            st.Add(new List<IAssemblyRule> { new NoResistorRule(), new DuplicateIdRule(), new InvalidValueRule(),
                                             new UnknownTerminalRule(), new UnconnectedTerminalRule() });
            st.Add(new List<IAssemblyRule> { new ShortCircuitRule(), new ElementShortedRule(),
                                             new AmmeterInParallelRule(), new ClosedLoopRule() });
            return new CircuitValidator(st);
        }

        public List<ValidationError> Validate(Circuit c)
        {
            List<ValidationError> errors = new List<ValidationError>();
            foreach (List<IAssemblyRule> stage in stages)
            {
                foreach (IAssemblyRule rule in stage) rule.Check(c, errors);
                if (errors.Count > 0) return errors;
            }
            return errors;
        }
    }
}
