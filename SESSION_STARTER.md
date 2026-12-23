# Dashboard session starter

Read this file and the [README](README.md) at the start of the next session. The Dashboard is a .NET 8 Blazor WebAssembly app for the NaturalGasPipeline.Core calculation engine. The design critique reviewed Dashboard commit `1c630c3` with engine commit `8825166` and verified findings against the matching [published Dashboard](https://fabiandiego.github.io/NaturalGasPipeline.Core.DashBoard/). The sections below record the original findings and the changes made in the usability pass.

## First fix in the preview (done)

Implemented: `PlannerRunInputs` records the inputs of each run and Station Planning shows **Inputs changed · recalculate**. The original finding is kept below for reference. For the current order of work, see [AGENTS.md](AGENTS.md).

Fix result freshness and handoffs in Station Planning.

1. Reproduce with the default **R3 · Ruby pipeline** case. Run **Calculate**, then change **Standard flow Q** from 42.47527 to 50 MMm³/d without recalculating. The previous KPIs remain visible without a stale-result notice. Compressor Station and Wall Thickness still offer to reuse the plan.
2. Record the inputs used for each completed run. Identify outdated results when a relevant planner, route, or gas input changes, including changes made in another tab.
3. Show **Inputs changed · recalculate** beside the previous KPIs. Require a current result for downstream handoffs. Copy all values used by each handoff from the same completed run. Today Compressor Station reads station pressures from the saved result and flow, temperature, and heat-capacity ratio from the editable planner.
4. Verify that editing inputs marks the result outdated, a successful recalculation restores both handoffs, and a failed run cannot make an older result appear current.

Start with [shared state](src/NaturalGasPipeline.Dashboard/AppState.cs), [Station Planning](src/NaturalGasPipeline.Dashboard/Pages/StationsTab.razor), [Compressor Station](src/NaturalGasPipeline.Dashboard/Pages/CompressorTab.razor), and [Wall Thickness](src/NaturalGasPipeline.Dashboard/Pages/MechanicsTab.razor).

## Findings from the initial critique

- **P1 · Field validation and accessibility.** All 14 Gas Properties inputs and selects lacked associated labels in the reviewed build. Typing `invalid` in Methane left the text visible while the calculation retained the prior value. Associate labels and units with controls and show recovery guidance inline.
- **P2 · Navigation and hierarchy.** All six Overview buttons say **Open**, and **Calculation diagrams** opens Gas Properties. In Station Planning, route editing appears below **Calculate** and warnings are at the end of the output. Use destination-specific labels and move key controls and warnings closer to the decisions they affect.
- **P2 · Responsive layout.** The Overview assembly table stretched the page to 1,256 px at a 1,153 px viewport. Contain wide tables and verify that tabs and charts stay usable at narrow widths and browser zoom. Mobile rendering still needs live verification.

## Local checks

Run from the repository root. If `dotnet` is missing from the PATH in this workspace, source `/workspace/.ngp-tools/activate-dotnet.sh` if present.

```sh
dotnet test tests/NaturalGasPipeline.Dashboard.Engine.Tests
dotnet run --project src/NaturalGasPipeline.Dashboard
```

The critique used desktop Chrome, live DOM inspection, and source review. The Impeccable launcher was unavailable, so the automated detector and archived critique snapshot were skipped.

## Sandbox usability pass

- The Overview now links directly to five calculators. Engine references are available under a disclosure, and calculator links support browser history.
- Numeric fields show an inline message for invalid drafts while preserving the last valid value. The Gas Properties calculator also gives recovery instructions for invalid composition totals and offers undo for bulk composition changes.
- Station Planning puts warnings by the results and keeps solver settings behind a disclosure. Compressor Station offers a choice from the stations in a current plan.
- The live build was checked in Chrome at desktop width and at a 375 px content width. The standalone [HTML review copy](src/NaturalGasPipeline.Dashboard/wwwroot/review.html) includes an offline English/Russian switch.
