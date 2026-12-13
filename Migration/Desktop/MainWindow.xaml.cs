using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using NightCrow.Adapters;
using NightCrow.Domain;

namespace NightCrow.Desktop;

public partial class MainWindow : Window
{
    private static readonly string Example = Path.Combine(AppContext.BaseDirectory, "Beispiele", "go-v1.json");
    public MainWindow()
    {
        InitializeComponent();
        ExampleButton.Visibility = File.Exists(Example) ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void OpenExample(object sender, RoutedEventArgs e) => await LoadAsync(Example);
    internal bool HasSample => Profiles.Items.Count==1 && Rows.Items.Count==1;
    internal void Display(Imported imported)
    {
        Profiles.ItemsSource = imported.Data.Profiles;
        Profiles.SelectedIndex = Profiles.Items.Count > 0 ? 0 : -1;
        if (Profiles.Items.Count == 0) Status.Text="Keine Profile gespeichert.";
    }
    internal async Task<bool> CheckFilesAsync()
    {
        foreach (var suffix in new[] { ".deps.json", ".runtimeconfig.json" })
        {
            await LoadAsync(Path.Combine(AppContext.BaseDirectory, "NightCrow.ProfileCheck" + suffix));
            if (!Status.Text.Contains("Programmdatei") || Rows.Items.Count != 0) return false;
        }
        await LoadAsync(Example);
        return Profiles.Items.Count == 4 && Rows.Items.Count == 5 && Status.Text.StartsWith("TESTDATEN");
    }

    private async void OpenProfile(object sender,RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Profiles.json aus dem Go-Manager auswählen",
            Filter = "Go-Profile (Profiles*.json, go-v1.json)|Profiles*.json;go-v1.json|Alle JSON-Dateien (*.json)|*.json",
            CheckFileExists = true,
            RestoreDirectory = true,
            AddToRecent = false
        };
        if (dialog.ShowDialog(this) == true) await LoadAsync(dialog.FileName);
    }

    internal async Task LoadAsync(string path)
    {
        _example = string.Equals(path, Example, StringComparison.OrdinalIgnoreCase);
        Profiles.ItemsSource=null;
        Rows.ItemsSource=null;
        OpenButton.IsEnabled = ExampleButton.IsEnabled = false;
        Status.Text="Profildatei wird geprüft …";
        try { Display(await Task.Run(()=>Portable.OpenAsync(path))); }
        catch (InvalidDataException ex) { Status.Text = ex.Message; }
        catch (JsonException ex)
        {
            Status.Text = ex.LineNumber is long line
                ? $"JSON oder v1-Struktur ungültig bei Zeile {line + 1}. Bitte UTF-8 und die vollständige Profiles.json prüfen."
                : "JSON-Struktur ungültig. Bitte die vollständige Profiles.json in UTF-8 wählen.";
        }
        catch (UnauthorizedAccessException) { Status.Text = "Kein Lesezugriff. Bitte eine lesbare Kopie wählen."; }
        catch (FileNotFoundException) { Status.Text = "Datei nicht gefunden. Bitte erneut auswählen."; }
        catch (IOException) { Status.Text = "Lesefehler. Bitte Dateisperre und Laufwerk prüfen."; }
        finally { OpenButton.IsEnabled = ExampleButton.IsEnabled = true; }
    }
    private bool _example;
    private void SelectProfile(object sender,SelectionChangedEventArgs e)
    {
        if (Profiles.SelectedItem is not Profile p) { Rows.ItemsSource=null; return; }
        Rows.ItemsSource=p.Mods.Select((m,i)=>new {Index=i+1,m.Pak,Source=m.Local?"Lokal":m.WorkshopId}).ToArray();
        Status.Text=$"{(_example ? "TESTDATEN" : "Profildatei")} · Profile: {Profiles.Items.Count} · {p.Mods.Length} Einträge im gewählten Profil · Dateiverfügbarkeit ungeprüft";
    }
}
