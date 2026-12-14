# Well Completion Intelligence (WCI) — v3.0 Studio Upgrade Notes

## Highlights Added in v3.0
1. **Native Vector Engineering Plots (`Views/EngineeringCharts.cs` — Zero External Dependencies):**
   - **Skin Sensitivity Curve (`SkinSensitivityChart`)**: Dual-axis plot of Production Rate `Q` (STB/D) and Flow Efficiency `FE` vs. Total Skin `St` (`-3` to `+20`), with a dashed `Q_ideal` reference line, highlighted operating-point marker for the active well, and an interactive mouse-hover crosshair readout.
   - **Skin Component Breakdown & Drawdown Utilization (`SkinBreakdownChart`)**: Visual horizontal breakdown of `S_fm`, `(S_c)cor`, `S_pp`, and `S_t`, paired with a `ΔP_effective` vs. `ΔP_skin` utilization bar and Flow Efficiency gauge.
2. **Real-Time "What-If" Stimulation & Perforation Optimizer (`EfficiencyView` / `EfficiencyViewModel`):**
   - Replaced the plain summary block with **4 semantic KPI cards** (`Q_actual`, `St`, `ΔP_skin`, `FE`).
   - Added live sliders for **Formation Skin `S_fm`**, **Perforated Interval `h_p`**, and **Completion Skin `(S_c)chart`** that update the curves and operating point in real time.
   - Added **Stimulation Uplift Diagnostics** + 1-click **Simulate Acidizing (`S_fm = -2`)** and **Full Penetration (`h_p = h`)** actions.
3. **Interactive Schematic Designer (`SchematicCanvas` / `SchematicView` / `SchematicModel`):**
   - Added **live depth crosshair** displaying both Oilfield (`ft MD`) and Metric (`m`) cursor depth.
   - Added **Ctrl + Mouse Wheel zoom**, zoom `− / Fit / +` controls with percentage pill, **All / None** layer toggles, **Click-to-Inspect Component** panel, and **1-Click Copy High-Res PNG to Clipboard**.
4. **Global Keyboard Shortcuts, Animated Toast System & Operational Health Pill (`MainWindow` / `MainViewModel`):**
   - Added **reduced-motion-safe animated toast notifications** (bottom-right overlay with semantic color coding).
   - Added global shortcuts (`Ctrl+1..9` views, `Ctrl+R` re-analyze, `Ctrl+T` theme toggle, `F1` shortcuts modal, `Esc` close).
   - Added a live **Suitability & Flow Efficiency status pill** in the top operational bar.
5. **Workflow Upgrades Across Every Screen:**
   - **Dashboard**: Category filter pills (`All`, `Kirkuk / Iraq`, `Sand Control`, `Multi-Zone`, `Textbook`) + visual Suitability and Flow Efficiency progress meters.
   - **Completion Comparison**: Added **ACTIVE** badge, suitability progress bars, and a **"Use This Design"** button on every compared assembly card.
   - **Completion Recommendation**: Visual suitability progress bars on assemblies + **"Compare side-by-side"** quick jump.
   - **Equipment Library**: Structured engineering datasheet cards (citation badge, green `+` Advantages, amber `−` Limitations, equipment pills) + layer filter chips.
   - **Saved Projects**: Search filter, **portable `.wci.json` Export / Import** for sharing individual well projects, and a **delete confirmation dialog**.
   - **Engineering Settings**: Live **Oilfield ↔ SI Unit Converter** (`ft↔m`, `psi↔bar/kPa`, `STB/D↔m³/d`, `in↔mm`, `°F↔°C`).
