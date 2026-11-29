using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace NaturalGasPipeline.Dashboard;

public abstract class LocalizedComponent : ComponentBase
{
    [CascadingParameter] public bool Russian { get; set; }

    protected string T(string text) => Russian ? RussianText.Translate(text) : text;
    protected string Diagnostic(string text) => Russian ? RussianDiagnostics.Translate(text) : text;

    protected string T(string text, params object?[] args) =>
        string.Format(CultureInfo.InvariantCulture, T(text), args);
}
