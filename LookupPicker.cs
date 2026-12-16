using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace SupermarketDesktop
{
    // A searchable modal for long lookups. The underlying selection remains typed
    // and only an item from the provided source can be returned.
    public sealed class LookupPicker : Button
    {
        private readonly ComboBox _source;
        private readonly string _placeholder;
        private readonly bool _products;
        private readonly TextBlock _caption = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };

        public LookupPicker(ComboBox source, string placeholder, bool products)
        {
            _source = source; _placeholder = placeholder; _products = products;
            var buttonStyle = Application.Current.TryFindResource(typeof(Button)) as Style;
            if(buttonStyle!=null)Style=buttonStyle;
            Background = Brushes.White;
            Foreground = Paint("#172B4D");
            BorderBrush = Paint("#D0D5DD");
            BorderThickness = new Thickness(1);
            Padding = new Thickness(10, 4, 10, 4);
            Margin = new Thickness(0);
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            var content = new Grid { ClipToBounds=true };
            content.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Auto });
            var arrow = new TextBlock { Text = "⌕", FontSize = 19, Foreground = Paint("#1769AA"), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment=VerticalAlignment.Center };
            Grid.SetColumn(arrow,1);
            content.Children.Add(_caption);
            content.Children.Add(arrow);
            Content = content;
            System.Windows.Automation.AutomationProperties.SetName(this,placeholder);
            _source.SelectionChanged += (s, e) => Refresh();
            Click += Open;
            Refresh();
        }

        public void Refresh()
        {
            var product = _source.SelectedItem as PurchaseProductOption;
            var lookup = _source.SelectedItem as LookupOption;
            var lot = _source.SelectedItem as StockLotOption;
            _caption.Text = product != null ? product.ProductName : lookup != null ? lookup.Caption : lot != null ? lot.Caption : _placeholder;
            ToolTip = product != null ? product.Caption : _caption.Text;
            IsEnabled = _source.IsEnabled && _source.Items.Count > 0;
        }

        private void Open(object sender, RoutedEventArgs args)
        {
            var items = _source.Items.Cast<object>().ToList();
            var dialog = new LookupPickerWindow(items, _products, _source.SelectedItem) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() == true && _source.Items.Contains(dialog.SelectedItem))
                _source.SelectedItem = dialog.SelectedItem;
        }

        internal static SolidColorBrush Paint(string value) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(value)); }
    }

    internal sealed class LookupPickerWindow : Window
    {
        public sealed class Row
        {
            public object Item { get; set; }
            public string Name { get; set; }
            public string Sku { get; set; }
            public string Category { get; set; }
            public string Barcode { get; set; }
            public string SupplierArticle { get; set; }
            public string SearchText { get { return string.Join(" ", Name, Sku, Category, Barcode, SupplierArticle); } }
        }

        private readonly List<Row> _rows;
        private readonly TextBox _search = new TextBox();
        private readonly DataGrid _grid = new DataGrid();
        private readonly TextBlock _count = new TextBlock();
        private readonly Button _accept = new Button { Content = "Выбрать", IsDefault = true, Padding = new Thickness(22, 8, 22, 8) };
        public object SelectedItem { get; private set; }

        public LookupPickerWindow(List<object> items, bool products, object previous)
        {
            bool lots=items.Any(x=>x is StockLotOption);
            Title = products ? "Выбор товара" : lots ? "Выбор партии" : "Выбор поставщика";
            Width = products || lots ? 870 : 600;
            Height = 570; MinWidth = products ? 680 : 450; MinHeight = 380;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = LookupPicker.Paint("#F3F6FA");
            FontFamily = new FontFamily("Segoe UI"); FontSize = 14;
            _rows = items.Select(item =>
            {
                var product = item as PurchaseProductOption;
                var lookup = item as LookupOption; var lot=item as StockLotOption;
                return product != null
                    ? new Row { Item = item, Name = product.ProductName, Sku = product.Sku, Category = product.Category, Barcode = product.Barcode, SupplierArticle = product.SupplierArticle }
                    : new Row { Item = item, Name = lookup != null ? lookup.Caption : lot != null ? lot.Caption : Convert.ToString(item), Sku = "", Category = "", Barcode = "", SupplierArticle = "" };
            }).ToList();

            var root = new Grid { Margin = new Thickness(20) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new StackPanel();
            header.Children.Add(new TextBlock { Text = Title, FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = LookupPicker.Paint("#172B4D") });
            header.Children.Add(new TextBlock { Text = products ? "Поиск по названию, категории, артикулу или штрихкоду" : lots ? "Поиск по товару, партии и сроку годности" : "Поиск по названию организации", Foreground = LookupPicker.Paint("#667085"), Margin = new Thickness(0, 4, 0, 10) });
            root.Children.Add(header);

            _search.Height = 36; _search.Margin = new Thickness(0, 0, 0, 12);
            _search.TextChanged += (s, e) => Filter();
            Grid.SetRow(_search, 1); root.Children.Add(_search);

            _grid.AutoGenerateColumns = false; _grid.CanUserAddRows = false; _grid.IsReadOnly = true;
            _grid.SelectionMode = DataGridSelectionMode.Single; _grid.SelectionUnit = DataGridSelectionUnit.FullRow;
            _grid.RowHeight = 37; _grid.ColumnHeaderHeight = 36; _grid.FontSize = 13;
            _grid.HeadersVisibility = DataGridHeadersVisibility.Column;
            _grid.Columns.Add(Column(products ? "Наименование" : "Организация", "Name", new DataGridLength(2, DataGridLengthUnitType.Star)));
            if (products)
            {
                _grid.Columns.Add(Column("Артикул", "Sku", new DataGridLength(110)));
                _grid.Columns.Add(Column("Категория", "Category", new DataGridLength(1, DataGridLengthUnitType.Star)));
                _grid.Columns.Add(Column("Штрихкод", "Barcode", new DataGridLength(130)));
                if (_rows.Any(x => !string.IsNullOrWhiteSpace(x.SupplierArticle)))
                    _grid.Columns.Add(Column("Арт. поставщика", "SupplierArticle", new DataGridLength(120)));
            }
            _grid.SelectionChanged += (s, e) => _accept.IsEnabled = _grid.SelectedItem is Row;
            _grid.MouseDoubleClick += (s, e) =>
            {
                var visual = e.OriginalSource as DependencyObject;
                while (visual is Visual && !(visual is DataGridRow)) visual = VisualTreeHelper.GetParent(visual);
                if (visual is DataGridRow) Accept();
            };
            Grid.SetRow(_grid, 2); root.Children.Add(_grid);

            var footer = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 10, 0, 0) };
            _count.VerticalAlignment = VerticalAlignment.Center; _count.Foreground = LookupPicker.Paint("#667085");
            footer.Children.Add(_count);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal };
            var cancel = new Button { Content = "Отмена", IsCancel = true, Background = LookupPicker.Paint("#E9EDF3"), Foreground = LookupPicker.Paint("#344054") };
            _accept.Click += (s, e) => Accept();
            buttons.Children.Add(cancel); buttons.Children.Add(_accept); DockPanel.SetDock(buttons, Dock.Right); footer.Children.Add(buttons);
            Grid.SetRow(footer, 3); root.Children.Add(footer);
            Content = root;
            Filter();
            if (previous != null) _grid.SelectedItem = _rows.FirstOrDefault(x => ReferenceEquals(x.Item, previous));
            Loaded += (s, e) => _search.Focus();
        }

        private static DataGridTextColumn Column(string heading, string property, DataGridLength width)
        {
            return new DataGridTextColumn { Header = heading, Binding = new Binding(property), Width = width };
        }

        private void Filter()
        {
            var terms = _search.Text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var visible = _rows.Where(r => terms.All(t => r.SearchText.IndexOf(t, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList();
            _grid.ItemsSource = visible;
            _grid.SelectedIndex = visible.Count == 1 ? 0 : -1;
            _accept.IsEnabled = _grid.SelectedItem is Row;
            _count.Text = visible.Count == 0 ? "Ничего не найдено" : "Найдено: " + visible.Count + " из " + _rows.Count;
        }

        private void Accept()
        {
            var row = _grid.SelectedItem as Row;
            if (row == null) return;
            SelectedItem = row.Item;
            DialogResult = true;
        }
    }
}
