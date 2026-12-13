using System.Windows;
using System.IO;
using System.Net.Http;
using Microsoft.Win32;
using NightCrow.Adapters;
using NightCrow.Domain;

namespace NightCrow.Launcher;

public partial class ServerWindow : Window
{
    private readonly ScanResult scan;
    private readonly CancellationTokenSource stop = new();
    private ServerRow[] checkedRows = [];
    internal Profile? Result { get; private set; }
    internal ServerWindow(ScanResult library, bool online)
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        scan = library;
        Link.IsEnabled = Fetch.IsEnabled = online;
        Info.Text = online ? "Öffentliche Steam-Kollektion oder bestätigte Serverliste verwenden." : "Offline · Liste einfügen oder TXT öffnen.";
        Closed += (_, _) => stop.Cancel();
    }

    private void Invalidate(object sender, RoutedEventArgs e)
    {
        if (Apply == null) return;
        checkedRows = [];
        Apply.IsEnabled = false;
        Rows.ItemsSource = null;
        Info.Text = "Bitte die aktuelle Liste prüfen.";
    }
    internal void ValidateList()
    {
        Invalidate(this, new RoutedEventArgs());
        try
        {
            checkedRows = ServerList.Resolve(Input.Text, scan.Items);
            Rows.ItemsSource = checkedRows;
            int open = checkedRows.Count(x => x.Match == null);
            Apply.IsEnabled = open == 0 && scan.Errors == 0 && scan.Roots > 0;
            Info.Text = scan.Errors > 0 || scan.Roots == 0 ? "Scan fehlt oder unvollständig. Bitte zuerst die Bibliothek prüfen." :
                $"{checkedRows.Length} Einträge   ·   {open} offen   ·   Bitte Reihenfolge mit der Serverliste abgleichen.";
        }
        catch (InvalidDataException ex) { Info.Text = ex.Message; }
    }
    private void CheckList(object sender, RoutedEventArgs e) => ValidateList();
    private bool ReplaceAllowed() => string.IsNullOrWhiteSpace(Input.Text) || MessageBox.Show(this,
        "Aktuelle Eingabe durch die neue Liste ersetzen?", "Eingabe", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    private void ReadList(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Serverliste (UTF-8)|*.txt", AddToRecent = false };
        if (dlg.ShowDialog(this) != true || !ReplaceAllowed()) return;
        try
        {
            var data = PortableFiles.Read(dlg.FileName, 262144);
            var text = new System.Text.UTF8Encoding(false, true).GetString(data).TrimStart('\ufeff');
            if (text.Contains('\0')) throw new InvalidDataException();
            Input.Text = text;
            ValidateList();
        }
        catch (Exception ex) when (Feed.IsFileError(ex) || ex is ArgumentException)
        {
            Invalidate(this, e); Info.Text = "Datei nicht geladen. UTF-8 bis 256 KiB erforderlich.";
        }
    }
    private async void LoadSteam(object sender, RoutedEventArgs e)
    {
        if (!Fetch.IsEnabled || !ReplaceAllowed()) return;
        IsEnabled = false;
        Invalidate(this, e);
        Info.Text = "Steam-Kollektion wird geladen …";
        try
        {
            using var client = Feed.NewClient();
            var ids = await SteamCollection.Load(client, Link.Text, stop.Token);
            if (stop.IsCancellationRequested) return;
            Input.Text = string.Join(Environment.NewLine, ids);
            ValidateList();
        }
        catch (InvalidDataException ex) { Info.Text = ex.Message; }
        catch (OperationCanceledException) { Info.Text = "Zeitüberschreitung beim Steam-Abruf."; }
        catch (Exception ex) when (Feed.IsFileError(ex) || ex is HttpRequestException)
        {
            Info.Text = "Steam nicht erreichbar oder Antwort ungültig. Keine Übernahme.";
        }
        finally { IsEnabled = true; }
    }
    private void Confirm(object sender, RoutedEventArgs e)
    {
        if (!Apply.IsEnabled) return;
        try
        {
            var profile = ServerList.Create(ProfileName.Text.Trim(), checkedRows);
            if (MessageBox.Show(this, $"Reihenfolge der {checkedRows.Length} Einträge geprüft? Als Vorschau B übernehmen und bisherige B-Auswahl ersetzen?",
                "Serverliste bestätigen", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            Result = profile;
            DialogResult = true;
        }
        catch (InvalidDataException) { Info.Text = "Profilnamen und Einträge prüfen."; }
    }
}
