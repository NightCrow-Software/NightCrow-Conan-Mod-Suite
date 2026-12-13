using NightCrow.Adapters;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        var path = Path.Combine(args[0], "go-v1.json");
        var before = File.ReadAllBytes(path);
        using var expected = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(args[0], "acceptance.json")));
        var profiles = expected.RootElement.GetProperty("profiles");
        var data = Portable.OpenAsync(path).GetAwaiter().GetResult();
        var window = new NightCrow.Desktop.MainWindow();
        try
        {
            window.Display(data);
            var list = (ListBox)window.FindName("Profiles");
            var grid = (DataGrid)window.FindName("Rows");
            if (list.Items.Count != 4 || profiles.GetArrayLength() != list.Items.Count ||
                grid.CanUserSortColumns || !grid.IsReadOnly || list.SelectedIndex != 0)
                throw new InvalidDataException("Profilwahl oder Sortierschutz");
            foreach (var index in new[] {0, 1, 2, 3, 0})
            {
                list.SelectedIndex = index;
                var profile = profiles[index];
                var mods = profile.GetProperty("mods");
                if (data.Data.Profiles[index].Name != profile.GetProperty("name").GetString() ||
                    grid.Items.Count != mods.GetArrayLength())
                    throw new InvalidDataException($"Profil oder Zeilenzahl {index}");
                for (int i = 0; i < grid.Items.Count; ++i)
                {
                    var item = grid.Items[i];
                    var fields = mods[i];
                    var source = fields.TryGetProperty("workshop_id", out var id) ? id.GetString() : "Lokal";
                    var values = new[] { (i+1).ToString(), fields.GetProperty("pak").GetString(), source };
                    for (int c=0; c<3; c++)
                    {
                        var column = (DataGridTextColumn)grid.Columns[c];
                        var binding = (System.Windows.Data.Binding)column.Binding;
                        var actual = item.GetType().GetProperty(binding.Path.Path)?.GetValue(item)?.ToString();
                        if (actual != values[c]) throw new InvalidDataException($"Profil {index}, Zeile {i+1}, Spalte {c+1}");
                    }
                }
                Console.WriteLine($"Profil {index+1}: {grid.Items.Count} Zeilen in Originalreihenfolge.");
            }
            if (!before.SequenceEqual(File.ReadAllBytes(path))) throw new IOException("Eingabe verändert");
        }
        finally { window.Close(); }
    }
}
