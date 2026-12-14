namespace WCI.Core;

public sealed class RuleHit
{
    public Rule Rule { get; set; } = new();
    public string Matched => string.Join(" AND ", Rule.Conditions);
}

public sealed class OptionEvaluation
{
    public CompletionOption Option { get; set; } = new();
    public double Score { get; set; }
    /// <summary>Documented: Clamp(50 + 8 * Score, 0, 100); 0 when excluded. A qualitative index, not a probability.</summary>
    public int Suitability { get; set; }
    public bool Excluded { get; set; }
    public List<RuleHit> Hits { get; set; } = new();
    public string ExclusionReason => Excluded ? string.Join("; ", Hits.Where(h => h.Rule.Effect == RuleEffect.Exclude).Select(h => $"{h.Rule.Reason} (p.{h.Rule.Pages}, {h.Rule.Status})")) : "";
}

public enum LayerStatus { Decided, Ambiguous, Unconstrained, NoFeasible, NotApplicable }
public enum OverallStatus { Recommended, Provisional, InsufficientInformation, NoFeasibleOption }

public sealed class LayerResult
{
    public Layer Layer { get; set; }
    public LayerStatus Status { get; set; }
    public string Note { get; set; } = "";
    public List<OptionEvaluation> Ranked { get; set; } = new();
    public List<OptionEvaluation> Rejected { get; set; } = new();
    /// <summary>Null when no input condition discriminates between candidates (Unconstrained): the engine will not pick arbitrarily.</summary>
    public OptionEvaluation? Top => Status == LayerStatus.Unconstrained ? null : Ranked.FirstOrDefault();
}

public sealed class MissingItem
{
    public string Id { get; set; } = "";
    public Severity Severity { get; set; }
    public string Message { get; set; } = "";
    public string Pages { get; set; } = "";
}

public sealed class AssemblyCandidate
{
    public string Label { get; set; } = "";
    public string? InterfaceId { get; set; }
    public string? FlowId { get; set; }
    public string? ZonalId { get; set; }
    public string? PerforationId { get; set; }
    public int Suitability { get; set; }
    public List<string> Warnings { get; set; } = new();
    public List<string> EquipmentIds { get; set; } = new();
    public IEnumerable<string> OptionIds => new[] { InterfaceId, FlowId, ZonalId, PerforationId }.Where(x => x != null).Select(x => x!);
}

public sealed class RecommendationResult
{
    public OverallStatus Status { get; set; }
    public string StatusMessage { get; set; } = "";
    public Dictionary<Layer, LayerResult> Layers { get; set; } = new();
    public List<MissingItem> Missing { get; set; } = new();
    public List<string> Assumptions { get; set; } = new();
    public AssemblyCandidate? Primary { get; set; }
    public List<AssemblyCandidate> Alternatives { get; set; } = new();
    public Dictionary<string, object?> Facts { get; set; } = new();
    public string Disclaimer { get; set; } = "Preliminary decision-support output derived from an educational reference. It is NOT a field-ready approved design; safety-critical choices require review by a qualified completion engineer.";
}
