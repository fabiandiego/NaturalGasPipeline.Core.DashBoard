# Read first

The three repositories form one project. Before proposing or changing anything, read:

1. [Decisions](https://github.com/fabiandiego/NaturalGasPipeline.Core/blob/master/docs/DECISIONS.md): purpose, scope and what the owner has decided.
2. [Roadmap](https://github.com/fabiandiego/NaturalGasPipeline.Core/blob/master/docs/ROADMAP.md): phases and the current order of work.
3. [Engineering references](https://github.com/fabiandiego/NaturalGasPipeline.Core/blob/master/docs/references/README.md): sources, their status and
   the rules for citing them. Do not add an equation, coefficient, cost or project
   value without a catalogue ID.

If a request conflicts with a decision, say so and ask the owner. Record new
decisions in DECISIONS.md. Do not leave them only in a chat or a pull request.

# Core-first development

The integration authority is the latest published NaturalGasPipeline.Core master.
Before editing, fetch the default branches and compare their remote tips with local
history. Preserve uncommitted changes. Reconcile upstream changes in Core first.
Record the full candidate SHA, run the Core Release build and tests, then test
consumers against that exact revision. Recheck master before publishing.
A local candidate is a checkpoint. Publish Core first and use its accepted commit
for the Dashboard engine gitlink and Unity plugin SOURCE.txt. Rebuild the plugins
from that commit. Never relabel an older binary or publish a dangling gitlink.

## Team handoff

The coordinator assigns only the roles needed for the current milestone. Give each
worker exclusive files, a baseline SHA, input/output units, acceptance checks and
a time or resource budget. Run independent tasks concurrently. Use one writer per
checkout for Git operations and one runner per shared build directory.

- Core owns physics, numerical contracts, limits and solver tests in SI.
- Dashboard owns the engine pin, bridge and published case regressions.
- Unity owns scenario compatibility, bridge, UI Toolkit and the lightweight HTML preview.
- Independent validation checks conservation, boundary cases and reference calculations
  against the public entry points. Use .NET for physics and headless HTML for layout.
  Launch the Unity editor only at the user's explicit request.
- Documentation owns the affected manual chapters, assumptions and PDF checks.

Each worker reports changed paths, commands, results, unresolved issues and its
next dependency. The coordinator reviews diffs, records a scoped Git checkpoint
after each verified unit, and reports the three commit IDs, Core pin and test
evidence. On resume inspect status, logs, untracked files and remote tips before
reassigning incomplete work. Keep synthetic fixtures identified and review items
open until their source evidence is available.

Keep engine/ as a gitlink. Run the bridge tests and Release publish before deployment.
