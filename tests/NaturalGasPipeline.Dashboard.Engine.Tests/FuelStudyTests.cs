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

    [Fact]
    public void R1BackpressureCanReverseTheRanking()
    {
        var settings = FuelStudyService.ReferenceSettings();
        var sweep = FuelStudyService.Sensitivity(FuelStudyService.ReferenceGas(), settings).ToArray();
        Assert.Equal(new double[] { 0, 500, 1000, 2000 }, sweep.Select(x => x.Pa));
        foreach (var point in sweep)
        {
            Assert.All(point.Study.Cases, x => Assert.Null(x.Error));
            Assert.Equal(sweep[0].Study.Cases[0].FuelKgS, point.Study.Cases[0].FuelKgS);
        }
        var zero = sweep[0].Study.Cases;
        var rated = sweep[2].Study.Cases;
        Assert.Equal(zero[0].FuelKgS, zero[2].FuelKgS);
        Assert.True(zero[^1].NetInputW < zero[0].NetInputW);
        Assert.True(rated[2].FuelKgS > rated[0].FuelKgS);
        Assert.Equal(rated[0].NetInputW, rated[^1].NetInputW);
    }
}
