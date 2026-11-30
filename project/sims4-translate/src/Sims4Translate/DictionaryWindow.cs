using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Sims4Translate.Core;
using Sims4Translate.Design;

namespace Sims4Translate;
public sealed class DictionaryWindow : BrandedWindow
{
    public DictionaryWindow(IReadOnlyList<DictionaryEntry> dictionary)
    {
        Title = "Wörterbuch";
        Width = 1100;
        Height = 650;
        MinWidth = 700;
        MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        if (Application.Current?.MainWindow?.IsVisible == true)
            Owner = Application.Current.MainWindow;
        var rows = dictionary.Where(e=>!DictionaryQuality.IsInternalReview(e.Source)).ToList();
        var grid = new Grid
        {
            Margin = new(22)
        };
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.Children.Add(new TextBlock { Text = $"{rows.Count} Wörter und feste Begriffe", Margin = new(0, 0, 0, 16) });
        var search = new TextBox { Name = "DictionarySearch", ToolTip = "Englischen oder deutschen Begriff suchen", Margin = new(0, 0, 0, 12) };
        Grid.SetRow(search, 1);
        grid.Children.Add(search);
        var table = new DataGrid
        {
            Name = "DictionaryEntries",
            IsReadOnly = true,
            ItemsSource = rows
        };
        table.Columns.Add(new DataGridTextColumn { Header = "Englisch", Binding = new Binding(nameof(DictionaryEntry.Source)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        table.Columns.Add(new DataGridTextColumn { Header = "Deutsch", Binding = new Binding(nameof(DictionaryEntry.German)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        search.TextChanged += (_, _) =>
        {
            string query = search.Text.Trim();
            table.ItemsSource = rows.Where(e => e.Source.Contains(query, StringComparison.OrdinalIgnoreCase) || e.German.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        };
        Grid.SetRow(table, 2);
        grid.Children.Add(table);
        var close = new Button
        {
            Content = "Schließen",
            IsCancel = true,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new(0, 16, 0, 0)
        };
        close.Click += (_, _) => Close();
        Grid.SetRow(close, 3);
        grid.Children.Add(close);
        Content = grid;
    }
}
