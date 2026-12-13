using System.Windows;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Controls;

namespace NightCrow.Launcher;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--self-test"] or ["--preview"])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var temp = Directory.CreateTempSubdirectory("nc-f03-");
            try
            {
                var steam = Directory.CreateDirectory(Path.Combine(temp.FullName, "steamapps"));
                var manifest = Path.Combine(steam.FullName, "appmanifest_440900.acf");
                File.WriteAllText(manifest, "\"installdir\"  \"Testordner\"");
                if (Path.GetFileName(Discovery.GameFolder(temp.FullName)) != "Testordner") throw new InvalidOperationException();
                File.WriteAllText(manifest, "\"installdir\"  \"../andere\"");
                if (Path.GetFileName(Discovery.GameFolder(temp.FullName)) != "Conan Exiles") throw new InvalidOperationException();
                var shell = new Shell(temp.FullName, true);
                await shell.Check(e.Args[0] == "--preview");
                shell.Close();
                Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message + " - " + ex.GetBaseException().Message);
                Shutdown(1);
            }
            finally { temp.Delete(true); }
            return;
        }
        var window = new Shell(Path.Combine(AppContext.BaseDirectory, "NightCrowData"), startOffline: e.Args.Contains("--offline"));
        window.Width = Math.Min(window.Width, SystemParameters.WorkArea.Width);
        window.Height = Math.Min(window.Height, SystemParameters.WorkArea.Height);
        window.Show();
    }
}

public partial class Shell
{
    internal async Task Check(bool preview)
    {
        static void Verify(bool value) { if (!value) throw new InvalidOperationException("Launcher-Selbsttest"); }
        void Draw(string name, int w, int h, Window? extra = null)
        {
            var root = (Grid)(extra ?? this).Content;
            Width = w; Height = h; LayoutFor(w, h);
            root.Measure(new Size(w, h)); root.Arrange(new Rect(0, 0, w, h)); root.UpdateLayout();
            if (!preview) return;
            var frame = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            frame.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(frame));
            using var file = File.Create(Path.Combine(AppContext.BaseDirectory, "NC-CMS-2.0.0-" + name + ".png"));
            encoder.Save(file);
        }
        Render(); Draw("Start", 1280, 790);
        await LoadProfiles(Sample, false);
        Verify(example);
        Verify(Profiles.Items.Count == 4 && Mods.Items.Count == 5);
        Draw("Klein", 760, 525); Draw("Profil", 1280, 790);
        var diagnosis = new Diagnosis(draft, new ScanResult([], 0, 0), feed);
        var examples = Path.Combine(AppContext.BaseDirectory, "Beispiele");
        Verify(NightCrow.Adapters.Inspection.Rules(Path.Combine(examples, "Regeln-Beispiel.txt"), draft!).Length == 2);
        Verify(NightCrow.Adapters.Inspection.Log(Path.Combine(examples, "Log-Beispiel.txt"), default).Length == 2);
        diagnosis.Sample();
        Verify(diagnosis.Results.Items.Count == 4 && diagnosis.Confirm.IsEnabled && !diagnosis.Dates.IsEnabled);
        Draw("Diagnose", 950, 680, diagnosis);
        diagnosis.Close();
        var play = new Play(draft, new ScanResult([], 0, 0), null, true);
        play.Present(new NightCrow.Adapters.GamePlan(draft!, [], [], draft!.Mods.Select(m => m.Pak).ToArray(), false));
        Verify(play.Order.Items.Count == 5 && !play.Write.IsEnabled && !play.Launch.IsEnabled);
        Draw("Spiel", 940, 620, play);
        play.Close();
        var tools = Tools();
        Verify(tools.Rows.Items.Count == 5);
        Verify(tools.Build(false).Profiles.Single().Mods.SequenceEqual(((ProfileRow)Profiles.Items[1]).Profile.Mods));
        Draw("Vergleich", 980, 610, tools);
        tools.NewName.Text = "Kopie";
        Verify(tools.Build(true).Profiles.Length == 5);
        Verify(tools.Backup.IsEnabled);

        var emptyTools = new ToolsWindow([], null, null, default, new ScanResult([], 0, 0));
        Verify(!emptyTools.Actions.IsEnabled && !emptyTools.Backup.IsEnabled);
        emptyTools.Close();
        var server = tools.ServerDialog();
        server.ValidateList();
        Verify(server.Apply.IsEnabled && !server.Fetch.IsEnabled);
        Draw("Server", 940, 600, server);
        server.Input.Text = "900002";
        Verify(!server.Apply.IsEnabled);
        server.ValidateList();
        Verify(!server.Apply.IsEnabled);
        server.Close();
        tools.Close();
        var order = draft!.Mods.ToArray();
        Go(2); Reorder(0, 4); Verify(Dirty && draft.Mods[4] == order[0]);
        Reorder(4, 0); Verify(!Dirty && order.SequenceEqual(draft.Mods));
        Profiles.SelectedIndex = 2; Verify(Mods.Items.Count == 0);
        Profiles.SelectedIndex = 3; Verify(Mods.Items.Count == 74);
        tiles = true; Go(1); Draw("Kacheln", 1280, 790);
        Query.Text = "Teil_74"; Render(); Verify(Mods.Items.Count == 1);
        Query.Clear(); tiles = false; Go(2);
        Verify(((Entry)Mods.Items[0]).Mod.Pak == "Test/Teil_74.pak");
        Verify(Mods.Items.Cast<Entry>().Select(e => e.Mod).SequenceEqual(original!.Mods));
        Reorder(73, 0);
        Verify(Dirty && draft.Mods[0] == original.Mods[73]);
        Reorder(0, 73);
        Verify(!Dirty && Mods.Items.Cast<Entry>().Select(e => e.Mod).SequenceEqual(original.Mods));
        Verify(Images.Decode([1, 2, 3]) == null);
        Verify(!Refresh.IsEnabled && example);
    }
}
