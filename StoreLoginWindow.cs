using System;
using System.Security;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    internal sealed class StoreLoginWindow : Window
    {
        private readonly TextBox _login=new TextBox{Height=44};
        private readonly PasswordBox _password=new PasswordBox{Height=44,FontSize=15,Padding=new Thickness(10,8,10,8),BorderBrush=StoreUi.Paint("#CCD6E3"),BorderThickness=new Thickness(1)};
        private readonly TextBlock _error=StoreUi.Text("",13,false,"#B42318");
        private readonly Button _signIn;
        public StoreLoginWindow()
        {
            Title="Supermarket · Вход";Width=480;Height=Math.Min(545,SystemParameters.WorkArea.Height-35);ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;
            Owner=Application.Current.MainWindow;Background=StoreUi.Paint("#F3F6FA");FontFamily=new System.Windows.Media.FontFamily("Segoe UI");
            var root=new StackPanel{Margin=new Thickness(28)};
            var brand=StoreUi.Text("SUPERMARKET",14,true,"#2463B5");brand.Margin=new Thickness(0,0,0,15);root.Children.Add(brand);
            root.Children.Add(StoreUi.Heading("Вход в рабочее место","Введите логин и пароль сотрудника."));
            var body=new StackPanel();
            var l=StoreUi.Text("Логин",13,true);l.Margin=new Thickness(0,0,0,6);body.Children.Add(l);body.Children.Add(_login);
            var p=StoreUi.Text("Пароль",13,true);p.Margin=new Thickness(0,15,0,6);body.Children.Add(p);body.Children.Add(_password);
            _error.Margin=new Thickness(0,12,0,0);body.Children.Add(_error);
            _signIn=StoreUi.Button("Войти",SignIn,true);_signIn.IsDefault=true;_signIn.Margin=new Thickness(0,18,0,8);_signIn.MinHeight=44;body.Children.Add(_signIn);
            var cancel=StoreUi.Button("Закрыть",()=>DialogResult=false);cancel.IsCancel=true;cancel.Margin=new Thickness(0);body.Children.Add(cancel);
            root.Children.Add(StoreUi.Card(body,20));Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            Loaded+=(s,e)=>_login.Focus();
        }
        private void SignIn()
        {
            _error.Text="";string login=_login.Text.Trim();
            using(SecureString password=_password.SecurePassword)
            {
                if(login.Length==0||password.Length==0){_error.Text="Введите логин и пароль.";return;}
                _signIn.IsEnabled=false;
                try{StoreSession.SignIn(login,password);_password.Clear();DialogResult=true;}
                catch(InvalidOperationException ex){_error.Text=ex.Message;_password.Clear();_password.Focus();}
                catch(Exception){_error.Text="Не удалось выполнить вход. Проверьте подключение к серверу.";_password.Clear();}
                finally{_signIn.IsEnabled=true;}
            }
        }
    }
}
