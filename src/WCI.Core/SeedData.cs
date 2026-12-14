namespace WCI.Core;

/// <summary>Knowledge extracted from "CH2 - Well Completion Operations" (49 pp.). Page numbers are PDF page numbers.</summary>
public static class SeedData
{
    private static Condition C(string f, Op o, object v) => new(f, o, Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)!.ToLowerInvariant());
    private static Condition T(string f) => C(f, Op.Eq, true);

    private static Rule R(string id, Layer l, string opt, RuleEffect e, double w, string reason, string pages, SourceStatus s, params Condition[] c) =>
        new() { Id = id, Layer = l, OptionId = opt, Effect = e, Weight = w, Reason = reason, Pages = pages, Status = s, Conditions = c.ToList() };

    private static CompletionOption O(string id, Layer l, string name, string desc, string pages, string fig, string[] adv, string[] lim, params string[] eq) =>
        new() { Id = id, Layer = l, Name = name, Description = desc, Pages = pages, Figure = fig, Advantages = adv.ToList(), Limitations = lim.ToList(), EquipmentIds = eq.ToList() };

    private static EquipmentDef E(string id, string name, string cat, string purpose, string pages, string fig, string lim = "") =>
        new() { Id = id, Name = name, Category = cat, Purpose = purpose, Pages = pages, Figure = fig, Limitations = lim, Symbol = id };

    public static readonly List<CompletionOption> Options = new()
    {
        // ---- Layer A: reservoir interface (pp.6-10)
        O("A.OPEN", Layer.Interface, "Open-hole completion", "Production casing set on top of the pay before the producing formation is drilled; pay left uncased. Greater application in carbonate zones.", "7", "1-4",
          new[]{"Adaptable to special drilling techniques that minimize formation damage / lost circulation","No perforating expense","Log interpretation not critical (entire interval open)","Full diameter opposite pay","Easily deepened","Easily converted to liner or perforated completion"},
          new[]{"Excessive gas/water production difficult to control","Selective fracturing/acidizing of sections more difficult","May require frequent wellbore cleanout","Requires more rig time"}, "EQ.CASING"),
        O("A.CASED", Layer.Interface, "Cased-hole completion", "Production casing cemented through the producing zone and perforated.", "8", "1-5",
          new[]{"Excess gas/water production controlled more easily","Can be selectively stimulated","Logs and samples available before casing/abandon decision","Full diameter opposite pay","Easily deepened","Controls most sand; adaptable to special sand-control techniques","Adaptable to multiple completion techniques","Minimum rig time"},
          new[]{"Casing, cement and perforating cost may be significant for long zones","Not adaptable to special drilling techniques that minimize formation damage","Log interpretation critical for most logs","Productivity lower than open hole"}, "EQ.CASING"),
        O("A.SCREEN", Layer.Interface, "Screen and liner completion", "Production casing set on top of pay; screen and liner run through the producing zone.", "9", "1-6",
          new[]{"Adaptable to special drilling techniques (damage / lost circulation)","No perforating expense","Log interpretation not critical","No frequent wellbore cleanout","Controls most sand; adaptable to special sand-control techniques"},
          new[]{"Excess gas/water production difficult to control","Selective fracturing/acidizing more difficult","Deepening not easy","Requires more rig time"}, "EQ.CASING", "EQ.LINER", "EQ.SCREEN"),
        O("A.PERFLINER", Layer.Interface, "Perforated-liner completion", "Pay drilled after production casing is set; liner set, cemented through the pay and perforated.", "10", "1-7",
          new[]{"Adaptable to special drilling techniques (damage / lost circulation)","Gas and water production easy to control","Selective fracturing/acidizing easier","Can be easily deepened","Controls most sand (liner obstructs sand movement)"},
          new[]{"Casing, cement and perforating cost may be significant for long zones","Log interpretation critical","Requires more rig time","Good liner cementing more difficult than first-stage casing cementing"}, "EQ.CASING", "EQ.LINER"),

        // ---- Layer B: single-zone flow configuration (pp.11-16)
        O("B.CASING", Layer.Flow, "Production through production casing", "Well produces through the casing.", "11", "1-8",
          new[]{"Suited to high production rates with medium/low closed-in flowing pressures"}, new[]{"Casing exposed to well fluids and pressure (no tubing)"}, "EQ.CASING", "EQ.XTREE"),
        O("B.CASING_TUBING", Layer.Flow, "Production through casing and tubing", "Flow through both annulus and tubing at the same time.", "11-12", "1-9",
          new[]{"Better flow efficiency","Circulation of kill fluids, corrosion inhibitors or paraffin solvents","Multiple flow paths for artificial lift","Protects casing","Allows BHP monitoring"}, new[]{"Lower production rate than casing flow"}, "EQ.TUBING", "EQ.NOGO", "EQ.FLOWCPL"),
        O("B.PUMP", Layer.Flow, "Production by pumping", "Tubing run with pump seating nipple below the working fluid level.", "12", "1-10",
          new[]{"Artificial lift for wells that cannot flow naturally"}, new[]{"Needs pump sizing data not in the PDF"}, "EQ.TUBING", "EQ.PUMPNIP", "EQ.ANCHOR", "EQ.RODS"),
        O("B.TUBING_PACKER", Layer.Flow, "Production through tubing with packer", "Tubing and a single production packer.", "12", "1-11",
          new[]{"Improves or stabilizes flow","Protects casing from fluids/pressure","Contains pressure with lift or safety shut-in systems","Holds annular kill fluid"}, new[]{"Maximum rate lower than casing flow or casing+tubing flow","A tubing leak may raise casing pressure"}, "EQ.TUBING", "EQ.PKR.RET", "EQ.SLEEVE", "EQ.LANDING", "EQ.NOGO", "EQ.FLOWCPL", "EQ.SSSV"),
        O("B.GASLIFT", Layer.Flow, "Gas-lift completion", "For low-pressure formations: gas injected via the annulus and lift mandrels reduces the hydrostatic column (or injected via tubing, produced through annulus).", "16", "1-12",
          new[]{"Lifts fluids where formation pressure cannot reach surface"}, new[]{"Feasibility needs lift-gas supply, injection pressure and valve design (not in the PDF)"}, "EQ.TUBING", "EQ.PKR.RET", "EQ.GLMANDREL", "EQ.LANDING"),

        // ---- Layer C: zonal architecture (pp.11-25)
        O("C.SINGLE", Layer.Zonal, "Single-zone completion", "One producing zone (conventional tubular configuration, casing OD > 4 1/2 in).", "11", "", new[]{"Simplest architecture"}, new[]{"One zone only"}),
        O("C.ALTERNATE", Layer.Zonal, "Single-well alternate completion", "Two formations; upper formation produced after the lower is depleted by perforating the tubing opposite it.", "16", "1-13",
          new[]{"Two zones from one string, isolated by dual packer"}, new[]{"Zones are produced sequentially, not simultaneously"}, "EQ.DUALPKR", "EQ.BLAST", "EQ.SLEEVE", "EQ.LANDING"),
        O("C.DUAL_SS_SP", Layer.Zonal, "Dual completion - single string, single packer", "Tubing and annulus flow.", "17", "1-14",
          new[]{"Lowest-cost conventional dual"}, new[]{"Upper zone cannot flow through tubing unless lower zone is blanked off","Casing subject to pressure and corrosion","Only the lower zone can be artificially lifted","Upper-zone sand may stick tubing","Upper-zone workover requires killing the lower zone"}, "EQ.TUBING", "EQ.PKR.RET", "EQ.BLAST", "EQ.LANDING", "EQ.FLOWCPL"),
        O("C.DUAL_XOVER", Layer.Zonal, "Cross-over dual - single string, dual packer", "Tubing and annulus flow; cross-over choke lets the upper zone flow through tubing.", "17", "1-15",
          new[]{"Upper zone can flow through tubing via cross-over choke"}, new[]{"Casing subject to pressure and corrosion","Both zones must be killed for upper-zone workover","No zone can be artificially lifted"}, "EQ.DUALPKR", "EQ.XOVERCHOKE", "EQ.BLAST", "EQ.FLOWCPL"),
        O("C.DUAL_PARALLEL", Layer.Zonal, "Dual completion - parallel strings, multiple packers", "Two parallel tubing strings.", "20", "1-16",
          new[]{"Can lift several zones simultaneously","Concentric and wireline workover practical in all zones"}, new[]{"High cost","Susceptible to tubing and packer leaks","Hesitation to stimulate or work over individual zones"}, "EQ.DUALPKR", "EQ.BLAST", "EQ.LANDING", "EQ.FLOWCPL"),
        O("C.DUAL_PARALLEL_ALT", Layer.Zonal, "Parallel dual with two alternate completions", "Parallel dual strings with two alternate zones (four zones in Fig 1-17).", "20", "1-17",
          new[]{"Four zones from one wellbore with alternate access"}, new[]{"Difficult to treat or reperforate individual zones unless well is killed and tubing pulled"}, "EQ.DUALPKR", "EQ.BLAST", "EQ.LANDING"),
        O("C.TRIPLE", Layer.Zonal, "Triple completion", "Two or three tubing strings with production packers.", "21", "1-18",
          new[]{"High rates from one well; faster payout"}, new[]{"Difficult to install","Possible communication between fluids of the three formations"}, "EQ.TRIPLEPKR", "EQ.DUALPKR", "EQ.BLAST"),
        O("C.PWC", Layer.Zonal, "Permanent well completion (PWC)", "Several strings cemented in one wellbore (originally OD <= 4 1/2 in).", "21", "1-19",
          new[]{"Reduced initial and workover cost","Each zone independent","Communication between strings easily located and eliminated"}, new[]{"Restricted production rate","Corrosion and paraffin control more critical","Higher risk from pressured well fluids","High-rate stimulation more difficult","Long-zone sand control more difficult"}, "EQ.TUBING", "EQ.CASING"),

        // ---- Layer E: perforation methods (pp.32-33)
        O("E.BULLET", Layer.Perforation, "Bullet perforators", "Guns OD >= 3 1/4 in; for compressive strength below ~6,000 psi; run under mud control with BOPs.", "32", "1-22",
          new[]{"May out-penetrate many jet guns in formations below ~2,000 psi"}, new[]{"Cannot pass through tree and tubing","Loses energy when gun clearance exceeds 0.5 in"}, "EQ.GUN.BULLET"),
        O("E.JET", Layer.Perforation, "Jet perforators", "Small guns (2 1/8, 1 11/16 in) usable through tree and tubing; ~12 in penetration quoted.", "32", "1-22",
          new[]{"Through-tubing capable; described as better and safer method","Deeper penetration in hard formations"}, new[]{"Penetration falls with compressive strength (Fig 1-24/25)"}, "EQ.GUN.JET"),
        O("E.HYDRAULIC", Layer.Perforation, "Hydraulic perforators", "High-pressure liquid (+ sand) through 1/4 in choke.", "32-33", "1-22",
          new[]{"Large, non-plugging perforations suited to water-injection wells"}, new[]{"Penetration reduced with compressive strength"}, "EQ.GUN.HYD"),
    };

    public static readonly List<EquipmentDef> Equipment = new()
    {
        E("EQ.CASING", "Production casing", "Tubular", "Last casing run, seated and cemented; may carry flow, tubing and packer.", "25", "1-1"),
        E("EQ.TUBING", "Production tubing", "Tubular", "Production, well control, and passage for measurement instruments.", "25", "1-9"),
        E("EQ.LINER", "Liner", "Tubular", "Hung casing part: cost reduction, sand control, gas coning.", "26", "1-6/1-7"),
        E("EQ.SCREEN", "Screen", "Sand control", "Screen section of screen-and-liner completion.", "9", "1-6", "Slot sizing not covered by the PDF."),
        E("EQ.PKR.PERM", "Permanent packer", "Packer", "Isolates annulus; removable only by milling.", "26", ""),
        E("EQ.PKR.RET", "Retrievable packer", "Packer", "Isolates annulus; mechanically retrievable and reusable.", "26", "1-11"),
        E("EQ.PKR.WEIGHT", "Weight-set packer", "Packer setting", "Slips/cone set by tubing movement, then weight expands the element; low-pressure use.", "28-29", "1-21"),
        E("EQ.PKR.TENSION", "Tension-set packer", "Packer setting", "Set by pulling tension; shallow wells, water injection, stimulation.", "29", ""),
        E("EQ.PKR.ROT", "Rotational-set packer", "Packer setting", "Set by rotating tubing; vertical shallow/medium wells.", "29", ""),
        E("EQ.PKR.HYD", "Hydraulic-set packer", "Packer setting", "Set with tubing pressure against shear plug/ball/equalizing valve; allows landing tree before setting.", "29-30", ""),
        E("EQ.PKR.ELEC", "Electric-set packer", "Packer setting", "Run on wireline; powder charge sets packer.", "30", ""),
        E("EQ.DUALPKR", "Dual packer", "Packer", "Isolates zones with two tubing strings.", "16-20", "1-13/1-16"),
        E("EQ.TRIPLEPKR", "Triple packer", "Packer", "Isolates zones in triple completion.", "21", "1-18"),
        E("EQ.SLEEVE", "Sliding sleeve", "Control", "Nipple above packer to open tubing for circulation/displacement; operated by slickline.", "12, 26", "1-11"),
        E("EQ.SSSV", "Subsurface safety valve", "Safety", "Plugs tubing at depth if surface valves fail (ball, flapper).", "26", ""),
        E("EQ.CHOKE", "Bottom-hole choke / regulator", "Control", "Reduces wellhead flowing pressure to avoid hydrates (ground-seat bean, positive orifice).", "26-27", ""),
        E("EQ.CHECK", "Injection check valve", "Control", "Prevents back-flow in injection wells (stem-and-seat, ball).", "27", ""),
        E("EQ.XTREE", "Christmas tree and wellhead", "Wellhead", "Valves, flanges, nipples controlling internal well pressure.", "27", "1-20"),
        E("EQ.NOGO", "No-go nipple", "Nipple", "Seat for safety tools (bottom-hole choke, safety valve, flow regulator).", "12", "1-9"),
        E("EQ.LANDING", "Selective landing nipple", "Nipple", "Landing profile for flow-control devices.", "16", "1-11"),
        E("EQ.FLOWCPL", "Flow coupling", "Tubular", "Reduces turbulent flow effect.", "12", "1-11"),
        E("EQ.BLAST", "Blast joint", "Tubular", "Thick-wall tubing opposite a producing zone to resist abrasion.", "16", "1-13"),
        E("EQ.XOVERCHOKE", "Cross-over choke", "Control", "Lets upper zone flow through tubing in cross-over dual.", "17", "1-15"),
        E("EQ.GLMANDREL", "Gas-lift mandrel", "Lift", "Admits injected gas into the tubing.", "16", "1-12"),
        E("EQ.PUMPNIP", "Pump seating nipple", "Lift", "Seat for the pump below working fluid level.", "12", "1-10"),
        E("EQ.ANCHOR", "Tubing anchor / anchor-catcher", "Lift", "Anchors tubing in pumping wells.", "15", "1-10"),
        E("EQ.RODS", "Rod string", "Lift", "Transmits motion to the downhole pump.", "15", "1-10"),
        E("EQ.GUN.BULLET", "Bullet gun", "Perforating", "OD >= 3 1/4 in; ~3,300 ft/s; ~5 in penetration quoted.", "32", "1-22"),
        E("EQ.GUN.JET", "Jet gun", "Perforating", "2 1/8 or 1 11/16 in; through-tubing.", "32", "1-22"),
        E("EQ.GUN.HYD", "Hydraulic perforator", "Perforating", "1/4 in choke, high-pressure liquid.", "32-33", "1-22"),
    };

    public static readonly List<DataRequirement> Requirements = new()
    {
        new(){ Id="Q-LITH", Severity=Severity.Critical, RequiredFacts={"lithology"}, Message="Formation lithology is unknown (sandstone / carbonate / other)." , Pages="7"},
        new(){ Id="Q-SAND1", Severity=Severity.Critical, When={T("sand")}, RequiredFacts={"consolidation"}, Message="Sand production is flagged: state whether the formation is consolidated or unconsolidated.", Pages="8-10"},
        new(){ Id="Q-SAND2", Severity=Severity.Advisory, When={T("sand")}, RequiredFacts={"sandSeverity"}, Message="Sand severity (and whether sand is measured or only predicted) is needed to distinguish candidates. Screen design and sand-retention sizing are NOT covered by the PDF.", Pages="8-10"},
        new(){ Id="Q-GAS", Severity=Severity.Advisory, When={T("lowPressure")}, RequiredFacts={"gasLiftSupplyAvailable"}, Message="Gas-lift feasibility needs lift-gas availability, injection pressure/rate and valve design - none of which are in the PDF.", Pages="16"},
        new(){ Id="Q-GAS2", Severity=Severity.Advisory, When={C("liftType", Op.Eq, "gaslift")}, RequiredFacts={"gasLiftSupplyAvailable"}, Message="Gas lift selected: confirm lift-gas availability and pressure.", Pages="16"},
        new(){ Id="Q-CS", Severity=Severity.Advisory, RequiredFacts={"compressiveStrength"}, Message="Formation compressive strength is needed to choose between bullet and jet perforators (Figs 1-24/1-25).", Pages="32,35-36"},
    };

    public static readonly List<Rule> Rules = BuildRules();

    private static List<Rule> BuildRules()
    {
        const SourceStatus P = SourceStatus.PdfSupported, D = SourceStatus.Derived;
        var A = Layer.Interface; var B = Layer.Flow; var Z = Layer.Zonal; var X = Layer.Perforation;
        var F = RuleEffect.Favor; var N = RuleEffect.Penalize; var K = RuleEffect.Exclude;
        return new()
        {
            // ---------- Layer A ----------
            R("A-01",A,"A.OPEN",F,2,"PDF: open hole has greater application in carbonate zones.","7",P,C("lithology",Op.Eq,"carbonate")),
            R("A-02",A,"A.OPEN",F,1,"Open hole is adaptable to special drilling techniques to minimize formation damage / lost circulation.","7",P,T("formationDamage")),
            R("A-03",A,"A.OPEN",N,2,"Limitation: excessive gas/water production is difficult to control.","7",P,T("waterOrGas")),
            R("A-04",A,"A.OPEN",N,2,"Limitation: selective fracturing/acidizing of sections is more difficult.","7",P,T("selectiveStim")),
            R("A-05",A,"A.OPEN",K,0,"Mandatory zonal isolation conflicts with the PDF limitation on selective control in open hole.","7",D,T("isolationMandatory")),
            R("A-06",A,"A.OPEN",N,2,"The PDF gives no sand-control claim for open hole (unlike cased, screen-and-liner, perforated liner).","7-10",D,T("sand")),
            R("A-07",A,"A.OPEN",N,3,"An uncased interval needs a stable formation; formation instability is flagged.","7",D,T("formationInstability")),
            R("A-08",A,"A.OPEN",N,1,"Zonal isolation is flagged and open hole has limited selectivity.","7",D,T("zonalIsolation")),
            R("A-10",A,"A.CASED",F,2,"Advantage: excessive gas/water production can be controlled more easily.","8",P,T("waterOrGas")),
            R("A-11",A,"A.CASED",F,2,"Advantage: can be selectively stimulated.","8",P,T("selectiveStim")),
            R("A-12",A,"A.CASED",F,2,"Advantage: will control most sand and is adaptable to special sand-control techniques.","8",P,T("sand")),
            R("A-13",A,"A.CASED",F,1,"Zonal isolation requirement: selective perforating isolates zones.","8",D,T("zonalIsolation")),
            R("A-14",A,"A.CASED",F,1,"Advantage: adaptable to multiple completion techniques.","8",P,C("zones",Op.Ge,2)),
            R("A-15",A,"A.CASED",N,1,"Limitation: not adaptable to special drilling techniques that minimize formation damage.","8",P,T("formationDamage")),
            R("A-16",A,"A.CASED",N,1,"Limitation: productivity is lower than open-hole completion.","8",P,T("highRate")),
            R("A-20",A,"A.SCREEN",F,3,"PDF: screen-and-liner will control most sand and is adaptable to special sand-control techniques.","9",P,T("sand")),
            R("A-21",A,"A.SCREEN",F,1,"Adaptable to special drilling techniques to minimize formation damage.","9",P,T("formationDamage")),
            R("A-22",A,"A.SCREEN",N,2,"Limitation: excessive gas/water production is difficult to control.","9",P,T("waterOrGas")),
            R("A-23",A,"A.SCREEN",N,2,"Limitation: selective fracturing/acidizing is more difficult.","9",P,T("selectiveStim")),
            R("A-24",A,"A.SCREEN",K,0,"Mandatory zonal isolation conflicts with the PDF limitation on selective control in screen-and-liner.","9",D,T("isolationMandatory")),
            R("A-25",A,"A.SCREEN",N,1,"Zonal isolation is flagged and screen-and-liner has limited selectivity.","9",D,T("zonalIsolation")),
            R("A-26",A,"A.SCREEN",N,1,"Multiple-zone completion figures in the PDF are cased/perforated.","16-24",D,C("zones",Op.Ge,2)),
            R("A-30",A,"A.PERFLINER",F,2,"Advantage: liner obstructs sand movement; adaptable to special sand-control techniques.","10",P,T("sand")),
            R("A-31",A,"A.PERFLINER",F,2,"Advantage: gas and water production easy to control.","10",P,T("waterOrGas")),
            R("A-32",A,"A.PERFLINER",F,2,"Advantage: selective fracturing/acidizing is easier.","10",P,T("selectiveStim")),
            R("A-33",A,"A.PERFLINER",F,1,"Adaptable to special drilling techniques to minimize formation damage.","10",P,T("formationDamage")),
            R("A-34",A,"A.PERFLINER",F,1,"Zonal isolation requirement: cemented, perforated liner isolates zones.","10",D,T("zonalIsolation")),

            // ---------- Layer B (single-zone flow) ----------
            R("B-01",B,"B.CASING",F,2,"Used for high production rates with medium/low closed flowing pressure.","11",P,T("highRate")),
            R("B-02",B,"B.CASING",N,2,"Tubing is used to protect casing from corrosion, abrasion and pressure.","12",P,T("corrosive")),
            R("B-03",B,"B.CASING",K,0,"Pumping requires tubing and a seating nipple.","12",D,C("liftType",Op.Eq,"pump")),
            R("B-04",B,"B.CASING",K,0,"Gas lift requires tubing and lift mandrels.","16",D,C("liftType",Op.Eq,"gaslift")),
            R("B-05",B,"B.CASING",N,1,"Tubing permits circulation of kill fluids, inhibitors, solvents.","12",P,T("difficultWorkover")),
            R("B-06",B,"B.CASING",N,2,"Packer/tubing used with safety shut-in systems.","12",D,T("safetyShutIn")),
            R("B-10",B,"B.CASING_TUBING",F,1,"Tubing protects casing from corrosion.","12",P,T("corrosive")),
            R("B-11",B,"B.CASING_TUBING",F,1,"Tubing allows circulation of kill fluids / solvents.","12",P,T("difficultWorkover")),
            R("B-12",B,"B.CASING_TUBING",N,1,"Production rate is lower than with casing-only flow.","11-12",P,T("highRate")),
            R("B-13",B,"B.CASING_TUBING",F,1,"Tubing provides multiple flow paths for artificial-lift systems.","12",P,T("artificialLift")),
            R("B-20",B,"B.PUMP",K,0,"No pumping requirement (lift type: none).","12",D,C("liftType",Op.Eq,"none")),
            R("B-21",B,"B.PUMP",K,0,"Lift type is gas lift.","16",D,C("liftType",Op.Eq,"gaslift")),
            R("B-22",B,"B.PUMP",F,3,"Pumping lift selected.","12",P,C("liftType",Op.Eq,"pump")),
            R("B-23",B,"B.PUMP",F,1,"Low pressure with undecided lift: pumping is a candidate (not a PDF rule).","12",D,T("lowPressure"),C("liftType",Op.Eq,"undecided")),
            R("B-30",B,"B.TUBING_PACKER",F,2,"Packer protects casing from well fluids and pressure.","12",P,T("corrosive")),
            R("B-31",B,"B.TUBING_PACKER",F,2,"Packer contains pressure with a safety shut-in system.","12",P,T("safetyShutIn")),
            R("B-32",B,"B.TUBING_PACKER",F,1,"Packer holds annular well-killing fluid.","12",P,T("difficultWorkover")),
            R("B-33",B,"B.TUBING_PACKER",N,2,"Maximum production rate is lower than casing flow or casing+tubing flow.","12",P,T("highRate")),
            R("B-40",B,"B.GASLIFT",K,0,"No lift required (lift type: none).","16",D,C("liftType",Op.Eq,"none")),
            R("B-41",B,"B.GASLIFT",K,0,"Lift type is pumping.","12",D,C("liftType",Op.Eq,"pump")),
            R("B-42",B,"B.GASLIFT",F,3,"PDF: gas lift is used in low-pressure formations that cannot raise fluids to surface.","16",P,T("lowPressure")),
            R("B-43",B,"B.GASLIFT",F,3,"Gas lift selected.","16",P,C("liftType",Op.Eq,"gaslift")),

            // ---------- Layer C (zonal) ----------
            R("C-01",Z,"C.SINGLE",K,0,"Single-zone architecture cannot serve more than one zone.","11",D,C("zones",Op.Ge,2)),
            R("C-02",Z,"C.SINGLE",F,2,"One productive zone.","11",P,C("zones",Op.Eq,1)),
            R("C-10",Z,"C.ALTERNATE",K,0,"Alternate completion serves exactly two formations.","16",D,C("zones",Op.Ne,2)),
            R("C-11",Z,"C.ALTERNATE",K,0,"Alternate completion produces zones sequentially, not simultaneously.","16",P,T("simultaneous")),
            R("C-12",Z,"C.ALTERNATE",F,3,"Two formations produced alternately.","16",P,C("zones",Op.Eq,2),C("simultaneous",Op.Eq,false)),
            R("C-20",Z,"C.DUAL_SS_SP",K,0,"Dual completion serves exactly two zones.","17",D,C("zones",Op.Ne,2)),
            R("C-21",Z,"C.DUAL_SS_SP",K,0,"Limitation: only the lower zone can be artificially lifted.","17",P,T("liftAllZones")),
            R("C-22",Z,"C.DUAL_SS_SP",N,2,"Limitation: upper-zone workover requires killing the lower zone.","17",P,T("zoneWorkover")),
            R("C-23",Z,"C.DUAL_SS_SP",N,2,"Limitation: casing subject to pressure and corrosion.","17",P,T("corrosive")),
            R("C-24",Z,"C.DUAL_SS_SP",F,1,"Lowest-cost conventional dual (qualitative; no cost data in PDF).","17",P,C("zones",Op.Eq,2),T("simultaneous")),
            R("C-30",Z,"C.DUAL_XOVER",K,0,"Dual completion serves exactly two zones.","17",D,C("zones",Op.Ne,2)),
            R("C-31",Z,"C.DUAL_XOVER",K,0,"Limitation: no zone can be artificially lifted (pump selected).","17",P,C("liftType",Op.Eq,"pump")),
            R("C-32",Z,"C.DUAL_XOVER",K,0,"Limitation: no zone can be artificially lifted (gas lift selected).","17",P,C("liftType",Op.Eq,"gaslift")),
            R("C-33",Z,"C.DUAL_XOVER",N,2,"Limitation: both zones must be killed for upper-zone workover.","17",P,T("zoneWorkover")),
            R("C-34",Z,"C.DUAL_XOVER",N,2,"Limitation: casing subject to pressure and corrosion.","17",P,T("corrosive")),
            R("C-35",Z,"C.DUAL_XOVER",F,1,"Cross-over choke permits upper zone to flow through tubing.","17",P,C("zones",Op.Eq,2),T("simultaneous")),
            R("C-40",Z,"C.DUAL_PARALLEL",K,0,"Dual completion serves exactly two zones.","20",D,C("zones",Op.Ne,2)),
            R("C-41",Z,"C.DUAL_PARALLEL",F,2,"Advantage: can lift several zones simultaneously.","20",P,T("liftAllZones")),
            R("C-42",Z,"C.DUAL_PARALLEL",F,1,"Advantage: concentric and wireline workover practical in all zones.","20",P,T("zoneWorkover")),
            R("C-43",Z,"C.DUAL_PARALLEL",F,1,"Separate strings give independent zone monitoring (derived).","20",D,T("independentMonitoring")),
            R("C-44",Z,"C.DUAL_PARALLEL",N,1,"Limitations: high cost; susceptibility to tubing/packer leaks (qualitative).","20",P,C("zones",Op.Eq,2)),
            R("C-50",Z,"C.DUAL_PARALLEL_ALT",K,0,"Configuration in Fig 1-17 serves three or four zones.","20",D,C("zones",Op.Lt,3)),
            R("C-51",Z,"C.DUAL_PARALLEL_ALT",F,2,"Fig 1-17 shows four zones.","20",D,C("zones",Op.Eq,4)),
            R("C-52",Z,"C.DUAL_PARALLEL_ALT",F,2,"Alternate zones produced after primary zones.","20",P,C("simultaneous",Op.Eq,false)),
            R("C-53",Z,"C.DUAL_PARALLEL_ALT",N,2,"Limitation: individual zone treatment/reperforation needs well kill and tubing pull.","20",P,T("zoneWorkover")),
            R("C-60",Z,"C.TRIPLE",K,0,"Triple completion serves exactly three zones.","21",D,C("zones",Op.Ne,3)),
            R("C-61",Z,"C.TRIPLE",F,2,"High rates from one well; faster payout.","21",P,T("simultaneous")),
            R("C-62",Z,"C.TRIPLE",F,1,"High production rate requirement.","21",P,T("highRate")),
            R("C-63",Z,"C.TRIPLE",N,2,"Limitation: possible communication between fluids of the formations.","21",P,C("fluidsCompatible",Op.Eq,false)),
            R("C-70",Z,"C.PWC",K,0,"PWC is a multi-string multi-zone concept.","21",D,C("zones",Op.Lt,2)),
            R("C-71",Z,"C.PWC",N,3,"Limitation: restricted production rate.","21",P,T("highRate")),
            R("C-72",Z,"C.PWC",N,1,"Limitation: corrosion and paraffin control more critical.","21",P,T("corrosive")),
            R("C-73",Z,"C.PWC",N,1,"Limitation: high-rate stimulation more difficult.","21",P,T("selectiveStim")),
            R("C-74",Z,"C.PWC",F,1,"Advantages: reduced cost; each zone independent.","21",P,C("zones",Op.Ge,2)),
            R("C-75",Z,"C.PWC",F,1,"Each zone can be worked on without disturbing others.","21",P,T("zoneWorkover")),

            // ---------- Layer E (perforating) ----------
            R("E-01",X,"E.BULLET",K,0,"Bullet guns are applicable below ~6,000 psi compressive strength.","32",P,C("compressiveStrength",Op.Ge,6000)),
            R("E-02",X,"E.BULLET",K,0,"Bullet guns (OD >= 3 1/4 in) cannot pass through tree and tubing.","32",P,T("throughTubing")),
            R("E-03",X,"E.BULLET",F,1,"Bullet guns may out-penetrate many jets below ~2,000 psi.","32,35",P,C("compressiveStrength",Op.Lt,2000)),
            R("E-10",X,"E.JET",F,2,"Small jet guns pass through tree and tubing.","32",P,T("throughTubing")),
            R("E-11",X,"E.JET",F,1,"Jets penetrate deeper than bullets in hard formations.","35",P,C("compressiveStrength",Op.Ge,2000)),
            R("E-12",X,"E.JET",F,1,"Jet perforating is described as the better and safer general method.","32",P,C("objective",Op.Ne,"injection")),
            R("E-20",X,"E.HYDRAULIC",F,3,"Hydraulic perforators are used for water-injection wells (large non-plugging perforations).","32-33",P,C("objective",Op.Eq,"injection")),
            R("E-21",X,"E.HYDRAULIC",N,1,"Hydraulic perforating is described only for injection wells.","33",D,C("objective",Op.Ne,"injection")),
        };
    }
}
