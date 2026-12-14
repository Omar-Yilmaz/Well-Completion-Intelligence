using System.Globalization;
using System.Net;
using System.Text;

namespace WCI.Schematics;

public static class SvgExporter
{
    private static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    public static string ToSvg(SchematicModel m, ISet<string>? hiddenLayers = null)
    {
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {N(m.Width)} {N(m.Height)}\" width=\"{N(m.Width)}\" height=\"{N(m.Height)}\" font-family=\"Segoe UI, Arial, sans-serif\">");
        sb.Append("<defs>");
        sb.Append("<pattern id=\"pat-cement\" width=\"8\" height=\"8\" patternUnits=\"userSpaceOnUse\" patternTransform=\"rotate(45)\"><line x1=\"0\" y1=\"0\" x2=\"0\" y2=\"8\" stroke=\"#64748B\" stroke-width=\"1.2\" stroke-opacity=\"0.55\"/><circle cx=\"4\" cy=\"4\" r=\"0.8\" fill=\"#64748B\" fill-opacity=\"0.55\"/></pattern>");
        sb.Append("<pattern id=\"pat-sand\" width=\"10\" height=\"10\" patternUnits=\"userSpaceOnUse\"><circle cx=\"2\" cy=\"2\" r=\"0.9\" fill=\"#92400E\" fill-opacity=\"0.35\"/><circle cx=\"7\" cy=\"6\" r=\"0.9\" fill=\"#92400E\" fill-opacity=\"0.35\"/></pattern>");
        sb.Append("<pattern id=\"pat-carb\" width=\"16\" height=\"10\" patternUnits=\"userSpaceOnUse\"><path d=\"M0,5 H16 M8,0 V5 M0,5 V10\" stroke=\"#334155\" stroke-width=\"0.7\" stroke-opacity=\"0.25\" fill=\"none\"/></pattern>");
        sb.Append("<pattern id=\"pat-blast\" width=\"6\" height=\"6\" patternUnits=\"userSpaceOnUse\" patternTransform=\"rotate(-45)\"><line x1=\"0\" y1=\"0\" x2=\"0\" y2=\"6\" stroke=\"#1E293B\" stroke-width=\"1.4\"/></pattern>");
        sb.Append("<pattern id=\"pat-screen\" width=\"6\" height=\"6\" patternUnits=\"userSpaceOnUse\"><path d=\"M0,3 H6 M3,0 V6\" stroke=\"#334155\" stroke-width=\"0.9\" stroke-opacity=\"0.55\"/></pattern>");
        sb.Append("</defs>");
        sb.Append("<rect width=\"100%\" height=\"100%\" fill=\"#ffffff\"/>");

        foreach (var s in m.Shapes)
        {
            if (hiddenLayers != null && hiddenLayers.Contains(s.Layer)) continue;
            string dash = s.Dashed ? " stroke-dasharray=\"5 4\"" : "";
            string title = string.IsNullOrEmpty(s.Tooltip) ? "" : $"<title>{WebUtility.HtmlEncode(s.Tooltip)}</title>";
            switch (s.Kind)
            {
                case ShapeKind.Line:
                    sb.Append($"<line x1=\"{N(s.X1)}\" y1=\"{N(s.Y1)}\" x2=\"{N(s.X2)}\" y2=\"{N(s.Y2)}\" stroke=\"{s.Stroke}\" stroke-width=\"{N(s.StrokeWidth)}\"{dash}>{title}</line>");
                    break;
                case ShapeKind.Rect:
                    sb.Append($"<rect x=\"{N(s.X1)}\" y=\"{N(s.Y1)}\" width=\"{N(Math.Abs(s.X2))}\" height=\"{N(Math.Abs(s.Y2))}\" fill=\"{s.Fill}\" fill-opacity=\"{N(s.Opacity)}\" stroke=\"{s.Stroke}\" stroke-width=\"{N(s.StrokeWidth)}\"{dash}>{title}</rect>");
                    if (s.Hatch != HatchPattern.None)
                    {
                        string pat = s.Hatch switch
                        {
                            HatchPattern.Cement => "pat-cement",
                            HatchPattern.FormationSand => "pat-sand",
                            HatchPattern.FormationCarbonate => "pat-carb",
                            HatchPattern.BlastJoint => "pat-blast",
                            HatchPattern.ScreenMesh => "pat-screen",
                            _ => ""
                        };
                        if (pat != "")
                            sb.Append($"<rect x=\"{N(s.X1)}\" y=\"{N(s.Y1)}\" width=\"{N(Math.Abs(s.X2))}\" height=\"{N(Math.Abs(s.Y2))}\" fill=\"url(#{pat})\" stroke=\"none\"/>");
                    }
                    break;
                case ShapeKind.Ellipse:
                    sb.Append($"<ellipse cx=\"{N(s.X1 + Math.Abs(s.X2) / 2)}\" cy=\"{N(s.Y1 + Math.Abs(s.Y2) / 2)}\" rx=\"{N(Math.Abs(s.X2) / 2)}\" ry=\"{N(Math.Abs(s.Y2) / 2)}\" fill=\"{s.Fill}\" fill-opacity=\"{N(s.Opacity)}\" stroke=\"{s.Stroke}\" stroke-width=\"{N(s.StrokeWidth)}\">{title}</ellipse>");
                    break;
                case ShapeKind.Polygon:
                    sb.Append($"<polygon points=\"{string.Join(' ', s.Points.Select(p => N(p.X) + "," + N(p.Y)))}\" fill=\"{s.Fill}\" fill-opacity=\"{N(s.Opacity)}\" stroke=\"{s.Stroke}\" stroke-width=\"{N(s.StrokeWidth)}\">{title}</polygon>");
                    break;
                case ShapeKind.Arrow:
                    {
                        double dx = s.X2 - s.X1, dy = s.Y2 - s.Y1, len = Math.Sqrt(dx * dx + dy * dy); if (len < 1) break;
                        double ux = dx / len, uy = dy / len, hx = s.X2 - ux * 10, hy = s.Y2 - uy * 10;
                        sb.Append($"<g stroke=\"{s.Stroke}\" fill=\"{s.Stroke}\" stroke-width=\"{N(s.StrokeWidth)}\">{title}<line x1=\"{N(s.X1)}\" y1=\"{N(s.Y1)}\" x2=\"{N(hx)}\" y2=\"{N(hy)}\"/>" +
                                  $"<polygon points=\"{N(s.X2)},{N(s.Y2)} {N(hx - uy * 5)},{N(hy + ux * 5)} {N(hx + uy * 5)},{N(hy - ux * 5)}\"/></g>");
                        break;
                    }
                case ShapeKind.Text:
                    sb.Append($"<text x=\"{N(s.X1)}\" y=\"{N(s.Y1)}\" font-size=\"{N(s.FontSize)}\" text-anchor=\"{s.Anchor}\" fill=\"{s.Stroke}\"{(s.Bold ? " font-weight=\"bold\"" : "")}>{WebUtility.HtmlEncode(s.Text)}</text>");
                    break;
            }
        }
        sb.Append("</svg>");
        return sb.ToString();
    }
}
