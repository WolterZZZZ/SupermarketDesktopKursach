using System;using System.Windows;using System.Windows.Controls;using System.Windows.Media;
namespace SupermarketDesktop
{
 public sealed class EmployeeIdDialog:Window
 {
  private ComboBox _employees;public int EmployeeId{get;private set;}
  public EmployeeIdDialog(){Title="Ответственный сотрудник";Width=420;Height=190;WindowStartupLocation=WindowStartupLocation.CenterOwner;Owner=Application.Current.MainWindow;Background=new SolidColorBrush(Color.FromRgb(231,250,221));FontFamily=new FontFamily("Comic Sans MS");var p=new StackPanel{Margin=new Thickness(16)};p.Children.Add(new TextBlock{Text="Выберите сотрудника, выполняющего операцию:"});_employees=new ComboBox{Height=30,Margin=new Thickness(0,8,0,10),DisplayMemberPath="Caption",SelectedValuePath="Value",ItemsSource=Database.LoadLookup("Employees","id_employee","last_name")};p.Children.Add(_employees);var b=new Button{Content="Продолжить",Width=140,HorizontalAlignment=HorizontalAlignment.Center};b.Click+=(s,e)=>{var value=_employees.SelectedValue;if(value==null){MessageBox.Show("В базе нет активных сотрудников или сотрудник не выбран.");return;}int n;if(!int.TryParse(Convert.ToString(value),out n)){MessageBox.Show("Некорректный ID сотрудника.");return;}EmployeeId=n;DialogResult=true;};p.Children.Add(b);Content=p;}
 }
}
