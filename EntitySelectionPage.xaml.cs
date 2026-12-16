using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace SupermarketDesktop
{
    public partial class EntitySelectionPage : Page
    {
        private static readonly string[] StaffTables =
        {
            "Products", "Suppliers", "Sales",
            "View_ProductStock", "View_ExpiryControl", "View_LowStock", "View_AvailableStock"
        };

        public EntitySelectionPage()
        {
            InitializeComponent();
            BuildStaffSections();
            BuildAdministratorSections();
        }

        private void BuildStaffSections()
        {
            AddStaffButton("Закупка и приёмка", "Оформить заказ и сразу принять товар", null, "purchase");
            AddStaffButton("Оформить продажу", "Пробить товары и принять оплату", null, "sale");
            AddStaffButton("Кассовая смена", "Открыть смену или закрыть её в конце работы", null, "cashshift");
            AddStaffButton("Переместить товар", "Перенести партии между складскими зонами", null, "transfer");
            AddStaffButton("Списать товар", "Оформить списание по выбранной причине", null, "writeoff");
            foreach (var tableName in StaffTables)
            {
                var definition = EntityDefinitions.All.FirstOrDefault(x => x.TableName == tableName);
                if (definition == null) continue;
                string caption = definition.DisplayName;
                if (tableName == "Products") caption = "Каталог товаров";
                else if (tableName == "Sales") caption = "Продажи и чеки";
                else if (tableName == "View_ProductStock") caption = "Остатки по товарам";
                else if (tableName == "View_ExpiryControl") caption = "Сроки годности";
                else if (tableName == "View_LowStock") caption = "Товары ниже минимума";
                else if (tableName == "View_AvailableStock") caption = "Доступно для продажи";
                AddStaffButton(caption, definition.DisplayName, definition, null);
            }
        }

        private void AddStaffButton(string title, string description, EntityDefinition definition, string operation)
        {
            var button = new Button
            {
                Background = Brushes.White,
                Foreground = new SolidColorBrush(Color.FromRgb(23, 43, 77)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(227, 232, 239)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(14),
                Margin = new Thickness(4),
                MinHeight = 76,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Tag = definition
            };
            var content = new StackPanel();
            content.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold });
            content.Children.Add(new TextBlock { Text = description, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(102, 112, 133)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
            button.Content = content;
            button.Click += (s, e) =>
            {
                try
                {
                    if (operation == "purchase") { new PurchaseReceiptWindow().ShowDialog(); return; }
                    if (operation == "sale") { new QuickSaleWindow().ShowDialog(); return; }
                    if (operation == "cashshift") { new QuickCashShiftWindow().ShowDialog(); return; }
                    if (operation == "transfer") { new QuickTransferWindow().ShowDialog(); return; }
                    if (operation == "writeoff") { new QuickWriteoffWindow().ShowDialog(); return; }
                    var selected = ((Button)s).Tag as EntityDefinition;
                    if (selected != null) Manager.MainFrame.Navigate(new EntityListPage(selected));
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show(ex.GetBaseException().Message, "Не удалось открыть операцию", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            StaffGrid.Children.Add(button);
        }

        private void BuildAdministratorSections()
        {
            foreach (var group in EntityDefinitions.All.GroupBy(x => x.Group))
            {
                var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                panel.Children.Add(new TextBlock
                {
                    Text = group.Key,
                    FontSize = 15,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(52, 64, 84)),
                    Margin = new Thickness(0, 4, 0, 6)
                });
                var grid = new UniformGrid { Columns = 3 };
                foreach (var def in group)
                {
                    var button = new Button
                    {
                        Content=def.DisplayName,
                        Tag = def,
                        MinHeight = 34,
                        Margin = new Thickness(3),
                        Background = def.IsView ? new SolidColorBrush(Color.FromRgb(238, 241, 245)) : new SolidColorBrush(Color.FromRgb(234, 242, 255)),
                        Foreground = new SolidColorBrush(Color.FromRgb(36, 87, 166)),
                        HorizontalContentAlignment = HorizontalAlignment.Left
                    };
                    button.Click += Open_Click;
                    grid.Children.Add(button);
                }
                panel.Children.Add(grid);
                GroupList.Items.Add(panel);
            }
        }

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var definition = button == null ? null : button.Tag as EntityDefinition;
            if (definition != null) Manager.MainFrame.Navigate(new EntityListPage(definition));
        }
    }
}
