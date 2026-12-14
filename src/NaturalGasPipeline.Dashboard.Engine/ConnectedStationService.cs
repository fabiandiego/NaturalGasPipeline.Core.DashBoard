using NaturalGasPipeline.Compression;
using NaturalGasPipeline.Core.Pipeline;
using NaturalGasPipeline.Network;
using NaturalGasPipeline.Thermodynamics;
using UnitsNet;

namespace NaturalGasPipeline.Dashboard.Engine;

/// <summary>Series duty and the suction fuel branch evaluated at that shaft demand.</summary>
public sealed record ConnectedStationAnalysis(SeriesSolution Process, StationEnergyBalance Energy);

/// <summary>Reproducible F5 station for comparison with the Unity station bridge.</summary>
public static class ConnectedStationService
{
    /// <summary>
    /// Synthetic horizontal dry-gas train using R1 composition. The boundary fixes
    /// delivery at 75 kg/s and supply at 7 MPa absolute, 288.15 K. Fuel is taken
    /// before the first pipe. Area in m² may be zero. The 200 kPa fuel loss and
    /// the specified process drops are fixed operating-point inputs.
    /// </summary>
    public static ConnectedStationAnalysis Run(double areaM2 = 0.2)
    {
        var definition = new GasDefinition();
        definition.Set(Presets.Cases.Single(c => c.Id == "R1").Composition);
        var gas = definition.ToMixture();
        var mass = gas.CalculateMolarMass();
        var z = new Aga8DetailModel(gas);
        var model = new IsothermalSegmentModel(mass, z, new LeeGonzalezEakinViscosityModel());
        var segment = new PipeSegment(Length.FromMeters(.4), Length.FromMeters(50),
            Length.FromMeters(.0000457), Length.FromMeters(0));
        PipeElement Pipe(int id, double kelvins) =>
            new($"Pipe {id}", segment, Temperature.FromKelvins(kelvins), model);
        var stage = new CompressorStage(mass, z, 1.28, CompressionEfficiencyBasis.Polytropic, .82, .98);
        var train = new SeriesSystem(new SystemElement[]
        {
            Pipe(1, 288.15),
            new PressureLossElement("Separator", Pressure.FromKilopascals(20), LossKind.Separator),
            Pipe(2, 288.15),
            new PressureLossElement("Isolation valve", Pressure.FromKilopascals(5), LossKind.Isolation),
            Pipe(3, 288.15),
            new CompressorElement("GPA", new CompressorStation("GPA", stage, 1), 1.25)
                .WithMaximumShaftPower(Power.FromMegawatts(5)),
            Pipe(4, 310),
            new CoolerElement("Air cooler", Temperature.FromKelvins(303.15), Pressure.FromKilopascals(45)),
            Pipe(5, 303.15)
        });
        var process = train.SolveForward(Pressure.FromMegapascals(7), Temperature.FromKelvins(288.15),
            MassFlow.FromKilogramsPerSecond(75));
        var energy = StationEnergyCircuit.Solve(gas, process.MassFlow.KilogramsPerSecond,
            process.InletPressure.Pascals, process.Nodes[0].Temperature.Kelvins,
            (double)process.CompressorShaftPower.Watts,
            new StationTurbine(.36, 50e6, 4e6, 320, 700, 5000),
            new StationExpander(.8, .96), new StationRecuperator(40, areaM2, 200000, 420),
            new StationConnection[]
            {
                new("supply.fuel-out", "expander.in"),
                new("expander.out", "recuperator.in"),
                new("recuperator.out", "turbine.fuel"),
                new("turbine.exhaust", "recuperator.exhaust"),
                new("turbine.shaft", "compressor.shaft")
            });
        return new ConnectedStationAnalysis(process, energy);
    }
}
