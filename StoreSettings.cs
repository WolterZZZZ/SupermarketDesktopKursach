using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    internal static partial class StorePages
    {
        public static Page People()
        {
            StoreSession.DemandManager();
            return StoreUi.Tabs("Сотрудники","Карточки персонала и управление рабочим доступом.",StoreUi.Tab("Персонал",PersonnelList),StoreUi.Tab("Рабочие роли",Accounts));
        }
        private static UIElement PersonnelList()
        {
            var l=new StoreList(()=>R(@"SELECT e.id_employee AS [Key],CONCAT(e.last_name,N' ',e.first_name,N' ',COALESCE(e.patronymic,N'')) AS Employee,p.position_name AS Position,e.personnel_number AS Personnel,e.phone AS Phone,e.email AS Email,e.hired_at AS Hired,CASE WHEN e.dismissed_at IS NULL THEN N'Работает' ELSE N'Уволен' END AS State FROM dbo.Employees e JOIN dbo.Positions p ON p.id_position=e.id_position ORDER BY e.last_name,e.first_name;"),C("Employee","Сотрудник",2),C("Position","Должность",1.3),C("Personnel","Таб. номер"),C("Phone","Телефон",1.3),C("Hired","Принят",1,"dd.MM.yyyy"),C("State","Статус")).Filter("State","Работает");
            l.Action("+ Сотрудник",()=>{EmployeeEdit(null);l.Reload();},true);l.OpenRow=r=>{EmployeeEdit(K(r));l.Reload();};l.RowAction("Карточка сотрудника",l.OpenRow);
            l.RowAction("Уволить",r=>{if(K(r)==StoreSession.EmployeeId)throw new InvalidOperationException("Нельзя уволить сотрудника, под которым выполнен вход.");if(StoreUi.Confirm("Отметить увольнение сотрудника «"+S(r,"Employee")+"»?")){DisableAccessIfAssigned(K(r));Database.StoreSave("Employees",K(r),new Dictionary<string,object>{{"dismissed_at",DateTime.Today}});l.Reload();}},r=>S(r,"State")=="Работает");
            return l;
        }
        private static void EmployeeEdit(int? id)
        {
            var r=id.HasValue?Database.StoreDetails("Employees","id_employee",id.Value).Rows[0]:null;var f=new StoreForm(id.HasValue?"Карточка сотрудника":"Новый сотрудник");
            var personnel=f.Input("Табельный номер *",S(r,"personnel_number"));var last=f.Input("Фамилия *",S(r,"last_name"));var first=f.Input("Имя *",S(r,"first_name"));var middle=f.Input("Отчество",S(r,"patronymic"));
            var position=f.Choice("Должность *",Look("Positions","id_position","position_name"),Val(r,"id_position"));var phone=f.Input("Телефон",S(r,"phone"));var email=f.Input("Эл. почта",S(r,"email"));var hired=f.Date("Дата приёма *",r==null?DateTime.Today:(DateTime?)Convert.ToDateTime(r["hired_at"]));
            f.Run(()=>{if(!hired.SelectedDate.HasValue)throw new InvalidOperationException("Укажите дату приёма.");Database.StoreSave("Employees",id,new Dictionary<string,object>{{"personnel_number",StoreForm.Required(personnel,"Табельный номер")},{"last_name",StoreForm.Required(last,"Фамилия")},{"first_name",StoreForm.Required(first,"Имя")},{"patronymic",StoreForm.Optional(middle)},{"id_position",StoreForm.Id(position,"должность")},{"phone",StoreForm.Optional(phone)},{"email",StoreForm.Optional(email)},{"hired_at",hired.SelectedDate.Value.Date}});});
        }

        // Settings are explicit domain forms, not generated from SQL metadata.
        private sealed class Setting
        {
            public string Title,Table,Key,Sql;public StoreColumn[] Columns;public Field[] Fields;
            public Setting(string title,string table,string key,string sql,StoreColumn[] columns,params Field[] fields){Title=title;Table=table;Key=key;Sql=sql;Columns=columns;Fields=fields;}
            public override string ToString(){return Title;}
        }
        private sealed class Field
        {
            public string Key,Label,Type;public bool Required;public Func<List<LookupOption>> Choices;
            public Field(string key,string label,string type="text",bool required=false,Func<List<LookupOption>> choices=null){Key=key;Label=label;Type=type;Required=required;Choices=choices;}
        }
        private static Field F(string key,string title,string type="text",bool required=false){return new Field(key,title,type,required);}
        private static Field L(string key,string title,string table,string id,string name,bool required=true){return new Field(key,title,"choice",required,()=>Look(table,id,name));}
        private static Setting[] AllSettings()
        {
            return new[]{
            new Setting("Категории товаров","Product_Categories","id_product_category","SELECT c.id_product_category AS [Key],c.category_name AS Name,p.category_name AS Parent,CASE c.is_active WHEN 1 THEN N'Активна' ELSE N'В архиве' END AS State FROM dbo.Product_Categories c LEFT JOIN dbo.Product_Categories p ON p.id_product_category=c.parent_category_id ORDER BY c.category_name;",new[]{C("Name","Категория",2),C("Parent","Группа",2),C("State","Статус")},F("category_name","Название","text",true),L("parent_category_id","Родительская категория","Product_Categories","id_product_category","category_name",false),F("is_active","Активна","bool")),
            new Setting("Единицы измерения","Units","id_unit","SELECT id_unit AS [Key],unit_name AS Name,unit_symbol AS Symbol,decimal_places AS Digits,CASE allows_fractional WHEN 1 THEN N'Да' ELSE N'Нет' END AS Fractional FROM dbo.Units ORDER BY unit_name;",new[]{C("Name","Единица",2),C("Symbol","Обозначение"),C("Digits","Десятичные знаки"),C("Fractional","Дробные значения")},F("unit_name","Название","text",true),F("unit_symbol","Обозначение","text",true),F("decimal_places","Десятичных знаков (0–3)","int",true),F("allows_fractional","Разрешить дробное количество","bool")),
            new Setting("Условия хранения","Storage_Conditions","id_storage_condition","SELECT id_storage_condition AS [Key],condition_name AS Name,min_temperature_c AS Min,max_temperature_c AS Max,description AS Note FROM dbo.Storage_Conditions ORDER BY condition_name;",new[]{C("Name","Условия",2),C("Min","От, °C"),C("Max","До, °C"),C("Note","Описание",2)},F("condition_name","Название","text",true),F("min_temperature_c","Температура от, °C","signed"),F("max_temperature_c","Температура до, °C","signed"),F("description","Описание","multiline")),
            new Setting("Складские зоны","Storage_Locations","id_storage_location",@"SELECT l.id_storage_location AS [Key],l.location_name AS Name,l.location_code AS Code,t.type_name AS Type,c.condition_name AS ConditionName,p.location_name AS Parent,CASE l.is_active WHEN 1 THEN N'Активна' ELSE N'В архиве' END AS State FROM dbo.Storage_Locations l JOIN dbo.Location_Types t ON t.id_location_type=l.id_location_type LEFT JOIN dbo.Storage_Conditions c ON c.id_storage_condition=l.id_storage_condition LEFT JOIN dbo.Storage_Locations p ON p.id_storage_location=l.parent_location_id ORDER BY l.location_name;",new[]{C("Name","Зона",2),C("Code","Код"),C("Type","Тип",1.2),C("ConditionName","Условия хранения",1.5),C("Parent","Расположение",1.3),C("State","Статус")},F("location_name","Название зоны","text",true),F("location_code","Код зоны","text",true),L("id_location_type","Тип зоны","Location_Types","id_location_type","type_name"),L("id_storage_condition","Условия хранения","Storage_Conditions","id_storage_condition","condition_name",false),L("parent_location_id","Расположение","Storage_Locations","id_storage_location","location_name",false),F("is_active","Активна","bool")),
            new Setting("Типы складских зон","Location_Types","id_location_type","SELECT id_location_type AS [Key],type_name AS Name,type_code AS Code,CASE can_store_stock WHEN 1 THEN N'Да' ELSE N'Нет' END AS Storage,CASE can_sell_from WHEN 1 THEN N'Да' ELSE N'Нет' END AS Sale,CASE is_quarantine WHEN 1 THEN N'Да' ELSE N'Нет' END AS Quarantine FROM dbo.Location_Types ORDER BY type_name;",new[]{C("Name","Тип зоны",2),C("Storage","Хранение"),C("Sale","Продажа"),C("Quarantine","Карантин")},F("type_name","Название","text",true),F("type_code","Условный код (для настроек)","text",true),F("can_store_stock","Можно хранить товар","bool"),F("can_sell_from","Можно продавать из этой зоны","bool"),F("is_quarantine","Карантинная зона","bool")),
            new Setting("Минимальные остатки","Product_Location_Min_Stock","id_product_location_min_stock",@"SELECT m.id_product_location_min_stock AS [Key],p.product_name AS Product,l.location_name AS Location,m.minimum_quantity AS Qty,u.unit_symbol AS Unit FROM dbo.Product_Location_Min_Stock m JOIN dbo.Products p ON p.id_product=m.id_product JOIN dbo.Storage_Locations l ON l.id_storage_location=m.id_storage_location JOIN dbo.Units u ON u.id_unit=p.id_unit ORDER BY p.product_name,l.location_name;",new[]{C("Product","Товар",2),C("Location","Зона",2),C("Qty","Минимум",1,"0.###"),C("Unit","Ед.",0.6)},L("id_product","Товар","Products","id_product","product_name"),L("id_storage_location","Место хранения","Storage_Locations","id_storage_location","location_name"),F("minimum_quantity","Минимальный остаток","decimal",true)),
            new Setting("Кассы","Cash_Registers","id_cash_register",@"SELECT c.id_cash_register AS [Key],c.register_code AS Name,l.location_name AS Location,c.serial_number AS Serial,CASE c.is_active WHEN 1 THEN N'Активна' ELSE N'В архиве' END AS State FROM dbo.Cash_Registers c JOIN dbo.Storage_Locations l ON l.id_storage_location=c.id_storage_location ORDER BY c.register_code;",new[]{C("Name","Касса",1.5),C("Location","Торговая зона",2),C("Serial","Серийный номер",1.2),C("State","Статус")},F("register_code","Название / номер кассы","text",true),new Field("id_storage_location","Торговая зона","choice",true,()=>Database.LoadSellableLocationLookup()),F("serial_number","Серийный номер"),F("is_active","Активна","bool")),
            new Setting("Способы оплаты","Payment_Types","id_payment_type","SELECT id_payment_type AS [Key],type_name AS Name,CASE is_active WHEN 1 THEN N'Активен' ELSE N'В архиве' END AS State FROM dbo.Payment_Types ORDER BY type_name;",new[]{C("Name","Способ оплаты",2),C("State","Статус")},F("type_name","Название","text",true),F("is_active","Активен","bool")),
            new Setting("Налоговые ставки","Tax_Rates","id_tax_rate","SELECT id_tax_rate AS [Key],tax_name AS Name,rate_percent AS Rate,valid_from AS Starts,valid_to AS Ends FROM dbo.Tax_Rates ORDER BY valid_from DESC;",new[]{C("Name","Ставка",2),C("Rate","Процент",1,"0.##"),C("Starts","Действует с",1,"dd.MM.yyyy"),C("Ends","Действует до",1,"dd.MM.yyyy")},F("tax_name","Название","text",true),F("rate_percent","Ставка, %","decimal",true),F("valid_from","Действует с","date",true),F("valid_to","Действует до","date")),
            new Setting("Виды доставки","Transport_Types","id_transport_type","SELECT id_transport_type AS [Key],transport_name AS Name FROM dbo.Transport_Types ORDER BY transport_name;",new[]{C("Name","Вид доставки",2)},F("transport_name","Название","text",true)),
            new Setting("Условия оплаты поставщикам","Payment_Terms","id_payment_term","SELECT id_payment_term AS [Key],term_name AS Name,days_to_pay AS Days,prepayment_percent AS Rate,description AS Note FROM dbo.Payment_Terms ORDER BY term_name;",new[]{C("Name","Условия оплаты",2),C("Days","Дней оплаты"),C("Rate","Предоплата, %"),C("Note","Описание",2)},F("term_name","Название","text",true),F("days_to_pay","Срок оплаты, дней","int",true),F("prepayment_percent","Предоплата, %","decimal",true),F("description","Описание","multiline")),
            new Setting("Должности","Positions","id_position","SELECT id_position AS [Key],position_name AS Name,description AS Note FROM dbo.Positions ORDER BY position_name;",new[]{C("Name","Должность",2),C("Note","Описание",2)},F("position_name","Название","text",true),F("description","Описание","multiline")),
            new Setting("Причины списаний","Writeoff_Reasons","id_writeoff_reason","SELECT id_writeoff_reason AS [Key],reason_name AS Name,CASE is_expiry_reason WHEN 1 THEN N'Да' ELSE N'Нет' END AS Expiry,CASE requires_approval WHEN 1 THEN N'Да' ELSE N'Нет' END AS Approval FROM dbo.Writeoff_Reasons ORDER BY reason_name;",new[]{C("Name","Причина",2),C("Expiry","Просрочка"),C("Approval","Подтверждение")},F("reason_name","Причина","text",true),F("is_expiry_reason","Связана с истечением срока","bool"),F("requires_approval","Требует подтверждения","bool")),
            new Setting("Причины возвратов","Return_Reasons","id_return_reason","SELECT id_return_reason AS [Key],reason_name AS Name,CASE return_scope WHEN 'CUSTOMER' THEN N'Покупатель' ELSE N'Поставщик' END AS Scope,CASE is_restockable WHEN 1 THEN N'Да' ELSE N'Нет' END AS Restock,description AS Note FROM dbo.Return_Reasons ORDER BY reason_name;",new[]{C("Name","Причина",2),C("Scope","Вид"),C("Restock","Можно продать"),C("Note","Описание",2)},F("reason_name","Причина","text",true),new Field("return_scope","Вид возврата","choiceText",true,()=>new List<LookupOption>{new LookupOption{Value="CUSTOMER",Caption="От покупателя"},new LookupOption{Value="SUPPLIER",Caption="Поставщику"}}),F("is_restockable","Можно вернуть в продажу","bool"),F("description","Описание","multiline")),
            new Setting("Покупатели","Clients","id_client","SELECT id_client AS [Key],client_name AS Name,phone AS Phone,email AS Email,address AS Address,CASE is_active WHEN 1 THEN N'Активен' ELSE N'В архиве' END AS State FROM dbo.Clients ORDER BY client_name;",new[]{C("Name","Покупатель",2),C("Phone","Телефон"),C("Email","Эл. почта"),C("Address","Адрес",2),C("State","Статус")},F("client_name","Имя покупателя","text",true),F("phone","Телефон"),F("email","Электронная почта"),F("address","Адрес"),F("is_active","Активен","bool"))
            };
        }
        public static Page Settings()
        {
            StoreSession.DemandManager();var root=new Grid();root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            var definitions=AllSettings();var selection=new ComboBox{ItemsSource=definitions,MinWidth=300,Height=36,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,12)};root.Children.Add(selection);var host=new ContentControl();Grid.SetRow(host,1);root.Children.Add(host);
            selection.SelectionChanged+=(s,e)=>{var definition=selection.SelectedItem as Setting;if(definition!=null)StoreUi.Try(()=>host.Content=SettingList(definition));};selection.SelectedIndex=0;
            return StoreUi.Page("Настройки магазина","Справочники и рабочие параметры. Только для управляющего.",root);
        }
        private static StoreList SettingList(Setting spec)
        {
            var list=new StoreList(()=>R(spec.Sql),spec.Columns);
            list.Action("+ Добавить",()=>{SettingEdit(spec,null);list.Reload();},true);
            list.OpenRow=r=>{SettingEdit(spec,K(r));list.Reload();};list.RowAction("Изменить",list.OpenRow);return list;
        }
        private static void SettingEdit(Setting spec,int? id)
        {
            var r=id.HasValue?Database.StoreDetails(spec.Table,spec.Key,id.Value).Rows[0]:null;var f=new StoreForm((id.HasValue?"Изменить · ":"Добавить · ")+spec.Title);
            var readers=new Dictionary<string,Func<object>>();
            foreach(var field in spec.Fields)
            {
                if(field.Type=="choice"||field.Type=="choiceText")
                {
                    var opts=field.Choices();if(id.HasValue&&(field.Key=="parent_category_id"||field.Key=="parent_location_id"))opts=opts.Where(x=>Convert.ToString(x.Value)!=id.Value.ToString()).ToList();
                    var combo=f.Choice(field.Label,opts,Val(r,field.Key),!field.Required);
                    readers[field.Key]=()=>field.Type=="choiceText"?(object)(combo.SelectedValue??throw new InvalidOperationException("Выберите значение поля «"+field.Label+"».")):field.Required?(object)StoreForm.Id(combo,field.Label):StoreForm.OptionalId(combo);
                }
                else if(field.Type=="bool"){var box=f.Check(field.Label,r==null?field.Key=="is_active":Flag(r,field.Key));readers[field.Key]=()=>box.IsChecked==true;}
                else if(field.Type=="date"){var date=f.Date(field.Label,r!=null&&!r.IsNull(field.Key)?(DateTime?)Convert.ToDateTime(r[field.Key]):field.Required?(DateTime?)DateTime.Today:null);readers[field.Key]=()=>field.Required&&!date.SelectedDate.HasValue?throw new InvalidOperationException("Укажите дату."):date.SelectedDate;}
                else
                {
                    var box=f.Input(field.Label,S(r,field.Key),field.Type=="multiline");
                    readers[field.Key]=()=>{
                        if(field.Type=="int"){int? value=StoreForm.OptionalInt(box,field.Label);if(field.Required&&!value.HasValue)throw new InvalidOperationException("Заполните «"+field.Label+"».");return value;}
                        if(field.Type=="decimal"||field.Type=="signed"){if(!field.Required&&string.IsNullOrWhiteSpace(box.Text))return null;return StoreUi.Decimal(box.Text,field.Label,field.Type=="signed"?-273.15m:0);}
                        return field.Required?StoreForm.Required(box,field.Label):StoreForm.Optional(box);
                    };
                }
            }
            f.Run(()=>Database.StoreSave(spec.Table,id,readers.ToDictionary(p=>p.Key,p=>p.Value())));
        }
    }
}
