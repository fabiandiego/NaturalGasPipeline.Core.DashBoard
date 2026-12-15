using System.Globalization;
using System.Reflection;
using NaturalGasPipeline.Compression;
using NaturalGasPipeline.Thermodynamics;

namespace NaturalGasPipeline.Dashboard.Engine;

/// <summary>Q4 preliminary machinery design. All sizing, ranking and constraints belong to Core.</summary>
public static class MachineryDesignService
{
    /// <summary>Local F5 compressor ports, absolute Pa, K and delivered kg/s. Fuel branches before process losses.</summary>
    public static DesignRequest ReferenceRequest()
    {
        var p = ConnectedStationService.Run().Process;
        return new DesignRequest(p.MassFlow.KilogramsPerSecond, p.Nodes[5].Pressure.Pascals,
            p.Nodes[5].Temperature.Kelvins, p.Nodes[6].Pressure.Pascals)
        {
            FuelSupplyPa = p.InletPressure.Pascals,
            FuelSupplyK = p.Nodes[0].Temperature.Kelvins
        };
    }

    /// <summary>Convert optional radial wheel and direct generator limits from rpm and mm to rev/s
    /// and m. Clearance divided by inlet blade height is a fraction. Blank limits remain unset.</summary>
    public static DriveCriteria WithExpanderLimits(DriveCriteria drive, double? maxWheelRpm,
        double? maxGeneratorRpm, double? minWheelMm, double? minBladeMm, double? clearanceMm,
        double? maxClearanceRatio) => drive with
    {
        MaxWheelRevS = maxWheelRpm / 60,
        MaxGeneratorRevS = maxGeneratorRpm / 60,
        MinWheelM = minWheelMm / 1000,
        MinBladeM = minBladeMm / 1000,
        ClearanceM = clearanceMm / 1000,
        MaxClearanceRatio = maxClearanceRatio
    };

    /// <summary>F5 duty in SI and dry R1 composition. No vendor data.</summary>
    public static DesignReport Run() => EquipmentDesign.Calculate(FuelStudyService.ReferenceGas(), ReferenceRequest());

    /// <summary>Recalculate the same design at ±2 percentage points of polytropic efficiency, within (0,1].</summary>
    public static IEnumerable<DesignReport> Sensitivity(GasMixture gas, DesignRequest request)
    {
        foreach (var delta in new[] { -.02, 0, .02 })
        {
            var eta = request.PolytropicEfficiency + delta;
            if (eta > 0 && eta <= 1)
                yield return EquipmentDesign.Calculate(gas, request with { PolytropicEfficiency = eta });
        }
    }

    /// <summary>Invariant long-format datasheets. Rejected options carry diagnostics only.</summary>
    public static string Export(DesignReport report)
    {
        var rows = new List<string> { "sheet,kind,parameter,value,unit,note" };
        static string Quote(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
        void Add(string sheet, string kind, string label, double? value, string unit, string note = "")
        {
            var number = value is double d && double.IsFinite(d) ? d.ToString("R", CultureInfo.InvariantCulture) : "";
            rows.Add($"{Quote(sheet)},{Quote(kind)},{Quote(label)},{number},{Quote(unit)},{Quote(note)}");
        }
        var r = report.Request;
        var version = typeof(EquipmentDesign).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        Add("Core", "Version", "EquipmentDesign", null, "", version ?? "unknown");
        Add("Duty", "Required", "Mass flow", r.MassKgS, "kg/s");
        Add("Duty", "Required", "Suction pressure", r.InletPa, "Pa(a)");
        Add("Duty", "Required", "Suction temperature", r.InletK, "K");
        Add("Duty", "Required", "Discharge pressure", r.OutletPa, "Pa(a)");
        Add("Duty", "Assumed", "Polytropic efficiency", r.PolytropicEfficiency, "1");
        Add("Duty", "Assumed", "Mechanical efficiency", r.MechanicalEfficiency, "1");
        Add("Duty", "Assumed", "Flow coefficient", r.FlowCoefficient, "1");
        Add("Duty", "Assumed", "Work coefficient", r.WorkCoefficient, "1");
        Add("Duty", "Assumed", "Stage distribution", null, "", r.Distribution.ToString());
        Add("Duty", "Assumed", "Separator K", r.Auxiliaries.SeparatorKMS, "m/s");
        Add("Duty", "Assumed", "Liquid density", r.Auxiliaries.LiquidDensityKgM3, "kg/m³");
        Add("Duty", "Assumed", "Filter face velocity", r.Auxiliaries.FilterFaceMS, "m/s");
        Add("Duty", "Assumed", "Cartridge area", r.Auxiliaries.CartridgeAreaM2, "m²");
        Add("Duty", "Assumed", "Valve loss", r.Auxiliaries.ValveDropPa, "Pa");
        Add("Duty", "Assumed", "xT", r.Auxiliaries.ValveXT, "1");
        Add("Duty", "Assumed", "Hub / eye", r.Geometry.HubEyeRatio, "1");
        Add("Duty", "Assumed", "Diffuser ratio", r.Geometry.DiffuserRatio, "1");
        Add("Duty", "Limit", "Disk stress", r.Geometry.DiskStressLimitPa, "Pa");
        if (r.Geometry.Losses is { } losses)
        {
            Add("Losses", "Calibrated", "Incidence", losses.Incidence, "1");
            Add("Losses", "Calibrated", "Passage", losses.Passage, "1");
            Add("Losses", "Calibrated", "Diffusion", losses.Diffusion, "1");
            Add("Losses", "Calibrated", "Collector", losses.Collector, "1");
        }
        Add("Duty", "Limit", "Maximum stages", r.MaxStages, "1");
        Add("Duty", "Limit", "Fixed stages", r.FixedStages, "1");
        Add("Duty", "Limit", "Minimum speed", r.MinRpm, "rpm");
        Add("Duty", "Limit", "Maximum speed", r.MaxRpm, "rpm");
        Add("Duty", "Limit", "Maximum tip speed", r.MaxTipMS, "m/s");
        Add("Duty", "Limit", "Maximum Mach", r.MaxMach, "1");
        Add("Duty", "Limit", "Maximum discharge temperature", r.MaxOutletK, "K");
        Add("Duty", "Limit", "Minimum diameter", r.MinDiameterM, "m");
        Add("Duty", "Limit", "Maximum diameter", r.MaxDiameterM, "m");
        Add("Duty", "Limit", "Allowable shear", r.AllowableShearPa, "Pa");
        Add("Duty", "Assumed", "Driver margin", r.DriverMargin, "1");
        Add("Duty", "Required", "Ambient", r.AmbientK, "K");
        Add("Duty", "Required", "Cooler target", r.CoolerTargetK, "K");
        Add("Duty", "Required", "Intercooling", r.IntercoolK, "K");
        Add("Duty", "Required", "Fuel supply", r.FuelSupplyPa ?? r.InletPa, "Pa(a)");
        Add("Duty", "Required", "Fuel supply", r.FuelSupplyK ?? r.InletK, "K");
        Add("Duty", "Required", "Fuel delivery", r.FuelDeliveryPa, "Pa(a)");
        Add("Duty", "Required", "Fuel target", r.FuelTargetK, "K");
        Add("Duty", "Assumed", "Fuel surface", r.FuelAreaM2, "m²");
        Add("Duty", "Assumed", "Fuel loss", r.FuelLossPa, "Pa");
        Add("Duty", "Assumed", "Exhaust backpressure increment", r.BackPressurePa, "Pa");
        var d = r.Drive;
        if (d.MaxWheelRevS != null) Add("Duty", "Limit", "Maximum wheel speed", d.MaxWheelRevS, "rev/s");
        if (d.MaxGeneratorRevS != null) Add("Duty", "Limit", "Maximum direct generator speed", d.MaxGeneratorRevS, "rev/s");
        if (d.MinWheelM != null) Add("Duty", "Limit", "Minimum wheel diameter", d.MinWheelM, "m");
        if (d.MinBladeM != null) Add("Duty", "Limit", "Minimum blade height", d.MinBladeM, "m");
        if (d.ClearanceM != null) Add("Duty", "Assumed", "Clearance", d.ClearanceM, "m");
        if (d.MaxClearanceRatio != null) Add("Duty", "Limit", "Maximum clearance / blade height", d.MaxClearanceRatio, "1");
        if (d.MinRadialRatio != null) Add("Duty", "Limit", "Minimum radial velocity / inlet tip speed", d.MinRadialRatio, "1");
        if (d.MinExitTipRatio != null) Add("Duty", "Limit", "Minimum exit tip / inlet diameter", d.MinExitTipRatio, "1");
        foreach (var warning in report.Warnings) Add("Design", "Warning", "", null, "", warning);
        foreach (var option in report.Candidates)
        {
            string key = $"N={option.StageCount}";
            if (option.Rejection is { } reason)
            {
                Add(key, "Rejected", "", null, "", reason);
                continue;
            }

            var kind = option == report.Selected ? "Selected" : "Alternative";
            Add(key, kind, "Speed", option.Rpm, "rpm");
            Add(key, kind, "Shaft power", option.ShaftW, "W");
            Add(key, kind, "Driver rating", option.RatingW, "W");
            Add(key, kind, "Torque", option.TorqueNm, "N·m");
            Add(key, kind, "Head", option.HeadJPerKg, "J/kg");
            Add(key, kind, "Discharge", option.OutletK, "K");
            foreach (var stage in option.Stages)
            {
                var stageKey = $"{key} / {stage.Number}";
                Add(stageKey, kind, "Inlet", stage.InletPa, "Pa(a)");
                Add(stageKey, kind, "Outlet", stage.OutletPa, "Pa(a)");
                Add(stageKey, kind, "Inlet", stage.InletK, "K");
                Add(stageKey, kind, "Outlet", stage.OutletK, "K");
                Add(stageKey, kind, "Inlet volume flow", stage.FlowM3S, "m³/s");
                Add(stageKey, kind, "Polytropic head", stage.HeadJPerKg, "J/kg");
                Add(stageKey, kind, "Gas work", stage.WorkJPerKg, "J/kg");
                Add(stageKey, kind, "Impeller diameter", stage.DiameterM, "m");
                Add(stageKey, kind, "Tip speed", stage.TipMS, "m/s");
                Add(stageKey, kind, "Mach", stage.Mach, "1");
            }
        }
        foreach (var sheet in report.Sheets)
        {
            Add(sheet.Name, "Note", "", null, "", sheet.Note);
            foreach (var item in sheet.Values) Add(sheet.Name, item.Kind, item.Label, item.Value, item.Unit);
        }
        return string.Join("\r\n", rows);
    }
}
