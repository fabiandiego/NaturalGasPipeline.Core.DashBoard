using System.Text.RegularExpressions;

namespace NaturalGasPipeline.Dashboard;

internal static class RussianDiagnostics
{
    private static readonly Regex CompositionComponent = new(@"(^|; )([a-zA-Z0-9+]+)(?= [\d.,]+ % [<>] )");

    private static readonly (Regex Pattern, string Russian)[] Patterns =
    {
        (new(@"^No physical outlet pressure: the requested mass flow (.+) kg/s exceeds the capacity of the segment for P1 = (.+) Pa\.$"),
            "Расход $1 кг/с превышает пропускную способность участка при P1 = $2 Па. Физически допустимое давление на выходе недостижимо."),
        (new(@"^Friction model (.+) is used outside its validated range \(Re = (.+), ε/D = (.+)\)\.$"),
            "Модель трения $1 применяется вне проверенного диапазона (Re = $2, ε/D = $3)."),
        (new(@"^Compressibility model (.+) is used outside its validated range at (.+) = (.+) kPa, T = (.+) K\.$"),
            "Модель сжимаемости $1 применяется вне проверенного диапазона при $2 = $3 кПа и T = $4 К."),
        (new(@"^Reynolds number (.+) is below 4000: flow is not fully turbulent, unusual for a transmission line\.$"),
            "Число Рейнольдса $1 ниже 4000. Поток не является полностью турбулентным, что нетипично для магистрального газопровода."),
        (new(@"^Maximum velocity (.+) m/s exceeds the API RP 14E erosional velocity (.+) m/s \(C = 100, continuous service\)\.$"),
            "Максимальная скорость $1 м/с превышает предел $2 м/с по API RP 14E (C = 100, непрерывная эксплуатация)."),
        (new(@"^Pressure drop is (.+) % of the inlet pressure: properties evaluated at P_avg are a coarse approximation; consider splitting the segment\.$"),
            "Потеря давления составляет $1 % от входного давления. Свойства при P_avg дают грубую оценку. Попробуйте разделить участок."),
        (new(@"^AGA8 DETAIL: mole fractions add up to (.+), not 1\.$"),
            "AGA8 DETAIL: сумма молярных долей равна $1. Требуется сумма 1."),
        (new(@"^(.+) is outside its validated range at ([-\d.,]+) MPa, ([-\d.,]+) °C\.$"),
            "$1: состояние при $2 МПа и $3 °C вне проверенного диапазона."),
        (new(@"^Velocity ([-\d.,]+) m/s exceeds the API RP 14E erosional velocity ([-\d.,]+) m/s \(C = 100\)\.$"),
            "Скорость $1 м/с превышает предельную скорость по API RP 14E ($2 м/с, C = 100)."),
        (new(@"^Chainage must increase strictly \(points (\d+) → (\d+)\)\.(.*)$"),
            "Расстояние от начала трассы должно строго возрастать (точки $1 → $2).$3"),
        (new(@"^D/t = ([-\d.,]+) < ([-\d.,]+): thin-wall \(Barlow\) formula outside its intended range\.$"),
            "D/t = $1 < $2: отношение вне диапазона применимости формулы Барлоу."),
        (new(@"^Delivery ([-\d.,]+) MPa is below the target\.$"),
            "Давление на выходе $1 МПа ниже заданного."),
        (new(@"^Operating ([-\d.,]+) MPa\(g\) exceeds the design pressure ([-\d.,]+) MPa\(g\)\.$"),
            "Рабочее давление $1 МПа (изб.) превышает расчётное $2 МПа (изб.)."),
        (new(@"^Isothermal \((.+)\) · Z (.+)$"),
            "Изотермический расчёт ($1) · Z $2"),
        (new(@"^Equal pressure ratio, (\d+) station\(s\)$"),
            "Равные степени сжатия, число станций: $1"),
        (new(@"^No compression needed: the gas arrives at ([-\d.,]+) MPa, ([-\d.,]+) kPa above the delivery pressure\.$"),
            "Сжатие не требуется: давление на выходе $1 МПа, на $2 кПа выше заданного."),
        (new(@"^The inlet pressure at A \(([-\d.,]+) MPa\) is below the station discharge pressure: the first section is shorter than the others for the same ratio\.$"),
            "Давление на входе A ($1 МПа) ниже давления нагнетания станции, поэтому при той же степени сжатия первый участок короче остальных."),
        (new(@"^(.+): pressure ([-\d.,]+) MPa\(a\) at km ([-\d.,]+) exceeds the MAOP ([-\d.,]+) MPa\(a\)\.$"),
            "$1: давление $2 МПа (абс.) на отметке $3 км превышает MAOP $4 МПа (абс.)."),
        (new(@"^(.+): gas velocity ([-\d.,]+) m/s at km ([-\d.,]+) exceeds the limit ([-\d.,]+) m/s\.$"),
            "$1: скорость газа $2 м/с на отметке $3 км превышает предел $4 м/с."),
        (new(@"^(.+): gas velocity at km ([-\d.,]+) is ([-\d.,]+) × the API RP 14E erosional velocity \(C = ([-\d.,]+)\)\.$"),
            "$1: скорость газа на отметке $2 км превышает в $3 раза предел по API RP 14E (C = $4).")
    };

    private static readonly (string English, string Russian)[] Prefixes =
    {
        ("Station-count comparison not available: ", "Сравнение вариантов по числу станций недоступно: "),
        ("Sizing (General Flow): ", "Подбор диаметра (общее уравнение расхода): "),
        ("Sutton pseudo-criticals: ", "Псевдокритические параметры по Саттону: "),
        ("Viscosity (Lee-Gonzalez-Eakin): ", "Вязкость (Ли — Гонсалес — Икин): "),
        ("Composition is outside the AGA8-DC92 normal range (the stated ≈0.1 % uncertainty in Z does not apply): ",
            "Состав смеси вне нормального диапазона AGA8-DC92. Указанная неопределённость Z (≈0,1 %) неприменима: ")
    };

    public static string Translate(string text)
    {
        foreach (var (english, russian) in Prefixes)
        {
            if (text.StartsWith(english, StringComparison.Ordinal))
                return russian + Translate(text[english.Length..]);
        }

        foreach (var (pattern, russian) in Patterns)
        {
            Match match = pattern.Match(text);
            if (match.Success)
                return match.Result(russian);
        }

        // .NET appends parameter/value details to several engine exceptions.
        int details = text.IndexOf(" (Parameter '", StringComparison.Ordinal);
        if (details >= 0)
            return Translate(text[..details]) + text[details..]
                .Replace(" (Parameter '", " (параметр '", StringComparison.Ordinal)
                .Replace("Actual value was ", "Фактическое значение: ", StringComparison.Ordinal);

        return CompositionComponent.Replace(RussianText.Translate(text),
            match => match.Groups[1].Value + RussianText.Translate(match.Groups[2].Value));
    }
}
