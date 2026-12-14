using NaturalGasPipeline.Compression;
using NaturalGasPipeline.Thermodynamics;

namespace NaturalGasPipeline.Dashboard.Engine;

/// <summary>Independent fuel design comparison at fixed compressor shaft demand, all units SI.</summary>
public static class FuelStudyService
{
    /// <summary>R1 composition and the F5 process at 7 MPa absolute, 288.15 K, 75 kg/s. Surface in m².</summary>
    public static FuelComparison Run(double areaM2 = .2) =>
        FuelStudy.Compare(ReferenceGas(), ReferenceSettings() with { AreaM2 = areaM2 });

    /// <summary>Dry mole fractions of the mapped R1 example.</summary>
    public static GasMixture ReferenceGas()
    {
        var definition = new GasDefinition();
        definition.Set(Presets.Cases.Single(c => c.Id == "R1").Composition);
        return definition.ToMixture();
    }

    /// <summary>Use the actual F5 shaft load (W), supply and delivery pressures (Pa absolute) and temperatures (K).</summary>
    public static FuelStudySettings ReferenceSettings() =>
        new((double)ConnectedStationService.Run().Process.CompressorShaftPower.Watts, 7e6, 288.15, 4e6, 320) { AreaM2 = .2 };

    /// <summary>Bracket the selected exhaust loss (Pa) at fixed shaft W, gas, surface m² and delivery state.</summary>
    public static IEnumerable<(double Pa, FuelComparison Study)> Sensitivity(GasMixture gas, FuelStudySettings settings)
    {
        if (settings.FixedEfficiency.HasValue)
            throw new ArgumentException("A fixed efficiency cannot predict a backpressure penalty.");
        foreach (var pa in new[] { 0d, settings.BackPressurePa / 2, settings.BackPressurePa, 2 * settings.BackPressurePa }.Distinct())
            yield return (pa, FuelStudy.Compare(gas, settings with { BackPressurePa = pa }));
    }

    /// <summary>Invariant SI CSV. Rejected designs retain their diagnostics with blank numeric cells.</summary>
    public static string Export(FuelComparison study)
    {
        static string Quote(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
        static string Number(double? x) => x.HasValue && double.IsFinite(x.Value)
            ? x.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture) : "";
        var rows = new List<string>
        {
            "configuration,error,outside_normal_range,LHV_J_kg,fuel_kg_s,air_kg_s,exhaust_kg_s,exhaust_K,stack_K,outlet_Pa,outlet_K,dew_K,preheat_K,expander_shaft_W,electric_W,preheat_W,recovered_W,trim_W,net_input_W,area_m2,preheat_area_m2,min_preheat_K,CO2_kg_s,efficiency,pressure_exergy_loss_W,heat_residual_W,cycle_residual_W,mass_residual_kg_s"
        };
        foreach (var c in study.Cases)
        {
            var values = new double?[]
            {
                study.LhvJPerKg, c.FuelKgS, c.AirKgS, c.ExhaustKgS, c.ExhaustK, c.StackK, c.OutletPa,
                c.OutletK, c.DewPointK, c.PreheatK, c.ExpanderW, c.ElectricW, c.PreheatW, c.RecoveredW,
                c.TrimW, c.NetInputW, c.AreaM2, c.PreheatAreaM2, study.MinimumPreheatK, c.Co2KgS, c.Efficiency, c.ExergyLossW,
                c.HeatResidualW, c.CycleResidualW, c.MassResidualKgS
            };
            rows.Add($"{Quote(c.Name)},{Quote(c.Error ?? "")},{c.OutsideNormalRange}," +
                string.Join(",", values.Select(x => c.Error is null ? Number(x) : "")));
        }
        return string.Join("\r\n", rows);
    }
}
