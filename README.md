# NaturalGasPipeline.Core · Dashboard

Interactive web dashboard for the natural-gas transmission calculation engine
[NaturalGasPipeline.Core](https://github.com/fabiandiego/NaturalGasPipeline.Core).
The engine itself is compiled to WebAssembly (Blazor, .NET 8) and runs in the
browser: the numbers on screen are the engine's, not a re-implementation.

**Live:** https://fabiandiego.github.io/NaturalGasPipeline.Core.DashBoard/

[Offline review copy](https://fabiandiego.github.io/NaturalGasPipeline.Core.DashBoard/review.html)
shows captured sample results and includes an English/Russian switch. Save the
HTML file to open it without an internet connection.

| Tab | Engine question | Engine module | Diagrams |
|---|---|---|---|
| Gas properties | Q1 · What gas do I have? | Thermodynamics | calculation flow, Z(P) for every model, deviation from AGA8-DC92 |
| Pipe segment | Q2 · Pressure loss A → B | Hydraulics, Correlations | segment schematic with ΔP split, P(x) profile, Moody chart with operating point |
| Station planning | Q3 · How many stations, how far apart? | Network | line diagram, hydraulic gradient, terrain, power vs station count |
| Compressor station | Q4 · What is each station like? | Compression | compression train, temperature path, power vs number of stages |
| Wall thickness | — | Mechanics (pending review) | cross-section with hoop stress, utilisation against SMYS |

Pressures are absolute unless marked (g). Standard flow is in MMm³/d at the
stated base conditions, with Z at those conditions from the selected model.

Q4 defaults to shaft power only. Select an electric motor or a gas turbine
and enter its shaft-to-input efficiency as a fraction at the operating point.
For turbines, use the lower heating value (LHV) basis for both efficiency and
fuel energy (MJ/kg). Core reports input power (MW) and fuel demand (kg/s)
without withdrawing fuel from pipeline flow. Auxiliary and idle loads are excluded.

### Q4 fuel expansion and reheat

For a gas turbine, select **Fuel expansion and reheat** to model a separate
fuel circuit with the pipeline composition. Verify that the gas stays dry
and single-phase throughout the AGA8 calculation. Supply both expander
pressures in MPa absolute, all circuit temperatures in K, expander efficiencies
as fractions and exhaust heat capacity rate in W/K. The minimum stack
temperature must lie between the fuel reheat target and exhaust inlet.
Zero capacity disables heat recovery while retaining expansion.

The useful efficiency divides compressor shaft power plus exported expander
power by LHV fuel input plus external heat. The baseline uses the same
expansion with all reheat supplied externally. Recovered heat reduces
external demand while turbine fuel consumption stays fixed.

Select **Size a counterflow exchanger** to enter the minimum turbine fuel
pressure in MPa absolute, fuel pressure drop in kPa, overall heat transfer
coefficient in W/(m²·K) and installed area in m². Core adds the specified
pressure drop to the turbine delivery pressure to find the required expander
outlet. For example, 4 MPa(a) plus 200 kPa requires 4.2 MPa(a) at the outlet.
If the supply cannot meet that pressure, the calculation fails.

The pressure loss is modelled as an isenthalpic drop before heat transfer.
Compare **Installed area** with **Area for full reheat**. If no finite area
can reach the target, an external heater must supply the shortfall.
Zero installed area disables heat transfer while retaining the pressure drop.
Clear the option to return to the ideal recovery ceiling with zero pressure loss.

### F5 connected station check

In Q4, expand **F5 · Connected station check** and click **Run connected station**.
This synthetic case uses the R1 composition with AGA8 DETAIL, Lee viscosity
and k = 1.28. It leaves the active case unchanged. Compare with the F5 station
in Unity using R1. Five level 50 m pipes (400 mm bore, 0.0457 mm roughness)
join a separator, open isolation valve, compressor package and air cooler.
Specified pressure drops are 20, 5 and 45 kPa respectively for the separator,
valve and cooler. Pressure ratio is 1.25, polytropic efficiency 82% and
mechanical efficiency 98%.

The station takes fuel upstream of the first pipe. Supply equals 75 kg/s
delivered plus fuel demand. The 36% turbine drives the package, using 50 MJ/kg
LHV fuel conditioned to 4 MPa(a) and 320 K. Change the installed area from
0.2 m² to zero to verify that external heating replaces exhaust recovery.
The 200 kPa loss remains fixed. Check the mass and fuel heat residuals, which
should both approach zero. The separator represents a dry gas pressure loss
only. Check the single-phase assumption separately.

### F7 equipment design

Optional **Main exhaust resistance** and **Recovery branch resistance** in
Pa/(kg/s)² activate a parallel exhaust sheet. Compare net demand against
full-flow C at the same shaft load. Use operating-point resistance data for
both branches. The sheet assumes fixed U and excludes induced draft fans.


Open **Q4 → F7 · Equipment design → Size equipment**. F5 uses R1 gas and
75 kg/s. The suction and discharge pressures come from the compressor ports
after inlet losses and before the cooler. Fuel comes from the original supply.
This sizes candidate machines at the specified duty independently of the Q4
catalogue and existing F5 shaft estimate. For your own design select **Active
gas**, specify local conditions in MPa absolute, K and kg/s, and enter a fuel
supply if it differs from suction. A change clears the study.

Set a stage count or let Core compare counts. Choose equal ratios, equal work
or a common diameter. N is in rev/s in φ and ψ. Use rpm for the speed limits.
Efficiencies are fractions. A blank intercooler target disables intercooling.
Equal work requires no intercooling and a constant efficiency. If calibrated
losses are enabled, enter all four dimensionless coefficients using Core's
velocity bases. The entered efficiency then seeds the iteration, so the
efficiency sensitivity control is disabled. Design limits are preliminary assumptions. Supply documented optional separator,
filter and valve inputs for their respective sheets. Missing data can leave an
auxiliary unresolved even with a feasible compressor.

Open **Fuel expander limits** to check the case C wheel separately from the
compressor. Enter speed ceilings in rpm, dimensions in mm and a clearance
fraction (0.05 means 5% of inlet blade height). Supply both clearance fields
together. Blank limits remain unchecked. For example, try a hypothetical
100,000 rpm wheel limit on R1. The compressor stays selected but the radial
expander sheet rejects the wheel and withholds direct generator output.
The CSV records the supplied limits in rev/s, m and fractions. Passing these
checks alone does not establish mechanical feasibility.

For a single-stage alternative, keep the 100,000 rpm wheel limit and set
minimum blade height to 1 mm. Try 0.06 for minimum radial velocity divided by
inlet tip speed and 0.20 for minimum exit tip diameter divided by inlet
diameter. Both fractions must be positive and at most 0.25 and 0.65
respectively. Leave both blank to skip the search. Compare **Radial wheel
alternative** with the rejected original in the report or CSV. Case C
efficiency stays fixed, so the search alone cannot demonstrate energy savings.

Inspect rejection reasons, warnings and shaft demand. For the selected train,
T–s connects total stage states in flow order. Expand each stage to inspect
the diffuser outline, impeller, eye and hub and the outlet velocity triangle.
The positive horizontal direction follows rotation. The vertical component is
meridional. These diagrams do not specify a manufacturing profile.
**Efficiency sensitivity** repeats the design at ±2 percentage points of
polytropic efficiency within (0, 1]. **Download CSV** exports the Core revision,
design conditions, alternatives and sheets with their units and notes.

### F6 fuel design comparison

In Q4 open **F6 · Fuel design comparison** and choose **Compare designs**.
By default the comparison uses the R1 gas and the calculated F5 shaft load
with 0.2 m² installed, matching Unity. **Backpressure sensitivity** samples zero,
half, the entered and double the additional exhaust resistance. Negative net
input differences mean lower demand than the valve at the same delivery duty.
Select **Active gas** to supply independent shaft power, pressure and temperature
for the current composition. Neither path changes the main compressor case.
Pressures are absolute. The minimum turbine delivery pressure plus downstream
loss fixes the outlet pressure of the regulator or expander.

The dry composition panel uses a 298.15 K combustion basis and 288.15 K,
101325 Pa metering conditions. An optional measured LHV replaces the energy
input only. Leave fixed efficiency blank for the preliminary Brayton model.
Fixed efficiency uses the specified Core exhaust defaults (700 K and 5000 W/K)
and has no cycle air, mass or energy closure results.

A uses a valve, B an expander, C downstream recovery, D upstream recovery,
and E an equal area split. F ranks feasible cases including intermediate splits
at 10% increments. Select net input, electricity, fuel, external heat, efficiency,
pressure reduction exergy loss or cost. For cost, enter prices in a common currency
per MWh. Fuel and purchased heat are charged and electricity is credited.
Net input equals LHV input plus external heating duty less exported electricity.
A negative saving means an increase. Annual energy and direct CO₂ differences
hold the selected duty constant over the entered operating hours. CO₂ includes
incoming CO₂. F versus A is available only if both are feasible.

The winning P–T and T–s plots preserve Core flow order. Temperature by state
uses the numbered stream locations. The ribbon widths partition fuel heating
only. Shaft loads, LHV input and exported electricity appear separately.

Inspect minimum preheat, upstream area, pressure exergy loss and the mass,
heater and cycle residuals. **Sample phase boundaries** requests 12 discrete
pressures up to supply. Gaps are unresolved roots. This screening does not
evaluate water, hydrates or guarantee dry operation. **Download CSV** exports
SI results with reasons and blank numeric cells for infeasible configurations.

## Keeping up with the engine

The engine is a git submodule (`engine/` → `NaturalGasPipeline.Core`, branch `master`).

- **Automatic:** the workflow `build-test-deploy` runs daily, moves `engine/`
  to the latest `master`, runs the bridge tests and, only if they pass,
  commits the update and redeploys the site.
- **On demand:** GitHub → Actions → *build-test-deploy* → *Run workflow*.
- **From the engine repo (optional):** a step in the engine's CI can send a
  `repository_dispatch` event of type `core-updated` to this repository
  (needs a token with access to this repo stored as a secret there).
- **Locally:** `git submodule update --remote engine`, then build.

What adapts without code changes: components, Z models
(`CompressibilityModelType`), friction correlations (`FrictionFactorModelType`),
pipe grades (`ApiLinePipeGrades.All`), location classes, seams, efficiency
bases and `[PendingReview]` items are discovered from the engine at start-up
(`src/NaturalGasPipeline.Dashboard.Engine/EngineCatalog.cs`). A change of the
engine's public API needs a matching change in the bridge, and the build says
so before anything is deployed.

The tests (`tests/NaturalGasPipeline.Dashboard.Engine.Tests`) run the five
example cases of the engine's `RealisticCasesTests` through the dashboard's
bridge and require the same station counts (R1 0, R2 0 — published
values; R3 2, S1 8, S2 1 — engine regression values). R1 and R3 assume 0.010 mm
roughness for their internal coating, so R3 no longer gives the three stations
built (Core decision D-09).

## Structure

```
engine/                                 git submodule: NaturalGasPipeline.Core
src/NaturalGasPipeline.Dashboard.Engine  bridge: display units ↔ engine, result records (pure C#)
src/NaturalGasPipeline.Dashboard         Blazor WebAssembly UI, SVG charts and diagrams
tests/NaturalGasPipeline.Dashboard.Engine.Tests
.github/workflows/build-deploy.yml      test, update engine, AOT publish, deploy to GitHub Pages (Actions)
```

## Run locally

```bash
git clone --recurse-submodules https://github.com/fabiandiego/NaturalGasPipeline.Core.DashBoard.git
cd NaturalGasPipeline.Core.DashBoard
dotnet test tests/NaturalGasPipeline.Dashboard.Engine.Tests
dotnet run --project src/NaturalGasPipeline.Dashboard
```

or open `NaturalGasPipeline.Dashboard.sln` in Visual Studio 2022. Without
`-p:RunAOTCompilation=true` the engine runs interpreted, which is slower for
the station planner with AGA8.

## Visual style

Industrial gas-transmission corporate look: deep blue, white and steel greys,
engineering-drawing frames with title blocks. The mark, palette and drawings
are original; no third-party logo, name or typeface is used. Fonts: PT Sans,
PT Sans Narrow and PT Mono (ParaType, SIL Open Font License), loaded from
Google Fonts.

## License

MIT, as the engine. See [LICENSE](LICENSE).
