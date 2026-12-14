using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WCI.Core;

namespace WCI.Data;

public class ProjectEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string WellName { get; set; } = "";
    public string Field { get; set; } = "";
    public int Revision { get; set; } = 1;
    public string InputJson { get; set; } = "";
    public string? ResultJson { get; set; }
    public string? CalcJson { get; set; }
    public string? OverridesJson { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

public class ReportEntity
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int Revision { get; set; }
    public string Format { get; set; } = "";
    public string Path { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Knowledge rows store the JSON of the Core models, so new methods/rules can be added by inserting rows.</summary>
public class KnowledgeRow { public string Id { get; set; } = ""; public string Json { get; set; } = ""; }
public class OptionRow : KnowledgeRow { }
public class RuleRow : KnowledgeRow { }
public class RequirementRow : KnowledgeRow { }
public class EquipmentRow : KnowledgeRow { }

public class WciDbContext : DbContext
{
    private readonly string _path;
    public WciDbContext(string path) => _path = path;
    public DbSet<ProjectEntity> Projects => Set<ProjectEntity>();
    public DbSet<ReportEntity> Reports => Set<ReportEntity>();
    public DbSet<OptionRow> Options => Set<OptionRow>();
    public DbSet<RuleRow> Rules => Set<RuleRow>();
    public DbSet<RequirementRow> Requirements => Set<RequirementRow>();
    public DbSet<EquipmentRow> Equipment => Set<EquipmentRow>();

    protected override void OnConfiguring(DbContextOptionsBuilder o) => o.UseSqlite($"Data Source={_path}");
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<OptionRow>().HasKey(x => x.Id);
        b.Entity<RuleRow>().HasKey(x => x.Id);
        b.Entity<RequirementRow>().HasKey(x => x.Id);
        b.Entity<EquipmentRow>().HasKey(x => x.Id);
    }
}

public sealed class DbKnowledge : IKnowledgeSource
{
    private static readonly JsonSerializerOptions J = new() { PropertyNameCaseInsensitive = true };
    public IReadOnlyList<CompletionOption> Options { get; private set; } = new List<CompletionOption>();
    public IReadOnlyList<Rule> Rules { get; private set; } = new List<Rule>();
    public IReadOnlyList<DataRequirement> Requirements { get; private set; } = new List<DataRequirement>();
    public IReadOnlyList<EquipmentDef> Equipment { get; private set; } = new List<EquipmentDef>();

    /// <summary>Creates the schema, seeds the built-in PDF knowledge once, then loads everything from SQLite.</summary>
    public static DbKnowledge Load(string dbPath)
    {
        using var db = new WciDbContext(dbPath);
        db.Database.EnsureCreated();
        if (!db.Rules.Any())
        {
            db.Options.AddRange(SeedData.Options.Select(o => new OptionRow { Id = o.Id, Json = JsonSerializer.Serialize(o) }));
            db.Rules.AddRange(SeedData.Rules.Select(r => new RuleRow { Id = r.Id, Json = JsonSerializer.Serialize(r) }));
            db.Requirements.AddRange(SeedData.Requirements.Select(r => new RequirementRow { Id = r.Id, Json = JsonSerializer.Serialize(r) }));
            db.Equipment.AddRange(SeedData.Equipment.Select(e => new EquipmentRow { Id = e.Id, Json = JsonSerializer.Serialize(e) }));
            db.SaveChanges();
        }
        return new DbKnowledge
        {
            Options = db.Options.AsEnumerable().Select(x => JsonSerializer.Deserialize<CompletionOption>(x.Json, J)!).ToList(),
            Rules = db.Rules.AsEnumerable().Select(x => JsonSerializer.Deserialize<Rule>(x.Json, J)!).ToList(),
            Requirements = db.Requirements.AsEnumerable().Select(x => JsonSerializer.Deserialize<DataRequirement>(x.Json, J)!).ToList(),
            Equipment = db.Equipment.AsEnumerable().Select(x => JsonSerializer.Deserialize<EquipmentDef>(x.Json, J)!).ToList(),
        };
    }
}

public sealed class ProjectRepository
{
    private readonly string _path;
    private static readonly JsonSerializerOptions J = new() { WriteIndented = false, PropertyNameCaseInsensitive = true };
    public ProjectRepository(string dbPath) { _path = dbPath; using var db = new WciDbContext(dbPath); db.Database.EnsureCreated(); }

    public static string Serialize<T>(T v) => JsonSerializer.Serialize(v, J);
    public static T? Deserialize<T>(string? json) => string.IsNullOrEmpty(json) ? default : JsonSerializer.Deserialize<T>(json, J);

    public List<ProjectEntity> List() { using var db = new WciDbContext(_path); return db.Projects.OrderByDescending(p => p.UpdatedUtc).ToList(); }

    public ProjectEntity Save(int? id, string name, WellInput input, object? result, object? calc, Dictionary<string, double>? overrides)
    {
        using var db = new WciDbContext(_path);
        var e = id.HasValue ? db.Projects.Find(id.Value) : null;
        if (e == null) { e = new ProjectEntity(); db.Projects.Add(e); } else e.Revision++;
        e.Name = string.IsNullOrWhiteSpace(name) ? (string.IsNullOrWhiteSpace(input.WellName) ? "Untitled" : input.WellName) : name;
        e.WellName = input.WellName; e.Field = input.Field;
        e.InputJson = Serialize(input); e.ResultJson = result == null ? null : Serialize(result);
        e.CalcJson = calc == null ? null : Serialize(calc); e.OverridesJson = overrides == null ? null : Serialize(overrides);
        e.UpdatedUtc = DateTime.UtcNow;
        db.SaveChanges();
        return e;
    }

    public ProjectEntity Duplicate(int id)
    {
        using var db = new WciDbContext(_path);
        var src = db.Projects.Find(id) ?? throw new InvalidOperationException("Project not found.");
        var copy = new ProjectEntity { Name = src.Name + " (copy)", WellName = src.WellName, Field = src.Field, InputJson = src.InputJson, ResultJson = src.ResultJson, CalcJson = src.CalcJson, OverridesJson = src.OverridesJson };
        db.Projects.Add(copy); db.SaveChanges(); return copy;
    }

    public void Delete(int id) { using var db = new WciDbContext(_path); var e = db.Projects.Find(id); if (e != null) { db.Projects.Remove(e); db.SaveChanges(); } }
    public ProjectEntity? Get(int id) { using var db = new WciDbContext(_path); return db.Projects.Find(id); }

    public void RecordReport(int projectId, int revision, string format, string path)
    { using var db = new WciDbContext(_path); db.Reports.Add(new ReportEntity { ProjectId = projectId, Revision = revision, Format = format, Path = path }); db.SaveChanges(); }
}
