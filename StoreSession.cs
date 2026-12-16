using System;
using System.Data;
using System.Security;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    // Each employee signs in with an independent SQL-authenticated account.
    // The client has no shared administrator credential and no role selector.
    public static class StoreSession
    {
        public static int EmployeeId { get; private set; }
        public static string Name { get; private set; }
        public static string Role { get; private set; }
        public static string Login { get; private set; }
        public static bool IsManager { get { return Role == "manager"; } }
        public static bool CanCash { get { return IsManager || Role == "cashier"; } }
        public static bool CanStock { get { return IsManager || Role == "warehouse"; } }
        public static string RoleCaption { get { return IsManager ? "Управляющий" : Role == "cashier" ? "Кассир" : Role == "warehouse" ? "Кладовщик" : "Нет доступа"; } }
        public static bool Open()
        {
            var dialog=new StoreLoginWindow();return dialog.ShowDialog()==true;
        }
        internal static void SignIn(string login,SecureString password)
        {
            SignOut();
            try
            {
                Database.PrepareCredentials(login,password);
                // SQL authentication happens before reading employee/role information.
                var identity=Database.StoreIdentity();
                if(identity.Rows.Count!=1)throw new InvalidOperationException("Доступ к программе не назначен или отключён.");
                DataRow row=identity.Rows[0];
                EmployeeId=Convert.ToInt32(row["employee_id"]);Name=Convert.ToString(row["employee_name"]);Role=Convert.ToString(row["role_code"]);Login=login;
                if(!CanCash&&!CanStock)throw new InvalidOperationException("Рабочая роль не назначена.");
                Database.TestConnection();
            }
            catch(Exception ex)
            {
                SignOut();
                var sql=ex.GetBaseException() as System.Data.SqlClient.SqlException;
                // Never print or log a connection string or password.
                if(sql!=null)
                {
                    if(sql.Number==18456||sql.Number==18452||sql.Number==18487||sql.Number==18488)
                        throw new InvalidOperationException("Не удалось войти. Проверьте логин, пароль и разрешение SQL-аутентификации.");
                    if(sql.Number==2812)throw new InvalidOperationException("Сначала установите обновление базы: скрипт 12 и демонстрационные аккаунты из скрипта 13.");
                    if(sql.Number==4060||sql.Number==229)throw new InvalidOperationException("Учётной записи не предоставлен доступ к SupermarketDB.");
                    throw new InvalidOperationException("Не удалось подключиться к базе. Проверьте SQL Server и адрес сервера в App.config.");
                }
                if(ex is InvalidOperationException)throw;
                throw new InvalidOperationException("Не удалось открыть рабочее место. Проверьте настройки базы.");
            }
        }
        public static void SignOut()
        {
            EmployeeId=0;Name=null;Role=null;Login=null;
            Database.ClearCredentials();
        }
        public static void DemandCash() { if (!CanCash) throw new InvalidOperationException("Операция доступна только кассиру или управляющему."); }
        public static void DemandStock() { if (!CanStock) throw new InvalidOperationException("Операция доступна только кладовщику или управляющему."); }
        public static void DemandManager() { if (!IsManager) throw new InvalidOperationException("Операция доступна только управляющему."); }
        public static void BindEmployee(ComboBox box)
        {
            box.ItemsSource = new[] { new LookupOption { Value = EmployeeId.ToString(), Caption = Name } };
            box.DisplayMemberPath = "Caption"; box.SelectedValuePath = "Value"; box.SelectedIndex = 0;
            box.IsEnabled = false;
        }
    }
}
