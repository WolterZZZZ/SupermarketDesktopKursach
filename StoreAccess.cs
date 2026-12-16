using System;
using System.Data;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    internal static partial class StorePages
    {
        private static DataTable AccountRows()
        {
            StoreSession.DemandManager();
            try { return Database.StoreRead("EXEC dbo.usp_StoreAccountList;"); }
            catch(System.Data.SqlClient.SqlException ex) when(ex.Number==2812)
            { throw new InvalidOperationException("Выполните Database/12_Авторизация_приложения.sql в SSMS, чтобы включить управление ролями.",ex); }
        }
        private static UIElement Accounts()
        {
            var list=new StoreList(AccountRows,C("Employee","Сотрудник",2),C("Position","Должность",1.3),C("RoleName","Рабочая роль",1.15),C("LoginName","Логин",1.5),C("State","Доступ",1)).Filter("State");
            list.OpenRow=r=>{EditAccount(r);list.Reload();};
            list.RowAction("Назначить / изменить роль",list.OpenRow,r=>K(r)!=StoreSession.EmployeeId&&Flag(r,"Employed"),true);
            list.RowAction("Отключить доступ",r=>{
                if(!StoreUi.Confirm("Отключить доступ сотрудника «"+S(r,"Employee")+"»?"))return;
                Database.StoreRead("EXEC dbo.usp_StoreAccountSet @EmployeeId=@employee,@Login=@login,@Role=@role,@Enabled=0;",P("@employee",K(r)),P("@login",S(r,"LoginName")),P("@role",S(r,"RoleCode")));list.Reload();
            },r=>K(r)!=StoreSession.EmployeeId&&Flag(r,"Enabled"));
            list.Action("Как подключить сотрудника",()=>MessageBox.Show("1. Администратор SQL Server подготавливает отдельный логин приложения (sm_...) и пользователя базы; пример в скрипте 14.\n2. Выберите сотрудника в списке и назначьте логин и роль.\n3. Сотрудник входит в приложение под своим логином и паролем.\nПароли не выводятся в списке: для сброса обратитесь к администратору.","Настройка доступа",MessageBoxButton.OK,MessageBoxImage.Information));
            return list;
        }
        private static void DisableAccessIfAssigned(int employee)
        {
            var row=AccountRows().AsEnumerable().FirstOrDefault(r=>K(r)==employee);
            if(row!=null && Flag(row,"Enabled"))
                Database.StoreRead("EXEC dbo.usp_StoreAccountSet @EmployeeId=@employee,@Login=@login,@Role=@role,@Enabled=0;",P("@employee",employee),P("@login",S(row,"LoginName")),P("@role",S(row,"RoleCode")));
        }
        private static void EditAccount(DataRow row)
        {
            StoreSession.DemandManager();
            if(K(row)==StoreSession.EmployeeId)throw new InvalidOperationException("Собственный доступ изменить нельзя.");
            if(!Flag(row,"Employed"))throw new InvalidOperationException("Сотрудник уволен.");
            var logins=Database.StoreRead("EXEC dbo.usp_StoreAccountCandidates @EmployeeId=@employee;",P("@employee",K(row))).AsEnumerable().Select(r=>new LookupOption{Value=S(r,"LoginName"),Caption=S(r,"LoginName")}).ToList();
            var existing=S(row,"LoginName");
            bool assigned=existing!="—" && !string.IsNullOrEmpty(existing);
            if(assigned)logins=logins.Where(x=>Convert.ToString(x.Value)==existing).ToList();
            if(logins.Count==0)throw new InvalidOperationException("Нет свободного SQL-логина приложения. Подготовьте его скриптом 14 (без db_owner), затем повторите.");
            var f=new StoreForm("Рабочий доступ · "+S(row,"Employee"),"Роль определяет доступные разделы и SQL-разрешения.",550,460);
            var login=f.Choice("Логин",logins,assigned?existing:null);if(assigned)login.IsEnabled=false;
            var roles=new List<LookupOption>{new LookupOption{Value="cashier",Caption="Кассир"},new LookupOption{Value="warehouse",Caption="Кладовщик"},new LookupOption{Value="manager",Caption="Управляющий"}};
            var role=f.Choice("Рабочая роль",roles,S(row,"RoleCode"));
            f.Run(()=>{
                if(login.SelectedValue==null||role.SelectedValue==null)throw new InvalidOperationException("Выберите учётную запись и роль.");
                Database.StoreRead("EXEC dbo.usp_StoreAccountSet @EmployeeId=@employee,@Login=@login,@Role=@role,@Enabled=1;",P("@employee",K(row)),P("@login",Convert.ToString(login.SelectedValue)),P("@role",Convert.ToString(role.SelectedValue)));
            },"Назначить доступ");
        }
    }
}
