using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace WCI.Reporting;

/// <summary>
/// Generates a publication-grade PDF engineering report branded for the
/// University of Kirkuk — College of Engineering — Department of Petroleum Engineering.
/// </summary>
public static class PdfReport
{
    private const string Navy = "#0F294A";
    private const string Accent = "#0284C7";
    private const string Slate = "#334155";
    private const string Muted = "#64748B";
    private const string Zebra = "#F4F7FB";
    private const string CalloutBg = "#EEF6FC";
    private const string BorderHex = "#CBD5E1";

    public static void Write(ReportData d, string path) => Build(d).GeneratePdf(path);

    /// <summary>Page images for the in-app preview (PNG per page).</summary>
    public static List<byte[]> Preview(ReportData d) => Build(d).GenerateImages().ToList();

    public static IDocument Build(ReportData d)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var blocks = ReportContent.Build(d);
        var h1 = blocks.Where(b => b.Kind == "H1").Select(b => b.Text).ToList();
        string wellTitle = string.IsNullOrWhiteSpace(d.Input.WellName) ? "Well" : d.Input.WellName;
        byte[]? leftLogo = d.UniversityLogoPng ?? d.LogoPng;
        byte[]? rightLogo = d.CollegeLogoPng;
        string recName = d.Recommendation.Primary?.InterfaceId is string iid
            ? (d.Options.FirstOrDefault(o => o.Id == iid)?.Name ?? iid)
            : d.Recommendation.Status.ToString();

        return Document.Create(doc =>
        {
            // ---- Cover Page
            doc.Page(p =>
            {
                p.Size(PageSizes.A4);
                p.Margin(42);
                p.DefaultTextStyle(t => t.FontSize(10.5f).FontColor(Slate));

                p.Content().Column(c =>
                {
                    c.Spacing(14);

                    // Top 3-column University of Kirkuk & College of Engineering banner
                    c.Item().BorderBottom(2).BorderColor(Navy).PaddingBottom(12).Row(r =>
                    {
                        r.ConstantItem(64).AlignMiddle().AlignLeft().Element(e =>
                        {
                            if (leftLogo != null) e.Height(62).Image(leftLogo).FitHeight();
                        });
                        r.RelativeItem().AlignMiddle().Column(ic =>
                        {
                            ic.Item().AlignCenter().Text("REPUBLIC OF IRAQ • MINISTRY OF HIGHER EDUCATION").FontSize(8.5f).FontColor(Muted);
                            ic.Item().AlignCenter().Text(d.UniversityName.ToUpperInvariant()).FontSize(15).Bold().FontColor(Navy);
                            ic.Item().AlignCenter().Text(d.CollegeName).FontSize(12).Bold().FontColor(Accent);
                            ic.Item().AlignCenter().Text(d.DepartmentName).FontSize(10.5f).FontColor(Slate);
                        });
                        r.ConstantItem(64).AlignMiddle().AlignRight().Element(e =>
                        {
                            if (rightLogo != null) e.Height(62).Image(rightLogo).FitHeight();
                        });
                    });

                    // Hero Title Band
                    c.Item().PaddingTop(28).Background(Navy).BorderTop(4).BorderBottom(4).BorderColor(Accent).Padding(24).Column(hc =>
                    {
                        hc.Spacing(6);
                        hc.Item().AlignCenter().Text("WELL COMPLETION DESIGN REPORT").FontSize(22).Bold().FontColor(Colors.White);
                        hc.Item().AlignCenter().Text($"{wellTitle}  —  {(string.IsNullOrWhiteSpace(d.Input.Field) ? "Engineering Design Study" : d.Input.Field)}").FontSize(13).FontColor("#BAE6FD");
                    });

                    // KPI Strip
                    c.Item().PaddingTop(8).Row(r =>
                    {
                        r.Spacing(10);
                        void Kpi(string label, string val)
                        {
                            r.RelativeItem().Background(Zebra).Border(1).BorderColor(BorderHex).Padding(10).Column(kc =>
                            {
                                kc.Item().Text(label).FontSize(8).Bold().FontColor(Muted);
                                kc.Item().PaddingTop(2).Text(val).FontSize(11).Bold().FontColor(Navy);
                            });
                        }
                        Kpi("RECOMMENDED INTERFACE", recName);
                        Kpi("SUITABILITY INDEX", d.Recommendation.Primary != null ? $"{d.Recommendation.Primary.Suitability}/100" : "Pending");
                        Kpi("MEASURED DEPTH", d.Input.MdFt.HasValue ? $"{d.Input.MdFt:0} ft MD" : "Unspecified");
                        Kpi("STATUS", d.Recommendation.Status.ToString());
                    });

                    // Metadata Card
                    c.Item().PaddingTop(8).Table(t =>
                    {
                        t.ColumnsDefinition(cd => { cd.RelativeColumn(1.2f); cd.RelativeColumn(2.4f); });
                        void Row(string k, string v, bool alt)
                        {
                            string bg = alt ? Zebra : "#FFFFFF";
                            t.Cell().Background(bg).Border(0.5f).BorderColor(BorderHex).Padding(7).Text(k).Bold().FontSize(9.5f).FontColor(Navy);
                            t.Cell().Background(bg).Border(0.5f).BorderColor(BorderHex).Padding(7).Text(string.IsNullOrWhiteSpace(v) ? "Not provided" : v).FontSize(9.5f).FontColor(Slate);
                        }
                        Row("Well Name / Number", wellTitle, true);
                        Row("Field / Reservoir", $"{d.Input.Field} / {d.Input.Reservoir}".Trim(' ', '/'), false);
                        Row("Project Title", string.IsNullOrWhiteSpace(d.Input.ProjectName) ? "Preliminary Well Completion Design" : d.Input.ProjectName, true);
                        Row("Prepared By", string.IsNullOrWhiteSpace(d.Input.Engineer) ? "Omar Yilmaz Ezzeldin" : d.Input.Engineer, false);
                        Row("Institution", d.Company, true);
                        Row("Revision / Date", $"Revision {d.Revision}  •  {d.Date:yyyy-MM-dd}", false);
                    });

                    // Disclaimer Callout
                    c.Item().PaddingTop(18).Background(CalloutBg).BorderLeft(4).BorderColor(Accent).Padding(10)
                        .Text("ENGINEERING DISCLAIMER: Preliminary academic & decision-support output generated by Well Completion Intelligence (WCI). Not a field-ready approved design; formal review by a qualified completion engineer is required.")
                        .Italic().FontSize(8.8f).FontColor(Slate);
                });
            });

            // ---- Contents & Body Pages
            doc.Page(p =>
            {
                p.Size(PageSizes.A4);
                p.MarginHorizontal(38);
                p.MarginVertical(42);
                p.DefaultTextStyle(t => t.FontSize(9.5f).FontColor(Slate));

                p.Header().BorderBottom(1).BorderColor(Accent).PaddingBottom(5).Row(r =>
                {
                    r.RelativeItem().Text($"{d.UniversityName}  •  {d.CollegeName}").FontSize(8.2f).Bold().FontColor(Navy);
                    r.ConstantItem(200).AlignRight().Text($"{wellTitle} — Completion Design  |  Rev {d.Revision}").FontSize(8.2f).FontColor(Muted);
                });

                p.Footer().BorderTop(0.5f).BorderColor(BorderHex).PaddingTop(5).Row(r =>
                {
                    r.RelativeItem().Text(d.DepartmentName).FontSize(8).FontColor(Muted);
                    r.ConstantItem(120).AlignRight().Text(t =>
                    {
                        t.Span("Page ").FontSize(8).FontColor(Muted);
                        t.CurrentPageNumber().FontSize(8).Bold().FontColor(Navy);
                        t.Span(" of ").FontSize(8).FontColor(Muted);
                        t.TotalPages().FontSize(8).Bold().FontColor(Navy);
                    });
                });

                p.Content().PaddingTop(8).Column(c =>
                {
                    c.Spacing(5);
                    c.Item().BorderBottom(1.5f).BorderColor(Accent).PaddingBottom(4).Text("1. Table of Contents").FontSize(15).Bold().FontColor(Navy);
                    foreach (var h in h1)
                        c.Item().PaddingVertical(1).Text(t =>
                        {
                            t.SectionLink(h, Id(h)).FontColor(Navy);
                            t.Span("   ····   ").FontColor(Muted);
                            t.BeginPageNumberOfSection(Id(h)).Bold().FontColor(Accent);
                        });
                    c.Item().PageBreak();

                    foreach (var b in blocks)
                    {
                        switch (b.Kind)
                        {
                            case "H1":
                                c.Item().PaddingTop(10).BorderBottom(1.2f).BorderColor(Accent).PaddingBottom(3)
                                    .Section(Id(b.Text)).Text(b.Text).FontSize(13.5f).Bold().FontColor(Navy);
                                break;
                            case "H2":
                                c.Item().PaddingTop(5).Text(b.Text).FontSize(11).Bold().FontColor(Accent);
                                break;
                            case "P":
                                c.Item().Text(b.Text).LineHeight(1.3f);
                                break;
                            case "B":
                                c.Item().PaddingLeft(10).Row(r =>
                                {
                                    r.ConstantItem(10).Text("•").Bold().FontColor(Accent);
                                    r.RelativeItem().Text(b.Text).LineHeight(1.25f);
                                });
                                break;
                            case "Note":
                                c.Item().Background(CalloutBg).BorderLeft(3).BorderColor(Accent).Padding(7).Text(b.Text).Italic().FontSize(8.5f).FontColor(Slate);
                                break;
                            case "Image":
                                if (d.SchematicPng != null)
                                {
                                    c.Item().ShowEntire().Column(imgCol =>
                                    {
                                        imgCol.Spacing(4);
                                        imgCol.Item().AlignCenter().Border(0.75f).BorderColor(BorderHex).Padding(4).MaxHeight(520).Image(d.SchematicPng).FitArea();
                                        imgCol.Item().AlignCenter().Text($"Figure 1: Wellbore, telescopic casing program, and completion schematic for {wellTitle}.").Italic().FontSize(8.5f).FontColor(Muted);
                                    });
                                }
                                else c.Item().Text("(Schematic image not supplied.)").Italic();
                                break;
                            case "T":
                                if (b.Rows == null || b.Rows.Count == 0) break;
                                int cols = b.Rows.Max(r => r.Length);
                                c.Item().PaddingVertical(3).Table(t =>
                                {
                                    t.ColumnsDefinition(cd => { for (int i = 0; i < cols; i++) cd.RelativeColumn(); });
                                    // Repeating table header across page breaks
                                    t.Header(h =>
                                    {
                                        var hdrRow = b.Rows[0];
                                        for (int i = 0; i < cols; i++)
                                            h.Cell().Background(Navy).Border(0.5f).BorderColor(BorderHex).Padding(5)
                                                .Text(i < hdrRow.Length ? hdrRow[i] : "").FontSize(8.5f).Bold().FontColor("#FFFFFF");
                                    });
                                    for (int rIdx = 1; rIdx < b.Rows.Count; rIdx++)
                                    {
                                        var row = b.Rows[rIdx];
                                        string bg = rIdx % 2 == 0 ? Zebra : "#FFFFFF";
                                        for (int i = 0; i < cols; i++)
                                        {
                                            var cellText = t.Cell().Background(bg).Border(0.5f).BorderColor(BorderHex).Padding(5)
                                                .Text(i < row.Length ? row[i] : "").FontSize(8.2f).FontColor(Slate);
                                            if (i == 0) cellText.Bold();
                                        }
                                    }
                                });
                                break;
                        }
                    }
                });
            });
        });
    }

    private static string Id(string s) => "sec_" + new string(s.Where(char.IsLetterOrDigit).ToArray());
}
