using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace SupermarketDesktop
{
    public partial class EntityListPage : Page
    {
        private readonly EntityDefinition _entity;
        private DataTable _all;
        private List<DataRow> _filtered = new List<DataRow>();
        private bool _buildingControls;
        private ScrollViewer _gridScrollViewer;
        private DispatcherTimer _smoothScrollTimer;
        private double _scrollStartOffset;
        private double _scrollTargetOffset;
        private double _scrollElapsedSeconds;
        private const double SmoothScrollDurationSeconds = 0.18;
        private const double WheelPixelsPerDelta = 1.0;

        public EntityListPage(EntityDefinition entity)
        {
            InitializeComponent();
            _entity = entity ?? throw new ArgumentNullException("entity");
            TitleBlock.Text = entity.DisplayName;
            SortDirectionCombo.SelectedIndex = 0;
            _smoothScrollTimer = new DispatcherTimer(DispatcherPriority.Render);
            _smoothScrollTimer.Interval = TimeSpan.FromMilliseconds(16);
            _smoothScrollTimer.Tick += SmoothScrollTimer_Tick;
            Loaded += EntityListPage_Loaded;
            Unloaded += EntityListPage_Unloaded;
            BtnAdd.Visibility = BtnEdit.Visibility = BtnDelete.Visibility = entity.IsEditable ? Visibility.Visible : Visibility.Collapsed;
            if (!string.IsNullOrEmpty(entity.ActionName)) { BtnAction.Visibility = Visibility.Visible; BtnAction.Content = entity.ActionLabel; }
            if (entity.TableName == "Sales") { BtnSecondary.Visibility = Visibility.Visible; BtnSecondary.Content = "Добавить товар по FEFO"; }
            Reload();
        }

        private void Reload()
        {
            try
            {
                _all = Database.LoadTable(_entity);
                BuildControls();
                Apply();
            }
            catch (Exception ex)
            {
                _all = null;
                RecordsGrid.ItemsSource = null;
                MessageBox.Show("Не удалось загрузить раздел «" + _entity.DisplayName + "».\n\n" + ex.GetBaseException().Message,
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BuildControls()
        {
            _buildingControls = true;
            SortCombo.Items.Clear();
            FilterColumnCombo.Items.Clear();
            FilterColumnCombo.Items.Add(new ComboBoxItem { Content = "Все столбцы", Tag = "" });
            if (_all != null)
            {
                foreach (DataColumn column in _all.Columns)
                {
                    string caption = DbNameMap.GetColumnCaption(_entity.TableName, column.ColumnName);
                    SortCombo.Items.Add(new ComboBoxItem { Content = caption, Tag = column.ColumnName });
                    FilterColumnCombo.Items.Add(new ComboBoxItem { Content = caption, Tag = column.ColumnName });
                }
            }
            if (SortCombo.Items.Count > 0) SortCombo.SelectedIndex = Math.Min(1, SortCombo.Items.Count - 1);
            FilterColumnCombo.SelectedIndex = 0;
            _buildingControls = false;
        }

        private void Apply()
        {
            if (_all == null) return;
            IEnumerable<DataRow> query = _all.AsEnumerable();

            string search = (SearchBox.Text ?? string.Empty).Trim();
            if (search.Length > 0)
                query = query.Where(row => _all.Columns.Cast<DataColumn>().Any(column => Contains(row[column], search, column.ColumnName)));

            string filter = (FilterBox.Text ?? string.Empty).Trim();
            if (filter.Length > 0)
            {
                var selected = FilterColumnCombo.SelectedItem as ComboBoxItem;
                string columnName = selected == null ? "" : Convert.ToString(selected.Tag);
                if (string.IsNullOrEmpty(columnName))
                    query = query.Where(row => _all.Columns.Cast<DataColumn>().Any(column => Contains(row[column], filter, column.ColumnName)));
                else if (_all.Columns.Contains(columnName))
                    query = query.Where(row => Contains(row[columnName], filter, columnName));
            }

            var sortItem = SortCombo.SelectedItem as ComboBoxItem;
            string sortColumn = sortItem == null ? null : Convert.ToString(sortItem.Tag);
            if (!string.IsNullOrEmpty(sortColumn) && _all.Columns.Contains(sortColumn))
            {
                bool descending = SortDirectionCombo.SelectedIndex == 1;
                var indexed = query.Select((row, index) => new { Row = row, Index = index });
                query = (descending
                    ? indexed.OrderByDescending(x => SortValue(sortColumn, x.Row[sortColumn]), Comparer<object>.Create(CompareValues))
                    : indexed.OrderBy(x => SortValue(sortColumn, x.Row[sortColumn]), Comparer<object>.Create(CompareValues)))
                    .ThenBy(x => x.Index).Select(x => x.Row);
            }

            _filtered = query.ToList();
            ShowAllRows();
        }

        private static bool Contains(object value, string term, string columnName)
        {
            if (value == null || value == DBNull.Value) return false;
            string text;
            if (value is DateTime) text = ((DateTime)value).ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.CurrentCulture);
            else if (value is IFormattable) text = ((IFormattable)value).ToString(null, CultureInfo.CurrentCulture);
            else text = Convert.ToString(value, CultureInfo.CurrentCulture);
            if (text.IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0) return true;
            string localized = DbNameMap.GetValueCaption(columnName, value);
            return localized.IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private static object SortValue(string columnName, object value)
        {
            if (value == null || value == DBNull.Value) return value;
            string localized = DbNameMap.GetValueCaption(columnName, value);
            return string.Equals(localized, Convert.ToString(value, CultureInfo.CurrentCulture), StringComparison.Ordinal)
                ? value : (object)localized;
        }

        private static int CompareValues(object left, object right)
        {
            bool leftNull = left == null || left == DBNull.Value;
            bool rightNull = right == null || right == DBNull.Value;
            if (leftNull && rightNull) return 0;
            if (leftNull) return 1;
            if (rightNull) return -1;
            if (left is IComparable && left.GetType() == right.GetType())
                return ((IComparable)left).CompareTo(right);
            decimal leftNumber, rightNumber;
            if (decimal.TryParse(Convert.ToString(left, CultureInfo.CurrentCulture), NumberStyles.Any, CultureInfo.CurrentCulture, out leftNumber) &&
                decimal.TryParse(Convert.ToString(right, CultureInfo.CurrentCulture), NumberStyles.Any, CultureInfo.CurrentCulture, out rightNumber))
                return leftNumber.CompareTo(rightNumber);
            return String.Compare(Convert.ToString(left, CultureInfo.CurrentCulture), Convert.ToString(right, CultureInfo.CurrentCulture), StringComparison.CurrentCultureIgnoreCase);
        }

        private void ShowAllRows()
        {
            if (_all == null) return;

            // Показываем весь отфильтрованный набор. Вертикальную навигацию
            // выполняет встроенная область прокрутки DataGrid, а не пагинация.
            DataTable result = _all.Clone();
            foreach (DataRow row in _filtered)
                result.ImportRow(row);

            RecordsGrid.ItemsSource = result.DefaultView;
            PageInfo.Text = "Прокручивайте список колесом мыши";
            CountInfo.Text = "Показано: " + result.Rows.Count + " из " + _all.Rows.Count;
            ScrollGridToTop();
        }

        private void EntityListPage_Loaded(object sender, RoutedEventArgs e)
        {
            RecordsGrid.ApplyTemplate();
            _gridScrollViewer = FindVisualChild<ScrollViewer>(RecordsGrid);
        }

        private void EntityListPage_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_smoothScrollTimer != null)
                _smoothScrollTimer.Stop();
        }

        private void ScrollGridToTop()
        {
            if (_gridScrollViewer == null)
                _gridScrollViewer = FindVisualChild<ScrollViewer>(RecordsGrid);
            if (_gridScrollViewer != null)
            {
                _smoothScrollTimer.Stop();
                _gridScrollViewer.ScrollToVerticalOffset(0);
                _scrollStartOffset = 0;
                _scrollTargetOffset = 0;
            }
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                T match = child as T;
                if (match != null) return match;
                T nested = FindVisualChild<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }

        private void RecordsGrid_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            if (_gridScrollViewer == null)
                _gridScrollViewer = FindVisualChild<ScrollViewer>(RecordsGrid);
            if (_gridScrollViewer == null) return;

            // Перехватываем стандартный скачкообразный шаг WPF и анимируем
            // переход по пикселям. Быстрые прокрутки суммируются.
            e.Handled = true;
            double currentOffset = _gridScrollViewer.VerticalOffset;
            double baseTarget = _smoothScrollTimer.IsEnabled ? _scrollTargetOffset : currentOffset;
            double maxOffset = Math.Max(0, _gridScrollViewer.ExtentHeight - _gridScrollViewer.ViewportHeight);

            _scrollStartOffset = currentOffset;
            _scrollTargetOffset = Math.Max(0, Math.Min(maxOffset,
                baseTarget - (e.Delta * WheelPixelsPerDelta)));
            _scrollElapsedSeconds = 0;

            _smoothScrollTimer.Stop();
            if (Math.Abs(_scrollTargetOffset - _scrollStartOffset) < 0.5)
            {
                _gridScrollViewer.ScrollToVerticalOffset(_scrollTargetOffset);
                return;
            }
            _smoothScrollTimer.Start();
        }

        private void SmoothScrollTimer_Tick(object sender, EventArgs e)
        {
            if (_gridScrollViewer == null)
            {
                _smoothScrollTimer.Stop();
                return;
            }

            _scrollElapsedSeconds += _smoothScrollTimer.Interval.TotalSeconds;
            double progress = Math.Min(1.0, _scrollElapsedSeconds / SmoothScrollDurationSeconds);
            // Cubic ease-out: быстрое начало и мягкая остановка.
            double eased = 1.0 - Math.Pow(1.0 - progress, 3.0);
            double offset = _scrollStartOffset + ((_scrollTargetOffset - _scrollStartOffset) * eased);
            _gridScrollViewer.ScrollToVerticalOffset(offset);

            if (progress >= 1.0)
            {
                _gridScrollViewer.ScrollToVerticalOffset(_scrollTargetOffset);
                _smoothScrollTimer.Stop();
            }
        }

        private void RecordsGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            e.Column.Header = DbNameMap.GetColumnCaption(_entity.TableName, e.PropertyName);
            var textColumn = e.Column as DataGridTextColumn;
            var binding = textColumn == null ? null : textColumn.Binding as Binding;
            if (binding != null)
            {
                binding.Converter = DbNameMap.ValueConverter;
                binding.ConverterParameter = e.PropertyName;
            }
            e.Column.Width = DataGridLength.SizeToCells;
            e.Column.MinWidth = Math.Min(420, Math.Max(115, Convert.ToString(e.Column.Header).Length * 8 + 24));
            e.Column.MaxWidth = 420;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (IsLoaded && !_buildingControls) Apply(); }
        private void FilterBox_TextChanged(object sender, TextChangedEventArgs e) { if (IsLoaded && !_buildingControls) Apply(); }
        private void Filter_Changed(object sender, SelectionChangedEventArgs e) { if (IsLoaded && !_buildingControls) Apply(); }
        private void SortCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (IsLoaded && !_buildingControls) Apply(); }
        private void Refresh_Click(object sender, RoutedEventArgs e) { Reload(); }
        private void ClearFilters_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = string.Empty;
            FilterBox.Text = string.Empty;
            FilterColumnCombo.SelectedIndex = 0;
            if (SortDirectionCombo.Items.Count > 0) SortDirectionCombo.SelectedIndex = 0;
            Apply();
        }

        private DataRow Selected()
        {
            var view = RecordsGrid.SelectedItem as DataRowView;
            return view == null ? null : view.Row;
        }
        private void Add_Click(object sender, RoutedEventArgs e) { OpenEditor(null, null); }
        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            DataRow row = Selected();
            if (row == null) { MessageBox.Show("Выберите запись."); return; }
            if (string.IsNullOrEmpty(_entity.IdColumn)) { MessageBox.Show("Для составного ключа редактирование через эту форму не настроено."); return; }
            OpenEditor(Convert.ToInt32(row[_entity.IdColumn]), row);
        }
        private void OpenEditor(int? id, DataRow row)
        {
            try { var window = new RecordEditorWindow(_entity, id, row); if (window.ShowDialog() == true) Reload(); }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Ошибка формы", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            DataRow row = Selected();
            if (row == null || string.IsNullOrEmpty(_entity.IdColumn)) { MessageBox.Show("Выберите запись с одиночным ID."); return; }
            int id = Convert.ToInt32(row[_entity.IdColumn]);
            if (MessageBox.Show("Удалить или деактивировать запись ID " + id + "?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try { Database.DeactivateOrDelete(_entity, id); Reload(); }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Операция запрещена", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
        private int? GetEmployeeId() { var dialog = new EmployeeIdDialog(); return dialog.ShowDialog() == true ? dialog.EmployeeId : (int?)null; }
        private void Action_Click(object sender, RoutedEventArgs e)
        {
            DataRow row = Selected();
            if (row == null || string.IsNullOrEmpty(_entity.IdColumn)) { MessageBox.Show("Выберите документ."); return; }
            int id = Convert.ToInt32(row[_entity.IdColumn]);
            string action = _entity.ActionName;
            int? employee = null;
            try
            {
                if (action == "transfer")
                {
                    string status = Convert.ToString(row["status"]);
                    action = status == "Draft" ? "send_transfer" : status == "Sent" ? "receive_transfer" : null;
                    if (action == null) throw new InvalidOperationException("Перемещение должно быть в статусе Draft или Sent.");
                    employee = GetEmployeeId(); if (!employee.HasValue) return;
                }
                else if (action == "stocktake")
                {
                    string status = Convert.ToString(row["status"]);
                    if (status == "Draft") action = "start_stocktake";
                    else if (status == "Counting") { action = "post_stocktake"; employee = GetEmployeeId(); if (!employee.HasValue) return; }
                    else throw new InvalidOperationException("Инвентаризация уже завершена или отменена.");
                }
                else if (action == "post_writeoff" || action == "post_receipt" || action == "approve_order")
                { employee = GetEmployeeId(); if (!employee.HasValue) return; }
                if (action == "set_price") { var dialog = new ProductPriceDialog(id); if (dialog.ShowDialog() == true) Reload(); return; }
                string message = Database.ExecuteAction(action, id, employee);
                MessageBox.Show(message, "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                Reload();
            }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Ошибка операции", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
        private void AddFefo_Click(object sender, RoutedEventArgs e)
        {
            DataRow row = Selected(); if (row == null) { MessageBox.Show("Выберите черновик чека."); return; }
            int saleId = Convert.ToInt32(row["id_sale"]);
            try { var dialog = new SaleItemFefoDialog(saleId); if (dialog.ShowDialog() == true) Reload(); }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Ошибка добавления товара", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }
}