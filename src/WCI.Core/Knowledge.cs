namespace WCI.Core;

public enum Layer { Interface = 0, Flow = 1, Zonal = 2, Perforation = 4 }
public enum RuleEffect { Favor, Penalize, Exclude }
public enum SourceStatus { PdfSupported, Derived, ExternallyVerified, Unverified }
public enum Op { Eq, Ne, Gt, Ge, Lt, Le }
public enum Severity { Critical, Advisory }

public sealed class CompletionOption
{
    public string Id { get; set; } = "";
    public Layer Layer { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Pages { get; set; } = "";
    public string Figure { get; set; } = "";
    public List<string> Advantages { get; set; } = new();
    public List<string> Limitations { get; set; } = new();
    public List<string> EquipmentIds { get; set; } = new();
}

public sealed class Condition
{
    public string Fact { get; set; } = "";
    public Op Op { get; set; }
    public string Value { get; set; } = "";
    public Condition() { }
    public Condition(string fact, Op op, string value) { Fact = fact; Op = op; Value = value; }
    public override string ToString() => $"{Fact} {Op} {Value}";
}

public sealed class Rule
{
    public string Id { get; set; } = "";
    public Layer Layer { get; set; }
    public string OptionId { get; set; } = "";
    public RuleEffect Effect { get; set; }
    /// <summary>Score weight (ignored for Exclude). Scale: 1 minor, 2 stated advantage/limitation, 3 explicit applicability.</summary>
    public double Weight { get; set; }
    public List<Condition> Conditions { get; set; } = new();
    public string Reason { get; set; } = "";
    public string Pages { get; set; } = "";
    public SourceStatus Status { get; set; }
}

public sealed class DataRequirement
{
    public string Id { get; set; } = "";
    public Severity Severity { get; set; }
    public List<Condition> When { get; set; } = new();
    public List<string> RequiredFacts { get; set; } = new();
    public string Message { get; set; } = "";
    public string Pages { get; set; } = "";
}

public sealed class EquipmentDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string Symbol { get; set; } = "";
    public string Pages { get; set; } = "";
    public string Figure { get; set; } = "";
    public string Limitations { get; set; } = "";
    /// <summary>The PDF gives no dimensions/ratings; these stay null unless the user supplies them.</summary>
    public double? OdIn { get; set; }
    public double? PressureRatingPsi { get; set; }
}

public interface IKnowledgeSource
{
    IReadOnlyList<CompletionOption> Options { get; }
    IReadOnlyList<Rule> Rules { get; }
    IReadOnlyList<DataRequirement> Requirements { get; }
    IReadOnlyList<EquipmentDef> Equipment { get; }
}

public sealed class CodeKnowledge : IKnowledgeSource
{
    public IReadOnlyList<CompletionOption> Options => SeedData.Options;
    public IReadOnlyList<Rule> Rules => SeedData.Rules;
    public IReadOnlyList<DataRequirement> Requirements => SeedData.Requirements;
    public IReadOnlyList<EquipmentDef> Equipment => SeedData.Equipment;
}
