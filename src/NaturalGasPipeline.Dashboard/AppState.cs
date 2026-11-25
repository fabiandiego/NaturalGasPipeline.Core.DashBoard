using NaturalGasPipeline.Dashboard.Engine;

namespace NaturalGasPipeline.Dashboard;

/// <summary>
/// Inputs shared by every tab. The gas composition is defined once and used
/// by the segment, planner and compressor calculations.
/// </summary>
public sealed class AppState
{
    public AppState()
    {
        // One set of standard conditions for every tab.
        Segment.Standard = Standard;
        Planner.Standard = Standard;
        Compressor.Standard = Standard;

        Presets.ExampleCase r3 = Presets.Cases.Single(c => c.Id == "R3");
        Presets.Apply(r3, Planner, Gas);
        CaseId = r3.Id;
    }

    public GasDefinition Gas { get; } = new();

    public string CaseId { get; set; }

    public double GasPressureMPa { get; set; } = 7.0;

    public double GasTemperatureC { get; set; } = 15.0;

    public NaturalGasPipeline.Thermodynamics.CompressibilityModelType GasModel { get; set; } =
        NaturalGasPipeline.Thermodynamics.CompressibilityModelType.Aga8Detail;

    public StandardConditionsInput Standard { get; } = new();

    public SegmentInput Segment { get; } = new();

    public PlannerInput Planner { get; } = new();

    public CompressorInput Compressor { get; } = new();

    public MechanicsInput Mechanics { get; } = new();

    /// <summary>Last planner result, kept across tab switches (the planner is the slow calculation).</summary>
    public PlanAnalysis? LastPlan { get; private set; }

    private PlannerRunInputs? _lastPlanInputs;

    public bool PlanRunning { get; set; }

    public PlanAnalysis? CurrentPlan =>
        !PlanRunning && _lastPlanInputs?.Matches(Planner, Gas) == true ? LastPlan : null;

    public void CalculatePlan()
    {
        LastPlan = null;
        _lastPlanInputs = null;

        var inputs = new PlannerRunInputs(Planner, Gas);
        LastPlan = PlannerService.Analyze(Gas, Planner);
        _lastPlanInputs = inputs;
    }

    public bool UsePlannedStation(StationRow station)
    {
        if (CurrentPlan is not { } plan || _lastPlanInputs is not { } inputs || !plan.Stations.Contains(station))
        {
            return false;
        }
        Compressor.SuctionPressureMPa = station.SuctionMPa;
        Compressor.DischargePressureMPa = station.DischargeMPa;
        Compressor.SuctionTemperatureC = inputs.FlowingTemperatureC;
        Compressor.FlowMMm3PerDay = inputs.FlowMMm3PerDay;
        Compressor.HeatCapacityRatio = inputs.HeatCapacityRatio;
        return true;
    }

    /// <summary>Raised when the gas changes, so tabs can recalculate.</summary>
    public event Action? GasChanged;

    public void NotifyGasChanged() => GasChanged?.Invoke();
}
