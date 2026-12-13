using Microsoft.Win32;
using NightCrow.Domain;
using NightCrow.Adapters;
using System.IO;
using System.Windows;

namespace NightCrow.Launcher;

public partial class Shell
{
    private void OpenDiagnosis(object sender, RoutedEventArgs args)
    {
        if (loading) return;
        var dialog = new Diagnosis(draft, example ? new ScanResult([], 0, 0) : scan, feed) { Owner = this };
        dialog.ShowDialog();
    }
}

public partial class Diagnosis : Window
{
    private readonly Profile? profile;
    private readonly ScanResult scan;
    private readonly Feed feed;
    private CancellationTokenSource? active;
    private bool showingHash;
    internal Diagnosis(Profile? selected, ScanResult library, Feed workshop)
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        profile = selected;
        scan = library;
        feed = workshop;
        Rules.IsEnabled = profile != null;
        Dates.IsEnabled = profile != null && scan.Roots > 0 && scan.Errors == 0;
        Summary.Text = profile == null ? "Profil für Regeln und Zeitvergleich öffnen. Log und SHA-256 sind unabhängig verfügbar." :
            !Dates.IsEnabled ? "Kein vollständiger Scan für den Zeitvergleich. Regeln prüfen den aktuellen Entwurf." :
            "Zeitvergleich und Regeln verwenden den aktuellen Profilentwurf.";
        Reference.TextChanged += (_, _) =>
        {
            if (!showingHash) return;
            Results.ItemsSource = null;
            Summary.Text = "Referenz geändert. PAK erneut vergleichen.";
            showingHash = false;
        };
        Closed += (_, _) => active?.Cancel();
        Results.SelectionChanged += (_, _) => Confirm.IsEnabled = Results.SelectedItem is Finding;
    }

    private void ShowResults(string title, Finding[] findings)
    {
        showingHash = findings.Any(x => x.Kind == "SHA-256");
        Results.ItemsSource = findings;
        Results.SelectedIndex = findings.Length > 0 ? 0 : -1;
        Summary.Text = title + "   ·   " + (findings.Length == 0 ? "Keine passenden Hinweise. Keine Aussage über Fehlerfreiheit." : $"{findings.Length} Hinweise");
    }

    internal void Sample()
    {
        var demo = new Profile("Test", [new("A.pak", "900001"), new("B.pak", "900002")]);
        var rules = Diagnostics.Rules(demo, "braucht|900001|900003|Beispiel A\nkonflikt|900001|900002|Beispiel B");
        var logs = Diagnostics.Log(new StringReader("Start\nFailed to mount\nVersion mismatch\nFailed to load"), default);
        ShowResults("Simulation   /   Keine Aussagen über installierte Mods", [.. rules, .. logs]);
    }
    private void Example(object sender, RoutedEventArgs e) => Sample();
    private void Acknowledge(object sender, RoutedEventArgs e)
    {
        if (Results.SelectedItem is not Finding item || item.Kind.EndsWith(" ✓", StringComparison.Ordinal)) return;
        if (MessageBox.Show(this, "Hinweis manuell geprüft? Die Markierung bestätigt nur die Durchsicht.", "NightCrow", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        int index = Results.SelectedIndex;
        var rows = Results.Items.Cast<Finding>().ToArray();
        rows[index] = item with { Kind = item.Kind + " ✓" };
        Results.ItemsSource = rows;
        Results.SelectedIndex = index;
    }
    private void Cancel(object sender, RoutedEventArgs e) => active?.Cancel();
    private async Task Run(string label, Func<CancellationToken, Task<Finding[]>> work)
    {
        if (active != null) return;
        using var source = new CancellationTokenSource();
        active = source;
        Controls.IsEnabled = Checksum.IsEnabled = Demo.IsEnabled = false;
        Stop.Visibility = Visibility.Visible;
        Results.ItemsSource = null;
        Summary.Text = label + " wird geprüft …";
        try
        {
            var results = await Task.Run(() => work(source.Token), source.Token);
            source.Token.ThrowIfCancellationRequested();
            ShowResults(label, results);
        }
        catch (OperationCanceledException) { Summary.Text = "Prüfung abgebrochen."; }
        catch (Exception ex) when (Feed.IsFileError(ex) || ex is ArgumentException or System.Security.SecurityException)
        {
            Summary.Text = "Prüfung fehlgeschlagen. Lokale Datei, Format, Größe und Leserechte prüfen.";
        }
        finally
        {
            active = null;
            Stop.Visibility = Visibility.Collapsed;
            Controls.IsEnabled = Checksum.IsEnabled = Demo.IsEnabled = true;
        }
    }

    private string? Pick(string filter)
    {
        var dialog = new OpenFileDialog { Filter = filter, AddToRecent = false };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }
    private async void OpenLog(object sender, RoutedEventArgs e)
    {
        if (Pick("UTF-8 bis 16 MiB|*.log;*.txt") is string file)
            await Run("Logmuster", ct => Task.FromResult(Inspection.Log(file, ct)));
    }
    private async void OpenRules(object sender, RoutedEventArgs e)
    {
        if (profile != null && Pick("Regeln in UTF-8 bis 64 KiB|*.txt") is string file)
            await Run("Lokale Regeln", ct => Task.FromResult(Inspection.Rules(file, profile)));
    }
    private async void CompareDates(object sender, RoutedEventArgs e)
    {
        if (profile != null) await Run("Zeitvergleich", ct => Task.FromResult(Inspection.Updates(profile, scan.Items, feed.Find, ct)));
    }
    private async void CheckPak(object sender, RoutedEventArgs e)
    {
        var sha = Reference.Text.Trim();
        if (sha.Length != 64 || !sha.All(char.IsAsciiHexDigit))
        {
            Results.ItemsSource = null;
            Summary.Text = "Eine SHA-256-Referenz mit genau 64 Hexadezimalzeichen eingeben.";
            return;
        }
        if (Pick("Lokale PAK|*.pak") is string file)
            await Run("Prüfsumme", async ct => new[] { await Inspection.Verify(file, sha, ct) });
    }
}
