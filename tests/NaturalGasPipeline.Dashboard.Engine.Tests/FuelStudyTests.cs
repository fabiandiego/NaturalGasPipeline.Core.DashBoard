using NaturalGasPipeline.Compression;
using NaturalGasPipeline.Dashboard.Engine;

namespace NaturalGasPipeline.Dashboard.Engine.Tests;

public class FuelStudyTests
{
    [Fact]
    public void ReferenceUsesF5ShaftAndExportsOnlyFeasibleValues()
    {
        var settings = FuelStudyService.ReferenceSettings();
        Assert.Equal((double)ConnectedStationService.Run().Process.CompressorShaftPower.Watts, settings.ShaftW);
        var result = FuelStudyService.Run();
        Assert.Equal(6, result.Cases.Count);
        Assert.Equal(result.Properties.LhvJPerKg, result.LhvJPerKg);
        var rows = FuelStudyService.Export(result).Split("\r\n");
        Assert.Equal(7, rows.Length);
        Assert.Contains("outlet_Pa", rows[0]);
        Assert.Contains(result.Cases, c => c.Error is null);
        foreach (var c in result.Cases.Where(c => c.Error is null))
        {
            Assert.Equal(settings.DeliveryPa + settings.LossPa, c.OutletPa, 3);
            Assert.InRange(Math.Abs(c.HeatResidualW), 0, 0.1);
            Assert.True(c.FuelKgS > 0);
        }
        var failed = new FuelAlternative("case", "unable to solve");
        var csv = FuelStudyService.Export(result with { Cases = new[] { failed } });
        Assert.EndsWith(new string(',', 25), csv);
    }
}
