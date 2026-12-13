namespace NightCrow.Adapters;

public enum GameState { Unknown, Running, Stopped }
public interface IGameProbe { GameState Check(); }

// Schreibschutz unmittelbar vor dem Austausch erneut prüfen.
public sealed class Replacement(IGameProbe game)
{
    private void RequireStopped()
    {
        if (game.Check() != GameState.Stopped)
            throw new InvalidOperationException("Spielstatus nicht sicher.");
    }

    private static void VerifyPath(string path)
    {
        if (!Path.IsPathFullyQualified(path)) throw new InvalidDataException("Absoluter Pfad erforderlich.");
        for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent)
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Verknüpftes Ziel.");
    }

    private static void DurableCreate(string file, byte[] bytes)
    {
        using var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        output.Write(bytes);
        output.Flush(true);
    }

    internal string? ReplaceList(string modsFolder, string backupFolder, byte[] content, Action recheck)
    {
        VerifyPath(modsFolder);
        VerifyPath(backupFolder);
        RequireStopped();
        var target = Path.Combine(modsFolder, "modlist.txt");
        var id = Guid.NewGuid().ToString("N");
        using var gate = new FileStream(Path.Combine(modsFolder, ".nightcrow-apply.lock"),
            FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        byte[]? old = null;
        string? backup = null;
        try
        {
            if ((File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Verknüpfte Datei.");
            old = PortableFiles.Read(target, 4 * 1024 * 1024);
        }
        catch (FileNotFoundException) { }
        if (old != null)
        {
            backup = Path.Combine(backupFolder, $"modlist-{id}.txt");
            DurableCreate(backup, old);
            if (!File.ReadAllBytes(backup).SequenceEqual(old)) throw new IOException("Backup fehlerhaft.");
        }
        var tmp = Path.Combine(modsFolder, $".nightcrow-{id}");
        var output = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (output)
            {
                output.Write(content);
                output.Flush(true);
            }
            VerifyPath(modsFolder);
            recheck();
            RequireStopped();
            if (old == null) File.Move(tmp, target, false);
            else
            {
                if ((File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0 ||
                    !PortableFiles.Read(target, 4 * 1024 * 1024).SequenceEqual(old)) throw new IOException("Extern geändert.");
                File.Replace(tmp, target, null);
            }
            return backup;
        }
        finally { File.Delete(tmp); }
    }
}
