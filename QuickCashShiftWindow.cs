using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace SupermarketDesktop
{
    public sealed class QuickCashRegisterOption
    {
        public int Id { get; set; }
        public string Caption { get; set; }
    }

    public sealed class QuickOpenCashShiftRecord
    {
        public int Id { get; set; }
        public string RegisterCaption { get; set; }
        public string CashierCaption { get; set; }
        public DateTime OpenedAt { get; set; }
        public decimal OpeningCash { get; set; }
    }

    public sealed class QuickCashShiftWindow : Window
    {
        private readonly ComboBox _register = new ComboBox();
        private readonly ComboBox _employee = new ComboBox();
        private readonly TextBox _openingCash = new TextBox();
        private readonly TextBox _closingCash = new TextBox();
        private readonly DataGrid _grid = new DataGrid();
        private readonly TextBlock _notice = new TextBlock();
        private readonly ObservableCollection<QuickOpenCashShiftRecord> _shifts = new ObservableCollection<QuickOpenCashShiftRecord>();
        private Button _openButton;
        private Button _closeButton;

        public QuickCashShiftWindow()
        {
            Title = "Управление кассовыми сменами";
            Width = 940;
            Height = 680;
            MinWidth = 820;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Owner = Application.Current.MainWindow;
            Background = StockUi.Brush("#F3F6FA");
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 13;
            LoadLookups();
            Build();
            RefreshShifts();
        }

        private void LoadLookups()
        {
            _register.ItemsSource = Database.LoadQuickCashRegisters();
            _register.DisplayMemberPath = "Caption";
            _register.SelectedValuePath = "Id";
            if (_register.Items.Count > 0) _register.SelectedIndex = 0;

            StoreSession.BindEmployee(_employee);

            _openingCash.Text = "0";
        }

        private void Build()
        {
            var root = new Grid { Margin = new Thickness(22) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            root.Children.Add(StockUi.Heading("Кассовая смена", "Откройте смену перед продажами. В конце работы внесите фактическую сумму денег в кассе и закройте её."));

            var openCard = StockUi.Card();
            var openPanel = new StackPanel();
            openPanel.Children.Add(new TextBlock { Text = "Открыть новую смену", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = StockUi.Brush("#172B4D"), Margin = new Thickness(0, 0, 0, 8) });
            var openFields = new Grid();
            openFields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
            openFields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
            openFields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
            openFields.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StockUi.AddField(openFields, "Касса", _register, 0);
            StockUi.AddField(openFields, "Кассир", _employee, 1);
            StockUi.AddField(openFields, "Наличные в начале смены, руб.", _openingCash, 2);
            _openButton = StockUi.Button("Открыть смену", "#16803D", "#FFFFFF");
            _openButton.VerticalAlignment = VerticalAlignment.Bottom;
            _openButton.Height = 38;
            _openButton.Margin = new Thickness(0, 2, 0, 2);
            _openButton.Click += Open_Click;
            Grid.SetColumn(_openButton, 3);
            openFields.Children.Add(_openButton);
            openPanel.Children.Add(openFields);
            openCard.Child = openPanel;
            Grid.SetRow(openCard, 1);
            root.Children.Add(openCard);

            var activeCard = StockUi.Card();
            var activePanel = new Grid();
            activePanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            activePanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            activePanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 8) };
            header.Children.Add(new TextBlock { Text = "Открытые смены", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = StockUi.Brush("#172B4D"), VerticalAlignment = VerticalAlignment.Center });
            var refresh = StockUi.Button("Обновить", "#EEF4FF", "#2457A6");
            refresh.Click += (s, e) => RefreshShifts();
            DockPanel.SetDock(refresh, Dock.Right);
            header.Children.Add(refresh);
            activePanel.Children.Add(header);

            _grid.ItemsSource = _shifts;
            _grid.AutoGenerateColumns = false;
            _grid.IsReadOnly = true;
            _grid.CanUserAddRows = false;
            _grid.SelectionMode = DataGridSelectionMode.Single;
            _grid.HeadersVisibility = DataGridHeadersVisibility.Column;
            _grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            _grid.RowBackground = Brushes.White;
            _grid.AlternatingRowBackground = StockUi.Brush("#F8FAFC");
            _grid.BorderBrush = StockUi.Brush("#E3E8EF");
            _grid.Columns.Add(new DataGridTextColumn { Header = "Касса", Binding = new Binding("RegisterCaption"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Кассир", Binding = new Binding("CashierCaption"), Width = new DataGridLength(1.2, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Открыта", Binding = new Binding("OpenedAt") { StringFormat = "dd.MM.yyyy HH:mm" }, Width = new DataGridLength(150) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Начальная сумма", Binding = new Binding("OpeningCash") { StringFormat = "N2" }, Width = new DataGridLength(130) });
            _grid.SelectionChanged += (s, e) => UpdateReadyState();
            Grid.SetRow(_grid, 1);
            activePanel.Children.Add(_grid);

            var closePanel = new WrapPanel { Margin = new Thickness(0, 10, 0, 0), VerticalAlignment = VerticalAlignment.Bottom };
            closePanel.Children.Add(StockUi.Field("Фактические наличные при закрытии, руб.", _closingCash, 250));
            _closeButton = StockUi.Button("Закрыть выбранную смену", "#B42318", "#FFFFFF");
            _closeButton.VerticalAlignment = VerticalAlignment.Bottom;
            _closeButton.Height = 38;
            _closeButton.Margin = new Thickness(0, 0, 8, 4);
            _closeButton.Click += Close_Click;
            closePanel.Children.Add(_closeButton);
            _notice.TextWrapping = TextWrapping.Wrap;
            _notice.Foreground = StockUi.Brush("#667085");
            _notice.VerticalAlignment = VerticalAlignment.Center;
            _notice.Margin = new Thickness(4, 0, 0, 5);
            closePanel.Children.Add(_notice);
            Grid.SetRow(closePanel, 2);
            activePanel.Children.Add(closePanel);
            activeCard.Child = activePanel;
            Grid.SetRow(activeCard, 2);
            root.Children.Add(activeCard);

            var footer = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 3, 0, 0) };
            var closeWindow = StockUi.Button("Закрыть окно", "#EEF1F5", "#344054");
            closeWindow.Click += (s, e) => Close();
            DockPanel.SetDock(closeWindow, Dock.Right);
            footer.Children.Add(closeWindow);
            Grid.SetRow(footer, 3);
            root.Children.Add(footer);

            Content = root;
            UpdateReadyState();
        }

        private void RefreshShifts()
        {
            _shifts.Clear();
            try
            {
                foreach (var shift in Database.LoadQuickOpenCashShifts()) _shifts.Add(shift);
                _notice.Text = _shifts.Count == 0
                    ? "Открытых смен нет. Откройте новую смену в верхней части окна."
                    : "Выберите смену, чтобы закрыть её. Закрытие запрещено, пока в ней остались незавершённые чеки.";
            }
            catch (Exception ex)
            {
                _notice.Text = "Не удалось обновить список смен: " + ex.GetBaseException().Message;
            }
            UpdateReadyState();
        }

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int registerId = StockUi.SelectedId(_register, "кассу");
                int employeeId = StockUi.SelectedId(_employee, "кассира");
                decimal cash = ParseMoney(_openingCash.Text, "начальную сумму");
                int shiftId = Database.OpenQuickCashShift(registerId, employeeId, cash);
                _openingCash.Text = "0";
                RefreshShifts();
                MessageBox.Show("Кассовая смена открыта.\n\nНомер смены: " + shiftId + "\nНачальные наличные: " + cash.ToString("N2", CultureInfo.CurrentCulture) + " руб.",
                    "Смена открыта", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Не удалось открыть смену", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selected = _grid.SelectedItem as QuickOpenCashShiftRecord;
                if (selected == null) throw new InvalidOperationException("Выберите смену в списке открытых смен.");
                decimal cash = ParseMoney(_closingCash.Text, "фактическую сумму наличных");
                var answer = MessageBox.Show("Закрыть смену кассы «" + selected.RegisterCaption + "»?\nКассир: " + selected.CashierCaption +
                    "\nФактические наличные: " + cash.ToString("N2", CultureInfo.CurrentCulture) + " руб.",
                    "Подтверждение закрытия", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (answer != MessageBoxResult.Yes) return;
                Database.CloseQuickCashShift(selected.Id, cash);
                _closingCash.Clear();
                RefreshShifts();
                MessageBox.Show("Кассовая смена закрыта.", "Смена закрыта", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Не удалось закрыть смену", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void UpdateReadyState()
        {
            if (_openButton != null) _openButton.IsEnabled = _register.SelectedValue != null && _employee.SelectedValue != null;
            if (_closeButton != null) _closeButton.IsEnabled = _grid.SelectedItem is QuickOpenCashShiftRecord;
        }

        private static decimal ParseMoney(string text, string field)
        {
            decimal value;
            if (!decimal.TryParse((text ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out value) &&
                !decimal.TryParse((text ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value))
                throw new InvalidOperationException("Введите корректное значение: " + field + ".");
            if (value < 0) throw new InvalidOperationException("Сумма не может быть отрицательной.");
            return decimal.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }
}
