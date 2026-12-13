using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using NightCrow.Domain;
using NightCrow.Adapters;

namespace NightCrow.Launcher;

internal sealed record ProfileRow(Profile Profile, ImageSource Cover)
{
    public string Name => Profile.Name;
    public int Count => Profile.Mods.Length;
}
internal sealed record Entry(Mod Mod, int Index, string Title, string State, Brush Tone, ImageSource Thumb)
{
    public string Position => Index < 0 ? "—" : (Index + 1).ToString("00");
    public string Source => Mod.Local ? "Lokal" : Mod.WorkshopId;
    public string Caption => Title == Mod.Pak ? Source : Mod.Pak + "   ·   " + Source;
    public string Description => $"{Title}\n{Mod.Pak}\n{Source}   ·   {State}";
}

public partial class Shell : Window
{
    private readonly PortableFiles files;
    private readonly HttpClient http = Feed.NewClient();
    private readonly Feed feed;
    private readonly bool testing;
    private readonly ImageSource emblem;
    private readonly Dictionary<string, ImageSource> thumbs = new();
    private readonly Dictionary<string, string> pictureNotes = new();
    private ScanResult scan = new([], 0, 0);
    private Profile? original, draft;
    private bool example, offline, tiles, editing, loading, scanning, closed;
    private int page, filter, revision;
    private string? manual;
    private string scanNote = "", cacheNote = "", syncNote = "";
    private CancellationTokenSource job = new();
    private Task? running;
    private Point anchor;
    private Entry? dragging;
    private static readonly string[] Filters = ["Alle", "Im Profil", "Inaktiv", "Zu prüfen"];
    private Brush Ice => (Brush)FindResource("Ice");
    private Brush Dim => (Brush)FindResource("Dim");
    private Brush Ember => (Brush)FindResource("Ember");
    private bool Dirty => draft != null && original != null && !draft.Mods.SequenceEqual(original.Mods);
    private static string KeyOf(Mod m) => m.WorkshopId + "|" + m.Pak.Replace('\\', '/');
    private static readonly StringComparer Match = StringComparer.OrdinalIgnoreCase;
    private static string Sample => Path.Combine(AppContext.BaseDirectory, "Beispiele", "go-v1.json");

    internal Shell(string dataFolder, bool test = false, bool startOffline = false)
    {
        testing = test;
        files = new(dataFolder);
        feed = new(files, http);
        InitializeComponent();
        emblem = new BitmapImage(new Uri("pack://application:,,,/Art/NightCrow-Emblem.png"));
        try { manualOnly = File.Exists(files.Location("manual.flag")); offline = test || startOffline || File.Exists(files.Location("offline.flag")); }
        catch (Exception error) when (Feed.IsFileError(error)) { offline = true; }
        Loaded += async (_, _) =>
        {
            if (test) return;
            Render();
            var own = Path.Combine(AppContext.BaseDirectory, "Profiles.json");
            if (File.Exists(own)) await LoadProfiles(own, false, true);
            await Scan();
        };
        Closing += (_, e) => { if (!Discard()) e.Cancel = true; };
        Closed += (_, _) => { closed = true; job.Cancel(); http.Dispose(); };
    }

    private bool Discard() => !Dirty || MessageBox.Show(this, "Der Profilentwurf wurde nicht in der Profilablage gespeichert. Entwurf verwerfen?",
        "NightCrow", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    private void Resize(object sender, SizeChangedEventArgs e)
    {
        if (DetailPanel == null) return;
        LayoutFor(ActualWidth, ActualHeight);
    }
    private void LayoutFor(double width, double height)
    {
        Side.Width = new GridLength(width < 960 ? 178 : 216);
        DetailPanel.Visibility = width >= 1080 ? Visibility.Visible : Visibility.Collapsed;
        DetailPanel.Width = width < 1210 ? 235 : 274;
        Hero.Height = Math.Clamp(height * .235, 148, 220);
        HeroText.MaxWidth = Math.Max(310, (width - Side.Width.Value - 64) * .58);
        Banner.Visibility = width < 890 ? Visibility.Collapsed : Visibility.Visible;
        RefreshLabel.Text = width < 1100 ? "Workshop" : "Workshop aktualisieren";
        Adjust(height);
    }
    private void Adjust(double? h = null)
    {
        Hero.Visibility = page == 0 && (h ?? ActualHeight) >= 660 ? Visibility.Visible : Visibility.Collapsed;
        Metrics.Visibility = (h ?? ActualHeight) >= 615 ? Visibility.Visible : Visibility.Collapsed;
        SearchStrip.Visibility = page != 2 ? Visibility.Visible : Visibility.Collapsed;
    }
    private void Navigate(object sender, RoutedEventArgs e) => Go(sender == Home ? 0 : sender == LibraryTab ? 1 : 2);
    private void Go(int target)
    {
        page = target; filter = 0; Query.Clear(); Render();
    }
    private void ViewMode(object sender, RoutedEventArgs e) { tiles = sender == TileMode; Render(); }
    private void FilterClicked(object sender, RoutedEventArgs e) { filter = (filter + 1) % Filters.Length; Render(); }
    private void Search(object sender, TextChangedEventArgs e) { if (IsLoaded) Render(); }
    private void KeyPressed(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (Keyboard.Modifiers == ModifierKeys.Alt && key is Key.D1 or Key.D2 or Key.D3) Go((int)key - (int)Key.D1);
        else if (Keyboard.Modifiers == ModifierKeys.Control && key == Key.O) OpenProfile(this, e);
        else if (Keyboard.Modifiers == ModifierKeys.Control && key == Key.F) { if (page == 2) Go(1); Query.Focus(); Query.SelectAll(); }
        else if (key == Key.F5 && Refresh.IsEnabled) RefreshClicked(this, e);
        else if (Keyboard.Modifiers == ModifierKeys.Alt && key is Key.Up or Key.Down && page == 2)
            Move(key == Key.Up ? Up : Down, e);
        else if (key == Key.F2 && Mods.SelectedItem != null) ShowEntry();
        else if (key == Key.Enter && Mods.IsKeyboardFocusWithin && Change.IsEnabled) Edit(this, e);
        else if (key == Key.Escape && Query.Text.Length > 0) Query.Clear();
        else return;
        e.Handled = true;
    }

    private void ShowEntry()
    {
        if (Mods.SelectedItem is not Entry entry) return;
        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new Image { Source = Preview.Source, Height = 165, Stretch = Stretch.Uniform });
        panel.Children.Add(new TextBlock
        {
            Text = entry.Description + "\n" + DetailDate.Text + "\n" + PictureNote.Text,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 12, 0, 10)
        });
        var close = new Button { Content = "Schließen", IsCancel = true, IsDefault = true };
        panel.Children.Add(close);
        var dialog = new Window
        {
            Owner = this,
            Title = "NightCrow · Mod-Details",
            Width = 420,
            Height = 405,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = (Brush)FindResource("Panel"),
            Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
        };
        close.Click += (_, _) => dialog.Close();
        dialog.ShowDialog();
    }
    private void Inspect(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && Hit(source) != null) { dragging = null; ShowEntry(); }
    }

    private async void OpenProfile(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        var dialog = new OpenFileDialog { Title = "Kopie der Profiles.json öffnen", Filter = "Go-Profile|Profiles*.json;go-v1.json|Alle JSON-Dateien|*.json", AddToRecent = false };
        if (dialog.ShowDialog(this) == true && Discard()) await LoadProfiles(dialog.FileName, false);
    }
    private async void Examples(object sender, RoutedEventArgs e)
    {
        if (!loading && Discard()) await LoadProfiles(Sample, true);
    }
    private bool portableStore;
    private static byte[] NameDigest(Profile p) => System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(p.Name));
    private int InitialSelection(ProfileRow[] rows)
    {
        if (rows.Length == 0) return -1;
        if (!portableStore) return 0;
        try
        {
            var path = files.Location("last-profile.bin");
            if (File.Exists(path))
            {
                var digest = PortableFiles.Read(path, 32);
                int i = Array.FindIndex(rows, r => NameDigest(r.Profile).SequenceEqual(digest));
                if (i >= 0) return i;
            }
        }
        catch (Exception ex) when (Feed.IsFileError(ex)) { }
        return 0;
    }

    private async Task LoadProfiles(string path, bool sample, bool starting = false)
    {
        loading = true;
        Profiles.IsEnabled = false;
        try
        {
            var imported = await Task.Run(() => Portable.OpenAsync(path));
            if (closed) return;
            initialBytes = imported.Original;
            example = sample || Match.Equals(Path.GetFullPath(path), Sample);
            editing = true;
            var rows = imported.Data.Profiles.Select(p => new ProfileRow(p, ReadCover(p.Name))).ToArray();
            Profiles.ItemsSource = rows;
            portableStore = !testing && !example && Match.Equals(Path.GetFullPath(path), Path.Combine(AppContext.BaseDirectory, "Profiles.json"));
            Profiles.SelectedIndex = InitialSelection(rows);
            editing = false;
            EmptyProfile.Text = rows.Length == 0 ? "Keine Profile enthalten" : "";
            EmptyProfile.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            original = draft = (Profiles.SelectedItem as ProfileRow)?.Profile;
            thumbs.Clear(); pictureNotes.Clear(); syncNote = cacheNote = "";
            Go(0); if (!starting) Schedule();
        }
        catch (Exception ex) when (Feed.IsFileError(ex))
        {
            Status.Text = ex is InvalidDataException ? ex.Message : "Profildatei nicht lesbar. Bitte eine vollständige Profiles.json in UTF-8 wählen.";
        }
        finally { editing = loading = false; Profiles.IsEnabled = true; }
    }
    private void ChangeProfile(object sender, SelectionChangedEventArgs e)
    {
        if (editing || Profiles.SelectedItem is not ProfileRow row) return;
        if (!Discard())
        {
            editing = true;
            Profiles.SelectedItem = Profiles.Items.Cast<ProfileRow>().FirstOrDefault(p => p.Profile == original);
            editing = false; return;
        }
        original = draft = row.Profile;
        if (portableStore)
        {
            try { files.Save("last-profile.bin", NameDigest(row.Profile)); }
            catch (Exception ex) when (Feed.IsFileError(ex)) { cacheNote = "Letzte Auswahl nicht gespeichert"; }
        }
        filter = 0; Query.Clear(); Render(); Schedule();
    }

    private ImageSource ReadCover(string name)
    {
        try
        {
            var file = files.Location(Images.Name((example ? "demo:" : "real:") + name));
            if (File.Exists(file)) return Images.Decode(PortableFiles.Read(file, Feed.ImageLimit)) ?? emblem;
        }
        catch (Exception e) when (Feed.IsFileError(e)) { }
        return emblem;
    }
    private void Picture(object sender, RoutedEventArgs e)
    {
        if (original == null) return;
        try
        {
            var leaf = Images.Name((example ? "demo:" : "real:") + original.Name);
            if (Keyboard.Modifiers == ModifierKeys.Shift)
            {
                if (MessageBox.Show(this, "Nur das zugeordnete Bild im Launcher zurücksetzen?", "Profilbild", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                File.Delete(files.Location(leaf));
            }
            else
            {
                var dlg = new OpenFileDialog { Filter = "PNG oder JPEG|*.png;*.jpg;*.jpeg", AddToRecent = false };
                if (dlg.ShowDialog(this) != true) return;
                files.Save(leaf, Images.Portrait(PortableFiles.Read(dlg.FileName, Feed.ImageLimit)));
            }
            editing = true;
            var index = Profiles.SelectedIndex;
            var rows = Profiles.Items.Cast<ProfileRow>().ToArray();
            rows[index] = rows[index] with { Cover = ReadCover(original.Name) };
            Profiles.ItemsSource = rows; Profiles.SelectedIndex = index;
            Status.Text = "Profilbild im portablen Launcher-Ordner aktualisiert.";
        }
        catch (Exception ex) when (Feed.IsFileError(ex)) { Status.Text = "Bild nicht verwendbar. PNG/JPEG bis 12 MiB und 20 MP, Schreibrechte prüfen."; }
        finally { editing = false; }
    }
    private async void ScanClicked(object sender, RoutedEventArgs e) { manual = null; chosenGame = null; extraWorkshops.Clear(); await Scan(); }
    private async void Browse(object sender, RoutedEventArgs e)
    {
        if (scanning) return;
        var dlg = new OpenFolderDialog { Title = "Workshop-Verzeichnis 440900 oder lokalen Mods-Ordner auswählen", AddToRecent = false };
        if (dlg.ShowDialog(this) != true) return;
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(dlg.FolderName));
        if (name != "440900" && !name.Equals("Mods", StringComparison.OrdinalIgnoreCase)) { Status.Text = "Bitte den Ordner 440900 oder Mods auswählen."; return; }
        manual = dlg.FolderName; await Scan();
    }
    private async Task Scan()
    {
        if (scanning || testing || example || closed) return;
        scanning = true; ScanButton.IsEnabled = Folder.IsEnabled = false;
        scanNote = "Bibliotheken werden gelesen …"; ShowStatus();
        try { scan = await Task.Run(() => Discovery.Scan(manual)); }
        catch (Exception e) when (Feed.IsFileError(e) || e is ArgumentException or System.Security.SecurityException)
        { scan = new([], 0, 1); }
        finally { scanning = false; ScanButton.IsEnabled = Folder.IsEnabled = true; }
        if (closed) return;
        scanNote = scan.Errors > 0 ? "Scan unvollständig" : scan.Roots == 0 ? "Kein Modordner gefunden" : $"{scan.Roots} Modordner";
        Render(); Schedule();
    }

    private void ToggleOffline(object sender, RoutedEventArgs e)
    {
        if (example || testing) return;
        offline = !offline;
        try
        {
            if (offline) files.Save("offline.flag", [1]);
            else if (File.Exists(files.Location("offline.flag"))) File.Delete(files.Location("offline.flag"));
        }
        catch (Exception ex) when (Feed.IsFileError(ex)) { cacheNote = "Modus nur für diese Sitzung"; }
        Schedule(); Render();
    }
    private bool manualOnly;
    private void ToggleAuto(object sender, RoutedEventArgs e)
    {
        if (offline || example || testing) return;
        try
        {
            if (manualOnly) File.Delete(files.Location("manual.flag"));
            else files.Save("manual.flag", [1]);
            manualOnly = !manualOnly;
            Schedule();
            ShowStatus();
        }
        catch (Exception ex) when (Feed.IsFileError(ex)) { Status.Text = "Abrufmodus nicht speicherbar."; }
    }

    private void RefreshClicked(object sender, RoutedEventArgs e)
    {
        if (!offline && !example && !testing) Schedule(true);
    }
    private string[] Ids() => scan.Items.Select(x => x.Mod.WorkshopId)
        .Concat(draft?.Mods.Select(m => m.WorkshopId) ?? []).Where(Mod.IsId).Distinct().ToArray();
    private void Schedule(bool explicitRefresh = false)
    {
        job.Cancel();
        var prior = running;
        var next = new CancellationTokenSource();
        job = next;
        var epoch = ++revision;
        running = Update(prior, epoch, next.Token, offline || (manualOnly && !explicitRefresh));
    }
    private async Task Update(Task? prior, int epoch, CancellationToken cancel, bool cacheOnlyMode)
    {
        try
        {
            if (prior != null) await prior;
            if (cancel.IsCancellationRequested || closed) return;
            if (example || testing) { syncNote = "Testdaten · ohne Netzwerk"; return; }
            var ids = Ids();
            if (ids.Length == 0) { syncNote = "Keine Workshop-IDs"; return; }
            Refresh.IsEnabled = false;
            var invalid = await Task.Run(() => feed.ReadCache(ids), cancel);
            if (epoch != revision) return;
            cacheNote = invalid == 0 ? "" : $"{invalid} beschädigte Cache-Einträge";
            syncNote = offline ? "Offline · Cache" : cacheOnlyMode ? "Manuell · Cache" : scanning ? "Warte auf Scan" : "Workshop wird aktualisiert …";
            Render();
            if (scanning) return;
            if (!cacheOnlyMode)
            {
                await Pictures(true);
                if (epoch != revision) return;
                Render();
                var report = await Task.Run(() => feed.SyncAsync(ids, cancel), cancel);
                if (epoch != revision || report == null) return;
                syncNote = $"{report.Fresh} geladen · {report.Cached} Cache · {report.Missing} offen";
                if (report.Warnings.Length != 0) syncNote += " · " + string.Join(" · ", report.Warnings);
                Render();
            }
            int failures = await Pictures(cacheOnlyMode);
            if (epoch != revision) return;
            if (failures > 0) syncNote += $" · {failures} Bildhinweise";
            Render();

            async Task<int> Pictures(bool cacheOnly)
            {
                int warnings = 0;
                await Parallel.ForEachAsync(ids, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancel }, async (id, ct) =>
                {
                    var entry = feed.Find(id);
                    if (entry == null) return;
                    var result = await feed.PreviewAsync(entry, cacheOnly, b => Images.Decode(b) != null, ct);
                    var bitmap = result.Bytes == null ? null : Images.Decode(result.Bytes);
                    await Dispatcher.InvokeAsync(() =>
                    {
                        if (epoch != revision || closed) return;
                        if (bitmap != null) thumbs[id] = bitmap;
                        if (result.Warning != null) { pictureNotes[id] = result.Warning; warnings++; }
                        else pictureNotes.Remove(id);
                        if (Mods.SelectedItem is Entry current && current.Mod.WorkshopId == id) Detail(current);
                    });
                });
                return warnings;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (Feed.IsFileError(ex) || ex is HttpRequestException or ArgumentException or InvalidOperationException)
        { if (epoch == revision) syncNote = "Workshop unvollständig · Cache bleibt verfügbar"; }
        finally
        {
            if (epoch == revision && !closed)
            {
                ShowStatus();
                Refresh.IsEnabled = !offline && !example && !testing;
            }
        }
    }

    private void ShowStatus()
    {
        Status.Text = string.Join("   ·   ", new[] { example ? "Testprofile" : scanNote, syncNote, cacheNote }.Where(s => s.Length > 0));
        AutoMode.Content = manualOnly ? "Manuell" : "Auto";
        AutoMode.IsEnabled = !offline && !example && !testing;
        Online.Content = example || offline ? "Offline" : "Online";
        Online.IsEnabled = !example && !testing;
        ScanButton.IsEnabled = Folder.IsEnabled = !scanning && !example && !testing;
        Refresh.IsEnabled = !offline && !example && !testing && (running == null || running.IsCompleted);
    }

}
