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
    public sealed class PurchaseReceiptLine
    {
        public int ProductId { get; set; }
        public string ProductCaption { get; set; }
        public int LocationId { get; set; }
        public string LocationCaption { get; set; }
        public decimal Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public string BatchCode { get; set; }
        public DateTime? ManufactureDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public bool RequiresExpiryTracking { get; set; }
        public decimal LineTotal { get { return Quantity * PurchasePrice; } }
    }

    public sealed class PurchaseReceiptResult
    {
        public string OrderNumber { get; set; }
        public string ReceiptNumber { get; set; }
        public int LineCount { get; set; }
    }

    public sealed class PurchaseReceiptWindow : Window
    {
        private readonly ComboBox _supplier = new ComboBox();
        private readonly ComboBox _location = new ComboBox();
        private readonly ComboBox _employee = new ComboBox();
        private readonly ComboBox _taxRate = new ComboBox();
        private readonly TextBox _supplierDocument = new TextBox();
        private readonly ComboBox _product = new ComboBox();
        private readonly TextBox _quantity = new TextBox();
        private readonly TextBox _purchasePrice = new TextBox();
        private readonly TextBox _batchCode = new TextBox();
        private readonly DatePicker _manufactureDate = new DatePicker();
        private readonly DatePicker _expiryDate = new DatePicker();
        private readonly DataGrid _linesGrid = new DataGrid();
        private readonly TextBlock _totalText = new TextBlock();
        private readonly ObservableCollection<PurchaseReceiptLine> _lines = new ObservableCollection<PurchaseReceiptLine>();
        private List<PurchaseProductOption> _products = new List<PurchaseProductOption>();
        private Button _completeButton, _newProduct, _newSupplier, _addLine;
        private LookupPicker _supplierPicker, _productPicker;
        private readonly CheckBox _manualLocation = new CheckBox { Content = "Изменить вручную (для позиции)" };
        private readonly TextBlock _locationNotice = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 11 };
        private readonly TextBlock _catalogNotice = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        private List<LookupOption> _locations = new List<LookupOption>();
        private bool _updatingLocations;
        private bool _refreshingSupplier;

        public PurchaseReceiptWindow(int? supplier = null)
        {
            StoreSession.DemandStock();
            Title = "Новая закупка и приёмка";
            Width = 1120;
            Height = Math.Min(830, SystemParameters.WorkArea.Height - 24);
            MinWidth = 960;
            MinHeight = 680;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Owner = Application.Current.MainWindow;
            Background = Brush("#F3F6FA");
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 13;
            LoadLookups();
            Build();
            if(supplier.HasValue) _supplier.SelectedValue=supplier.Value.ToString();
            SupplierChanged();
        }

        private void LoadLookups()
        {
            _supplier.ItemsSource = Database.LoadQuickLookup("Suppliers", "id_supplier", "supplier_name");
            _supplier.DisplayMemberPath = "Caption";
            _supplier.SelectedValuePath = "Value";


            _locations = Database.LoadQuickPurchaseLocations();
            _location.ItemsSource = _locations;
            _location.DisplayMemberPath = "Caption";
            _location.SelectedValuePath = "Value";
            _location.IsEnabled = false;

            StoreSession.BindEmployee(_employee);

            _taxRate.ItemsSource = Database.LoadQuickPurchaseTaxRates();
            _taxRate.DisplayMemberPath = "Caption";
            _taxRate.SelectedValuePath = "Value";
            if (_taxRate.Items.Count > 0) _taxRate.SelectedIndex = 0;

            _product.DisplayMemberPath = "Caption";
            _product.SelectedValuePath = "Id";
        }

        private void ReloadProducts(int? selectId = null)
        {
            _product.ItemsSource = null;
            _products = new List<PurchaseProductOption>();
            int supplierId;
            if (_supplier.SelectedValue != null && int.TryParse(Convert.ToString(_supplier.SelectedValue), out supplierId))
                _products = Database.LoadPurchaseProducts(supplierId);
            _product.ItemsSource = _products;
            if (selectId.HasValue) _product.SelectedValue = selectId.Value;
            _productPicker.Refresh();
            _catalogNotice.Text = _supplier.SelectedItem == null ? "Сначала выберите поставщика."
                : _products.Count == 0 ? "У поставщика пока нет товаров. Создайте товар или привяжите существующий в справочнике «Ассортимент поставщиков»."
                : "В ассортименте этого поставщика: " + _products.Count + ". Другие товары скрыты.";
            UpdateLocation();
        }

        private void SupplierChanged()
        {
            if (_refreshingSupplier) return;
            _manualLocation.IsChecked = false;
            _supplierDocument.Clear();
            _quantity.Text = "1"; _purchasePrice.Text = "0"; _batchCode.Clear();
            _manufactureDate.SelectedDate = null; _expiryDate.SelectedDate = null;
            try { ReloadProducts(); }
            catch (Exception ex)
            {
                _product.ItemsSource = null; _productPicker.Refresh();
                _catalogNotice.Text = "Не удалось загрузить ассортимент. Выберите поставщика повторно.";
                UpdateLocation();
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            UpdateReadyState();
        }

        private void UpdateLocation()
        {
            if (_updatingLocations) return;
            _updatingLocations = true;
            try
            {
                var product = _product.SelectedItem as PurchaseProductOption;
                int? recommendation = product == null ? SupplierLocation() : product.RecommendedLocationId;
                bool manual = _manualLocation.IsChecked == true && product != null;
                object old = _location.SelectedValue;
                _location.ItemsSource = _locations.Where(l => product == null || !product.StorageConditionId.HasValue ||
                    l.StorageConditionId == product.StorageConditionId).ToList();
                _location.IsEnabled = manual;
                _manualLocation.IsEnabled = product != null;
                if (manual && old != null) _location.SelectedValue = old;
                else if (recommendation.HasValue) _location.SelectedValue = recommendation.Value.ToString(CultureInfo.InvariantCulture);
                else _location.SelectedIndex = -1;
                _locationNotice.Text = _supplier.SelectedItem == null ? "Выберите поставщика."
                    : manual ? "Ручной режим: выберите подходящее место."
                    : recommendation.HasValue ? (product == null ? "Автоматически · основное место поставщика" : "Автоматически · для выбранного товара")
                    : product == null ? "Место уточнится при выборе товара."
                    : "Нет однозначного места. Включите ручной выбор.";
                _locationNotice.Foreground = Brush(recommendation.HasValue && !manual ? "#16803D" : "#667085");
            }
            finally { _updatingLocations = false; }
            UpdateReadyState();
        }

        private int? SupplierLocation()
        {
            var groups = _products.Where(p => p.RecommendedLocationId.HasValue).GroupBy(p => p.RecommendedLocationId.Value)
                .OrderByDescending(g => g.Count()).ToList();
            return groups.Count > 0 && (groups.Count == 1 || groups[0].Count() > groups[1].Count()) ? (int?)groups[0].Key : null;
        }

        private void UpdateReadyState()
        {
            if (_completeButton == null) return;
            bool hasSupplier = _supplier.SelectedItem != null;
            _supplier.IsEnabled = _lines.Count == 0;
            _supplierPicker.Refresh();
            _supplierPicker.ToolTip = _lines.Count > 0 ? "Удалите все позиции, чтобы изменить поставщика." : ((LookupOption)_supplier.SelectedItem == null ? "Выбрать поставщика" : ((LookupOption)_supplier.SelectedItem).Caption);
            _newSupplier.IsEnabled = _lines.Count == 0;
            _newProduct.IsEnabled = hasSupplier;
            _addLine.IsEnabled = hasSupplier && _product.SelectedItem != null && _location.SelectedItem != null;
            _completeButton.IsEnabled = hasSupplier && _lines.Count > 0;
        }

        private void Build()
        {
            var root = new Grid { Margin = new Thickness(22) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var heading = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            heading.Children.Add(new TextBlock { Text = "Новая закупка и приёмка", FontSize = 25, FontWeight = FontWeights.SemiBold, Foreground = Brush("#172B4D") });
            heading.Children.Add(new TextBlock { Text = "Выберите поставщика, добавьте товары и завершите приёмку одной операцией.", Foreground = Brush("#667085"), Margin = new Thickness(0, 3, 0, 0) });
            root.Children.Add(heading);

            var details = new Border { Background = Brushes.White, BorderBrush = Brush("#E3E8EF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12) };
            var fields = new Grid();
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            fields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var supplierField = new StackPanel { Margin = new Thickness(0, 2, 12, 10) };
            supplierField.Children.Add(new TextBlock { Text = "Поставщик", Foreground = Brush("#475467"), Margin = new Thickness(0, 0, 0, 4) });
            var supplierPanel = new DockPanel();
            _newSupplier = SmallButton("+ Новый", "#EEF4FF", "#2457A6");
            _newSupplier.Margin = new Thickness(6, 0, 0, 0);
            _newSupplier.Click += NewSupplier_Click;
            DockPanel.SetDock(_newSupplier, Dock.Right);
            supplierPanel.Children.Add(_newSupplier);
            _supplierPicker = new LookupPicker(_supplier, "Выбрать поставщика", false) { Height = 38 };
            supplierPanel.Children.Add(_supplierPicker);
            supplierField.Children.Add(supplierPanel);
            Grid.SetRow(supplierField, 0); Grid.SetColumn(supplierField, 0); fields.Children.Add(supplierField);

            var locationPanel = new StackPanel { Margin = new Thickness(0, 2, 12, 10) };
            locationPanel.Children.Add(new TextBlock { Text = "Место приёмки позиции", Foreground = Brush("#475467"), Margin = new Thickness(0, 0, 0, 4) });
            _location.Height = 38;
            locationPanel.Children.Add(_location);
            _manualLocation.Margin = new Thickness(0, 5, 0, 2);
            locationPanel.Children.Add(_manualLocation);
            locationPanel.Children.Add(_locationNotice);
            Grid.SetColumn(locationPanel, 1); fields.Children.Add(locationPanel);
            AddField(fields, "Ответственный сотрудник", _employee, 2, 0);
            AddField(fields, "Налоговая ставка", _taxRate, 0, 1);
            AddField(fields, "Номер накладной поставщика (необязательно)", _supplierDocument, 1, 1);
            Grid.SetRow(details, 1); root.Children.Add(details); details.Child = fields;

            var addPanel = new Border { Background = Brush("#EAF2FF"), BorderBrush = Brush("#D5E3FA"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(14), Margin = new Thickness(0, 0, 0, 12) };
            var addStack = new StackPanel();
            var addHeading = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 8) };
            addHeading.Children.Add(new TextBlock { Text = "Добавить товар в поставку", FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Brush("#172B4D"), VerticalAlignment = VerticalAlignment.Center });
            _newProduct = SmallButton("+ Новый товар", Brushes.White, "#2457A6");
            _newProduct.HorizontalAlignment = HorizontalAlignment.Right;
            _newProduct.Click += NewProduct_Click;
            DockPanel.SetDock(_newProduct, Dock.Right);
            addHeading.Children.Add(_newProduct);
            addStack.Children.Add(addHeading);

            var refreshProducts = SmallButton("Обновить список", "#EEF4FF", "#2457A6");
            refreshProducts.Click += (s, e) =>
            {
                try { ReloadProducts(); }
                catch (Exception ex) { _productPicker.Refresh(); UpdateLocation(); MessageBox.Show(ex.GetBaseException().Message, "Не удалось обновить ассортимент", MessageBoxButton.OK, MessageBoxImage.Warning); }
            };
            DockPanel.SetDock(refreshProducts, Dock.Right);
            addHeading.Children.Add(refreshProducts);
            _catalogNotice.Foreground = Brush("#475467");
            _catalogNotice.Margin = new Thickness(0, 0, 0, 8);
            addStack.Children.Add(_catalogNotice);
            var row = new WrapPanel { VerticalAlignment = VerticalAlignment.Bottom };
            _productPicker = new LookupPicker(_product, "Найти товар", true);
            row.Children.Add(Field("Товар", _productPicker, 300));
            _quantity.Text = "1";
            row.Children.Add(Field("Количество", _quantity, 90));
            _purchasePrice.Text = "0";
            row.Children.Add(Field("Закупочная цена за ед.", _purchasePrice, 130));
            row.Children.Add(Field("Код партии (можно пусто)", _batchCode, 145));
            row.Children.Add(Field("Дата производства", _manufactureDate, 140));
            row.Children.Add(Field("Годен до", _expiryDate, 140));
            _addLine = SmallButton("Добавить позицию", "#1769AA", Brushes.White);
            _addLine.Height = 36;
            _addLine.Margin = new Thickness(5, 0, 0, 5);
            _addLine.VerticalAlignment = VerticalAlignment.Bottom;
            _addLine.Click += AddLine_Click;
            row.Children.Add(_addLine);
            addStack.Children.Add(row);
            addPanel.Child = addStack;
            Grid.SetRow(addPanel, 2); root.Children.Add(addPanel);

            _linesGrid.ItemsSource = _lines;
            _linesGrid.AutoGenerateColumns = false;
            _linesGrid.IsReadOnly = true;
            _linesGrid.CanUserAddRows = false;
            _linesGrid.SelectionMode = DataGridSelectionMode.Single;
            _linesGrid.HeadersVisibility = DataGridHeadersVisibility.Column;
            _linesGrid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            _linesGrid.RowHeight = 40;
            _linesGrid.RowBackground = Brushes.White;
            _linesGrid.AlternatingRowBackground = Brush("#F8FAFC");
            _linesGrid.BorderBrush = Brush("#E3E8EF");
            _linesGrid.Columns.Add(new DataGridTextColumn { Header = "Товар", Binding = new Binding("ProductCaption"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            _linesGrid.Columns.Add(new DataGridTextColumn { Header = "Место приёмки", Binding = new Binding("LocationCaption"), Width = new DataGridLength(1.5, DataGridLengthUnitType.Star) });
            _linesGrid.Columns.Add(new DataGridTextColumn { Header = "Количество", Binding = new Binding("Quantity"), Width = new DataGridLength(85) });
            _linesGrid.Columns.Add(new DataGridTextColumn { Header = "Цена за ед.", Binding = new Binding("PurchasePrice") { StringFormat = "N2" }, Width = new DataGridLength(100) });
            _linesGrid.Columns.Add(new DataGridTextColumn { Header = "Код партии", Binding = new Binding("BatchCode"), Width = new DataGridLength(95) });
            _linesGrid.Columns.Add(new DataGridTextColumn { Header = "Годен до", Binding = new Binding("ExpiryDate") { StringFormat = "dd.MM.yyyy" }, Width = new DataGridLength(105) });
            var listPanel = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            listPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            listPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var listHeader = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 8) };
            listHeader.Children.Add(new TextBlock { Text = "Состав поставки", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Brush("#172B4D") });
            var remove = SmallButton("Удалить выбранную строку", "#FFF1F0", "#B42318");
            remove.Click += RemoveLine_Click;
            DockPanel.SetDock(remove, Dock.Right);
            listHeader.Children.Add(remove);
            listPanel.Children.Add(listHeader);
            Grid.SetRow(_linesGrid, 1); listPanel.Children.Add(_linesGrid);
            Grid.SetRow(listPanel, 3); root.Children.Add(listPanel);

            var footer = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 3, 0, 0) };
            _totalText.Text = "Позиции: 0 · Сумма закупки: 0,00";
            _totalText.FontSize = 15;
            _totalText.FontWeight = FontWeights.SemiBold;
            _totalText.Foreground = Brush("#172B4D");
            _totalText.VerticalAlignment = VerticalAlignment.Center;
            footer.Children.Add(_totalText);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = SmallButton("Отмена", "#EEF1F5", "#344054");
            cancel.Click += (s, e) => { DialogResult = false; Close(); };
            _completeButton = SmallButton("Завершить приёмку", "#16803D", Brushes.White);
            _completeButton.FontWeight = FontWeights.SemiBold;
            _completeButton.Click += Complete_Click;
            buttons.Children.Add(cancel);
            buttons.Children.Add(_completeButton);
            DockPanel.SetDock(buttons, Dock.Right);
            footer.Children.Add(buttons);
            Grid.SetRow(footer, 4); root.Children.Add(footer);

            Content = root;
            _supplier.SelectionChanged += (s, e) => SupplierChanged();
            _product.SelectionChanged += Product_SelectionChanged;
            _manualLocation.Checked += (s, e) => UpdateLocation();
            _manualLocation.Unchecked += (s, e) => UpdateLocation();
            _location.SelectionChanged += (s, e) => { if (!_updatingLocations) UpdateReadyState(); };
            _manufactureDate.SelectedDateChanged += (s, e) => UpdateDefaultExpiry(true);
            _lines.CollectionChanged += (s, e) => { UpdateTotal(); UpdateReadyState(); };
            UpdateTotal();
        }

        private void AddField(Grid grid, string label, FrameworkElement control, int column, int row)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 2, 12, 10) };
            panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Foreground = Brush("#475467"), Margin = new Thickness(0, 0, 0, 4) });
            control.Height = 38;
            panel.Children.Add(control);
            Grid.SetColumn(panel, column); Grid.SetRow(panel, row); grid.Children.Add(panel);
        }

        private FrameworkElement Field(string label, FrameworkElement control, double width)
        {
            var panel = new StackPanel { Width = width, Margin = new Thickness(0, 0, 8, 0) };
            panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Foreground = Brush("#475467"), Margin = new Thickness(0, 0, 0, 4) });
            control.Height = 38;
            control.Margin = new Thickness(0, 0, 0, 4);
            panel.Children.Add(control);
            return panel;
        }

        private Button SmallButton(string text, object background, object foreground)
        {
            var button = new Button
            {
                Content = text,
                Background = background as Brush ?? Brush(Convert.ToString(background)),
                Foreground = foreground as Brush ?? Brush(Convert.ToString(foreground)),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(12, 7, 12, 7),
                Margin = new Thickness(5, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            return button;
        }

        private void Product_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _expiryDate.SelectedDate = null;
            _manualLocation.IsChecked = false;
            UpdateLocation();
            UpdateDefaultExpiry();
        }

        private void UpdateDefaultExpiry(bool recalculate = false)
        {
            var selected = _product.SelectedItem as PurchaseProductOption;
            if (selected == null || !selected.RequiresExpiryTracking || !selected.DefaultShelfLifeDays.HasValue) return;
            if (_manufactureDate.SelectedDate.HasValue && (recalculate || !_expiryDate.SelectedDate.HasValue))
            {
                DateTime startDate = _manufactureDate.SelectedDate.Value.Date;
                _expiryDate.SelectedDate = startDate.AddDays(selected.DefaultShelfLifeDays.Value);
            }
        }

        private void AddLine_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selected = _product.SelectedItem as PurchaseProductOption;
                if (selected == null) throw new InvalidOperationException("Выберите товар.");
                int locationId = SelectedId(_location, "место приёмки");
                decimal quantity = ParseDecimal(_quantity.Text, "количество");
                decimal price = ParseDecimal(_purchasePrice.Text, "закупочную цену");
                if (quantity <= 0) throw new InvalidOperationException("Количество должно быть больше нуля.");
                if (price < 0) throw new InvalidOperationException("Цена не может быть отрицательной.");
                if (selected.RequiresExpiryTracking && !_expiryDate.SelectedDate.HasValue)
                    throw new InvalidOperationException("Для этого товара нужно указать дату окончания срока годности.");
                if (_expiryDate.SelectedDate.HasValue && _expiryDate.SelectedDate.Value.Date < DateTime.Today)
                    throw new InvalidOperationException("Нельзя принять товар с уже истёкшим сроком годности.");
                if (_manufactureDate.SelectedDate.HasValue && _expiryDate.SelectedDate.HasValue && _expiryDate.SelectedDate.Value.Date < _manufactureDate.SelectedDate.Value.Date)
                    throw new InvalidOperationException("Срок годности не может быть раньше даты производства.");

                _lines.Add(new PurchaseReceiptLine
                {
                    ProductId = selected.Id,
                    ProductCaption = selected.Caption,
                    LocationId = locationId,
                    LocationCaption = ((LookupOption)_location.SelectedItem).Caption,
                    Quantity = quantity,
                    PurchasePrice = price,
                    BatchCode = _batchCode.Text.Trim(),
                    ManufactureDate = _manufactureDate.SelectedDate,
                    ExpiryDate = _expiryDate.SelectedDate,
                    RequiresExpiryTracking = selected.RequiresExpiryTracking
                });
                _quantity.Text = "1";
                _purchasePrice.Text = "0";
                _batchCode.Clear();
                _manufactureDate.SelectedDate = null;
                _expiryDate.SelectedDate = null;
                _manualLocation.IsChecked = false;
                UpdateLocation();
                UpdateDefaultExpiry();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Проверьте позицию", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void RemoveLine_Click(object sender, RoutedEventArgs e)
        {
            var selected = _linesGrid.SelectedItem as PurchaseReceiptLine;
            if (selected != null) _lines.Remove(selected);
        }

        private void UpdateTotal()
        {
            decimal total = _lines.Sum(x => x.LineTotal);
            _totalText.Text = "Позиции: " + _lines.Count + " · Сумма закупки: " + total.ToString("N2", CultureInfo.CurrentCulture) + " руб.";
        }

        private void NewProduct_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int supplierId = SelectedId(_supplier, "поставщика");
                var dialog = new QuickProductWindow(supplierId, ((LookupOption)_supplier.SelectedItem).Caption) { Owner = this };
                if (dialog.ShowDialog() == true) ReloadProducts(dialog.ProductId);
            }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Не удалось обновить товары", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void NewSupplier_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new QuickSupplierWindow { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _refreshingSupplier = true;
                    _supplier.ItemsSource = Database.LoadQuickLookup("Suppliers", "id_supplier", "supplier_name");
                    _supplier.SelectedValue = dialog.SupplierId.ToString(CultureInfo.InvariantCulture);
                }
                catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Не удалось обновить поставщиков", MessageBoxButton.OK, MessageBoxImage.Warning); }
                finally { _refreshingSupplier = false; SupplierChanged(); }
            }
        }

        private void Complete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int supplierId = SelectedId(_supplier, "поставщика");
                int employeeId = SelectedId(_employee, "ответственного сотрудника");
                int taxId = SelectedId(_taxRate, "налоговую ставку");
                if (_lines.Count == 0) throw new InvalidOperationException("Добавьте хотя бы одну товарную позицию.");

                decimal sum = _lines.Sum(x => x.LineTotal);
                var confirm = MessageBox.Show("Будет создан заказ поставщику и сразу проведено поступление.\n\n" +
                    "Позиций: " + _lines.Count + "\nСумма закупки: " + sum.ToString("N2", CultureInfo.CurrentCulture) + " руб.\n\n" +
                    "После подтверждения остатки товаров увеличатся.", "Подтвердите приёмку", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;

                _completeButton.IsEnabled = false;
                var result = Database.CreateAndPostPurchaseReceipt(supplierId, employeeId, taxId, _supplierDocument.Text, _lines.ToList());
                MessageBox.Show("Приёмка завершена.\n\nЗаказ: " + result.OrderNumber + "\nПоступление: " + result.ReceiptNumber +
                    "\nПозиций: " + result.LineCount + "\nОстатки обновлены.", "Товары приняты", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                _completeButton.IsEnabled = true;
                StoreUi.Error(ex);
            }
        }

        private static int SelectedId(ComboBox combo, string field)
        {
            int id;
            if (combo.SelectedValue == null || !int.TryParse(Convert.ToString(combo.SelectedValue, CultureInfo.InvariantCulture), out id))
                throw new InvalidOperationException("Выберите " + field + ".");
            return id;
        }

        private static decimal ParseDecimal(string text, string field)
        {
            decimal value;
            if (!decimal.TryParse((text ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out value) &&
                !decimal.TryParse((text ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value))
                throw new InvalidOperationException("Введите корректное значение: " + field + ".");
            return value;
        }

        private static SolidColorBrush Brush(string color) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); }
    }

    public sealed class QuickProductWindow : Window
    {
        private readonly TextBox _sku = new TextBox();
        private readonly TextBox _name = new TextBox();
        private readonly TextBox _barcode = new TextBox();
        private readonly TextBox _shelfLife = new TextBox();
        private readonly ComboBox _category = new ComboBox();
        private readonly ComboBox _unit = new ComboBox();
        private readonly ComboBox _condition = new ComboBox();
        private readonly int _supplierId;
        private readonly string _supplierName;
        private readonly CheckBox _expiry = new CheckBox { Content = "Для товара нужно контролировать срок годности" };
        public int ProductId { get; private set; }

        public QuickProductWindow(int supplierId, string supplierName)
        {
            _supplierId = supplierId; _supplierName = supplierName;
            Title = "Добавить товар"; Width = 520; Height = 690; MinWidth = 480; MinHeight = 500;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(244, 246, 248)); FontFamily = new FontFamily("Segoe UI");
            _category.ItemsSource = Database.LoadQuickLookup("Product_Categories", "id_product_category", "category_name");
            _category.DisplayMemberPath = "Caption"; _category.SelectedValuePath = "Value"; if (_category.Items.Count > 0) _category.SelectedIndex = 0;
            _unit.ItemsSource = Database.LoadQuickLookup("Units", "id_unit", "unit_name");
            _unit.DisplayMemberPath = "Caption"; _unit.SelectedValuePath = "Value"; if (_unit.Items.Count > 0) _unit.SelectedIndex = 0;
            _condition.ItemsSource = Database.LoadQuickLookup("Storage_Conditions", "id_storage_condition", "condition_name");
            _condition.DisplayMemberPath = "Caption"; _condition.SelectedValuePath = "Value";
            Build();
        }

        private void Build()
        {
            var root = new StackPanel { Margin = new Thickness(22) };
            root.Children.Add(new TextBlock { Text = "Новый товар", FontSize = 23, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(23, 43, 77)), Margin = new Thickness(0, 0, 0, 6) });
            root.Children.Add(new TextBlock { Text = "Товар будет добавлен в ассортимент: " + _supplierName + ". Укажите условия хранения для автоматического выбора места.", Foreground = new SolidColorBrush(Color.FromRgb(102, 112, 133)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) });
            root.Children.Add(Field("Артикул *", _sku));
            root.Children.Add(Field("Название товара *", _name));
            root.Children.Add(Field("Штрихкод (необязательно)", _barcode));
            root.Children.Add(Field("Категория *", _category));
            root.Children.Add(Field("Единица измерения *", _unit));
            root.Children.Add(Field("Условия хранения *", _condition));
            _expiry.Margin = new Thickness(0, 6, 0, 4);
            _expiry.Checked += (s, e) => _shelfLife.IsEnabled = true;
            _expiry.Unchecked += (s, e) => _shelfLife.IsEnabled = false;
            root.Children.Add(_expiry);
            root.Children.Add(Field("Срок хранения, дней (для контроля годности)", _shelfLife));
            _shelfLife.IsEnabled = false;
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var cancel = Button("Отмена", "#EEF1F5", "#344054"); cancel.Click += (s, e) => { DialogResult = false; Close(); };
            var save = Button("Добавить товар", "#1769AA", "#FFFFFF"); save.Click += Save_Click;
            actions.Children.Add(cancel); actions.Children.Add(save); root.Children.Add(actions);
            Content = new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        private FrameworkElement Field(string label, FrameworkElement control)
        {
            control.Height = 38;
            var panel = new StackPanel { Margin = new Thickness(0, 5, 0, 5) };
            panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Color.FromRgb(71, 84, 103)), Margin = new Thickness(0, 0, 0, 4) });
            panel.Children.Add(control); return panel;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int category, unit, condition;
                if (_category.SelectedValue == null || !int.TryParse(Convert.ToString(_category.SelectedValue), out category)) throw new InvalidOperationException("Выберите категорию товара.");
                if (_unit.SelectedValue == null || !int.TryParse(Convert.ToString(_unit.SelectedValue), out unit)) throw new InvalidOperationException("Выберите единицу измерения.");
                if (_condition.SelectedValue == null || !int.TryParse(Convert.ToString(_condition.SelectedValue), out condition)) throw new InvalidOperationException("Укажите условия хранения.");
                int? days = null;
                if (_expiry.IsChecked == true)
                {
                    int n; if (!int.TryParse(_shelfLife.Text.Trim(), out n) || n <= 0) throw new InvalidOperationException("Укажите срок хранения в днях.");
                    days = n;
                }
                ProductId = Database.CreateQuickProduct(_sku.Text, _name.Text, category, unit, _expiry.IsChecked == true, days, _barcode.Text, _supplierId, condition);
                DialogResult = true; Close();
            }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Не удалось добавить товар", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private static Button Button(string text, string background, string foreground)
        {
            return new Button { Content = text, Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(background)), Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(foreground)), BorderThickness = new Thickness(0), Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(5, 0, 0, 0) };
        }
    }

    public sealed class QuickSupplierWindow : Window
    {
        private readonly TextBox _name = new TextBox();
        private readonly TextBox _address = new TextBox();
        private readonly TextBox _phone = new TextBox();
        private readonly TextBox _tax = new TextBox();
        public int SupplierId { get; private set; }

        public QuickSupplierWindow()
        {
            Title = "Добавить поставщика"; Width = 500; Height = 420; MinWidth = 460; MinHeight = 360;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(244, 246, 248)); FontFamily = new FontFamily("Segoe UI");
            Build();
        }

        private void Build()
        {
            var root = new StackPanel { Margin = new Thickness(22) };
            root.Children.Add(new TextBlock { Text = "Новый поставщик", FontSize = 23, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(23, 43, 77)), Margin = new Thickness(0, 0, 0, 12) });
            root.Children.Add(Field("Название организации *", _name));
            root.Children.Add(Field("Адрес *", _address));
            root.Children.Add(Field("Телефон (необязательно)", _phone));
            root.Children.Add(Field("ИНН (необязательно)", _tax));
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var cancel = MakeButton("Отмена", "#EEF1F5", "#344054"); cancel.Click += (s, e) => { DialogResult = false; Close(); };
            var save = MakeButton("Добавить поставщика", "#1769AA", "#FFFFFF"); save.Click += Save_Click;
            actions.Children.Add(cancel); actions.Children.Add(save); root.Children.Add(actions);
            Content = root;
        }

        private FrameworkElement Field(string label, TextBox input)
        {
            input.Height = 38;
            var panel = new StackPanel { Margin = new Thickness(0, 5, 0, 5) };
            panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Color.FromRgb(71, 84, 103)), Margin = new Thickness(0, 0, 0, 4) });
            panel.Children.Add(input); return panel;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SupplierId = Database.CreateQuickSupplier(_name.Text, _address.Text, _phone.Text, _tax.Text);
                DialogResult = true; Close();
            }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Не удалось добавить поставщика", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private static Button MakeButton(string text, string background, string foreground)
        {
            return new Button { Content = text, Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(background)), Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(foreground)), BorderThickness = new Thickness(0), Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(5, 0, 0, 0) };
        }
    }
}
