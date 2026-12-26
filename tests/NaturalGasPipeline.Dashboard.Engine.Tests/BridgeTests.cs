using NaturalGasPipeline.Dashboard.Engine;
using NaturalGasPipeline.Thermodynamics;
using Xunit.Abstractions;

namespace NaturalGasPipeline.Dashboard.Engine.Tests;

/// <summary>
/// The dashboard bridge must give the same answers as the engine's own
/// regression cases. These run against whatever engine version the
/// submodule points to, so an engine update that changes a published
/// result fails the dashboard build before it is deployed.
/// </summary>
public class BridgeTests
{
    private readonly ITestOutputHelper _output;

    public BridgeTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Catalog_DiscoversEngineComponentsAndModels()
    {
        Assert.Contains("Methane", EngineCatalog.ComponentNames);
        Assert.Contains("CarbonDioxide", EngineCatalog.ComponentNames);
        Assert.Contains(CompressibilityModelType.Aga8Detail, EngineCatalog.CompressibilityModels);
        Assert.NotEmpty(EngineCatalog.FrictionModels);
        Assert.NotEmpty(EngineCatalog.PipeGrades);
        Assert.Equal("Soave Redlich Kwong", EngineCatalog.Humanize("SoaveRedlichKwong"));
        Assert.Equal("Class 1 Division 2", EngineCatalog.Humanize("Class1Division2"));

        foreach ((string module, string version) in EngineCatalog.Modules())
        {
            _output.WriteLine($"{module} {version}");
        }

        foreach (var item in EngineCatalog.PendingReviewItems())
        {
            _output.WriteLine($"[{item.Item}] {item.Member}: {item.Reason}");
        }
    }

    // Station counts published for R1–R2 and engine regression values for R3 and S1–S2
    // (engine/tests/NaturalGasPipeline.Network.Tests/RealisticCasesTests.cs).
    [Theory]
    [InlineData("R1", 0)]
    [InlineData("R2", 0)]
    [InlineData("R3", 2)]
    [InlineData("S1", 8)]
    [InlineData("S2", 1)]
    public void Planner_ReproducesEngineExampleCases(string id, int expectedStations)
    {
        Presets.ExampleCase c = Presets.Cases.Single(x => x.Id == id);
        var gas = new GasDefinition();
        var input = new PlannerInput();
        Presets.Apply(c, input, gas);

        PlanAnalysis plan = PlannerService.Analyze(gas, input);

        _output.WriteLine($"{id}: {plan.Method}, N = {plan.Stations.Count}, P = {plan.TotalPowerMW:F2} MW, delivery {plan.DeliveryMPa:F3} MPa, {plan.ElapsedMs} ms");
        Assert.Equal(expectedStations, plan.Stations.Count);
        Assert.True(plan.DeliveryMPa >= c.DeliveryMPa - 1e-6);

        // Profile is continuous in chainage and ends at the route end.
        Assert.Equal(plan.RouteLengthKm, plan.PressureProfile[^1].Km, 6);
        for (int i = 1; i < plan.PressureProfile.Count; i++)
        {
            Assert.True(plan.PressureProfile[i].Km >= plan.PressureProfile[i - 1].Km - 1e-9);
        }
    }

    [Fact]
    public void Gas_AllModelsEvaluateForTypicalGas()
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        GasAnalysis a = GasService.Analyze(gas, 7.0, 15.0, CompressibilityModelType.Aga8Detail, new StandardConditionsInput());

        foreach (ZRow row in a.ZTable)
        {
            _output.WriteLine($"{row.Model,-28} {row.Basis,-28} Z = {row.Z:F5}  dev {row.DeviationFromAga8Percent:F2} %  {row.Error}");
        }

        Assert.InRange(a.Z, 0.80, 0.95);
        Assert.InRange(a.MolarMassGPerMol, 16.0, 20.0);
        Assert.True(a.ViscosityMicroPaS > 5.0);
        Assert.All(a.ZTable.Where(r => r.Error is null), r => Assert.InRange(r.Z!.Value, 0.5, 1.2));
        Assert.NotEmpty(a.ZCurves);
    }

    [Fact]
    public void Gas_Aga8CompositionRangeIsReportedOncePerGas()
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Cases.Single(c => c.Id == "R3").Composition);
        GasAnalysis inside = GasService.Analyze(gas, 7.0, 15.0, CompressibilityModelType.Aga8Detail, new StandardConditionsInput());
        Assert.True(inside.Aga8CompositionInNormalRange);

        // 1 mol % H2S exceeds the AGA8 normal-range limit of 0.02 mol %.
        gas.Set(new[] { ("Methane", 95.0), ("Ethane", 3.0), ("Nitrogen", 1.0), ("HydrogenSulfide", 1.0) });
        GasAnalysis sour = GasService.Analyze(gas, 7.0, 15.0, CompressibilityModelType.Aga8Detail, new StandardConditionsInput());
        _output.WriteLine("AGA8 composition: " + string.Join("; ", sour.Aga8CompositionViolations));
        Assert.False(sour.Aga8CompositionInNormalRange);
        Assert.NotEmpty(sour.Aga8CompositionViolations);
        Assert.Single(sour.Warnings, w => w.Contains("AGA8-DC92 normal range"));
    }

    [Fact]
    public void Segment_SolveModesAreConsistent()
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        var input = new SegmentInput();

        SegmentAnalysis p2 = SegmentService.Analyze(gas, input);
        _output.WriteLine($"P2 = {p2.OutletPressureMPa:F4} MPa, Re = {p2.ReynoldsNumber:E3}, f = {p2.DarcyFrictionFactor:F5}, v1 = {p2.InletVelocityMs:F2} m/s");
        foreach (EquationRow e in p2.Equations)
        {
            _output.WriteLine($"  {e.Equation,-34} P2 = {e.OutletPressureMPa:F4} ({e.DifferencePercent:F2} %) {e.Error}");
        }

        Assert.True(p2.OutletPressureMPa < input.InletPressureMPa);
        Assert.Equal(p2.OutletPressureMPa, p2.Profile[^1].MPa, 2);

        input.Mode = SegmentSolveMode.FlowRate;
        input.OutletPressureMPa = p2.OutletPressureMPa;
        SegmentAnalysis q = SegmentService.Analyze(gas, input);
        Assert.Equal(input.FlowMMm3PerDay, q.FlowMMm3PerDay, 4);

        input.Mode = SegmentSolveMode.InternalDiameter;
        SegmentAnalysis d = SegmentService.Analyze(gas, input);
        _output.WriteLine($"D (General Flow) = {d.InternalDiameterMm:F1} mm for {input.InternalDiameterMm} mm");
        Assert.InRange(d.InternalDiameterMm, 0.97 * input.InternalDiameterMm, 1.03 * input.InternalDiameterMm);
    }

    [Fact]
    public void Compressor_StagesMultiplyToTheOverallRatio()
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        var input = new CompressorInput();
        CompressorAnalysis r = CompressorService.Analyze(gas, input);

        double product = r.Stages.Aggregate(1.0, (acc, s) => acc * s.Ratio);
        _output.WriteLine($"r = {r.OverallRatio:F3}, gas {r.GasPowerMW:F2} MW, shaft {r.ShaftPowerMW:F2} MW, T2 {r.DischargeC:F1} °C");
        Assert.Equal(r.OverallRatio, product, 6);
        Assert.True(r.ShaftPowerMW > r.GasPowerMW);
        Assert.Null(r.DriverInputMW);
        Assert.Null(r.FuelMassFlowKgS);
    }

    [Fact]
    public void Compressor_DriverUsesTotalShaftDutyAndKeepsFuelSeparate()
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        var input = new CompressorInput { Drive = StationDrive.ElectricMotor, MotorEfficiency = 0.96 };
        var electric = CompressorService.Analyze(gas, input);
        Assert.Equal(electric.ShaftPowerMW / 0.96, electric.DriverInputMW!.Value, 9);
        Assert.Equal(0.0, electric.FuelMassFlowKgS!.Value);

        input.Drive = StationDrive.GasTurbine;
        input.TurbineEfficiencyLhv = 0.35;
        input.FuelLhvMJPerKg = 48;
        var turbine = CompressorService.Analyze(gas, input);
        Assert.Equal(electric.MassFlowKgS, turbine.MassFlowKgS);
        Assert.Equal(electric.ShaftPowerMW, turbine.ShaftPowerMW);
        Assert.Equal(turbine.ShaftPowerMW / 0.35, turbine.DriverInputMW!.Value, 9);
        Assert.Equal(turbine.ShaftPowerMW / (0.35 * 48), turbine.FuelMassFlowKgS!.Value, 9);
    }

    [Theory]
    [InlineData(null, 48.0)]
    [InlineData(0.35, null)]
    [InlineData(0.35, 0.0)]
    [InlineData(1.01, 48.0)]
    public void Compressor_RejectsInvalidOrIncompleteTurbineData(double? efficiency, double? lhv)
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        var input = new CompressorInput
        {
            Drive = StationDrive.GasTurbine, TurbineEfficiencyLhv = efficiency, FuelLhvMJPerKg = lhv
        };
        Assert.ThrowsAny<ArgumentException>(() => CompressorService.Analyze(gas, input));
    }

    // Synthetic duty. Recovery changes the reheat source, not the turbine fuel rate.
    [Theory]
    [InlineData(0.0)]
    [InlineData(10.0)]
    [InlineData(5000.0)]
    public void Compressor_FuelRecoveryBalancesHeatAndUsefulOutput(double capacityWPerK)
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        var input = new CompressorInput
        {
            Drive = StationDrive.GasTurbine, TurbineEfficiencyLhv = 0.35, FuelLhvMJPerKg = 48,
            Recovery =
            {
                InletPressureMPa = 6, OutletPressureMPa = 4, InletTemperatureK = 315,
                IsentropicEfficiency = 0.8, MechanicalEfficiency = 0.96, TargetTemperatureK = 320,
                ExhaustTemperatureK = 700, MinimumStackTemperatureK = 420, ExhaustCapacityRateWPerK = capacityWPerK
            }
        };
        var plain = CompressorService.Analyze(gas, input);
        Assert.Null(plain.Recovery);

        input.Recovery.Enabled = true;
        var station = CompressorService.Analyze(gas, input);
        var r = station.Recovery;
        Assert.NotNull(r);
        Assert.Equal(plain.MassFlowKgS, station.MassFlowKgS);
        Assert.Equal(plain.FuelMassFlowKgS, station.FuelMassFlowKgS);
        Assert.True(r.OutletTemperatureK < 315);
        Assert.True(r.ExpanderPowerW > 0);
        Assert.InRange(r.StackTemperatureK, 420 - 1e-8, 700);
        Assert.Equal(capacityWPerK * (700 - r.StackTemperatureK), r.RecoveredHeatW, 5);
        Assert.Equal(capacityWPerK > 0, r.RecoveredHeatW > 0);
        Assert.True(r.RecoveredHeatW + r.ExternalHeatW > 0);

        double usefulW = station.ShaftPowerMW * 1e6 + r.ExpanderPowerW;
        double inputW = station.DriverInputMW!.Value * 1e6 + r.ExternalHeatW;
        Assert.Equal(usefulW / inputW, r.UsefulEfficiency, 9);
        Assert.Equal(usefulW / (inputW + r.RecoveredHeatW), r.BaselineEfficiency, 9);
    }

    // Synthetic fuel train. Delivery pressure is absolute MPa, exchanger loss is kPa.
    private static CompressorInput ExchangerInput() => new()
    {
        Drive = StationDrive.GasTurbine, TurbineEfficiencyLhv = 0.36, FuelLhvMJPerKg = 50,
        Recovery =
        {
            Enabled = true, InletPressureMPa = 6, OutletPressureMPa = 4, InletTemperatureK = 315,
            IsentropicEfficiency = 0.8, MechanicalEfficiency = 0.96, TargetTemperatureK = 320,
            ExhaustTemperatureK = 700, MinimumStackTemperatureK = 420, ExhaustCapacityRateWPerK = 5000,
            UseExchanger = true, FuelPressureDropKPa = 200, InstalledAreaM2 = 0.2, OverallCoefficientWPerM2K = 40
        }
    };

    [Fact]
    public void Compressor_ReservesPressureAndLimitsRecoveryBySurface()
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        var input = ExchangerInput();
        var partialDuty = CompressorService.Analyze(gas, input).Recovery!;
        var hx = partialDuty.Exchanger!;
        Assert.Equal(4.2e6, hx.ExpanderOutletPressurePa, 6);
        Assert.True(hx.RequiredAreaM2 > 0.2);
        Assert.True(hx.HeaterOutletTemperatureK > hx.HeaterInletTemperatureK);
        Assert.True(hx.HeaterOutletTemperatureK < 320);
        Assert.True(partialDuty.RecoveredHeatW > 0 && partialDuty.ExternalHeatW > 0);

        input.Recovery.InstalledAreaM2 = 0;
        var bypass = CompressorService.Analyze(gas, input).Recovery!;
        Assert.Equal(0, bypass.RecoveredHeatW);
        Assert.Equal(partialDuty.ExpanderPowerW, bypass.ExpanderPowerW);
        Assert.Equal(partialDuty.RecoveredHeatW + partialDuty.ExternalHeatW, bypass.ExternalHeatW, 5);

        input.Recovery.InstalledAreaM2 = hx.RequiredAreaM2 * 1.01;
        var full = CompressorService.Analyze(gas, input).Recovery!;
        Assert.Equal(0, full.ExternalHeatW, 5);
        Assert.Equal(320, full.Exchanger!.HeaterOutletTemperatureK, 5);

        input.Recovery.ExhaustCapacityRateWPerK = 0;
        Assert.Null(CompressorService.Analyze(gas, input).Recovery!.Exchanger!.RequiredAreaM2);
    }

    [Fact]
    public void Compressor_ValidatesExchangerOnlyWhenSelected()
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        var input = ExchangerInput();
        input.Recovery.FuelPressureDropKPa = 2100;
        Assert.ThrowsAny<ArgumentException>(() => CompressorService.Analyze(gas, input));
        input.Recovery.FuelPressureDropKPa = null;
        Assert.Throws<ArgumentException>(() => CompressorService.Analyze(gas, input));
        input.Recovery.UseExchanger = false;
        Assert.Null(CompressorService.Analyze(gas, input).Recovery!.Exchanger);
    }

    [Fact]
    public void Compressor_RequiresRecoveryFieldsOnlyForOptedInTurbines()
    {
        var gas = new GasDefinition();
        gas.Set(Presets.Gases()[0].Composition);
        var input = new CompressorInput
        {
            Drive = StationDrive.GasTurbine, TurbineEfficiencyLhv = 0.35, FuelLhvMJPerKg = 48,
            Recovery = { Enabled = true }
        };
        Assert.Throws<ArgumentException>(() => CompressorService.Analyze(gas, input));
        input.Drive = StationDrive.ElectricMotor;
        input.MotorEfficiency = 0.95;
        Assert.Null(CompressorService.Analyze(gas, input).Recovery);
    }

    [Fact]
    public void Mechanics_DesignPressureFollowsBarlow()
    {
        var input = new MechanicsInput();
        MechanicsAnalysis r = MechanicsService.Analyze(input);

        double barlow = 2.0 * r.SmysMPa * input.WallThicknessMm / input.OutsideDiameterMm * r.DesignFactor * r.JointFactor * r.TemperatureFactor;
        Assert.Equal(barlow, r.DesignPressureGaugeMPa, 6);
        Assert.True(r.RequiredWallMm < input.WallThicknessMm == r.WithinDesignPressure);
    }
}
