using NaturalGasPipeline.Compression;
using NaturalGasPipeline.Dashboard.Engine;

namespace NaturalGasPipeline.Dashboard.Engine.Tests;

public class MachineryDesignTests
{
    [Fact]
    public void F5SizesAtTheLocalPortsAndExportsTheSelectedTrain()
    {
        var report = MachineryDesignService.Run();
        var r = report.Request;
        Assert.Equal(75, r.MassKgS);
        Assert.True(r.InletPa < 7e6 - 25000);
        Assert.Equal(1.25, r.OutletPa / r.InletPa, 9);
        Assert.Equal(7e6, r.FuelSupplyPa!.Value, 4);
        var selected = Assert.IsType<CompressorOption>(report.Selected);
        Assert.Equal(selected.StageCount, selected.Stages.Count);
        Assert.Equal(r.InletPa, selected.Stages[0].InletPa, 3);
        Assert.InRange(Math.Abs(r.OutletPa - selected.Stages[^1].OutletPa), 0, 1);
        Assert.Equal(selected.ShaftW, selected.TorqueNm * 2 * Math.PI * selected.Rpm / 60, 5);
        var csv = MachineryDesignService.Export(report);
        Assert.Contains("\"Selected\",\"Shaft power\"", csv);
        Assert.Contains("\"Required\",\"Suction pressure\"", csv);
        Assert.NotEmpty(report.Sheets);
        Assert.DoesNotContain("NaN", csv);
    }

    [Fact]
    public void ExpanderSpeedLimitRejectsWheelWithoutDiscardingCompressor()
    {
        var r = MachineryDesignService.ReferenceRequest();
        var drive = MachineryDesignService.WithExpanderLimits(r.Drive, 100000, null, 10, 1, .05, .1);
        Assert.Equal(100000.0 / 60, drive.MaxWheelRevS);
        Assert.Null(drive.MaxGeneratorRevS);
        Assert.Equal(.01, drive.MinWheelM);
        Assert.Equal(.001, drive.MinBladeM);
        Assert.Equal(.00005, drive.ClearanceM);
        Assert.Equal(.1, drive.MaxClearanceRatio);
        var report = EquipmentDesign.Calculate(FuelStudyService.ReferenceGas(), r with { Drive = drive });
        Assert.NotNull(report.Selected);
        var wheel = Assert.Single(report.Sheets, s => s.Name == "Radial expander and generator");
        Assert.StartsWith("Rejected", wheel.Note);
        Assert.DoesNotContain(wheel.Values, v => v.Label == "Direct generator output");
        var csv = MachineryDesignService.Export(report);
        Assert.Contains("Maximum wheel speed", csv);
        Assert.DoesNotContain("Direct generator output", csv);
    }

    [Fact]
    public void R1SearchRetainsRejectedWheelAndExportsConstrainedAlternative()
    {
        var r = MachineryDesignService.ReferenceRequest();
        var drive = MachineryDesignService.WithExpanderLimits(
            r.Drive with { MinRadialRatio = .06, MinExitTipRatio = .20 }, 100000, null, null, 1, null, null);
        var report = EquipmentDesign.Calculate(FuelStudyService.ReferenceGas(), r with { Drive = drive });
        var original = Assert.Single(report.Sheets, s => s.Name == "Radial expander and generator");
        Assert.StartsWith("Rejected", original.Note);
        var alternative = Assert.Single(report.Sheets, s => s.Name == "Radial wheel alternative");
        double Value(string label) => Assert.Single(alternative.Values, v => v.Label == label).Value;
        Assert.InRange(Value("Wheel speed"), double.Epsilon, 100000.0 / 60);
        Assert.True(Value("Blade height") >= .001);
        var csv = MachineryDesignService.Export(report);
        Assert.Contains("Minimum radial velocity / inlet tip speed", csv);
        Assert.Contains("Minimum exit tip / inlet diameter", csv);
        Assert.Contains("Radial wheel alternative", csv);
    }

    [Fact]
    public void TightTipSpeedLimitRetainsDiagnosticsWithoutFabricatedPower()
    {
        var r = MachineryDesignService.ReferenceRequest() with { MaxTipMS = 1 };
        var report = EquipmentDesign.Calculate(FuelStudyService.ReferenceGas(), r);
        Assert.Null(report.Selected);
        Assert.All(report.Candidates, c => Assert.NotNull(c.Rejection));
        var csv = MachineryDesignService.Export(report);
        Assert.Contains("\"Rejected\"", csv);
        Assert.DoesNotContain("\"Shaft power\"", csv);
    }
}
