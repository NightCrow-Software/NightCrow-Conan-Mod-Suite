using Microsoft.Win32;
using NightCrow.Domain;
using NightCrow.Adapters;
using System.IO;
using System.Windows;

namespace NightCrow.Launcher;

public partial class Shell
{
    private string? chosenGame;
    private readonly HashSet<string> extraWorkshops = new(StringComparer.OrdinalIgnoreCase);
    private async void OpenPlay(object sender, RoutedEventArgs e)
    {
        if (loading || testing) return;
        if (scanning) { Status.Text = "Bibliothek wird noch gelesen. Bitte kurz warten."; return; }
        if (example)
        {
            if (draft == null) return;
            var demo = new Play(draft, new ScanResult([], 0, 0), null, true) { Owner = this };
            demo.Present(new GamePlan(draft, [], [], draft.Mods.Select(m => m.Pak).ToArray(), false));
            demo.ShowDialog();
            return;
        }
        var selection = scan with
        {
            Games = chosenGame == null ? scan.Games : [chosenGame],
            Workshops = scan.Workshops.Concat(extraWorkshops).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        };
        var play = new Play(draft, selection, manual, steamGame: scan.Games.Length == 1 ? scan.Games[0] : null);
        play.Owner = this;
        play.ShowDialog();
        chosenGame = play.ManualGame ?? chosenGame;
        extraWorkshops.UnionWith(play.Added);
        if (play.Saved is string file && Discard()) await LoadProfiles(file, false);
    }
}

public partial class Play : Window
{
    private readonly Profile? active;
    private readonly HashSet<string> workshops = new(StringComparer.OrdinalIgnoreCase);
    private readonly string backups = Path.Combine(AppContext.BaseDirectory, "Backups");
    private readonly bool simulation;
    private readonly string? steamGame;
    private string? game;
    private GamePlan? plan;
    private bool busy;
    internal string? ManualGame { get; private set; }
    internal List<string> Added { get; } = [];
    public string? Saved { get; private set; }
    internal Play(Profile? profile, ScanResult scan, string? manual, bool demo = false, string? steamGame = null)
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        simulation = demo;
        this.steamGame = steamGame;
        active = profile;
        if (scan.Games.Length == 1) game = scan.Games[0];
        workshops.UnionWith(scan.Workshops);
        if (manual != null && Path.GetFileName(manual) == "440900") workshops.Add(manual);
        TitleLine.Text = profile == null ? "Kein Profil geöffnet" : $"Auswahl   /   {profile.Name}   ·   {profile.Mods.Length} Einträge";
        Check.IsEnabled = profile != null;
        if (demo)
        {
            Title = "NightCrow · Simulation";
            ChooseGame.IsEnabled = Sources.IsEnabled = ChooseWorkshop.IsEnabled = NameBox.IsEnabled = false;
        }
        NameBox.Text = profile?.Name ?? "Neues Profil";
        Reset("Liste auswählen und prüfen. Erst die bestätigte Anwendung schreibt modlist.txt.");
        Closing += (_, e) => e.Cancel = busy;
    }
    private Game Service() => new(game ?? throw new InvalidDataException("Spielordner auswählen."), workshops.ToArray(),
        backups, new WindowsGameProbe(), WindowsGameProbe.StartSteam);
    private void Reset(string note)
    {
        GamePath.Text = game ?? "Bitte den Ordner mit ConanSandbox wählen";
        Roots.Text = $"{workshops.Count} Workshop-Ordner   ·   lokale Mods aus dem gewählten Spiel";
        Roots.ToolTip = string.Join(Environment.NewLine, workshops);
        Write.IsEnabled = Launch.IsEnabled = Save.IsEnabled = false;
        Heading.Text = "VORSCHAU";
        Info.Text = note;
        plan = null;
        Order.ItemsSource = null;
    }
    private void SelectFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { AddToRecent = false };
        if (dialog.ShowDialog(this) != true) return;
        var path = Path.TrimEndingDirectorySeparator(dialog.FolderName);
        if (sender == ChooseGame) game = ManualGame = path;
        else if (Path.GetFileName(path) == "440900") { if (workshops.Add(path)) Added.Add(path); }
        else { Reset("Workshop-Ordner 440900 wählen."); return; }
        Reset("Ordner geändert. Bitte erneut prüfen.");
    }
    private async Task Run(Func<Task> work)
    {
        if (busy || simulation) return;
        IsEnabled = false; busy = true;
        try { await work(); }
        catch (InvalidDataException ex) { Reset(ex.Message); }
        catch (InvalidOperationException) { Reset("Spiel läuft oder Status unklar. Kein Start. Modliste vor dem nächsten Versuch prüfen."); }
        catch (Exception ex) when (Feed.IsFileError(ex) || ex is ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            Reset("Vorgang gestoppt. Liste, PAKs, Zugriffsrechte, freien Dateinamen und Backups prüfen. Kein Spielstart.");
        }
        finally { IsEnabled = true; busy = false; }
    }
    internal void Present(GamePlan next)
    {
        plan = next;
        var profile = next.Profile;
        Heading.Text = $"{profile.Name}   /   {profile.Mods.Length} Einträge";
        NameBox.Text = profile.Name;
        Order.ItemsSource = profile.Mods.Select((m, i) => new { Number = (i + 1).ToString("00"), Name = m.Pak, Source = m.Local ? "Lokal" : m.WorkshopId, Path = next.Paths[i] }).ToArray();
        Info.Text = profile.Mods.Length == 0 ? "Vanilla · Keine Mod-Spielstände ohne ihre Mods laden." :
            next.Previous == null ? "Keine bestehende Liste. Bei Anwendung wird eine neue erstellt." :
            "Vor dem Ersetzen wird die bisherige Liste im Ordner Backups neben der EXE gesichert.";
        if (simulation)
        {
            Info.Text = "Simulation mit Testprofil · Kein Schreiben und kein Spielstart möglich.";
            GamePath.Text = "Testmodus · Keine Spielinstallation verbunden";
            Roots.Text = "Zurück zum echten Profil über Strg+O im Hauptfenster";
        }
        Save.IsEnabled = Write.IsEnabled = !simulation;
        Launch.IsEnabled = !simulation && steamGame != null && string.Equals(steamGame, game, StringComparison.OrdinalIgnoreCase);
        if (!simulation && !Launch.IsEnabled) Info.Text += " Steam-Ziel unklar. Nach Prüfung manuell starten.";
    }
    private async void Prepare(object sender, RoutedEventArgs e)
    {
        string? backup = null;
        if (sender == Restore)
        {
            var pick = new OpenFileDialog { InitialDirectory = backups, Filter = "NightCrow-Sicherung|modlist-*.txt", AddToRecent = false };
            if (pick.ShowDialog(this) != true) return;
            backup = pick.FileName;
        }
        var profile = sender == Check ? active! : new Profile("Vanilla", []);
        Reset("Prüfe Installation und PAK-Dateien …");
        await Run(async () => Present(await Task.Run(() => Service().Preview(profile, backup))));
    }
    private async void Import(object sender, RoutedEventArgs e)
    {
        string? file = null;
        if (sender != Current)
        {
            var pick = new OpenFileDialog { Filter = "Modliste|*.txt", AddToRecent = false };
            if (pick.ShowDialog(this) != true) return;
            file = pick.FileName;
        }
        Reset("Prüfe Modliste …");
        await Run(async () => Present(await Task.Run(() =>
        {
            var service = Service();
            return service.Preview(service.Import(file));
        })));
    }
    private async void SaveProfile(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text)) { Info.Text = "Profilnamen eingeben."; return; }
        var profile = new Profile(NameBox.Text.Trim(), sender == New ? [] : plan!.Profile.Mods);
        var dialog = new SaveFileDialog
        {
            Title = "Als neue Profilablage speichern und öffnen",
            FileName = "Profiles-Kopie.json",
            DefaultExt = ".json",
            Filter = "Go-Profilablage|*.json",
            OverwritePrompt = false,
            AddToRecent = false
        };
        if (dialog.ShowDialog(this) != true) return;
        await Run(async () =>
        {
            await Task.Run(() => Exchange.Export(dialog.FileName, new Store(1, [profile])));
            Saved = dialog.FileName;
        });
        if (Saved != null) Close();
    }
    private async void Apply(object sender, RoutedEventArgs e)
    {
        if (plan is not GamePlan chosen || simulation || busy) return;
        bool play = sender == Launch;
        var service = Service();
        var warning = chosen.Profile.Mods.Length == 0 ? "VANILLA: Die Modliste wird geleert. Modifizierte Spielstände können Schaden nehmen.\n\n" : "";
        var confirm = warning + $"{chosen.Profile.Name} · {chosen.Paths.Length} Einträge\n{service.Target}\n\n" +
            (chosen.Previous == null ? "Neue Liste erstellen." : "Vorherige Liste sichern und ersetzen.") +
            (play ? " Danach Conan über Steam anfordern." : "") + "\n\nJetzt anwenden?";
        if (MessageBox.Show(this, confirm, "NightCrow · Modliste ändern", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        Reset("Erneute Prüfung und Sicherung …");
        await Run(async () =>
        {
            var result = await Task.Run(() => service.Apply(chosen, play, true));
            var note = result.Backup == null ? "Keine Vorgängerdatei." : $"Backups / {Path.GetFileName(result.Backup)}";
            Info.Text = "Modliste geschrieben. " + note + (result.LaunchFailed ? " Start blockiert oder Steam nicht erreichbar." : play ? " Steam-Start angefordert." : "");
        });
    }
}
