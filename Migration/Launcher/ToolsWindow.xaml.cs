using System.Windows;
using System.IO;
using Microsoft.Win32;
using NightCrow.Domain;
using NightCrow.Adapters;

namespace NightCrow.Launcher;

public partial class Shell
{
    private ReadOnlyMemory<byte> initialBytes;
    private ToolsWindow Tools() => new(Profiles.Items.Cast<ProfileRow>().Select(x => x.Profile).ToArray(),
        original, draft, initialBytes, example ? new ScanResult([], 0, 0) : scan, !offline && !example && !testing, example);
    private void OpenTools(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        var tools = Tools();
        tools.Owner = this;
        tools.ShowDialog();
    }
}

public partial class ToolsWindow : Window
{
    private readonly ReadOnlyMemory<byte> initialBytes;
    private readonly Profile[] originals;
    private readonly ScanResult scan;
    private bool Complete => scan.Roots > 0 && scan.Errors == 0;
    private static readonly Profile Empty = new("Leer", []);
    internal ToolsWindow(Profile[] profiles, Profile? selected, Profile? draft, ReadOnlyMemory<byte> bytes, ScanResult library, bool allowOnline = false, bool example = false)
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        initialBytes = bytes;
        Backup.IsEnabled = !bytes.IsEmpty;
        scan = library;
        online = allowOnline;
        demo = example;
        originals = profiles;
        LeftProfile.ItemsSource = profiles.Length > 0 ? profiles : new[] { Empty };
        LeftProfile.SelectedItem = selected ?? Empty;
        var candidates = profiles.Select(p => p == selected ? draft! : p).ToArray();
        Target.Text = selected != draft ? "B   /   MIT AKTUELLEM ENTWURF" : "B   /   ZIELPROFIL";
        RightProfile.ItemsSource = candidates;
        RightProfile.SelectedItem = selected != draft ? draft : candidates.FirstOrDefault(x => x != selected) ?? selected;
        Compare();
    }
    private readonly bool online, demo;
    internal ServerWindow ServerDialog()
    {
        if (!demo || originals.Length == 0) return new ServerWindow(scan, online);
        var sample = originals[0].Mods.Select(m => new Installed(m, m.Pak)).ToArray();
        var dialog = new ServerWindow(new ScanResult(sample, 1, 0), false);
        dialog.Title = "NightCrow · Simulierter Bestand aus Testprofil 01";
        dialog.ProfileName.Text = "Testserver";
        dialog.Input.Text = "900001\r\n900002|Ziel/Zitadelle.pak\r\nlokal|Lokal/Ödland.pak\r\n900002|Ergänzung/Zitadelle.pak\r\n900003";
        dialog.ValidateList();
        return dialog;
    }
    private void OpenServer(object sender, RoutedEventArgs e)
    {
        var window = ServerDialog();
        window.Owner = this;
        if (window.ShowDialog() != true || window.Result is not Profile profile) return;
        RightProfile.ItemsSource = new[] { profile };
        RightProfile.SelectedIndex = 0;
        Target.Text = "B   /   BESTÄTIGTE SERVERLISTE";
        Compare();
        Note.Text = "Vorschau übernommen. Erst der Export erstellt eine neue Datei.";
    }

    private void RefreshView(object sender, RoutedEventArgs e)
    {
        if (RightProfile?.SelectedItem is Profile p)
        {
            if (sender == RightProfile) NewName.Text = p.Name;
            Compare();
        }
    }
    private void Compare(object? sender = null, RoutedEventArgs? e = null)
    {
        Actions.IsEnabled = RightProfile.SelectedItem != null;
        Bundle.IsEnabled = originals.Length > 0;
        if (RightProfile.SelectedItem is not Profile b || LeftProfile.SelectedItem is not Profile a)
        {
            Counts.Text = "Profil öffnen, JSON importieren oder Workshop-IDs eingeben.";
            Rows.ItemsSource = null;
            return;
        }
        var result = Comparison.Between(a, b, scan.Items, Complete);
        Rows.ItemsSource = result;
        Counts.Text = $"{result.Count(x => x.Change == "Hinzugefügt")} hinzugefügt   ·   {result.Count(x => x.Change == "Entfernt")} entfernt   ·   {result.Count(x => x.Change == "Verschoben")} verschoben   ·   " +
            (Complete ? $"{result.Count(x => x.State == "Fehlt" && x.After != "–")} fehlen in B" : "Bestand unvollständig geprüft");
        Note.Text = "B einzeln speichern oder B unter neuem Namen zu einer Kopie aller Originalprofile hinzufügen.";
    }
    private void Collection(object sender, RoutedEventArgs e)
    {
        Actions.IsEnabled = false;
        Rows.ItemsSource = null;
        try
        {
            var result = Comparison.Collection(Ids.Text, scan.Items, Complete);
            Rows.ItemsSource = result;
            Counts.Text = $"Sammlung   ·   {result.Select(x => x.Source).Distinct().Count()} IDs   ·   {result.Count(x => x.State == "Gefunden")} lokale PAK-Treffer";
            Note.Text = "B zeigt die Position der ID. Mehrere PAKs je ID bleiben sichtbar. Keine automatische Übernahme.";
        }
        catch (InvalidDataException ex) { Counts.Text = ex.Message; Note.Text = "Beispiel für die Eingabe   900001, 900002"; }
    }
    private async void ImportFile(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Profile|*.json", AddToRecent = false };
        if (dialog.ShowDialog(this) != true) return;
        IsEnabled = false;
        try
        {
            var data = await Task.Run(() => Exchange.Import(PortableFiles.Read(dialog.FileName, 16 * 1024 * 1024)));
            if (data.Profiles.Length == 0) throw new InvalidDataException();
            RightProfile.ItemsSource = data.Profiles;
            RightProfile.SelectedIndex = 0;
            Target.Text = $"B   /   IMPORT   ·   {data.Profiles.Length} PROFILE";
            Compare();
            Note.Text = "Importvorschau. Nur das ausgewählte Profil B wird beim Export übernommen.";
        }
        catch (Exception ex) when (Feed.IsFileError(ex) || ex is ArgumentException)
        {
            Note.Text = "Import abgelehnt. Lesbares, nicht leeres Profilformat v1 ohne doppelte Einträge erforderlich.";
        }
        finally { IsEnabled = true; }
    }
    internal Store Build(bool bundle)
    {
        var profile = ((Profile)RightProfile.SelectedItem) with { Name = NewName.Text };
        var result = new Store(1, bundle ? [.. originals, profile] : [profile]);
        result.Validate();
        return result;
    }
    private async void SaveOriginal(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Go-Profile|*.json",
            DefaultExt = ".json",
            FileName = "Profiles-Backup.json",
            Title = "Ursprüngliche Profilablage ohne Entwurf sichern",
            AddToRecent = false,
            OverwritePrompt = false
        };
        if (dialog.ShowDialog(this) != true) return;
        IsEnabled = false;
        try
        {
            await Task.Run(() => Exchange.Backup(dialog.FileName, initialBytes));
            Note.Text = "Bytegenaue Kopie der ursprünglich geöffneten Datei gespeichert und geprüft.";
        }
        catch (Exception ex) when (Feed.IsFileError(ex) || ex is ArgumentException)
        {
            Note.Text = "Sicherung fehlgeschlagen. Neuen Dateinamen und beschreibbaren Ordner wählen.";
        }
        finally { IsEnabled = true; }
    }
    private async void Export(object sender, RoutedEventArgs e)
    {
        Store data;
        try { data = Build(sender == Bundle); }
        catch (InvalidDataException) { Note.Text = "Bitte einen eindeutigen, nicht leeren Namen für B wählen."; return; }
        var dialog = new SaveFileDialog
        {
            Filter = "Go-Profile|*.json",
            DefaultExt = ".json",
            FileName = "Profiles-Kopie.json",
            Title = $"{data.Profiles.Length} Profil(e) als neue Datei speichern",
            AddToRecent = false,
            OverwritePrompt = false
        };
        if (dialog.ShowDialog(this) != true) return;
        IsEnabled = false;
        try
        {
            await Task.Run(() => Exchange.Export(dialog.FileName, data));
            Note.Text = $"Neue Datei mit {data.Profiles.Length} Profil(en) geprüft und gespeichert. Mit Strg+O im Launcher öffnen.";
        }
        catch (Exception ex) when (Feed.IsFileError(ex) || ex is ArgumentException)
        {
            Note.Text = "Export abgelehnt. Freien JSON-Dateinamen und beschreibbaren Ordner wählen. Maximal 16 MiB.";
        }
        finally { IsEnabled = true; }
    }
}
