namespace WCI.Schematics;

public enum ShapeKind { Line, Rect, Polygon, Text, Arrow, Ellipse }
public enum HatchPattern { None, Cement, FormationSand, FormationCarbonate, BlastJoint, ScreenMesh }

public sealed class Shape
{
    public ShapeKind Kind { get; set; }
    public string Layer { get; set; } = "Casing";
    public string Name { get; set; } = "";
    public string Tooltip { get; set; } = "";
    public double X1 { get; set; }
    public double Y1 { get; set; }
    public double X2 { get; set; }
    public double Y2 { get; set; }   // Rect/Ellipse: X2/Y2 = width/height
    public List<(double X, double Y)> Points { get; set; } = new();
    public string Fill { get; set; } = "none";
    public string Stroke { get; set; } = "#222222";
    public double StrokeWidth { get; set; } = 1.5;
    public bool Dashed { get; set; }
    public HatchPattern Hatch { get; set; } = HatchPattern.None;
    /// <summary>Fill opacity 0..1 (colors are always #RRGGBB so WPF and SVG agree).</summary>
    public double Opacity { get; set; } = 1;
    public string Text { get; set; } = "";
    public double FontSize { get; set; } = 11;
    public bool Bold { get; set; }
    public string Anchor { get; set; } = "start";   // start|middle|end
}

/// <summary>A depth-driven component the engineer may move in the editor.</summary>
public sealed class EditableComponent
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public double DepthFt { get; set; }
    public bool IsDefault { get; set; }
}

public sealed class SchematicModel
{
    public double Width { get; set; } = 920;
    public double Height { get; set; } = 1080;
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public bool Conceptual { get; set; }
    public string ScaleNote { get; set; } = "";
    /// <summary>Depth-to-Y mapping metadata for interactive cursor depth readout.</summary>
    public double TopY { get; set; } = 148;
    public double BottomY { get; set; } = 955;
    public double TopDepthFt { get; set; }
    public double BottomDepthFt { get; set; } = 1000;
    public List<Shape> Shapes { get; } = new();
    public List<EditableComponent> Components { get; } = new();
    public List<string> Notes { get; } = new();
    public IEnumerable<string> Layers => Shapes.Select(s => s.Layer).Distinct();

    /// <summary>Converts a canvas Y coordinate to measured depth (ft MD), or null if outside the wellbore depth span.</summary>
    public double? YToDepthFt(double y)
    {
        if (y < TopY || y > BottomY || BottomY <= TopY || BottomDepthFt <= TopDepthFt) return null;
        return TopDepthFt + ((y - TopY) / (BottomY - TopY)) * (BottomDepthFt - TopDepthFt);
    }
}
