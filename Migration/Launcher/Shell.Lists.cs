using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using NightCrow.Domain;
using NightCrow.Adapters;
using System.Globalization;
using System.IO;

namespace NightCrow.Launcher;

public partial class Shell
{
    private readonly Dictionary<int, ImageSource> icons = new();

    private ImageSource Placeholder(Mod mod)
    {
        int i = mod.Local ? 0 : 1 + mod.Pak.Aggregate(0, (n, c) => (n + c) % 5);
        if (icons.TryGetValue(i, out var result)) return result;
        string[] glyphs = ["\uE8B7", "\uE8F1", "\uE81E", "\uE7C3", "\uE809", "\uE943"];
        string[] colors = ["#ADB6C5", "#90CCF1", "#8AD6C2", "#F6B081", "#D1B3FB", "#F59182"];
        var color = (Color)ColorConverter.ConvertFromString(colors[i]);
        var brush = new SolidColorBrush(color);
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawRectangle(new LinearGradientBrush(Color.FromArgb(72, color.R, color.G, color.B), Color.FromRgb(14, 24, 34), 60), null, new Rect(0, 0, 96, 80));
            var text = new FormattedText(glyphs[i], CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe Fluent Icons"), 37, brush, 1);
            dc.DrawText(text, new Point((96 - text.Width) / 2, (80 - text.Height) / 2));
        }
        var image = new DrawingImage(group);
        image.Freeze();
        icons[i] = image; return image;
    }
    private void Render(Mod? select = null)
    {
        if (closed) return;
        select ??= (Mods.SelectedItem as Entry)?.Mod;
        var order = draft?.Mods ?? [];
        var positions = new Dictionary<string, int>(Match);
        for (int i = 0; i < order.Length; i++) positions.TryAdd(KeyOf(order[i]), i);
        var library = example ? new ScanResult([], 0, 0) : scan;
        var matches = library.Items.ToLookup(x => KeyOf(x.Mod), Match);
        bool known = library.Roots > 0 && library.Errors == 0;
        var all = order.Concat(library.Items.Select(x => x.Mod).OrderBy(m => m.Pak, Match)).DistinctBy(KeyOf, Match).ToArray();
        Entry Build(Mod mod)
        {
            var id = mod.WorkshopId;
            var count = matches[KeyOf(mod)].Count();
            var index = positions.GetValueOrDefault(KeyOf(mod), -1);
            var info = example ? null : feed.Find(id);
            var state = count > 1 ? "Mehrdeutig" : count == 1 ? "Installiert" : known ? "Fehlt" : example ? "Testdaten" : "Ungeprüft";
            var thumb = (!example ? thumbs.GetValueOrDefault(id) : null) ?? Placeholder(mod);
            return new(mod, index, info?.Title ?? mod.Pak, state, state switch { "Fehlt" or "Mehrdeutig" => Ember, "Installiert" => Ice, _ => Dim }, thumb);
        }
        var entries = all.Select(Build).ToArray();
        var issues = entries.Count(x => x.Index >= 0 && x.State is "Fehlt" or "Mehrdeutig");
        var q = Query.Text.Trim();
        var visible = entries.Where(x => page == 2 ? x.Index >= 0 :
            (filter switch { 1 => x.Index >= 0, 2 => x.Index < 0, 3 => x.State is "Fehlt" or "Mehrdeutig" or "Ungeprüft", _ => true })
            && (q.Length == 0 || x.Description.Contains(q, StringComparison.OrdinalIgnoreCase))).ToArray();
        if (page == 1) visible = visible.OrderBy(e => e.Title, Match).ThenBy(e => e.Mod.Pak, Match).ToArray();
        int n = 0;
        foreach (var b in new[] { Home, LibraryTab, OrderTab })
        {
            b.Background = page == n ? (Brush)FindResource("Panel") : Brushes.Transparent;
            b.BorderBrush = page == n ? (Brush)FindResource("Line") : Brushes.Transparent;
            n++;
        }
        Heading.Text = new[] { "Übersicht", "Modbibliothek", "Ladereihenfolge" }[page];
        Heading.ToolTip = Heading.Text;
        HeroName.Text = draft?.Name ?? "Conan Mod Suite";
        HeroName.ToolTip = HeroName.Text;
        Kicker.Text = example ? "TESTPROFILE   /   OFFLINE" : draft != null ? "CONAN EXILES   /   SERVERPROFIL" : "CONAN EXILES   /   ENHANCED";
        HeroNote.Text = Dirty ? "Entwurf · Änderungen nur in dieser Sitzung" : draft != null ?
            $"{order.Length} Einträge   ·   Originaldatei bleibt unverändert" : "Öffne dein Serverprofil oder erkunde die Testprofile.";
        ListHeading.Text = page == 2 ? "Reihenfolge" : page == 1 ? "Alle Mods" : draft == null ? "Entdeckte Mods" : "Profil & Bibliothek";
        InstalledCount.Text = known ? library.Items.Length.ToString() : "–";
        ActiveCount.Text = draft == null ? "–" : order.Length.ToString();
        MissingCount.Text = known && draft != null ? issues.ToString() : "–";
        MissingCount.Foreground = issues > 0 ? Ember : Ice;
        Filter.Content = Filters[filter]; Hint.Visibility = q.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        CoverButton.IsEnabled = original != null;
        Adjust(); ShowStatus();
        ListMode.BorderBrush = tiles ? (Brush)FindResource("Line") : Ice;
        TileMode.BorderBrush = tiles ? Ice : (Brush)FindResource("Line");
        Mods.ItemTemplate = (DataTemplate)FindResource(tiles ? "TileTemplate" : "RowTemplate");
        Mods.ItemsPanel = (ItemsPanelTemplate)FindResource(tiles ? "Tiles" : "Rows");
        Mods.ItemsSource = visible;
        Mods.SelectedItem = visible.FirstOrDefault(e => select != null && Match.Equals(KeyOf(e.Mod), KeyOf(select))) ?? visible.FirstOrDefault();
        Empty.Visibility = visible.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = q.Length != 0 || filter != 0 ? "Keine passenden Mods" : page == 2 && draft != null ? "Das Profil enthält keine Mods." :
            draft != null ? "Keine Mods verfügbar." : "Profil öffnen oder Modordner auswählen.";
        EmptyAction.Visibility = draft == null && q.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Up.Visibility = Down.Visibility = page == 2 ? Visibility.Visible : Visibility.Collapsed;
        Reset.IsEnabled = Dirty;
        ListNote.Text = Dirty ? $"{visible.Length}  ·  Entwurf (nicht gespeichert)" : page == 2 ? $"{visible.Length}  ·  Ziehen oder Alt + ↑ / ↓" : $"{visible.Length} Einträge";
        ListNote.Foreground = Dirty ? Ember : Dim;
        ListNote.ToolTip = ListNote.Text;
        Detail(Mods.SelectedItem as Entry);
    }
    private void Details(object sender, SelectionChangedEventArgs e)
    {
        if (Preview != null) Detail(Mods.SelectedItem as Entry);
    }
    private void Detail(Entry? item)
    {
        var index = item?.Index ?? -1;
        Change.IsEnabled = draft != null && item != null && page != 0;
        Change.Visibility = page == 0 ? Visibility.Collapsed : Visibility.Visible;
        Change.Content = index < 0 ? "Hinzufügen" : "Entfernen";
        Change.ToolTip = "Nur im Entwurf · Eingabe";
        Up.IsEnabled = index > 0;
        Down.IsEnabled = index >= 0 && index + 1 < (draft?.Mods.Length ?? 0);
        Preview.Source = item == null ? emblem : (!example ? thumbs.GetValueOrDefault(item.Mod.WorkshopId) : null) ?? item.Thumb;
        DetailTitle.Text = item?.Title ?? "NightCrow";
        DetailPath.Text = item?.Mod.Pak ?? "Wähle einen Eintrag für weitere Informationen.";
        DetailId.Text = item == null ? "" : item.Mod.Local ? "Lokale Mod" : "Workshop-ID  ·  " + item.Source;
        DetailState.Text = item == null ? "" : item.State + (index < 0 ? "   /   Inaktiv" : $"   /   Position {index + 1}");
        var info = item == null || example ? null : feed.Find(item.Mod.WorkshopId);
        DetailDate.Text = info?.Updated is > 0 and <= 253402300799 ? $"Workshop-Stand: {DateTimeOffset.FromUnixTimeSeconds(info.Updated):dd.MM.yyyy}" : "";
        PictureNote.Text = item == null || example ? "" : pictureNotes.GetValueOrDefault(item.Source, "");
    }
    private void Move(object sender, RoutedEventArgs e)
    {
        if (Mods.SelectedItem is Entry item) Reorder(item.Index, item.Index + (sender == Up ? -1 : 1));
    }
    private void Reorder(int from, int to)
    {
        if (loading || page != 2 || draft == null || from < 0 || to < 0 || from >= draft.Mods.Length || to >= draft.Mods.Length || from == to) return;
        draft = draft.Move(from, to);
        Render(draft.Mods[to]);
        if (Mods.SelectedItem != null) Mods.ScrollIntoView(Mods.SelectedItem);
        Mods.Focus();
    }
    private void Edit(object sender, RoutedEventArgs e)
    {
        if (loading || draft == null || Mods.SelectedItem is not Entry entry) return;
        var list = draft.Mods.ToList();
        if (entry.Index < 0) list.Add(entry.Mod); else list.RemoveAt(entry.Index);
        draft = draft with { Mods = list.ToArray() };
        Render();
    }
    private void Restore(object sender, RoutedEventArgs e)
    {
        if (!loading && Discard()) { draft = original; Render(); }
    }
    private Entry? Hit(DependencyObject? source) => source != null && ItemsControl.ContainerFromElement(Mods, source) is ListBoxItem row
        ? row.DataContext as Entry : null;
    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        anchor = e.GetPosition(Mods); dragging = page == 2 ? Hit(e.OriginalSource as DependencyObject) : null;
    }
    private void DragItem(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) { dragging = null; return; }
        if (dragging == null || page != 2 || (e.GetPosition(Mods) - anchor).Length < 7) return;
        try { DragDrop.DoDragDrop(Mods, new DataObject("NC.Order", true), DragDropEffects.Move); }
        finally { dragging = null; }
    }
    private void OverItem(object sender, DragEventArgs e)
    {
        e.Effects = dragging != null && page == 2 ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true;
    }
    private void DropItem(object sender, DragEventArgs e)
    {
        if (dragging != null && Hit(e.OriginalSource as DependencyObject) is Entry target) Reorder(dragging.Index, target.Index);
        e.Handled = true;
    }
}
