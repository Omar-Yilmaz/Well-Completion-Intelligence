using System.Text.Json;

namespace WCI.Calculations;

public enum ChartStatus { Ok, DatasetNotLoaded, OutOfRange }

public sealed record ChartReading(double? Value, ChartStatus Status, string Message, double Uncertainty);

public sealed class ChartCurve
{
    /// <summary>Curve parameter: ht/rw for Fig 1-40, shots/ft for Fig 1-42/43.</summary>
    public double Key { get; set; }
    /// <summary>[x, y] pairs, x ascending.</summary>
    public List<double[]> Points { get; set; } = new();
}

/// <summary>
/// A digitized printed chart. The package ships with EMPTY datasets: the PDF charts must be digitized by the user
/// (see data/charts/README.md). Lookup never extrapolates.
/// </summary>
public sealed class ChartDataset
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Source { get; set; } = "";
    public string XName { get; set; } = "";
    public string KeyName { get; set; } = "";
    public bool Verified { get; set; }
    public bool InterpolateBetweenCurves { get; set; }
    public double ReadingUncertaintyFraction { get; set; } = 0.05;
    public List<ChartCurve> Curves { get; set; } = new();

    public bool HasData => Curves.Count > 0 && Curves.All(c => c.Points.Count >= 2);

    public ChartReading Lookup(double key, double x)
    {
        if (!HasData)
            return new(null, ChartStatus.DatasetNotLoaded, $"{Id}: no digitized data loaded. Use manual chart reading or import a dataset.", 0);

        var curves = Curves.OrderBy(c => c.Key).ToList();
        if (key < curves[0].Key - 1e-9 || key > curves[^1].Key + 1e-9)
            return new(null, ChartStatus.OutOfRange, $"{Id}: key {key:G4} outside digitized range [{curves[0].Key:G4}, {curves[^1].Key:G4}]; extrapolation unsupported.", 0);

        var exact = curves.FirstOrDefault(c => Math.Abs(c.Key - key) < 1e-9);
        if (exact != null) return Wrap(EvalCurve(exact, x), x);

        if (!InterpolateBetweenCurves)
            return new(null, ChartStatus.OutOfRange, $"{Id}: key {key:G4} is not a digitized curve and interpolation between curves is disabled for this chart.", 0);

        var lo = curves.Last(c => c.Key < key);
        var hi = curves.First(c => c.Key > key);
        double? yl = EvalCurve(lo, x), yh = EvalCurve(hi, x);
        if (yl == null || yh == null) return Wrap(null, x);
        double t = (Math.Log(key) - Math.Log(lo.Key)) / (Math.Log(hi.Key) - Math.Log(lo.Key));
        return Wrap(yl + t * (yh - yl), x);
    }

    private ChartReading Wrap(double? y, double x) => y == null
        ? new(null, ChartStatus.OutOfRange, $"{Id}: x = {x:G4} outside digitized curve range; extrapolation unsupported.", 0)
        : new(y, ChartStatus.Ok, Verified ? "Digitized (verified)." : "Digitized dataset is NOT verified - treat as approximate.",
              Math.Abs(y.Value) * ReadingUncertaintyFraction);

    private static double? EvalCurve(ChartCurve c, double x)
    {
        var p = c.Points.OrderBy(a => a[0]).ToList();
        if (x < p[0][0] - 1e-12 || x > p[^1][0] + 1e-12) return null;
        for (int i = 0; i < p.Count - 1; i++)
        {
            if (x <= p[i + 1][0] + 1e-12)
            {
                double x0 = p[i][0], x1 = p[i + 1][0], y0 = p[i][1], y1 = p[i + 1][1];
                double t = x1 == x0 ? 0 : (x - x0) / (x1 - x0);
                // log-linear in y when both positive (log-scale charts), otherwise linear (negative-skin region)
                return y0 > 0 && y1 > 0 ? Math.Exp(Math.Log(y0) + t * (Math.Log(y1) - Math.Log(y0))) : y0 + t * (y1 - y0);
            }
        }
        return p[^1][1];
    }
}

public sealed class ChartRegistry
{
    public const string Fig140 = "fig-1-40", Fig142 = "fig-1-42", Fig143 = "fig-1-43";
    private readonly Dictionary<string, ChartDataset> _sets = new();

    public ChartRegistry()
    {
        Add(new ChartDataset { Id = Fig140, Title = "Skin factor due to partial penetration, Spp", Source = "PDF Fig 1-40, p.43", XName = "Penetration ratio b = hp/ht", KeyName = "ht/rw", InterpolateBetweenCurves = true });
        Add(new ChartDataset { Id = Fig142, Title = "Completion skin Sc, one-side phasing", Source = "PDF Fig 1-42, p.45 (wb 9 7/8 in, perf 1/2 in)", XName = "Formation penetration, in", KeyName = "shots/ft" });
        Add(new ChartDataset { Id = Fig143, Title = "Completion skin Sc, 180 deg phasing", Source = "PDF Fig 1-43, p.46 (wb 9 7/8 in, perf 1/2 in)", XName = "Formation penetration, in", KeyName = "shots/ft" });
    }

    public void Add(ChartDataset d) => _sets[d.Id] = d;
    public ChartDataset? Get(string id) => _sets.TryGetValue(id, out var d) ? d : null;
    public IEnumerable<ChartDataset> All => _sets.Values;

    public void LoadFromFile(string path)
    {
        var d = JsonSerializer.Deserialize<ChartDataset>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidDataException("Empty chart file.");
        Add(d);
    }

    public void LoadFolder(string folder)
    {
        if (!Directory.Exists(folder)) return;
        foreach (var f in Directory.GetFiles(folder, "fig-*.json")) LoadFromFile(f);
    }
}
