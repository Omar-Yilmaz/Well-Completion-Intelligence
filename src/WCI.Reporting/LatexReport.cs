using System.Text;
using WCI.Calculations;

namespace WCI.Reporting;

/// <summary>
/// Exports a compile-ready LaTeX (.tex) academic engineering report branded for the
/// University of Kirkuk — College of Engineering — Department of Petroleum Engineering,
/// with Times typography, dual-logo tcolorbox banner, booktabs tables,
/// numbered amsmath governing equations, and embedded casing schematic.
/// </summary>
public static class LatexReport
{
    public static void Write(ReportData d, string texPath)
    {
        string dir = Path.GetDirectoryName(texPath) ?? ".";
        Directory.CreateDirectory(dir);
        string well = string.IsNullOrWhiteSpace(d.Input.WellName) ? "Well" : d.Input.WellName;
        string safePrefix = new string(well.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-').ToArray()).Trim('-');
        if (string.IsNullOrWhiteSpace(safePrefix)) safePrefix = "Well";

        // Write companion image assets beside the .tex file so pdflatex compiles immediately
        bool hasUniv = false, hasColl = false, hasSchem = false;
        if (d.UniversityLogoPng is { Length: > 0 }) { File.WriteAllBytes(Path.Combine(dir, "kik.png"), d.UniversityLogoPng); hasUniv = true; }
        if (d.CollegeLogoPng is { Length: > 0 }) { File.WriteAllBytes(Path.Combine(dir, "eng1.png"), d.CollegeLogoPng); hasColl = true; }
        string schemFile = $"{safePrefix}-schematic.png";
        if (d.SchematicPng is { Length: > 0 }) { File.WriteAllBytes(Path.Combine(dir, schemFile), d.SchematicPng); hasSchem = true; }

        var sb = new StringBuilder();
        sb.AppendLine(@"\documentclass[11pt,a4paper]{article}");
        sb.AppendLine(@"\usepackage[T1]{fontenc}");
        sb.AppendLine(@"\usepackage[utf8]{inputenc}");
        sb.AppendLine(@"\usepackage[margin=2cm]{geometry}");
        sb.AppendLine(@"\usepackage{tgtermes}");
        sb.AppendLine(@"\usepackage{amsmath,amssymb}");
        sb.AppendLine(@"\usepackage{graphicx,booktabs,tabularx,array,xcolor,tcolorbox,fancyhdr,hyperref}");
        sb.AppendLine(@"\definecolor{KirkukNavy}{HTML}{0F294A}");
        sb.AppendLine(@"\definecolor{KirkukAccent}{HTML}{0284C7}");
        sb.AppendLine(@"\definecolor{KirkukTint}{HTML}{EEF6FC}");
        sb.AppendLine(@"\pagestyle{fancy}");
        sb.AppendLine(@"\fancyhf{}");
        sb.AppendLine($@"\lhead{{\small\bfseries\color{{KirkukNavy}}{Esc(d.UniversityName)} $\cdot$ {Esc(d.CollegeName)}}}");
        sb.AppendLine($@"\rhead{{\small\color{{gray}}{Esc(well)} --- Completion Design (Rev {d.Revision})}}");
        sb.AppendLine($@"\lfoot{{\small\color{{gray}}{Esc(d.DepartmentName)}}}");
        sb.AppendLine(@"\rfoot{\small\bfseries\color{KirkukNavy}Page \thepage}");
        sb.AppendLine(@"\renewcommand{\headrulewidth}{0.8pt}");
        sb.AppendLine(@"\begin{document}");
        sb.AppendLine();

        // Dual-Logo University of Kirkuk Academic Header Banner
        sb.AppendLine(@"\begin{tcolorbox}[colback=white,colframe=KirkukNavy,boxrule=1.2pt,arc=3pt,left=8pt,right=8pt,top=8pt,bottom=8pt]");
        sb.AppendLine(@"\begin{tabularx}{\textwidth}{@{}m{2.2cm} >{\centering\arraybackslash}X m{2.2cm}@{}}");
        sb.AppendLine((hasUniv ? @"\includegraphics[height=1.9cm,keepaspectratio]{kik.png}" : "") + " & ");
        sb.AppendLine($@"{{\small\color{{gray}}REPUBLIC OF IRAQ --- MINISTRY OF HIGHER EDUCATION}}\\[2pt]");
        sb.AppendLine($@"{{\Large\bfseries\color{{KirkukNavy}}{Esc(d.UniversityName.ToUpperInvariant())}}}\\[2pt]");
        sb.AppendLine($@"{{\large\bfseries\color{{KirkukAccent}}{Esc(d.CollegeName)}}}\\[1pt]");
        sb.AppendLine($@"{{\normalsize {Esc(d.DepartmentName)}}} & ");
        sb.AppendLine((hasColl ? @"\hfill\includegraphics[height=1.9cm,keepaspectratio]{eng1.png}" : "") + @" \\");
        sb.AppendLine(@"\end{tabularx}");
        sb.AppendLine(@"\end{tcolorbox}");
        sb.AppendLine();

        // Title Band
        sb.AppendLine(@"\begin{tcolorbox}[colback=KirkukNavy,colframe=KirkukAccent,boxrule=1.5pt,arc=2pt,top=14pt,bottom=14pt]");
        sb.AppendLine(@"\centering");
        sb.AppendLine(@"{\LARGE\bfseries\color{white}WELL COMPLETION DESIGN REPORT}\\[6pt]");
        sb.AppendLine($@"{{\large\color{{cyan!25}}{Esc(well)} --- {Esc(string.IsNullOrWhiteSpace(d.Input.Field) ? "Engineering Study" : d.Input.Field)}}}");
        sb.AppendLine(@"\end{tcolorbox}");
        sb.AppendLine();

        sb.AppendLine($@"\noindent\textbf{{Prepared by:}} {Esc(string.IsNullOrWhiteSpace(d.Input.Engineer) ? "Omar Yilmaz Ezzeldin" : d.Input.Engineer)} \hfill \textbf{{Revision:}} {d.Revision} \quad \textbf{{Date:}} {d.Date:yyyy-MM-dd}\\[6pt]");
        sb.AppendLine(@"\tableofcontents");
        sb.AppendLine(@"\newpage");
        sb.AppendLine();

        foreach (var b in ReportContent.Build(d))
        {
            switch (b.Kind)
            {
                case "H1":
                    sb.AppendLine($@"\section{{{Esc(StripLeadingNum(b.Text))}}}");
                    break;
                case "H2":
                    sb.AppendLine($@"\subsection{{{Esc(b.Text)}}}");
                    break;
                case "P":
                    sb.AppendLine(Esc(b.Text));
                    sb.AppendLine();
                    break;
                case "B":
                    sb.AppendLine($@"\noindent$\bullet$\; {Esc(b.Text)}\\[2pt]");
                    break;
                case "Note":
                    sb.AppendLine(@"\begin{tcolorbox}[colback=KirkukTint,colframe=KirkukAccent,leftrule=3pt,rightrule=0.4pt,toprule=0.4pt,bottomrule=0.4pt,arc=1pt]");
                    sb.AppendLine($@"\small\itshape {Esc(b.Text)}");
                    sb.AppendLine(@"\end{tcolorbox}");
                    break;
                case "Image":
                    if (hasSchem)
                    {
                        sb.AppendLine(@"\begin{figure}[htbp]\centering");
                        sb.AppendLine($@"\includegraphics[width=0.92\textwidth,height=0.78\textheight,keepaspectratio]{{{schemFile}}}");
                        sb.AppendLine($@"\caption{{Depth-true wellbore, telescopic casing program, and completion schematic for {Esc(well)}.}}");
                        sb.AppendLine(@"\end{figure}");
                    }
                    break;
                case "T":
                    if (b.Rows is { Count: > 0 })
                    {
                        int cols = b.Rows.Max(r => r.Length);
                        string spec = string.Join(" ", Enumerable.Repeat("X", cols));
                        sb.AppendLine(@"\begin{center}\small");
                        sb.AppendLine($@"\begin{{tabularx}}{{\textwidth}}{{@{{}}{spec}@{{}}}}");
                        sb.AppendLine(@"\toprule");
                        for (int rIdx = 0; rIdx < b.Rows.Count; rIdx++)
                        {
                            var row = b.Rows[rIdx];
                            string line = string.Join(" & ", Enumerable.Range(0, cols).Select(c =>
                            {
                                string cell = c < row.Length ? Esc(row[c]) : "";
                                return rIdx == 0 ? $@"\textbf{{{cell}}}" : cell;
                            }));
                            sb.AppendLine(line + @" \\");
                            if (rIdx == 0) sb.AppendLine(@"\midrule");
                        }
                        sb.AppendLine(@"\bottomrule");
                        sb.AppendLine(@"\end{tabularx}\end{center}");
                        sb.AppendLine();
                    }
                    break;
            }
        }

        // Dedicated Numbered LaTeX Equations Appendix from Efficiency Calculation
        if (d.Efficiency is { IsValid: true } eff)
        {
            sb.AppendLine(@"\section{Governing Equations \& Step-by-Step LaTeX Derivations}");
            sb.AppendLine("All flow-efficiency calculations follow steady-state radial Darcy flow and Hawkins' skin formulation (CH2, pp. 38--49):");
            sb.AppendLine();
            sb.AppendLine(CompletionEfficiencyCalculator.ToLatexBlock(eff));
        }

        sb.AppendLine(@"\end{document}");
        File.WriteAllText(texPath, sb.ToString(), new UTF8Encoding(false));
    }

    private static string StripLeadingNum(string s)
    {
        int dot = s.IndexOf('.');
        return dot > 0 && dot <= 3 && s[..dot].All(char.IsDigit) ? s[(dot + 1)..].Trim() : s;
    }

    private static string Esc(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace(@"\", @"\textbackslash{}")
                .Replace("&", @"\&").Replace("%", @"\%").Replace("$", @"\$")
                .Replace("#", @"\#").Replace("_", @"\_").Replace("{", @"\{").Replace("}", @"\}")
                .Replace("~", @"\textasciitilde{}").Replace("^", @"\textasciicircum{}")
                .Replace("—", "---").Replace("–", "--").Replace("°", "$^\\circ$")
                .Replace("Δ", @"$\Delta$").Replace("μ", @"$\mu$").Replace("×", @"$\times$")
                .Replace("·", @"$\cdot$").Replace("−", "$-$").Replace("→", @"$\rightarrow$")
                .Replace("ₒ", "$_o$").Replace("ₑ", "$_e$").Replace("•", @"$\bullet$")
                .Replace("≥", @"$\ge$").Replace("≤", @"$\le$").Replace("±", @"$\pm$");
    }
}
