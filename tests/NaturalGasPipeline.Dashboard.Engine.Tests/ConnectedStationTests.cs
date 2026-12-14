using NaturalGasPipeline.Dashboard.Engine;

namespace NaturalGasPipeline.Dashboard.Engine.Tests;

public class ConnectedStationTests
{
    [Fact]
    public void F5_ClosesMassAndEnergyAtTheFuelTakeoff()
    {
        var station = ConnectedStationService.Run();
        var p = station.Process;
        var e = station.Energy;
        var r = e.Recovery;
        Assert.True(r.OutsideNormalRange); // R1 has 1.0116 mol% combined butanes.
        Assert.Equal(10, p.Nodes.Count);
        double KPa(int i) => p.Nodes[i].Pressure.Kilopascals;
        Assert.Equal(20, KPa(1) - KPa(2), 7);
        Assert.Equal(5, KPa(3) - KPa(4), 7);
        Assert.Equal(1.25, KPa(6) / KPa(5), 10);
        Assert.Equal(45, KPa(7) - KPa(8), 7);
        Assert.Equal(303.15, p.Nodes[8].Temperature.Kelvins, 8);
        Assert.Equal(75, e.ProcessKgS);
        Assert.True(e.FuelKgS > 0);
        Assert.Equal(75 + e.FuelKgS, e.SupplyKgS, 10);
        Assert.Equal((double)p.CompressorShaftPower.Watts, e.FuelKgS * 50e6 * .36, 5);
        Assert.Equal(4.2e6, r.Exchanger!.ExpanderOutletPressurePa, 6);
        Assert.Equal(r.RecoveredHeatW, 5000 * (700 - r.StackTemperatureK), 5);
        Assert.Equal(e.FuelHeatingW, r.RecoveredHeatW + r.ExternalHeatW, 5);
        Assert.InRange(Math.Abs(e.MassResidualKgS), 0, 1e-10);
        Assert.InRange(Math.Abs(e.HeatResidualW), 0, 1e-4);
    }

    [Fact]
    public void F5_AreaChangesTrimAndPreservesDeliveryAndPressureLoss()
    {
        var cold = ConnectedStationService.Run(0);
        var rated = ConnectedStationService.Run();
        var full = ConnectedStationService.Run(10);
        Assert.Equal(0, cold.Energy.Recovery.RecoveredHeatW);
        Assert.True(rated.Energy.Recovery.RecoveredHeatW > 0);
        Assert.True(rated.Energy.Recovery.ExternalHeatW > 0);
        Assert.Equal(0, full.Energy.Recovery.ExternalHeatW, 5);
        Assert.Equal(cold.Energy.FuelKgS, full.Energy.FuelKgS);
        Assert.Equal(cold.Process.OutletPressure, full.Process.OutletPressure);
        Assert.Equal(cold.Energy.Recovery.ExpanderPowerW, full.Energy.Recovery.ExpanderPowerW);
        Assert.ThrowsAny<ArgumentException>(() => ConnectedStationService.Run(-1));
    }
}
