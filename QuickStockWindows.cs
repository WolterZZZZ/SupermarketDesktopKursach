using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace SupermarketDesktop
{
    public sealed class StockLotOption
    {
        public int ReceiptItemId { get; set; }
        public int StorageLocationId { get; set; }
        public string Caption { get; set; }
        public decimal AvailableQuantity { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }

    public sealed class QuickWriteoffReasonOption
    {
        public int Id { get; set; }
        public string Caption { get; set; }
        public bool IsExpiryReason { get; set; }
        public bool RequiresApproval { get; set; }
    }

    public sealed class QuickTransferLine
    {
        public int ReceiptItemId { get; set; }
        public string ProductCaption { get; set; }
        public decimal AvailableQuantity { get; set; }
        public decimal Quantity { get; set; }
    }

    public sealed class QuickWriteoffLine
    {
        public int ReceiptItemId { get; set; }
        public int StorageLocationId { get; set; }
        public string ProductCaption { get; set; }
        public decimal AvailableQuantity { get; set; }
        public decimal Quantity { get; set; }
    }

    public sealed class QuickStockOperationResult
    {
        public bool Posted { get; set; }
        public string DocumentNumber { get; set; }
        public int LineCount { get; set; }
    }

    public sealed class QuickTransferWindow : Window
    {
        private readonly ComboBox _employee = new ComboBox();
        private readonly ComboBox _source = new ComboBox();
        private readonly ComboBox _destination = new ComboBox();
        private readonly ComboBox _lot = new ComboBox();
        private LookupPicker _lotPicker;
        private readonly TextBox _quantity = new TextBox();
        private readonly DataGrid _grid = new DataGrid();
        private readonly TextBlock _summary = new TextBlock();
        private readonly ObservableCollection<QuickTransferLine> _lines = new ObservableCollection<QuickTransferLine>();
        private Button _complete;

        public QuickTransferWindow()
        {
            Title = "Перемещение товара";
            Width = 1040; Height = 720; MinWidth = 900; MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Owner = Application.Current.MainWindow;
            Background = StockUi.Brush("#F3F6FA"); FontFamily = new FontFamily("Segoe UI"); FontSize = 13;
            LoadLookups(); Build(); LoadLots();
        }

        private void LoadLookups()
        {
            StoreSession.BindEmployee(_employee);

            _source.ItemsSource = Database.LoadQuickOperationLocations(false);
            _source.DisplayMemberPath = "Caption"; _source.SelectedValuePath = "Value";
            if (_source.Items.Count > 0) _source.SelectedIndex = 0;
            _destination.ItemsSource = Database.LoadQuickOperationLocations(false);
            _destination.DisplayMemberPath = "Caption"; _destination.SelectedValuePath = "Value";
            if (_destination.Items.Count > 1) _destination.SelectedIndex = 1;
            else if (_destination.Items.Count > 0) _destination.SelectedIndex = 0;
        }

        private void Build()
        {
            var root = StockUi.RootGrid();
            var heading = StockUi.Heading("Перемещение товара", "Выберите склад-источник и зону назначения. Добавьте позиции и подтвердите операцию.");
            root.Children.Add(heading);

            var details = StockUi.Card();
            var fields = new Grid();
            fields.ColumnDefinitions.Add(new ColumnDefinition());
            fields.ColumnDefinitions.Add(new ColumnDefinition());
            fields.ColumnDefinitions.Add(new ColumnDefinition());
            StockUi.AddField(fields, "Ответственный сотрудник", _employee, 0);
            StockUi.AddField(fields, "Откуда переместить", _source, 1);
            StockUi.AddField(fields, "Куда переместить", _destination, 2);
            details.Child = fields;
            Grid.SetRow(details, 1); root.Children.Add(details);

            var addCard = StockUi.Card("#EAF2FF", "#D5E3FA");
            var add = new StackPanel();
            add.Children.Add(new TextBlock { Text = "Добавить товар", FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = StockUi.Brush("#172B4D"), Margin = new Thickness(0, 0, 0, 8) });
            var row = new WrapPanel { VerticalAlignment = VerticalAlignment.Bottom };
            row.Children.Add(StockUi.Field("Партия и доступный остаток", _lotPicker=new LookupPicker(_lot,"Найти партию",false), 560));
            _quantity.Text = "1";
            row.Children.Add(StockUi.Field("Количество", _quantity, 110));
            var addButton = StockUi.Button("Добавить в документ", "#1769AA", "#FFFFFF");
            addButton.Click += Add_Click; row.Children.Add(addButton);
            add.Children.Add(row);
            addCard.Child = add;
            Grid.SetRow(addCard, 2); root.Children.Add(addCard);

            _grid.ItemsSource = _lines; _grid.AutoGenerateColumns = false; _grid.IsReadOnly = true; _grid.CanUserAddRows = false;
            _grid.HeadersVisibility = DataGridHeadersVisibility.Column; _grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            _grid.RowBackground = Brushes.White; _grid.AlternatingRowBackground = StockUi.Brush("#F8FAFC"); _grid.BorderBrush = StockUi.Brush("#E3E8EF");
            _grid.Columns.Add(new DataGridTextColumn { Header = "Товар и партия", Binding = new Binding("ProductCaption"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Доступно", Binding = new Binding("AvailableQuantity") { StringFormat = "N3" }, Width = new DataGridLength(120) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Переместить", Binding = new Binding("Quantity") { StringFormat = "N3" }, Width = new DataGridLength(130) });

            var listPanel = new Grid(); listPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); listPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var listHeader = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 8) };
            listHeader.Children.Add(new TextBlock { Text = "Состав перемещения", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = StockUi.Brush("#172B4D") });
            var remove = StockUi.Button("Удалить строку", "#FFF1F0", "#B42318"); remove.Click += Remove_Click; DockPanel.SetDock(remove, Dock.Right); listHeader.Children.Add(remove);
            listPanel.Children.Add(listHeader); Grid.SetRow(_grid, 1); listPanel.Children.Add(_grid);
            Grid.SetRow(listPanel, 3); root.Children.Add(listPanel);

            var footer = StockUi.Footer(_summary, out _complete, "Завершить перемещение");
            _complete.Click += Complete_Click;
            Grid.SetRow(footer, 4); root.Children.Add(footer);
            Content = root;

            _source.SelectionChanged += (s, e) => LoadLots();
            _destination.SelectionChanged += (s, e) => UpdateReadyState();
            _lines.CollectionChanged += (s, e) => { UpdateSummary(); UpdateLockState(); };
            UpdateSummary(); UpdateLockState();
        }

        private void LoadLots()
        {
            int locationId;
            if (!StockUi.TrySelectedId(_source, out locationId)) { _lot.ItemsSource = null; if(_lotPicker!=null)_lotPicker.Refresh(); UpdateReadyState(); return; }
            _lot.ItemsSource = null;
            try
            {
                var lots = Database.LoadQuickStockLots(locationId, false);
                _lot.ItemsSource = lots;
                _lot.DisplayMemberPath = "Caption"; _lot.SelectedValuePath = "ReceiptItemId";
                _lot.SelectedIndex = -1; if(_lotPicker!=null)_lotPicker.Refresh();
                _lot.ToolTip = lots.Count == 0 ? "В выбранной зоне сейчас нет доступных остатков." : null;
            }
            catch (Exception ex) { _lot.ItemsSource = null; StoreUi.Error(ex); }
            UpdateReadyState();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var lot = _lot.SelectedItem as StockLotOption;
                int sourceSelection, destination;
                if (lot == null) throw new InvalidOperationException("В выбранной зоне нет доступных остатков.");
                if (!StockUi.TrySelectedId(_source, out sourceSelection)) throw new InvalidOperationException("Выберите исходную зону.");
                if (!StockUi.TrySelectedId(_destination, out destination)) throw new InvalidOperationException("Выберите зону назначения.");
                if (lot.StorageLocationId != sourceSelection) throw new InvalidOperationException("Партия не относится к выбранной исходной зоне. Обновите список остатков.");
                if (sourceSelection == destination) throw new InvalidOperationException("Зона отправления и зона назначения должны различаться.");
                decimal quantity = StockUi.ParseDecimal(_quantity.Text, "количество");
                if (quantity <= 0 || quantity > lot.AvailableQuantity) throw new InvalidOperationException("Количество должно быть больше нуля и не превышать доступный остаток.");
                var existing = _lines.FirstOrDefault(x => x.ReceiptItemId == lot.ReceiptItemId);
                var line = new QuickTransferLine { ReceiptItemId = lot.ReceiptItemId, ProductCaption = lot.Caption,
                    AvailableQuantity = lot.AvailableQuantity, Quantity = quantity + (existing == null ? 0 : existing.Quantity) };
                if (line.Quantity > line.AvailableQuantity) throw new InvalidOperationException("Общее количество этой партии превышает остаток.");
                if (existing == null) _lines.Add(line); else _lines[_lines.IndexOf(existing)] = line;
                _quantity.Text = "1";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Проверьте позицию", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            var selected = _grid.SelectedItem as QuickTransferLine;
            if (selected != null) _lines.Remove(selected);
        }

        private void UpdateSummary()
        {
            _summary.Text = "Позиций: " + _lines.Count + " · Количество: " + _lines.Sum(x => x.Quantity).ToString("N3", CultureInfo.CurrentCulture);
            UpdateReadyState();
        }

        private void UpdateLockState()
        {
            bool locked = _lines.Count > 0;
            _source.IsEnabled = !locked; _destination.IsEnabled = !locked;
        }

        private void UpdateReadyState()
        {
            if (_complete != null) _complete.IsEnabled = _lines.Count > 0 && _employee.SelectedValue != null && _source.SelectedValue != null && _destination.SelectedValue != null;
        }

        private void Complete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int employee = StockUi.SelectedId(_employee, "ответственного сотрудника");
                int source = StockUi.SelectedId(_source, "исходную зону");
                int destination = StockUi.SelectedId(_destination, "зону назначения");
                if (_lines.Count == 0) throw new InvalidOperationException("Добавьте хотя бы одну позицию.");
                var confirm = MessageBox.Show("Переместить " + _lines.Count + " позиций из выбранной зоны в зону назначения? Остатки обновятся сразу после подтверждения.",
                    "Подтверждение перемещения", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;
                _complete.IsEnabled = false;
                var result = Database.CreateAndPostQuickTransfer(employee, source, destination, _lines.ToList());
                MessageBox.Show("Перемещение завершено.\n\nДокумент: " + result.DocumentNumber + "\nПозиций: " + result.LineCount,
                    "Товар перемещён", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true; Close();
            }
            catch (Exception ex) { _complete.IsEnabled = true; StoreUi.Error(ex); }
        }
    }

    public sealed class QuickWriteoffWindow : Window
    {
        private readonly ComboBox _employee = new ComboBox();
        private readonly ComboBox _location = new ComboBox();
        private readonly ComboBox _reason = new ComboBox();
        private readonly ComboBox _lot = new ComboBox();
        private LookupPicker _lotPicker;
        private readonly TextBox _quantity = new TextBox();
        private readonly DataGrid _grid = new DataGrid();
        private readonly TextBlock _summary = new TextBlock();
        private readonly TextBlock _notice = new TextBlock();
        private readonly ObservableCollection<QuickWriteoffLine> _lines = new ObservableCollection<QuickWriteoffLine>();
        private Button _complete;

        public QuickWriteoffWindow()
        {
            Title = "Списание товара";
            Width = 1060; Height = 740; MinWidth = 920; MinHeight = 630;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Owner = Application.Current.MainWindow;
            Background = StockUi.Brush("#F3F6FA"); FontFamily = new FontFamily("Segoe UI"); FontSize = 13;
            LoadLookups(); Build(); LoadLots();
        }

        private void LoadLookups()
        {
            StoreSession.BindEmployee(_employee);
            _location.ItemsSource = Database.LoadQuickOperationLocations(true);
            _location.DisplayMemberPath = "Caption"; _location.SelectedValuePath = "Value"; if (_location.Items.Count > 0) _location.SelectedIndex = 0;
            _reason.ItemsSource = Database.LoadQuickWriteoffReasons();
            _reason.DisplayMemberPath = "Caption"; _reason.SelectedValuePath = "Id"; if (_reason.Items.Count > 0) _reason.SelectedIndex = 0;
        }

        private void Build()
        {
            var root = StockUi.RootGrid();
            root.Children.Add(StockUi.Heading("Списание товара", "Выберите причину и место хранения, добавьте партии и подтвердите списание."));

            var details = StockUi.Card(); var fields = new Grid();
            fields.ColumnDefinitions.Add(new ColumnDefinition()); fields.ColumnDefinitions.Add(new ColumnDefinition()); fields.ColumnDefinitions.Add(new ColumnDefinition());
            StockUi.AddField(fields, "Ответственный сотрудник", _employee, 0);
            StockUi.AddField(fields, "Место хранения", _location, 1);
            StockUi.AddField(fields, "Причина списания", _reason, 2);
            details.Child = fields; Grid.SetRow(details, 1); root.Children.Add(details);

            var addCard = StockUi.Card("#EAF2FF", "#D5E3FA"); var add = new StackPanel();
            add.Children.Add(new TextBlock { Text = "Добавить партию в списание", FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = StockUi.Brush("#172B4D"), Margin = new Thickness(0, 0, 0, 8) });
            var row = new WrapPanel { VerticalAlignment = VerticalAlignment.Bottom };
            row.Children.Add(StockUi.Field("Партия и остаток", _lotPicker=new LookupPicker(_lot,"Найти партию",false), 610)); _quantity.Text = "1";
            row.Children.Add(StockUi.Field("Количество", _quantity, 110));
            var addButton = StockUi.Button("Добавить позицию", "#1769AA", "#FFFFFF"); addButton.Click += Add_Click; row.Children.Add(addButton);
            add.Children.Add(row);
            _notice.TextWrapping = TextWrapping.Wrap; _notice.Margin = new Thickness(2, 8, 2, 0); _notice.Foreground = StockUi.Brush("#667085");
            add.Children.Add(_notice); addCard.Child = add; Grid.SetRow(addCard, 2); root.Children.Add(addCard);

            _grid.ItemsSource = _lines; _grid.AutoGenerateColumns = false; _grid.IsReadOnly = true; _grid.CanUserAddRows = false;
            _grid.HeadersVisibility = DataGridHeadersVisibility.Column; _grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            _grid.RowBackground = Brushes.White; _grid.AlternatingRowBackground = StockUi.Brush("#F8FAFC"); _grid.BorderBrush = StockUi.Brush("#E3E8EF");
            _grid.Columns.Add(new DataGridTextColumn { Header = "Товар и партия", Binding = new Binding("ProductCaption"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Доступно", Binding = new Binding("AvailableQuantity") { StringFormat = "N3" }, Width = new DataGridLength(120) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Списать", Binding = new Binding("Quantity") { StringFormat = "N3" }, Width = new DataGridLength(120) });
            var listPanel = new Grid(); listPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); listPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var listHeader = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 8) };
            listHeader.Children.Add(new TextBlock { Text = "Состав списания", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = StockUi.Brush("#172B4D") });
            var remove = StockUi.Button("Удалить строку", "#FFF1F0", "#B42318"); remove.Click += Remove_Click; DockPanel.SetDock(remove, Dock.Right); listHeader.Children.Add(remove);
            listPanel.Children.Add(listHeader); Grid.SetRow(_grid, 1); listPanel.Children.Add(_grid); Grid.SetRow(listPanel, 3); root.Children.Add(listPanel);

            var footer = StockUi.Footer(_summary, out _complete, "Провести списание"); _complete.Click += Complete_Click; Grid.SetRow(footer, 4); root.Children.Add(footer);
            Content = root;

            _location.SelectionChanged += (s, e) => LoadLots();
            _reason.SelectionChanged += (s, e) => LoadLots();
            _lines.CollectionChanged += (s, e) => { UpdateSummary(); UpdateLockState(); };
            UpdateSummary(); UpdateLockState();
        }

        private void LoadLots()
        {
            int locationId;
            if (!StockUi.TrySelectedId(_location, out locationId)) { _lot.ItemsSource = null; if(_lotPicker!=null)_lotPicker.Refresh(); UpdateReadyState(); return; }
            var reason = _reason.SelectedItem as QuickWriteoffReasonOption;
            bool expiredOnly = reason != null && reason.IsExpiryReason;
            _lot.ItemsSource = null;
            try
            {
                var lots = Database.LoadQuickStockLots(locationId, expiredOnly);
                _lot.ItemsSource = lots;
                _lot.DisplayMemberPath = "Caption"; _lot.SelectedValuePath = "ReceiptItemId"; _lot.SelectedIndex = -1; if(_lotPicker!=null)_lotPicker.Refresh();
                _notice.Text = lots.Count == 0
                    ? (expiredOnly ? "В этом месте нет остатков просроченных партий." : "В этом месте пока нет доступных остатков для списания.")
                    : (expiredOnly
                        ? "Показаны только просроченные партии. Система не позволит списать по этой причине товар с действующим сроком годности."
                        : "Выберите конкретную партию. Количество списания не может превышать её текущий остаток.");
            }
            catch (Exception ex) { _lot.ItemsSource = null; StoreUi.Error(ex); }
            UpdateReadyState();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var lot = _lot.SelectedItem as StockLotOption;
                if (lot == null) throw new InvalidOperationException("В выбранном месте хранения нет подходящих остатков.");
                decimal quantity = StockUi.ParseDecimal(_quantity.Text, "количество");
                if (quantity <= 0 || quantity > lot.AvailableQuantity) throw new InvalidOperationException("Количество должно быть больше нуля и не превышать доступный остаток.");
                var existing = _lines.FirstOrDefault(x => x.ReceiptItemId == lot.ReceiptItemId && x.StorageLocationId == lot.StorageLocationId);
                var line = new QuickWriteoffLine { ReceiptItemId = lot.ReceiptItemId, StorageLocationId = lot.StorageLocationId,
                    ProductCaption = lot.Caption, AvailableQuantity = lot.AvailableQuantity, Quantity = quantity + (existing == null ? 0 : existing.Quantity) };
                if (line.Quantity > line.AvailableQuantity) throw new InvalidOperationException("Общее количество этой партии превышает остаток.");
                if (existing == null) _lines.Add(line); else _lines[_lines.IndexOf(existing)] = line;
                _quantity.Text = "1";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Проверьте позицию", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            var selected = _grid.SelectedItem as QuickWriteoffLine;
            if (selected != null) _lines.Remove(selected);
        }

        private void UpdateSummary()
        {
            _summary.Text = "Позиций: " + _lines.Count + " · Количество: " + _lines.Sum(x => x.Quantity).ToString("N3", CultureInfo.CurrentCulture);
            UpdateReadyState();
        }

        private void UpdateLockState()
        {
            bool locked = _lines.Count > 0;
            _location.IsEnabled = !locked; _reason.IsEnabled = !locked;
        }

        private void UpdateReadyState()
        {
            if (_complete != null) _complete.IsEnabled = _lines.Count > 0 && _employee.SelectedValue != null && _location.SelectedValue != null && _reason.SelectedValue != null;
        }

        private void Complete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int employee = StockUi.SelectedId(_employee, "ответственного сотрудника");
                int reason = StockUi.SelectedId(_reason, "причину списания");
                if (_lines.Count == 0) throw new InvalidOperationException("Добавьте хотя бы одну позицию.");
                var confirm = MessageBox.Show("Провести списание " + _lines.Count + " позиций? Остатки выбранных партий уменьшатся, документ и история операции сохранятся.",
                    "Подтверждение списания", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes) return;
                _complete.IsEnabled = false;
                var result = Database.CreateAndPostQuickWriteoff(reason, employee, _lines.ToList());
                MessageBox.Show((result.Posted ? "Списание проведено." : "Черновик передан управляющему на подтверждение.") + "\n\nДокумент: " + result.DocumentNumber + "\nПозиций: " + result.LineCount,
                    "Списание завершено", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true; Close();
            }
            catch (Exception ex) { _complete.IsEnabled = true; StoreUi.Error(ex); }
        }
    }

    internal static class StockUi
    {
        public static Grid RootGrid()
        {
            var grid = new Grid { Margin = new Thickness(22) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            return grid;
        }

        public static FrameworkElement Heading(string title, string subtitle)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            panel.Children.Add(new TextBlock { Text = title, FontSize = 25, FontWeight = FontWeights.SemiBold, Foreground = Brush("#172B4D") });
            panel.Children.Add(new TextBlock { Text = subtitle, Foreground = Brush("#667085"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            return panel;
        }

        public static Border Card(string background = "#FFFFFF", string border = "#E3E8EF")
        {
            return new Border { Background = Brush(background), BorderBrush = Brush(border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(15), Margin = new Thickness(0, 0, 0, 12) };
        }

        public static void AddField(Grid grid, string label, FrameworkElement control, int column)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 2, 12, 2) };
            panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Foreground = Brush("#475467"), Margin = new Thickness(0, 0, 0, 4) });
            control.Height = 38; panel.Children.Add(control); Grid.SetColumn(panel, column); grid.Children.Add(panel);
        }

        public static FrameworkElement Field(string label, FrameworkElement control, double width)
        {
            var panel = new StackPanel { Width = width, Margin = new Thickness(0, 0, 8, 0) };
            panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Foreground = Brush("#475467"), Margin = new Thickness(0, 0, 0, 4) });
            control.Height = 38; control.Margin = new Thickness(0, 0, 0, 4); panel.Children.Add(control); return panel;
        }

        public static DockPanel Footer(TextBlock summary, out Button complete, string buttonText)
        {
            var footer = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 3, 0, 0) };
            summary.FontSize = 15; summary.FontWeight = FontWeights.SemiBold; summary.Foreground = Brush("#172B4D"); summary.VerticalAlignment = VerticalAlignment.Center;
            footer.Children.Add(summary);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = Button("Отмена", "#EEF1F5", "#344054"); cancel.Click += (s, e) =>
            {
                var window = Window.GetWindow((DependencyObject)s);
                if (window != null) { window.DialogResult = false; window.Close(); }
            };
            complete = Button(buttonText, "#16803D", "#FFFFFF"); complete.FontWeight = FontWeights.SemiBold;
            buttons.Children.Add(cancel); buttons.Children.Add(complete); DockPanel.SetDock(buttons, Dock.Right); footer.Children.Add(buttons);
            return footer;
        }

        public static Button Button(string text, string background, string foreground)
        {
            return new Button { Content = text, Background = Brush(background), Foreground = Brush(foreground), BorderThickness = new Thickness(0), Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(5, 0, 0, 0), Cursor = System.Windows.Input.Cursors.Hand };
        }

        public static SolidColorBrush Brush(string color) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); }

        public static decimal ParseDecimal(string text, string field)
        {
            decimal value;
            if (!decimal.TryParse((text ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out value) &&
                !decimal.TryParse((text ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value))
                throw new InvalidOperationException("Введите корректное значение: " + field + ".");
            return value;
        }

        public static bool TrySelectedId(ComboBox combo, out int id)
        {
            return int.TryParse(Convert.ToString(combo.SelectedValue, CultureInfo.InvariantCulture), out id);
        }

        public static int SelectedId(ComboBox combo, string field)
        {
            int id;
            if (!TrySelectedId(combo, out id)) throw new InvalidOperationException("Выберите " + field + ".");
            return id;
        }
    }
}
