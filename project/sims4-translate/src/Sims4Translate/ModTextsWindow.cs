using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Sims4Translate.Core;
using Sims4Translate.Design;

namespace Sims4Translate;
public sealed class ModTextsWindow : BrandedWindow
{
    readonly UserStore store;
    readonly IUserInteraction dialogs;
    readonly List<ModTextEntry> entries;
    readonly DataGrid table;
    readonly TextBlock summary = new();
    readonly TextBox search = new();
    readonly ComboBox state = new();
    public ModTextsWindow(UserStore store, IUserInteraction dialogs)
    {
        this.store = store;
        this.dialogs = dialogs;
        entries = store.LoadModTexts().Select(e => e.Clone()).ToList();
        Title = "Modtexte";
        Width = 1240;
        Height = 780;
        MinWidth = 850;
        MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        if (Application.Current?.MainWindow?.IsVisible == true)
            Owner = Application.Current.MainWindow;
        var grid = new Grid
        {
            Margin = new(22)
        };
        foreach (var height in new[]
        {
            GridLength.Auto,
            GridLength.Auto,
            new GridLength(1, GridUnitType.Star),
            GridLength.Auto
        }

        )
            grid.RowDefinitions.Add(new() { Height = height });
        grid.Children.Add(summary);
        var filters = new DockPanel
        {
            Margin = new(0, 14, 0, 12)
        };
        state.ItemsSource = new[]
        {
            "Geprüft",
            "Prüfen",
            "Alle"
        };
        state.SelectedIndex = 0;
        state.Width = 170;
        state.Margin = new(0, 0, 12, 0);
        filters.Children.Add(state);
        search.ToolTip = "Modtexte durchsuchen";
        filters.Children.Add(search);
        Grid.SetRow(filters, 1);
        grid.Children.Add(filters);
        table = new DataGrid
        {
            SelectionMode = DataGridSelectionMode.Extended
        };
        table.Columns.Add(new DataGridTextColumn { Header = "Originaltext", Binding = new Binding(nameof(ModTextEntry.Source)), IsReadOnly = true, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        table.Columns.Add(new DataGridTextColumn { Header = "Deutscher Modtext", Binding = new Binding(nameof(ModTextEntry.German)) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        table.Columns.Add(new DataGridTextColumn { Header = "Prüfstatus", Binding = new Binding(nameof(ModTextEntry.State)), IsReadOnly = true, Width = 90 });
        Grid.SetRow(table, 2);
        grid.Children.Add(table);
        var actions = new WrapPanel
        {
            Margin = new(0, 15, 0, 0)
        };
        Add("Auswahl freigeben", () =>
        {
            table.CommitEdit();
            var selected = table.SelectedItems.Cast<ModTextEntry>().ToList();
            if (selected.Count == 0)
                return;
            if (!dialogs.Confirm("Modtexte freigeben", "Ausgewählte Texte als vollständig geprüft freigeben?"))
                return;
            foreach (var e in selected)
            {
                string? reason = ModTextStore.ApprovalProblem(e);
                if (reason != null)
                {
                    dialogs.Inform("Freigabe nicht möglich", e.Source + "\n" + reason);
                    continue;
                }

                e.Approved = true;
                e.Reason = "Vom Nutzer inhaltlich geprüft.";
            }

            Save();
        });
        Add("Freigabe aufheben", () =>
        {
            foreach (var e in table.SelectedItems.Cast<ModTextEntry>())
                e.Approved = false;
            Save();
        });
        Add("Auswahl entfernen", () =>
        {
            var selected = table.SelectedItems.Cast<ModTextEntry>().ToList();
            if (selected.Count > 0 && dialogs.Confirm("Modtexte entfernen", $"{selected.Count} ausgewählte Modtexte entfernen?"))
            {
                foreach (var e in selected)
                    entries.Remove(e);
                Save();
            }
        });
        Add("Speichern", Save);
        Add("Schließen", () =>
        {
            Save();
            Close();
        });
        Grid.SetRow(actions, 3);
        grid.Children.Add(actions);
        Content = grid;
        void Add(string label, Action action)
        {
            var button = new Button
            {
                Content = label,
                Margin = new(0, 0, 8, 8)
            };
            button.Click += (_, _) =>
            {
                try
                {
                    action();
                }
                catch (Exception e)when (e is IOException or InvalidDataException or UnauthorizedAccessException)
                {
                    dialogs.Inform("Modtexte konnten nicht gespeichert werden", e.Message);
                }
            };
            actions.Children.Add(button);
        }

        search.TextChanged += (_, _) => Refresh();
        state.SelectionChanged += (_, _) => Refresh();
        Closing += (_, e) =>
        {
            try
            {
                Save();
            }
            catch (Exception ex)when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                e.Cancel = true;
                dialogs.Inform("Modtexte nicht gespeichert", ex.Message);
            }
        };
        Refresh();
    }

    void Refresh()
    {
        table.ItemsSource = entries.Where(e => (state.SelectedItem as string is "Alle" || e.State == (string? )state.SelectedItem) && (search.Text.Trim().Length == 0 || e.Source.Contains(search.Text, StringComparison.OrdinalIgnoreCase) || e.German.Contains(search.Text, StringComparison.OrdinalIgnoreCase))).ToList();
        summary.Text = $"{entries.Count(e => e.Approved)} freigegebene Modtexte";
    }

    void Save()
    {
        table.CommitEdit();
        store.SaveModTexts(entries);
        Refresh();
    }
}
