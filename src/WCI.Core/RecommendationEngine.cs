namespace WCI.Core;

/// <summary>Explainable, rule-based, layered selection. Exclusion rules are hard constraints: no score can override them.</summary>
public sealed class RecommendationEngine
{
    private readonly IKnowledgeSource _k;
    public RecommendationEngine(IKnowledgeSource knowledge) => _k = knowledge;

    public const double AmbiguityGap = 1.0;      // top-two score gap <= this => layer is Ambiguous
    public static int ToSuitability(double score) => (int)Math.Round(Math.Clamp(50 + 8 * score, 0, 100));

    public RecommendationResult Evaluate(WellInput w)
    {
        var res = new RecommendationResult();
        var facts = FactBuilder.Build(w, res.Assumptions);
        res.Facts = facts;
        int zones = (int)facts["zones"]!;

        // ---- data requirements
        foreach (var q in _k.Requirements)
        {
            if (q.When.Any() && !q.When.All(c => FactBuilder.Matches(c, facts))) continue;
            if (q.RequiredFacts.Any(rf => !facts.TryGetValue(rf, out var v) || v is null))
                res.Missing.Add(new MissingItem { Id = q.Id, Severity = q.Severity, Message = q.Message, Pages = q.Pages });
        }

        // ---- layers
        res.Layers[Layer.Interface] = EvalLayer(Layer.Interface, facts);
        res.Layers[Layer.Flow] = zones == 1
            ? EvalLayer(Layer.Flow, facts)
            : new LayerResult { Layer = Layer.Flow, Status = LayerStatus.NotApplicable, Note = "Multiple zones: flow paths are defined by the zonal configuration (Layer C)." };
        res.Layers[Layer.Zonal] = EvalLayer(Layer.Zonal, facts);
        res.Layers[Layer.Perforation] = EvalPerf(res.Layers[Layer.Interface].Top?.Option.Id, facts);

        // ---- overall status
        var applicable = res.Layers.Values.Where(l => l.Status != LayerStatus.NotApplicable).ToList();
        bool anyCriticalMissing = res.Missing.Any(m => m.Severity == Severity.Critical);
        var iface = res.Layers[Layer.Interface];
        bool ifaceWeak = iface.Status is LayerStatus.Ambiguous or LayerStatus.Unconstrained;
        if (applicable.Any(l => l.Status == LayerStatus.NoFeasible))
        {
            res.Status = OverallStatus.NoFeasibleOption;
            var bad = applicable.First(l => l.Status == LayerStatus.NoFeasible);
            res.StatusMessage = $"No feasible option in layer {bad.Layer}: every candidate violates a hard constraint (see Rejected list).";
        }
        else if ((ifaceWeak || res.Layers[Layer.Zonal].Status == LayerStatus.Ambiguous) && anyCriticalMissing)
        {
            res.Status = OverallStatus.InsufficientInformation;
            res.StatusMessage = "Insufficient Engineering Information: the top candidates cannot be separated and critical data is missing.";
        }
        else if (anyCriticalMissing || ifaceWeak || applicable.Any(l => l.Status == LayerStatus.Ambiguous))
        {
            res.Status = OverallStatus.Provisional;
            res.StatusMessage = iface.Status == LayerStatus.Unconstrained
                ? "Provisional: no entered condition discriminates between reservoir-interface types (open / cased / screen / perforated liner) - supply more data."
                : "Provisional recommendation: close scores or missing data - see the data requests.";
        }
        else { res.Status = OverallStatus.Recommended; res.StatusMessage = "Recommendation supported by the evaluated rules."; }

        if (res.Status is OverallStatus.NoFeasibleOption or OverallStatus.InsufficientInformation) return res;

        // ---- assemblies
        res.Primary = Compose("Primary", res.Layers[Layer.Interface].Top?.Option.Id, res.Layers[Layer.Flow].Top?.Option.Id,
                              res.Layers[Layer.Zonal].Top?.Option.Id, res.Layers[Layer.Perforation].Top?.Option.Id, res, facts);
        var alts = new List<AssemblyCandidate>();
        foreach (var a in (iface.Status == LayerStatus.Unconstrained ? new List<OptionEvaluation>() : iface.Ranked).Skip(1).Take(2))
        {
            var perf = a.Option.Id is "A.CASED" or "A.PERFLINER" ? EvalPerf(a.Option.Id, facts).Top?.Option.Id : null;
            alts.Add(Compose($"Alternative interface: {a.Option.Name}", a.Option.Id, res.Primary.FlowId, res.Primary.ZonalId, perf, res, facts));
        }
        foreach (var z in res.Layers[Layer.Zonal].Ranked.Skip(1).Take(1))
            alts.Add(Compose($"Alternative zonal layout: {z.Option.Name}", res.Primary.InterfaceId, res.Primary.FlowId, z.Option.Id, res.Primary.PerforationId, res, facts));
        if (res.Layers[Layer.Flow].Ranked.Count > 1)
            alts.Add(Compose($"Alternative flow path: {res.Layers[Layer.Flow].Ranked[1].Option.Name}", res.Primary.InterfaceId, res.Layers[Layer.Flow].Ranked[1].Option.Id, res.Primary.ZonalId, res.Primary.PerforationId, res, facts));
        res.Alternatives = alts.OrderByDescending(a => a.Suitability).Take(3).ToList();
        return res;
    }

    private LayerResult EvalLayer(Layer layer, Dictionary<string, object?> facts)
    {
        var lr = new LayerResult { Layer = layer };
        foreach (var opt in _k.Options.Where(o => o.Layer == layer)) { var ev = Evaluate(opt, facts); (ev.Excluded ? lr.Rejected : lr.Ranked).Add(ev); }
        lr.Ranked = lr.Ranked.OrderByDescending(e => e.Score).ThenBy(e => e.Option.Id).ToList();
        Finish(lr);
        return lr;
    }

    private LayerResult EvalPerf(string? interfaceId, Dictionary<string, object?> facts)
    {
        if (interfaceId is not ("A.CASED" or "A.PERFLINER"))
            return new LayerResult { Layer = Layer.Perforation, Status = LayerStatus.NotApplicable, Note = "Perforating strategy applies only to cased-hole or perforated-liner interfaces." };
        return EvalLayer(Layer.Perforation, facts);
    }

    private static void Finish(LayerResult lr)
    {
        if (lr.Ranked.Count == 0) { lr.Status = LayerStatus.NoFeasible; return; }
        if (lr.Ranked.All(r => r.Hits.Count == 0)) { lr.Status = LayerStatus.Unconstrained; lr.Note = "No entered condition discriminates between these candidates; no option is preselected."; return; }
        bool tie = lr.Ranked.Count > 1 && lr.Ranked[0].Score - lr.Ranked[1].Score <= AmbiguityGap;
        lr.Status = tie ? LayerStatus.Ambiguous : LayerStatus.Decided;
        if (tie) lr.Note = $"Top candidates within {AmbiguityGap:0.#} score point: {string.Join(", ", lr.Ranked.TakeWhile(r => lr.Ranked[0].Score - r.Score <= AmbiguityGap).Select(r => r.Option.Name))}.";
    }

    private OptionEvaluation Evaluate(CompletionOption opt, Dictionary<string, object?> facts)
    {
        var ev = new OptionEvaluation { Option = opt };
        foreach (var r in _k.Rules.Where(r => r.OptionId == opt.Id))
        {
            if (!r.Conditions.All(c => FactBuilder.Matches(c, facts))) continue;
            ev.Hits.Add(new RuleHit { Rule = r });
            if (r.Effect == RuleEffect.Exclude) ev.Excluded = true;
            else ev.Score += r.Effect == RuleEffect.Favor ? r.Weight : -r.Weight;
        }
        ev.Suitability = ev.Excluded ? 0 : ToSuitability(ev.Score);
        return ev;
    }

    private AssemblyCandidate Compose(string label, string? a, string? b, string? c, string? e, RecommendationResult res, Dictionary<string, object?> facts)
    {
        var asm = new AssemblyCandidate { Label = label, InterfaceId = a, FlowId = b, ZonalId = c, PerforationId = e };
        var scores = new List<int>();
        foreach (var id in asm.OptionIds)
        {
            var opt = _k.Options.First(o => o.Id == id);
            scores.Add(Evaluate(opt, facts).Suitability);
            asm.EquipmentIds.AddRange(opt.EquipmentIds);
        }
        asm.EquipmentIds = asm.EquipmentIds.Distinct().ToList();
        asm.Suitability = scores.Count == 0 ? 0 : scores.Min();   // weakest-link rule
        // Compatibility (Derived): multi-zone PDF figures are all cased/perforated.
        if (c is not null and not "C.SINGLE" && a is "A.OPEN" or "A.SCREEN")
            asm.Warnings.Add("Multi-zone configurations in the PDF (Figs 1-13 to 1-19) are drawn in cased/perforated completions; an open-hole or screen interface with packers is not shown - verify.");
        if (b == "B.GASLIFT") asm.Warnings.Add("Gas-lift feasibility is conditional on data not in the PDF (lift gas, pressure, valve design).");
        return asm;
    }

    /// <summary>"Why this completion?" - generated from the fired rules, never from templates.</summary>
    public Explanation Explain(RecommendationResult res, AssemblyCandidate asm)
    {
        var ex = new Explanation { Title = asm.Label };
        foreach (var id in asm.OptionIds)
        {
            var layer = res.Layers.Values.FirstOrDefault(l => l.Ranked.Concat(l.Rejected).Any(x => x.Option.Id == id));
            var ev = layer?.Ranked.Concat(layer.Rejected).First(x => x.Option.Id == id);
            if (ev == null) continue;
            foreach (var h in ev.Hits)
            {
                var line = $"[{ev.Option.Name}] {h.Rule.Reason}  (when {h.Matched}; p.{h.Rule.Pages}; {h.Rule.Status})";
                (h.Rule.Effect == RuleEffect.Favor ? ex.Supporting : ex.Limiting).Add(line);
            }
            ex.AppliedPdfCriteria.AddRange(ev.Hits.Where(h => h.Rule.Status == SourceStatus.PdfSupported).Select(h => $"R {h.Rule.Id}: {h.Rule.Reason} (p.{h.Rule.Pages})"));
            ex.Advantages.AddRange(ev.Option.Advantages.Select(x => $"{ev.Option.Name}: {x} (p.{ev.Option.Pages}, Fig {ev.Option.Figure})"));
            ex.Limitations.AddRange(ev.Option.Limitations.Select(x => $"{ev.Option.Name}: {x} (p.{ev.Option.Pages})"));
            if (layer != null)
                foreach (var o in layer.Ranked.Where(x => x.Option.Id != id).Select(x => $"{x.Option.Name}: score {x.Score:+0.#;-0.#;0} vs {ev.Score:+0.#;-0.#;0}").Concat(
                         layer.Rejected.Select(x => $"{x.Option.Name}: REJECTED - {x.ExclusionReason}")))
                    ex.WhyOthersRankedLower.Add($"[Layer {layer.Layer}] {o}");
        }
        ex.MissingOrAssumed.AddRange(res.Missing.Select(m => $"{m.Severity}: {m.Message}"));
        ex.MissingOrAssumed.AddRange(res.Assumptions);
        ex.FurtherEvaluation.Add("Mechanical design (casing/tubing/packer ratings, burst/collapse/tension) is outside the PDF and must be done with validated references.");
        if (asm.InterfaceId is "A.SCREEN" or "A.CASED" or "A.PERFLINER" && res.Facts.TryGetValue("sand", out var s) && s is true)
            ex.FurtherEvaluation.Add("Sand control: screen/slot sizing and sand-retention design are NOT in the PDF; particle-size data and a dedicated sand-control design are required.");
        ex.FurtherEvaluation.AddRange(asm.Warnings);
        return ex;
    }
}

public sealed class Explanation
{
    public string Title { get; set; } = "";
    public List<string> Supporting { get; set; } = new();
    public List<string> Limiting { get; set; } = new();
    public List<string> AppliedPdfCriteria { get; set; } = new();
    public List<string> Advantages { get; set; } = new();
    public List<string> Limitations { get; set; } = new();
    public List<string> WhyOthersRankedLower { get; set; } = new();
    public List<string> MissingOrAssumed { get; set; } = new();
    public List<string> FurtherEvaluation { get; set; } = new();
}
