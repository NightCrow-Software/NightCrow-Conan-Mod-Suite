using NightCrow.Adapters;
using NightCrow.Domain;
using System.Text;

internal static class GameTests
{
    private sealed class Status : IGameProbe
    {
        public int Calls;
        public int BlockAt = int.MaxValue;
        public GameState State = GameState.Running;
        public GameState Check() => ++Calls >= BlockAt ? State : GameState.Stopped;
    }
    public static void Run(string root)
    {
        static void Check(bool success) { if (!success) throw new Exception("F07-Test fehlgeschlagen"); }
        static void Reject(Action action)
        {
            try { action(); } catch (Exception e) when (e is IOException or InvalidOperationException or InvalidDataException or UnauthorizedAccessException) { return; }
            throw new Exception("F07-Sperre fehlt");
        }
        var game = Directory.CreateDirectory(Path.Combine(root, "fixture-game")).FullName;
        var sandbox = Path.Combine(game, "ConanSandbox");
        Directory.CreateDirectory(Path.Combine(sandbox, "Binaries", "Win64"));
        var mods = Directory.CreateDirectory(Path.Combine(sandbox, "Mods")).FullName;
        var workshop = Path.Combine(root, "fixture-workshop", "440900");
        var dir = Directory.CreateDirectory(Path.Combine(workshop, "123")).FullName;
        var a = Path.Combine(dir, "A.pak");
        var b = Path.Combine(dir, "B.pak");
        var c = Path.Combine(mods, "Ö.pak");
        foreach (var path in new[] { a, b, c }) File.WriteAllBytes(path, [1]);
        var profile = new Profile("Test", [new("B.pak", "123"), new("Ö.pak", Local: true), new("A.pak", "123")]);
        var status = new Status();
        var launched = 0;
        var backups = Path.Combine(root, "fixture-backup");
        var service = new Game(game, [workshop], backups, status, () => launched++);
        var target = service.Target;
        var original = Encoding.UTF8.GetBytes("*" + a + "\n");
        var expected = Encoding.UTF8.GetBytes($"*{b}\r\n*{c}\r\n*{a}\r\n");
        Check(WindowsGameProbe.IsGame("ConanSandbox-Win64-Shipping") && WindowsGameProbe.IsGame("Conan Exiles"));
        Check(!WindowsGameProbe.IsGame("NightCrow.ConanModSuite"));
        var first = service.Preview(profile);
        Check(first.Previous == null && first.Next.SequenceEqual(expected) && !File.Exists(target));
        File.WriteAllBytes(target, original);
        Reject(() => service.Apply(first, true, false));
        Check(service.Import(null).Mods.Single().Pak == "A.pak");
        var plan = service.Preview(profile);
        foreach (var state in new[] { GameState.Unknown, GameState.Running })
        {
            foreach (var stage in new[] { 1, 4 })
            {
                status.Calls = 0; status.BlockAt = stage; status.State = state;
                Reject(() => service.Apply(plan, true, false));
                Check(File.ReadAllBytes(target).SequenceEqual(original) && launched == 0);
            }
        }
        status.BlockAt = int.MaxValue;
        var broken = new Game(game, [workshop], a, status, () => launched++);
        Reject(() => broken.Apply(plan, true, false));
        File.WriteAllBytes(a, []);
        Reject(() => service.Apply(plan, true, false));
        File.Delete(a);
        Reject(() => service.Apply(plan, true, false));
        File.WriteAllBytes(a, [1]);
        var second = Directory.CreateDirectory(Path.Combine(root, "fixture-extra", "440900", "123"));
        File.WriteAllBytes(Path.Combine(second.FullName, "A.pak"), [1]);
        Reject(() => new Game(game, [workshop, second.Parent!.FullName], backups, status, () => launched++).Preview(profile));
        Check(File.ReadAllBytes(target).SequenceEqual(original) && launched == 0);
        File.WriteAllBytes(target, [1, 2, 3]);
        Reject(() => service.Apply(plan, true, false));
        Check(File.ReadAllBytes(target).SequenceEqual(new byte[] { 1, 2, 3 }) && launched == 0);
        File.WriteAllBytes(target, original);
        using (var blocker = new FileStream(Path.Combine(sandbox, ".nightcrow-apply.lock"), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
            Reject(() => service.Apply(plan, true, false));
        var external = Path.Combine(root, "fixture-import.txt");
        File.WriteAllText(external, "*123/B.pak\nÖ.pak\nA.pak");
        Check(service.Import(external).Mods.SequenceEqual(profile.Mods));
        File.WriteAllText(external, "*123/B.pak\n123/B.pak");
        Reject(() => service.Import(external));
        var result = service.Apply(plan, true, false);
        Check(!result.LaunchFailed && launched == 1 && File.ReadAllBytes(target).SequenceEqual(expected));
        Check(File.ReadAllBytes(result.Backup!).SequenceEqual(original));
        Check(service.Import(null).Mods.SequenceEqual(profile.Mods));
        var vanilla = service.Preview(new("Vanilla", []));
        Reject(() => service.Apply(vanilla, true, false));
        service.Apply(vanilla, false, true);
        Check(File.ReadAllBytes(target).Length == 0 && launched == 1);
        var rollback = service.Preview(profile, result.Backup);
        service.Apply(rollback, false, false);
        Check(File.ReadAllBytes(target).SequenceEqual(original));
        status.Calls = 0; status.BlockAt = 5;
        Check(service.Apply(plan, true, false).LaunchFailed && launched == 1);
        status.BlockAt = int.MaxValue;
        var failed = new Game(game, [workshop], backups, status, () => throw new IOException());
        Check(failed.Apply(service.Preview(profile), true, false).LaunchFailed);
        var fresh = Directory.CreateDirectory(Path.Combine(root, "fresh", "ConanSandbox", "Content")).Parent!.Parent!;
        var clean = new Game(fresh.FullName, [workshop], backups, status, () => launched++);
        var cleanPlan = clean.Preview(new Profile("Neu", [new("A.pak", "123")]));
        Check(clean.Apply(cleanPlan, false, false).Backup == null && File.Exists(clean.Target));
        Check(!Directory.EnumerateFiles(sandbox, ".nightcrow-*", SearchOption.AllDirectories).Any());
        Console.WriteLine("F07 Vorschau, Prozessschutz, Modliste, Backup, Vanilla, Restore und Startsimulation bestanden.");
    }
}
