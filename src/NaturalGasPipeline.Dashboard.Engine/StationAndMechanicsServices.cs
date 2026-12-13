using NaturalGasPipeline.Compression;
using NaturalGasPipeline.Core.Flow;
using NaturalGasPipeline.Mechanics;
using NaturalGasPipeline.Thermodynamics;
using UnitsNet;

namespace NaturalGasPipeline.Dashboard.Engine;

public sealed record StageRow(
    int Stage, double SuctionMPa, double SuctionC, double DischargeMPa, double DischargeC,
    double Ratio, double SuctionZ, double DischargeZ, double HeadKJkg, double GasPowerMW, double ShaftPowerMW);

public sealed record CompressorAnalysis
{
    public required string ZModel { get; init; }
    public required double MassFlowKgS { get; init; }
    public required double OverallRatio { get; init; }
    public required double DischargeC { get; init; }
    public required double GasPowerMW { get; init; }
    public required double ShaftPowerMW { get; init; }
    public double? DriverInputMW { get; init; }
    public double? FuelMassFlowKgS { get; init; }
    public FuelRecoveryDuty? Recovery { get; init; }
    public required double? IntercoolerC { get; init; }
    public required IReadOnlyList<StageRow> Stages { get; init; }
}

/// <summary>Question 4 of the engine: what each station is like and how much power it needs.</summary>
public static class CompressorService
{
    /// <summary>
    /// Steady station duty. Absolute pressures in MPa, temperatures in °C, standard
    /// flow in million m³/day. Driver efficiency is a fraction at the specified
    /// load. Turbine efficiency and fuel energy (MJ/kg) use the LHV basis.
    /// Fuel demand (kg/s) is reported separately from the compressed stream.
    /// Optional turbine fuel expansion assumes dry, single-phase fuel with the
    /// pipeline composition. Fuel and exhaust temperatures use K, heat rates W.
    /// </summary>
    public static CompressorAnalysis Analyze(GasDefinition gas, CompressorInput input)
    {
        CompressorDriver? driver = input.Drive switch
        {
            StationDrive.ShaftOnly => null,
            StationDrive.ElectricMotor => CompressorDriver.Electric(
                input.MotorEfficiency ?? throw new ArgumentException("Enter the motor efficiency.")),
            StationDrive.GasTurbine => CompressorDriver.GasTurbine(
                input.TurbineEfficiencyLhv ?? throw new ArgumentException("Enter the turbine efficiency on an LHV basis."),
                (input.FuelLhvMJPerKg ?? throw new ArgumentException("Enter the fuel LHV in MJ/kg.")) * 1e6),
            _ => throw new ArgumentOutOfRangeException(nameof(input.Drive))
        };
        GasMixture mixture = gas.ToMixture();
        MolarMass m = mixture.CalculateMolarMass();
        ICompressibilityModel z = CompressibilityModelFactory.Create(input.ZModel, mixture);
        StandardFlowConditions std = input.Standard.Build(z);
        MassFlow flow = FlowRateConverter.ConvertStandardVolumeToMass(SegmentService.StandardFlow(input.FlowMMm3PerDay, std), m);

        var stage = new CompressorStage(m, z, input.HeatCapacityRatio, input.Basis, input.Efficiency, input.MechanicalEfficiency);
        Temperature? cooler = input.IntercoolerOutletC is double c ? Temperature.FromDegreesCelsius(c) : (Temperature?)null;
        var station = new CompressorStation("CS", stage, Math.Max(1, input.Stages), cooler);

        CompressorStationResult r = station.Compress(
            Pressure.FromMegapascals(input.SuctionPressureMPa),
            Temperature.FromDegreesCelsius(input.SuctionTemperatureC),
            Pressure.FromMegapascals(input.DischargePressureMPa),
            flow);

        FuelRecoveryDuty? recovery = input.Drive == StationDrive.GasTurbine && input.Recovery.Enabled
            ? driver!.EvaluateRecovery(r.ShaftPower, mixture, RecoverySettings(input.Recovery))
            : null;
        DriverDuty? duty = recovery?.Driver ?? driver?.Evaluate(r.ShaftPower);
        return new CompressorAnalysis
        {
            ZModel = EngineCatalog.ModelName(z, input.ZModel),
            MassFlowKgS = flow.KilogramsPerSecond,
            OverallRatio = r.PressureRatio,
            DischargeC = r.DischargeTemperature.DegreesCelsius,
            GasPowerMW = (double)r.GasPower.Megawatts,
            ShaftPowerMW = (double)r.ShaftPower.Megawatts,
            DriverInputMW = duty is null ? null : (double)duty.InputPower.Megawatts,
            FuelMassFlowKgS = duty?.FuelMassFlow.KilogramsPerSecond,
            Recovery = recovery,
            IntercoolerC = input.IntercoolerOutletC,
            Stages = r.Stages.Select((s, i) => new StageRow(
                i + 1,
                s.SuctionPressure.Megapascals, s.SuctionTemperature.DegreesCelsius,
                s.DischargePressure.Megapascals, s.DischargeTemperature.DegreesCelsius,
                s.PressureRatio, s.SuctionCompressibilityFactor, s.DischargeCompressibilityFactor,
                s.Head.KilojoulesPerKilogram, (double)s.GasPower.Megawatts, (double)s.ShaftPower.Megawatts)).ToList()
        };
    }

    /// <summary>
    /// Convert absolute MPa and fuel pressure loss (kPa) to Pa. With a finite
    /// exchanger, outlet pressure specifies minimum turbine delivery. Pass K,
    /// efficiency fractions, W/K, W/(m²·K) and m² unchanged.
    /// </summary>
    private static FuelRecoverySettings RecoverySettings(FuelRecoveryInput input)
    {
        static double Required(double? value) =>
            value ?? throw new ArgumentException("Fill in all fuel expansion and reheat fields.");

        return new FuelRecoverySettings(
            Pressure.FromMegapascals(Required(input.InletPressureMPa)).Pascals,
            Pressure.FromMegapascals(Required(input.OutletPressureMPa)).Pascals,
            Required(input.InletTemperatureK),
            Required(input.IsentropicEfficiency),
            Required(input.MechanicalEfficiency),
            Required(input.TargetTemperatureK),
            Required(input.ExhaustTemperatureK),
            Required(input.MinimumStackTemperatureK),
            Required(input.ExhaustCapacityRateWPerK))
        {
            Exchanger = input.UseExchanger
                ? new FuelExchanger(Required(input.OverallCoefficientWPerM2K),
                    Required(input.InstalledAreaM2), Pressure.FromKilopascals(Required(input.FuelPressureDropKPa)).Pascals)
                : null
        };
    }
}

public sealed record MechanicsAnalysis
{
    public required string Grade { get; init; }
    public required double SmysMPa { get; init; }
    public required double DesignFactor { get; init; }
    public required double JointFactor { get; init; }
    public required double TemperatureFactor { get; init; }
    public required double AllowableHoopMPa { get; init; }
    public required double DesignPressureGaugeMPa { get; init; }
    public required double DesignPressureAbsoluteMPa { get; init; }
    public required double OperatingGaugeMPa { get; init; }
    public required double HoopStressMPa { get; init; }
    public required double FractionOfSmys { get; init; }
    public required double DiameterToThickness { get; init; }
    public required bool WithinDesignPressure { get; init; }
    public required double RequiredWallMm { get; init; }
    public required IReadOnlyList<string> Warnings { get; init; }
}

/// <summary>Wall thickness and design pressure (ASME B31.8 / 49 CFR 192 form). The engine marks this module as pending review.</summary>
public static class MechanicsService
{
    public static MechanicsAnalysis Analyze(MechanicsInput input)
    {
        LinePipeGrade grade = EngineCatalog.PipeGrades.FirstOrDefault(g => g.Name == input.GradeName)
                              ?? throw new ArgumentException($"Unknown grade '{input.GradeName}'.");
        PipeDesignBasis basis = PipeDesignBasis.FromCode(
            grade, input.LocationClass, input.Joint, Temperature.FromDegreesCelsius(input.DesignTemperatureC));

        var od = Length.FromMillimeters(input.OutsideDiameterMm);
        var wall = Length.FromMillimeters(input.WallThicknessMm);
        var atm = Pressure.FromKilopascals(input.AtmosphericKPa);
        var operating = Pressure.FromMegapascals(input.OperatingPressureMPa);

        PipeDesignCheck check = SteelPipeDesign.Check(od, wall, basis, operating, atm);
        Length required = SteelPipeDesign.RequiredWallThickness(od, SteelPipeDesign.ToGauge(operating, atm), basis);

        return new MechanicsAnalysis
        {
            Grade = grade.Name,
            SmysMPa = basis.Smys.Megapascals,
            DesignFactor = basis.DesignFactor,
            JointFactor = basis.JointFactor,
            TemperatureFactor = basis.TemperatureFactor,
            AllowableHoopMPa = basis.AllowableHoopStress.Megapascals,
            DesignPressureGaugeMPa = check.DesignPressureGauge.Megapascals,
            DesignPressureAbsoluteMPa = check.DesignPressureAbsolute.Megapascals,
            OperatingGaugeMPa = check.OperatingPressureGauge.Megapascals,
            HoopStressMPa = check.OperatingHoopStress.Megapascals,
            FractionOfSmys = check.FractionOfSmys,
            DiameterToThickness = check.DiameterToThickness,
            WithinDesignPressure = check.WithinDesignPressure,
            RequiredWallMm = required.Millimeters,
            Warnings = check.Warnings
        };
    }
}
