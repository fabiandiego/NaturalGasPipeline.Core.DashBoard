using NaturalGasPipeline.Dashboard.Engine;
using NaturalGasPipeline.Hydraulics;
using NaturalGasPipeline.Thermodynamics;

namespace NaturalGasPipeline.Dashboard;

/// <summary>Value snapshot of the mutable inputs used by a completed planner run.</summary>
internal sealed class PlannerRunInputs(PlannerInput planner, GasDefinition gas)
{
    private readonly Settings _settings = CaptureSettings(planner);
    private readonly (double ChainageKm, double ElevationM)[] _route =
        planner.Route.Select(p => (p.ChainageKm, p.ElevationM)).ToArray();
    private readonly (string Name, double Percent)[] _composition =
        gas.Components.Select(c => (c.Name, c.Percent)).ToArray();

    public double FlowingTemperatureC => _settings.FlowingTemperatureC;
    public double FlowMMm3PerDay => _settings.FlowMMm3PerDay;
    public double HeatCapacityRatio => _settings.HeatCapacityRatio;

    public bool Matches(PlannerInput candidate, GasDefinition candidateGas) =>
        _settings == CaptureSettings(candidate) &&
        _route.SequenceEqual(candidate.Route.Select(p => (p.ChainageKm, p.ElevationM))) &&
        _composition.SequenceEqual(candidateGas.Components.Select(c => (c.Name, c.Percent)));

    private static Settings CaptureSettings(PlannerInput input) => new(
        input.ZModel, input.Friction.Type, input.Friction.UseAgaDragFactor, input.Friction.DragFactor,
        input.Standard.TemperatureC, input.Standard.PressureKPa,
        input.FlowingTemperatureC, input.FlowMMm3PerDay, input.InletPressureMPa, input.DeliveryPressureMPa,
        input.StationDischargeMPa, input.MinimumSuctionMPa, input.MaopMPa, input.MaximumVelocityMs,
        input.ErosionalConstant, input.StepKm, input.InternalDiameterMm, input.RoughnessMm,
        input.HeatCapacityRatio, input.Placement, input.StationCount, input.AdditionalStations);

    private sealed record Settings(
        CompressibilityModelType ZModel, FrictionFactorModelType Friction, bool UseAgaDragFactor, double DragFactor,
        double StandardTemperatureC, double StandardPressureKPa,
        double FlowingTemperatureC, double FlowMMm3PerDay, double InletPressureMPa, double DeliveryPressureMPa,
        double? StationDischargeMPa, double? MinimumSuctionMPa, double? MaopMPa, double? MaximumVelocityMs,
        double ErosionalConstant, double StepKm, double InternalDiameterMm, double RoughnessMm,
        double HeatCapacityRatio, PlacementChoice Placement, int StationCount, int AdditionalStations);
}
