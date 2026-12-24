# Well Completion Intelligence (WCI)

Preliminary decision-support tool built on the 49-page "CH2 - Well Completion Operations" PDF.
C# / .NET 10 / WPF / MVVM. **Not an approved design tool - qualified engineering review is required.**

## Build and run (Windows, Visual Studio 2026 or .NET 10 SDK)
```
dotnet restore WCI.slnx
dotnet test tests/WCI.Tests          # 30+ tests: equations, worked-example audit, 6 scenarios, schematics
dotnet run --project src/WCI.App
```
Data (SQLite DB, logs, settings): `%LOCALAPPDATA%\WellCompletionIntelligence\`.
The knowledge base (options, 70+ rules, equipment, data requests) is seeded into the DB on first run and then LOADED FROM the DB,
so rules/options can be added or edited without recompiling.

## STATUS - read this first
This source tree was written without access to a .NET SDK or NuGet, so it has **never been compiled or run**.
Expect a first build to need small fixes (typos, API-version differences in QuestPDF / OpenXML / EF). Nothing here has been
verified except the worked-example arithmetic (recomputed in Python). Run `dotnet test` first; fix compile errors project by
project in this order: Calculations -> Core -> Schematics -> Data -> Reporting -> App.

## Modules
| Project | Content |
|---|---|
| WCI.Calculations | Hawkins Sfm, Spp/Sc handling, St, dPskin, rates, FE; chart lookup framework (no extrapolation); worked-example audit |
| WCI.Core | Wizard model, fact builder, 5-layer rule engine, hard constraints, data requests, explanations, validator, seed knowledge |
| WCI.Schematics | Depth-true or conceptual schematic builder (all 4 interfaces, 5 flow types, 8 zonal layouts), SVG export |
| WCI.Data | EF Core + SQLite: projects, reports, knowledge rows. (`EnsureCreated`, no migrations - see below) |
| WCI.Reporting | 14-section report as PDF (QuestPDF, with in-app preview) and Word (Open XML) |
| WCI.App | WPF shell, dark/light themes, 12 navigation entries, wizard (8 stages), results, comparison, schematic editor, calculator, library, reports, projects, settings |
| WCI.Tests | xUnit tests |

## Known limitations (deliberate or open)
* **Chart data is not shipped.** Figs 1-40/1-42/1-43 are scanned graphs; values must not be invented. Use manual readings
  or import digitized JSON (`data/charts/README.md`). Lookups never extrapolate.
* **No EF migrations**: `EnsureCreated()` is used. Run `dotnet ef migrations add Initial -p src/WCI.Data` yourself if you want them.
* **No charting library**: the calculator shows trace and sensitivity as tables, not plots.
* **Units**: oilfield units only; no unit-conversion layer.
* **Navigation mapping**: "Well Data" and "Reservoir and Formation" open wizard stages 1-2; "Reservoir Analysis", "Perforation Designer" and "Completion Efficiency Calculator" are the wizard stage 2/6 plus the Perforation & Efficiency screen.
* **Windows installer** (MSIX/WiX) not produced. Use `dotnet publish src/WCI.App -c Release -r win-x64 --self-contained`.
* Word report: TOC is a field that refreshes when opened in Word. Schematic is embedded as PNG rendered by the app.
* Zone-layout rules beyond the PDF (e.g. "PWC needs >= 2 zones", "open hole + packers: verify") are tagged **Derived** in the rule table.
* Equipment dimensions/ratings are null: the PDF gives none.

## Source audit of the PDF worked example (pp.48-49)
See docs/PDF_AUDIT.md. Printed Sc 6.88, St 8.58, dPskin 528.74 psi and FE 0.47 are wrong; correct values are 7.083, 8.783, 540.1 psi, 0.46.

---

## Author & License

**Omar Yilmaz** — Department of Petroleum Engineering, University of Kirkuk ([GitHub](https://github.com/Omar-Yilmaz))  
Licensed under the [MIT License](./LICENSE).
