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
    public MainWindow() => InitializeComponent();
    internal bool HasSample => Profiles.Items.Count==1 && Rows.Items.Count==1;
    internal void Display(Imported imported)
    {
        Profiles.ItemsSource = imported.Data.Profiles;
        Profiles.SelectedIndex = Profiles.Items.Count > 0 ? 0 : -1;
        if (Profiles.Items.Count == 0) Status.Text="Keine Profile gespeichert.";
    }
    private async void OpenProfile(object sender,RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter="Profildateien (*.json)|*.json", CheckFileExists=true };
        if (dialog.ShowDialog(this)!=true) return;
        Profiles.ItemsSource=null;
        Rows.ItemsSource=null;
        OpenButton.IsEnabled=false;
        Status.Text="Profildatei wird geprüft …";
        var path = dialog.FileName;
        try { Display(await Task.Run(()=>Portable.OpenAsync(path))); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        { Status.Text="Datei nicht lesbar oder Profilformat ungültig. Das Original bleibt unverändert."; }
        finally { OpenButton.IsEnabled=true; }
    }
    private void SelectProfile(object sender,SelectionChangedEventArgs e)
    {
        if (Profiles.SelectedItem is not Profile p) { Rows.ItemsSource=null; return; }
        Rows.ItemsSource=p.Mods.Select((m,i)=>new {Index=i+1,m.Pak,Source=m.Local?"Lokal":m.WorkshopId}).ToArray();
        Status.Text=$"{Profiles.Items.Count} Profile · {p.Mods.Length} Einträge im gewählten Profil · Dateiverfügbarkeit ungeprüft";
    }
}
