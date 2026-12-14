using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace WCI.Reporting;

/// <summary>
/// Generates a publication-grade editable Microsoft Word (.docx) engineering report branded for
/// the University of Kirkuk — College of Engineering — Department of Petroleum Engineering.
/// </summary>
public static class DocxReport
{
    private const string Navy = "0F294A";
    private const string Accent = "0284C7";
    private const string Slate = "334155";
    private const string Muted = "64748B";
    private const string Zebra = "F4F7FB";
    private const string CalloutBg = "EEF6FC";
    private const string BorderHex = "CBD5E1";

    private static uint _nextImageId;

    public static void Write(ReportData d, string path)
    {
        using var pkg = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = pkg.AddMainDocumentPart();
        main.Document = new Document(new Body());
        var body = main.Document.Body!;

        AddStyles(main);
        var settings = main.AddNewPart<DocumentSettingsPart>();
        settings.Settings = new Settings(new UpdateFieldsOnOpen { Val = true });

        string wellTitle = string.IsNullOrWhiteSpace(d.Input.WellName) ? "Well" : d.Input.WellName;

        // ---- Running Header & Footer
        var hp = main.AddNewPart<HeaderPart>();
        hp.Header = new Header(
            new Paragraph(
                new ParagraphProperties(
                    new ParagraphBorders(new BottomBorder { Val = BorderValues.Single, Size = 6, Color = Accent, Space = 4 }),
                    new SpacingBetweenLines { After = "80" }),
                new Run(new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Bold(), new Color { Val = Navy }, new FontSize { Val = "17" }),
                    new Text($"{d.UniversityName}  •  {d.CollegeName}")),
                new Run(new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Color { Val = Muted }, new FontSize { Val = "17" }),
                    new Text($"   |   {wellTitle} — Completion Design (Rev {d.Revision})") { Space = SpaceProcessingModeValues.Preserve })));

        var fp = main.AddNewPart<FooterPart>();
        fp.Footer = new Footer(
            new Paragraph(
                new ParagraphProperties(
                    new Justification { Val = JustificationValues.Center },
                    new ParagraphBorders(new TopBorder { Val = BorderValues.Single, Size = 4, Color = BorderHex, Space = 4 })),
                new Run(new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Color { Val = Muted }, new FontSize { Val = "17" }),
                    new Text($"{d.DepartmentName}  •  Page ") { Space = SpaceProcessingModeValues.Preserve }),
                new SimpleField(new Run(new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Bold(), new Color { Val = Navy }, new FontSize { Val = "17" }), new Text("1"))) { Instruction = " PAGE " },
                new Run(new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Color { Val = Muted }, new FontSize { Val = "17" }),
                    new Text(" of ") { Space = SpaceProcessingModeValues.Preserve }),
                new SimpleField(new Run(new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Bold(), new Color { Val = Navy }, new FontSize { Val = "17" }), new Text("1"))) { Instruction = " NUMPAGES " }));

        // ---- Cover Page: 3-Column Institutional Header Banner (kik.png | Center Text | eng1.png)
        body.Append(InstitutionalHeaderTable(main, d));
        body.Append(Spacer(260));

        // Navy Cover Title Banner Box
        var coverBanner = new Table(new TableProperties(
            new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" },
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 18, Color = Accent },
                new BottomBorder { Val = BorderValues.Single, Size = 18, Color = Accent },
                new LeftBorder { Val = BorderValues.None }, new RightBorder { Val = BorderValues.None })));
        var bannerCell = new TableCell(
            new TableCellProperties(
                new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = Navy },
                new TableCellMargin(new TopMargin { Width = "280", Type = TableWidthUnitValues.Dxa }, new BottomMargin { Width = "280", Type = TableWidthUnitValues.Dxa },
                                    new LeftMargin { Width = "320", Type = TableWidthUnitValues.Dxa }, new RightMargin { Width = "320", Type = TableWidthUnitValues.Dxa })),
            StyledPara("WELL COMPLETION DESIGN REPORT", 48, true, "FFFFFF", JustificationValues.Center, 0, 80),
            StyledPara($"{wellTitle}  —  {(string.IsNullOrWhiteSpace(d.Input.Field) ? "Field Engineering Study" : d.Input.Field)}", 28, false, "BAE6FD", JustificationValues.Center, 0, 0));
        coverBanner.Append(new TableRow(bannerCell));
        body.Append(coverBanner);
        body.Append(Spacer(260));

        // Cover Metadata Card Table
        var metaRows = new List<string[]>
        {
            new[] { "Report Field", "Engineering Detail" },
            new[] { "Well Name / Number", wellTitle },
            new[] { "Field / Reservoir", $"{d.Input.Field} / {d.Input.Reservoir}".Trim(' ', '/') },
            new[] { "Project Title", string.IsNullOrWhiteSpace(d.Input.ProjectName) ? "Preliminary Well Completion Design" : d.Input.ProjectName },
            new[] { "Recommended Interface", d.Recommendation.Primary?.InterfaceId is string iid ? (d.Options.FirstOrDefault(o => o.Id == iid)?.Name ?? iid) : d.Recommendation.Status.ToString() },
            new[] { "Suitability Index", d.Recommendation.Primary != null ? $"{d.Recommendation.Primary.Suitability}/100 (Qualitative)" : "Pending" },
            new[] { "Prepared By", string.IsNullOrWhiteSpace(d.Input.Engineer) ? "Omar Yilmaz Ezzeldin" : d.Input.Engineer },
            new[] { "Institution", d.Company },
            new[] { "Revision / Date", $"Rev {d.Revision}  •  {d.Date:yyyy-MM-dd}" }
        };
        body.Append(StyledTable(metaRows));
        body.Append(Spacer(220));
        body.Append(CalloutBox("ENGINEERING DISCLAIMER: Preliminary academic & decision-support output generated by Well Completion Intelligence (WCI). Not a field-ready approved design; formal review by a qualified completion engineer is required."));
        body.Append(new Paragraph(new Run(new Break { Type = BreakValues.Page })));

        // ---- 1. Table of Contents
        body.Append(P("1. Table of Contents", "Heading1"));
        body.Append(new Paragraph(
            new Run(new FieldChar { FieldCharType = FieldCharValues.Begin }),
            new Run(new FieldCode(" TOC \\o \"1-2\" \\h \\z \\u ") { Space = SpaceProcessingModeValues.Preserve }),
            new Run(new FieldChar { FieldCharType = FieldCharValues.Separate }),
            new Run(new RunProperties(new Italic(), new Color { Val = Muted }), new Text("Right-click and select 'Update Field' in Microsoft Word to refresh page numbers.")),
            new Run(new FieldChar { FieldCharType = FieldCharValues.End })));
        body.Append(new Paragraph(new Run(new Break { Type = BreakValues.Page })));

        // ---- Sections 2–14
        foreach (var b in ReportContent.Build(d))
        {
            switch (b.Kind)
            {
                case "H1": body.Append(P(b.Text, "Heading1")); break;
                case "H2": body.Append(P(b.Text, "Heading2")); break;
                case "P": body.Append(P(b.Text)); break;
                case "B": body.Append(BulletPara(b.Text)); break;
                case "Note": body.Append(CalloutBox(b.Text)); break;
                case "Image":
                    if (d.SchematicPng != null)
                    {
                        body.Append(ImagePara(main, d.SchematicPng, 6.2));
                        body.Append(StyledPara($"Figure 1: Wellbore, telescopic casing program, and completion schematic for {wellTitle}.", 18, false, Muted, JustificationValues.Center, 40, 140, italic: true));
                    }
                    break;
                case "T":
                    if (b.Rows is { Count: > 0 })
                    {
                        body.Append(StyledTable(b.Rows));
                        body.Append(Spacer(100));
                    }
                    break;
            }
        }

        body.Append(new SectionProperties(
            new HeaderReference { Type = HeaderFooterValues.Default, Id = main.GetIdOfPart(hp) },
            new FooterReference { Type = HeaderFooterValues.Default, Id = main.GetIdOfPart(fp) },
            new PageSize { Width = 11906, Height = 16838 }, // A4
            new PageMargin { Top = 1134, Bottom = 1134, Left = 1134, Right = 1134, Header = 567, Footer = 567 }));
        main.Document.Save();
    }

    private static Table InstitutionalHeaderTable(MainDocumentPart main, ReportData d)
    {
        var tbl = new Table(new TableProperties(
            new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" },
            new TableBorders(
                new TopBorder { Val = BorderValues.None }, new LeftBorder { Val = BorderValues.None },
                new RightBorder { Val = BorderValues.None }, new InsideHorizontalBorder { Val = BorderValues.None },
                new InsideVerticalBorder { Val = BorderValues.None },
                new BottomBorder { Val = BorderValues.Single, Size = 12, Color = Navy })));

        byte[]? leftLogo = d.UniversityLogoPng ?? d.LogoPng;
        byte[]? rightLogo = d.CollegeLogoPng;

        var cLeft = new TableCell(
            new TableCellProperties(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "1000" }, new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center }),
            leftLogo != null ? ImagePara(main, leftLogo, 0.95) : new Paragraph());

        var cCenter = new TableCell(
            new TableCellProperties(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "3000" }, new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center }),
            StyledPara("REPUBLIC OF IRAQ — MINISTRY OF HIGHER EDUCATION", 17, false, Muted, JustificationValues.Center, 0, 20),
            StyledPara(d.UniversityName.ToUpperInvariant(), 26, true, Navy, JustificationValues.Center, 0, 20),
            StyledPara(d.CollegeName, 22, true, Accent, JustificationValues.Center, 0, 20),
            StyledPara(d.DepartmentName, 20, false, Slate, JustificationValues.Center, 0, 40));

        var cRight = new TableCell(
            new TableCellProperties(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "1000" }, new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center }),
            rightLogo != null ? ImagePara(main, rightLogo, 0.95) : new Paragraph());

        tbl.Append(new TableRow(cLeft, cCenter, cRight));
        return tbl;
    }

    private static Table CalloutBox(string text)
    {
        var t = new Table(new TableProperties(
            new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" },
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4, Color = BorderHex },
                new BottomBorder { Val = BorderValues.Single, Size = 4, Color = BorderHex },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = BorderHex },
                new LeftBorder { Val = BorderValues.Single, Size = 24, Color = Accent })));
        var cell = new TableCell(
            new TableCellProperties(
                new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = CalloutBg },
                new TableCellMargin(new TopMargin { Width = "110", Type = TableWidthUnitValues.Dxa }, new BottomMargin { Width = "110", Type = TableWidthUnitValues.Dxa },
                                    new LeftMargin { Width = "180", Type = TableWidthUnitValues.Dxa }, new RightMargin { Width = "160", Type = TableWidthUnitValues.Dxa })),
            StyledPara(text, 19, false, Slate, JustificationValues.Left, 0, 0, italic: true));
        t.Append(new TableRow(cell));
        return t;
    }

    private static Table StyledTable(IReadOnlyList<string[]> rows)
    {
        int cols = rows.Max(r => r.Length);
        var t = new Table(new TableProperties(
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 6, Color = Navy },
                new BottomBorder { Val = BorderValues.Single, Size = 8, Color = Navy },
                new LeftBorder { Val = BorderValues.Single, Size = 4, Color = BorderHex },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = BorderHex },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = BorderHex },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = BorderHex }),
            new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" }));

        for (int rIdx = 0; rIdx < rows.Count; rIdx++)
        {
            var r = rows[rIdx];
            bool isHeader = rIdx == 0;
            var tr = new TableRow();
            if (isHeader) tr.Append(new TableRowProperties(new TableHeader(), new CantSplit()));
            else tr.Append(new TableRowProperties(new CantSplit()));

            string bg = isHeader ? Navy : (rIdx % 2 == 0 ? Zebra : "FFFFFF");
            string fg = isHeader ? "FFFFFF" : Slate;

            for (int i = 0; i < cols; i++)
            {
                string val = i < r.Length ? r[i] : "";
                var cell = new TableCell(
                    new TableCellProperties(
                        new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = bg },
                        new TableCellMargin(
                            new TopMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                            new BottomMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                            new LeftMargin { Width = "120", Type = TableWidthUnitValues.Dxa },
                            new RightMargin { Width = "120", Type = TableWidthUnitValues.Dxa })),
                    StyledPara(val, isHeader ? 19 : 18, isHeader || i == 0, fg, JustificationValues.Left, 0, 0));
                tr.Append(cell);
            }
            t.Append(tr);
        }
        return t;
    }

    private static Paragraph P(string text, string? style = null)
    {
        // Let Heading1/Heading2 inherit their defined style font size & color instead of overriding them on the Run
        var run = style != null
            ? new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve })
            : new Run(new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new FontSize { Val = "22" }),
                      new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        var p = new Paragraph(run);
        var pp = style != null
            ? new ParagraphProperties(new ParagraphStyleId { Val = style })
            : new ParagraphProperties(new SpacingBetweenLines { After = "100", Line = "276", LineRule = LineSpacingRuleValues.Auto });
        p.PrependChild(pp);
        return p;
    }

    private static Paragraph BulletPara(string text)
    {
        var pp = new ParagraphProperties(
            new Indentation { Left = "360", Hanging = "180" },
            new SpacingBetweenLines { After = "60", Line = "260", LineRule = LineSpacingRuleValues.Auto });
        return new Paragraph(pp,
            new Run(new RunProperties(new Bold(), new Color { Val = Accent }, new FontSize { Val = "21" }), new Text("•  ") { Space = SpaceProcessingModeValues.Preserve }),
            new Run(new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Color { Val = Slate }, new FontSize { Val = "21" }), new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
    }

    private static Paragraph StyledPara(string text, int halfPts, bool bold, string colorHex, JustificationValues align, int spaceBefore, int spaceAfter, bool italic = false)
    {
        var rp = new RunProperties(
            new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" },
            new Color { Val = colorHex },
            new FontSize { Val = halfPts.ToString() });
        if (bold) rp.Append(new Bold());
        if (italic) rp.Append(new Italic());
        return new Paragraph(
            new ParagraphProperties(
                new Justification { Val = align },
                new SpacingBetweenLines { Before = spaceBefore.ToString(), After = spaceAfter.ToString() }),
            new Run(rp, new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
    }

    private static Paragraph Spacer(int dxa) => new(new ParagraphProperties(new SpacingBetweenLines { Before = "0", After = dxa.ToString() }));

    private static void AddStyles(MainDocumentPart main)
    {
        var sp = main.AddNewPart<StyleDefinitionsPart>();
        var h1Props = new StyleParagraphProperties(
            new KeepNext(),
            new SpacingBetweenLines { Before = "280", After = "100" },
            new ParagraphBorders(new BottomBorder { Val = BorderValues.Single, Size = 8, Color = Accent, Space = 3 }),
            new OutlineLevel { Val = 0 });
        var h1 = new Style(
            new StyleName { Val = "heading 1" }, new BasedOn { Val = "Normal" }, new NextParagraphStyle { Val = "Normal" }, h1Props,
            new StyleRunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Bold(), new Color { Val = Navy }, new FontSize { Val = "30" }))
        { Type = StyleValues.Paragraph, StyleId = "Heading1", PrimaryStyle = new PrimaryStyle() };

        var h2 = new Style(
            new StyleName { Val = "heading 2" }, new BasedOn { Val = "Normal" }, new NextParagraphStyle { Val = "Normal" },
            new StyleParagraphProperties(new KeepNext(), new SpacingBetweenLines { Before = "200", After = "60" }, new OutlineLevel { Val = 1 }),
            new StyleRunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Bold(), new Color { Val = Accent }, new FontSize { Val = "24" }))
        { Type = StyleValues.Paragraph, StyleId = "Heading2", PrimaryStyle = new PrimaryStyle() };

        sp.Styles = new Styles(
            new Style(new StyleName { Val = "Normal" },
                new StyleRunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman" }, new Color { Val = Slate }, new FontSize { Val = "22" }))
            { Type = StyleValues.Paragraph, StyleId = "Normal", Default = true },
            h1, h2);
    }

    private static (int w, int h) PngSize(byte[] png) =>
        png.Length > 24 ? ((png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19], (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23]) : (800, 600);

    private static Paragraph ImagePara(MainDocumentPart main, byte[] png, double widthInches)
    {
        var ip = main.AddImagePart(ImagePartType.Png);
        using (var ms = new MemoryStream(png)) ip.FeedData(ms);
        string rid = main.GetIdOfPart(ip);
        var (pw, ph) = PngSize(png);
        long cx = (long)(widthInches * 914400), cy = (long)(cx * (double)ph / Math.Max(1, pw));
        if (cy > 7600000) { cy = 7600000; cx = (long)(cy * (double)pw / Math.Max(1, ph)); }
        uint imgId = Interlocked.Increment(ref _nextImageId);
        var drawing = new Drawing(new DW.Inline(
            new DW.Extent { Cx = cx, Cy = cy },
            new DW.DocProperties { Id = imgId, Name = $"Figure_{imgId}" },
            new A.Graphic(new A.GraphicData(new PIC.Picture(
                new PIC.NonVisualPictureProperties(new PIC.NonVisualDrawingProperties { Id = imgId, Name = $"image_{imgId}.png" }, new PIC.NonVisualPictureDrawingProperties()),
                new PIC.BlipFill(new A.Blip { Embed = rid }, new A.Stretch(new A.FillRectangle())),
                new PIC.ShapeProperties(new A.Transform2D(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = cx, Cy = cy }), new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
            { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
        { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U });
        return new Paragraph(new ParagraphProperties(new Justification { Val = JustificationValues.Center }), new Run(drawing));
    }
}
