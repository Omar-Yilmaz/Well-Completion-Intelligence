using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using WCI.App.Services;
using WCI.Data;
using WCI.Reporting;

namespace WCI.App.ViewModels;

public sealed record PreviewPage(int Number, string Caption, BitmapSource Image);

public sealed partial class ReportsViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    private readonly AppSettings _settings; private readonly ProjectRepository _repo;

    public ObservableCollection<PreviewPage> PreviewPages { get; } = new();

    [ObservableProperty] private string _company;
    [ObservableProperty] private string _logoPath;
    [ObservableProperty] private bool _useKirkukBranding = true;
    [ObservableProperty] private string _status = "Ready to preview or export branded DOCX, PDF, and LaTeX (.tex) reports.";
    [ObservableProperty] private string _pageText = "Click 'Preview All Report Pages' to render all pages";
    [ObservableProperty] private double _zoom = 0.78;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviewCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportPdfCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportDocxCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportLatexCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportBothCommand))]
    private bool _isBusy;

    public ReportsViewModel(ProjectSession s, AppSettings st, ProjectRepository repo)
    {
        Session = s; _settings = st; _repo = repo;
        _company = string.IsNullOrWhiteSpace(st.Company)
            ? "University of Kirkuk — College of Engineering — Department of Petroleum Engineering"
            : st.Company;
        _logoPath = st.LogoPath;
        s.DefaultsUpdated += () =>
        {
            if (!string.IsNullOrWhiteSpace(_settings.Company)) Company = _settings.Company;
        };
    }

    private bool CanRunExport() => !IsBusy;

    private ReportData? Data()
    {
        if (Session.Recommendation == null) { Status = "Run an analysis (or load a Ready Case) first."; return null; }
        byte[]? univLogo = UseKirkukBranding && File.Exists(AppPaths.UniversityLogo) ? File.ReadAllBytes(AppPaths.UniversityLogo) : null;
        byte[]? collLogo = UseKirkukBranding && File.Exists(AppPaths.CollegeLogo) ? File.ReadAllBytes(AppPaths.CollegeLogo) : null;
        byte[]? customLogo = File.Exists(LogoPath) ? File.ReadAllBytes(LogoPath) : null;

        return new ReportData
        {
            Input = Session.Input,
            Recommendation = Session.Recommendation,
            Explanation = Session.Explanation,
            Efficiency = Session.Efficiency,
            Schematic = Session.Schematic,
            SchematicPng = Session.Schematic == null ? null : SchematicDrawing.ToPng(Session.Schematic, null, 2.2),
            LogoPng = customLogo ?? univLogo,
            UniversityLogoPng = univLogo ?? customLogo,
            CollegeLogoPng = collLogo,
            Options = Session.Knowledge.Options,
            Equipment = Session.Knowledge.Equipment,
            Company = Company,
            Revision = Session.Revision
        };
    }

    [RelayCommand]
    private void BrowseLogo()
    {
        var d = new OpenFileDialog { Filter = "PNG logo|*.png" };
        if (d.ShowDialog() == true) { LogoPath = d.FileName; _settings.LogoPath = LogoPath; _settings.Save(); }
    }

    [RelayCommand(CanExecute = nameof(CanRunExport))]
    private async Task ExportPdf()
    {
        var data = Data(); if (data == null) return;
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "PDF Report|*.pdf", FileName = $"{well}-Completion-Report-Rev{Session.Revision}.pdf" };
        if (d.ShowDialog() != true) return;
        IsBusy = true;
        Status = "Generating branded PDF report...";
        try { await Task.Run(() => PdfReport.Write(data, d.FileName)); Status = "Saved PDF: " + d.FileName; Record("PDF", d.FileName); }
        catch (Exception ex) { Status = "PDF failed: " + ex.Message; Serilog.Log.Error(ex, "PDF export"); }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanRunExport))]
    private async Task ExportDocx()
    {
        var data = Data(); if (data == null) return;
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "Word Report|*.docx", FileName = $"{well}-Completion-Report-Rev{Session.Revision}.docx" };
        if (d.ShowDialog() != true) return;
        IsBusy = true;
        Status = "Generating branded Word (.docx) report...";
        try { await Task.Run(() => DocxReport.Write(data, d.FileName)); Status = "Saved DOCX: " + d.FileName; Record("DOCX", d.FileName); }
        catch (Exception ex) { Status = "Word export failed: " + ex.Message; Serilog.Log.Error(ex, "DOCX export"); }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanRunExport))]
    private async Task ExportLatex()
    {
        var data = Data(); if (data == null) return;
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "LaTeX Source|*.tex", FileName = $"{well}-Completion-Report-Rev{Session.Revision}.tex" };
        if (d.ShowDialog() != true) return;
        IsBusy = true;
        Status = "Generating LaTeX (.tex) report & image assets...";
        try { await Task.Run(() => LatexReport.Write(data, d.FileName)); Status = "Saved LaTeX (.tex + logos + schematic): " + d.FileName; Record("TEX", d.FileName); }
        catch (Exception ex) { Status = "LaTeX export failed: " + ex.Message; Serilog.Log.Error(ex, "LaTeX export"); }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanRunExport))]
    private async Task ExportBoth()
    {
        var data = Data(); if (data == null) return;
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "PDF Report|*.pdf", FileName = $"{well}-Completion-Report-Rev{Session.Revision}.pdf", Title = "Save PDF + matching DOCX report" };
        if (d.ShowDialog() != true) return;
        string pdfPath = d.FileName;
        string docxPath = Path.ChangeExtension(pdfPath, ".docx");
        IsBusy = true;
        Status = "Generating both PDF and DOCX reports...";
        try
        {
            await Task.Run(() => { PdfReport.Write(data, pdfPath); DocxReport.Write(data, docxPath); });
            Status = $"Saved both PDF & DOCX:\n{pdfPath}\n{docxPath}";
            Record("PDF", pdfPath); Record("DOCX", docxPath);
        }
        catch (Exception ex) { Status = "Export failed: " + ex.Message; Serilog.Log.Error(ex, "ExportBoth"); }
        finally { IsBusy = false; }
    }

    private void Record(string fmt, string path) { if (Session.ProjectId is int id) _repo.RecordReport(id, Session.Revision, fmt, path); }

    [RelayCommand(CanExecute = nameof(CanRunExport))]
    private async Task Preview()
    {
        var data = Data(); if (data == null) return;
        IsBusy = true;
        Status = "Rendering all PDF pages...";
        try
        {
            var rawPages = await Task.Run(() => PdfReport.Preview(data));
            PreviewPages.Clear();
            int total = rawPages.Count;
            for (int i = 0; i < total; i++)
            {
                var bmp = SchematicDrawing.ToBitmap(rawPages[i]);
                PreviewPages.Add(new PreviewPage(i + 1, $"Page {i + 1} of {total}", bmp));
            }
            PageText = total == 0 ? "No pages rendered" : $"Showing all {total} page(s) — scroll to view";
            Status = $"Rendered {total} page(s).";
        }
        catch (Exception ex) { Status = "Preview failed: " + ex.Message; Serilog.Log.Error(ex, "Preview"); }
        finally { IsBusy = false; }
    }

    [RelayCommand] private void ResetZoom() => Zoom = 0.78;
}
