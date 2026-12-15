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
