using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    public partial class MainWindow : Window
    {
        private Button _active;
        public MainWindow()
        {
            InitializeComponent();Manager.MainFrame=MainFrame;
            Loaded+=Start;
            Closed+=(s,e)=>StoreSession.SignOut();
        }
        private void Start(object sender,RoutedEventArgs e)
        {
            Loaded-=Start;
            try
            {
                Navigation.Children.Clear();_active=null;UserName.Text="";RoleName.Text="";
                if(!StoreSession.Open()){Close();return;}
                UserName.Text=StoreSession.Name;RoleName.Text=StoreSession.RoleCaption+" · "+StoreSession.Login;TopDate.Text=DateTime.Now.ToString("dddd, dd MMMM yyyy",new System.Globalization.CultureInfo("ru-RU"));
                Add("Главная",StorePages.Home);
                if(StoreSession.CanCash)Add("Касса",StorePages.Cash);
                Add("Товары",StorePages.Catalog);
                if(StoreSession.CanStock){Add("Закупки",StorePages.Procurement);Add("Склад",StorePages.Warehouse);}
                if(StoreSession.IsManager){Add("Отчёты",StorePages.Reports);Add("Сотрудники",StorePages.People);Add("Настройки",StorePages.Settings);}
                var first=(Button)Navigation.Children[0];Navigate(first,"Главная",StorePages.Home);
            }
            catch(Exception ex)
            {
                StoreUi.Error(ex);
                var p=new StackPanel{Margin=new Thickness(28)};p.Children.Add(StoreUi.Heading("Рабочее место недоступно","Проверьте подключение к SupermarketDB и настройку доступа сотрудника."));
                p.Children.Add(StoreUi.Text(ex is InvalidOperationException?ex.Message:"Не удалось подключиться к базе данных.",14));
                p.Children.Add(StoreUi.Button("Повторить подключение",()=>{Navigation.Children.Clear();Start(this,new RoutedEventArgs());},true));MainFrame.Navigate(StoreUi.Page("Подключение","",p));
            }
        }
        private void Add(string name,Func<Page> page)
        {
            var glyphs=new Dictionary<string,string>{{"Главная","\uE80F"},{"Касса","\uE8C7"},{"Товары","\uE719"},{"Закупки","\uE7BF"},{"Склад","\uE7B8"},{"Отчёты","\uE9D2"},{"Сотрудники","\uE716"},{"Настройки","\uE713"}};
            var content=new StackPanel{Orientation=Orientation.Horizontal};
            content.Children.Add(new TextBlock{Text=glyphs.ContainsKey(name)?glyphs[name]:"\uE10C",FontFamily=new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),FontSize=17,Width=28,VerticalAlignment=VerticalAlignment.Center});
            content.Children.Add(new TextBlock{Text=name,VerticalAlignment=VerticalAlignment.Center});
            var b=new Button{Content=content,Style=(Style)FindResource("SidebarButton")};
            System.Windows.Automation.AutomationProperties.SetName(b,name);
            b.Click+=(s,e)=>Navigate(b,name,page);Navigation.Children.Add(b);
        }
        private void Navigate(Button button,string title,Func<Page> build)
        {
            StoreUi.Try(()=>{
                Page page=build();
                if(_active!=null)_active.Tag=null;
                _active=button;button.Tag="active";
                SectionTitle.Text="Управление магазином";MainFrame.Navigate(page);
                while(MainFrame.CanGoBack)MainFrame.RemoveBackEntry();
            });
        }
        private void Switch_Click(object sender,RoutedEventArgs e)
        {
            if(!StoreUi.Confirm("Выйти из текущей учётной записи и войти как другой сотрудник?"))return;
            StoreSession.SignOut();
            Navigation.Children.Clear();_active=null;UserName.Text="";RoleName.Text="";
            MainFrame.Navigate(StoreUi.Page("Вход","Выберите рабочую учётную запись.",new StackPanel()));
            Dispatcher.BeginInvoke(new Action(()=>{
                while(MainFrame.CanGoBack)MainFrame.RemoveBackEntry();
                Start(this,new RoutedEventArgs());
            }));
        }
        private void Exit_Click(object sender,RoutedEventArgs e){Close();}
    }
}
