using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    public partial class DashboardPage : Page
    {
        public DashboardPage()
        {
            InitializeComponent();
            Loaded += (s, e) => RefreshData();
        }

        private void RefreshData()
        {
            try
            {
                Database.TestConnection();
                Dictionary<string, object> data = Database.LoadDashboard();
                ProductsCount.Text = Get(data, "products");
                LowStockCount.Text = Get(data, "lowstock");
                ExpiryCount.Text = Get(data, "expiry7");
                ExpiredCount.Text = Get(data, "expired");
                MessageBlock.Text = "Черновики поступлений: " + Get(data, "receipts") + " · Черновики чеков: " + Get(data, "sales");
            }
            catch (Exception ex)
            {
                MessageBlock.Text = "Нет подключения к базе данных: " + ex.GetBaseException().Message;
            }
        }

        private static string Get(Dictionary<string, object> data, string key)
        {
            object value;
            return data.TryGetValue(key, out value) ? Convert.ToString(value) : "0";
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) { RefreshData(); }

        private void StartPurchase_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = new PurchaseReceiptWindow();
                if (window.ShowDialog() == true) RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Не удалось открыть приёмку", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StartSale_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = new QuickSaleWindow();
                if (window.ShowDialog() == true) RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Не удалось открыть продажу", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenSections_Click(object sender, RoutedEventArgs e) { Manager.MainFrame.Navigate(new EntitySelectionPage()); }
        private void OpenProducts_Click(object sender, RoutedEventArgs e) { Open("Products"); }
        private void OpenSales_Click(object sender, RoutedEventArgs e) { Open("Sales"); }
        private void OpenCashShift_Click(object sender, RoutedEventArgs e)
        {
            try { new QuickCashShiftWindow().ShowDialog(); }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Не удалось открыть управление сменами", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
        private void OpenStock_Click(object sender, RoutedEventArgs e) { Open("View_ProductStock"); }
        private void OpenExpiry_Click(object sender, RoutedEventArgs e) { Open("View_ExpiryControl"); }
        private void OpenTransfers_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = new QuickTransferWindow();
                if (window.ShowDialog() == true) RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Не удалось открыть перемещение", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenWriteoffs_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = new QuickWriteoffWindow();
                if (window.ShowDialog() == true) RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Не удалось открыть списание", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Open(string tableName)
        {
            var definition = EntityDefinitions.All.Find(x => x.TableName == tableName);
            if (definition != null) Manager.MainFrame.Navigate(new EntityListPage(definition));
        }

        private void WriteoffExpired_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Списать все остатки партий, срок годности которых истёк? Будет создан документ списания с сохранением истории.",
                "Подтверждение списания", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                MessageBlock.Text = Database.WriteoffExpired();
                RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка списания", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
