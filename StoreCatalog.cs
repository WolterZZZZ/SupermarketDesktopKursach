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
        private static StoreColumn C(string name,string label,double weight=1,string format=null){return new StoreColumn(name,label,weight,format);}
        private static DataTable R(string sql,params System.Data.SqlClient.SqlParameter[] args){return Database.StoreRead(sql,args);}
        private static System.Data.SqlClient.SqlParameter P(string name,object value){return Database.P(name,value);}
        private static int K(DataRow row,string name="Key"){return StoreUi.Key(row,name);}
        private static string S(DataRow row,string name){return StoreUi.Str(row,name);}
        private static bool Flag(DataRow row,string name){return row!=null&&!row.IsNull(name)&&Convert.ToBoolean(row[name]);}
        private static object Val(DataRow row,string name){return row==null?null:row[name];}
        private static List<LookupOption> Look(string table,string key,string title){return Database.LoadQuickLookup(table,key,title);}
        private static void Show(Window window){StoreUi.ShowWindow(window);}
        private static UIElement Info(params string[] labels)
        {
            var stack=new StackPanel();
            for(int i=0;i<labels.Length;i+=2)
            {
                var line=new Grid{Margin=new Thickness(0,0,0,12)};line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(200)});line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
                line.Children.Add(StoreUi.Text(labels[i],13,false,"#667085"));var value=StoreUi.Text(string.IsNullOrWhiteSpace(labels[i+1])?"—":labels[i+1],15,true);Grid.SetColumn(value,1);line.Children.Add(value);stack.Children.Add(line);
            }
            return new ScrollViewer{Content=StoreUi.Card(stack),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        }

        public static Page Catalog()
        {
            var list=new StoreList(()=>R(Database.CatalogSql),
                C("Product","Товар",2.5),C("Category","Категория",1.3),C("Price","Цена, ₽",0.9,"N2"),C("Available","В продаже",0.9,"0.###"),C("Unit","Ед.",0.55),C("State","Статус",0.9)).Filter("State","Активен").CategoryFilter("Category").SearchAlso("Article","Barcode");
            list.OpenRow=row=>{ProductCard(K(row));list.Reload();};
            list.RowAction("Карточка товара",list.OpenRow,truePredicate,true);
            if(StoreSession.IsManager)
            {
                list.Action("+ Добавить товар",()=>{EditProduct(null);list.Reload();},true);
                list.RowAction("Изменить цену",row=>{PriceEditor(K(row),S(row,"Product"));list.Reload();},row=>Flag(row,"Active"));
                list.RowAction("Изменить карточку",row=>{EditProduct(K(row));list.Reload();});
                list.RowAction("В архив / восстановить",row=>{bool active=Flag(row,"Active");if(StoreUi.Confirm((active?"Перенести в архив «":"Восстановить «")+S(row,"Product")+"»?")){Database.StoreSetActive("Products",K(row),!active);list.Reload();}});
            }
            return StoreUi.Page("Каталог товаров","Поиск по названию, артикулу и штрихкоду. Двойной щелчок открывает карточку.",list);
        }
        private static bool truePredicate(DataRow row){return true;}
        private static void ProductCard(int product)
        {
            var row=R(@"SELECT p.*,c.category_name AS Category,u.unit_name AS Unit,sc.condition_name AS ConditionName
FROM dbo.Products p JOIN dbo.Product_Categories c ON c.id_product_category=p.id_product_category JOIN dbo.Units u ON u.id_unit=p.id_unit LEFT JOIN dbo.Storage_Conditions sc ON sc.id_storage_condition=p.id_storage_condition WHERE p.id_product=@id;",P("@id",product)).Rows[0];
            var tabs=new List<Tuple<string,Func<UIElement>>>();
            tabs.Add(StoreUi.Tab("Карточка",()=>Info("Название",S(row,"product_name"),"Категория",S(row,"Category"),"Артикул",S(row,"sku"),"Штрихкод",S(row,"barcode"),"Единица измерения",S(row,"Unit"),"Условия хранения",S(row,"ConditionName"),"Срок хранения, дней",S(row,"default_shelf_life_days"),"Контролировать срок годности",Flag(row,"requires_expiry_tracking")?"Да":"Нет","Весовой товар",Flag(row,"is_weighted")?"Да":"Нет","Описание",S(row,"description"),"Статус",Flag(row,"is_active")?"Активен":"В архиве")));
            if(StoreSession.CanStock)
            {
                tabs.Add(StoreUi.Tab("Остатки и партии",()=>Lots(product)));
                tabs.Add(StoreUi.Tab("Поставщики",()=>new StoreList(()=>R(@"SELECT s.supplier_name AS Supplier,sp.supplier_article AS Article,sp.minimum_order_quantity AS Minimum,sp.delivery_days AS Days,CASE sp.is_preferred WHEN 1 THEN N'Основной' ELSE N'Дополнительный' END AS State FROM dbo.Supplier_Products sp JOIN dbo.Suppliers s ON s.id_supplier=sp.id_supplier WHERE sp.id_product=@id ORDER BY s.supplier_name;",P("@id",product)),C("Supplier","Поставщик",2),C("Article","Артикул"),C("Minimum","Мин. заказ",1,"0.###"),C("Days","Доставка, дней"),C("State","Статус"))));
            }
            if(StoreSession.IsManager)
                tabs.Add(StoreUi.Tab("История цен",()=>new StoreList(()=>R(@"SELECT pp.unit_sale_price AS Price,pp.valid_from AS Starts,pp.valid_to AS Ends,t.tax_name AS Tax,CONCAT(e.last_name,N' ',e.first_name) AS Employee,pp.comment AS Note FROM dbo.Product_Prices pp JOIN dbo.Tax_Rates t ON t.id_tax_rate=pp.id_tax_rate JOIN dbo.Employees e ON e.id_employee=pp.changed_by_employee_id WHERE pp.id_product=@id ORDER BY pp.valid_from DESC;",P("@id",product)),C("Price","Цена, ₽",1,"N2"),C("Starts","Действует с",1.4,"dd.MM.yyyy HH:mm"),C("Ends","Действует до",1.4,"dd.MM.yyyy HH:mm"),C("Tax","Налог"),C("Employee","Сотрудник",1.5),C("Note","Комментарий",2))));
            Show(new StoreDetailWindow(S(row,"product_name"),"Карточка товара",tabs.ToArray()));
        }
        private static void EditProduct(int? id)
        {
            StoreSession.DemandManager();
            var row=id.HasValue?Database.StoreDetails("Products","id_product",id.Value).Rows[0]:null;
            var form=new StoreForm(id.HasValue?"Изменить товар":"Новый товар","Укажите необходимые сведения. Внутренние коды система сохраняет автоматически.");
            var name=form.Input("Название *",S(row,"product_name"));
            var sku=form.Input("Артикул *",S(row,"sku"));
            var barcode=form.Input("Штрихкод",S(row,"barcode"));
            var category=form.Choice("Категория *",Look("Product_Categories","id_product_category","category_name"),Val(row,"id_product_category"));
            var unit=form.Choice("Единица измерения *",Look("Units","id_unit","unit_name"),Val(row,"id_unit"));
            var condition=form.Choice("Условия хранения",Look("Storage_Conditions","id_storage_condition","condition_name"),Val(row,"id_storage_condition"),true);
            var expiry=form.Check("Контролировать срок годности",Flag(row,"requires_expiry_tracking"));
            var days=form.Input("Срок хранения, дней",S(row,"default_shelf_life_days"));
            var weighted=form.Check("Весовой товар",Flag(row,"is_weighted"));
            var description=form.Input("Описание",S(row,"description"),true);
            form.Run(()=>{
                int? d=StoreForm.OptionalInt(days,"Срок хранения");
                if(expiry.IsChecked==true&&(!d.HasValue||d.Value<=0))throw new InvalidOperationException("Для скоропортящегося товара укажите срок хранения больше нуля.");
                if(d.HasValue&&d.Value<=0)throw new InvalidOperationException("Срок хранения должен быть больше нуля.");
                Database.StoreSave("Products",id,new Dictionary<string,object>{{"product_name",StoreForm.Required(name,"Название")},{"sku",StoreForm.Required(sku,"Артикул")},{"barcode",StoreForm.Optional(barcode)},{"id_product_category",StoreForm.Id(category,"категорию")},{"id_unit",StoreForm.Id(unit,"единицу измерения")},{"id_storage_condition",StoreForm.OptionalId(condition)},{"default_shelf_life_days",d},{"requires_expiry_tracking",expiry.IsChecked==true},{"is_weighted",weighted.IsChecked==true},{"description",StoreForm.Optional(description)}});
            });
        }
        private static void PriceEditor(int product,string title)
        {
            StoreSession.DemandManager();var prices=Database.LoadQuickSalePrices(product);
            var form=new StoreForm("Изменить розничную цену",title,520,460);
            var price=form.Input("Новая цена, ₽",prices.Count>0?prices[0].UnitPrice.ToString("0.00"):"");
            var tax=form.Choice("Налоговая ставка",Database.LoadQuickPurchaseTaxRates());
            var comment=form.Input("Причина изменения (необязательно)","",true);
            form.Run(()=>Database.SetProductPrice(product,StoreForm.Id(tax,"налоговую ставку"),StoreUi.Decimal(price.Text,"Новая цена",0.01m),StoreSession.EmployeeId,comment.Text),"Установить цену");
        }

        public static UIElement Suppliers()
        {
            var list=new StoreList(()=>R(@"SELECT s.id_supplier AS [Key],s.supplier_name AS Supplier,s.phone AS Phone,s.email AS Email,s.address AS Address,s.tax_number AS TaxNumber,COUNT(sp.id_supplier_product) AS Products,CASE s.is_active WHEN 1 THEN N'Активен' ELSE N'В архиве' END AS State,s.is_active AS Active FROM dbo.Suppliers s LEFT JOIN dbo.Supplier_Products sp ON sp.id_supplier=s.id_supplier GROUP BY s.id_supplier,s.supplier_name,s.phone,s.email,s.address,s.tax_number,s.is_active ORDER BY s.supplier_name;"),C("Supplier","Поставщик",2),C("Phone","Телефон",1.3),C("Email","Эл. почта",1.3),C("Products","Товаров",0.8),C("State","Статус",0.9)).Filter("State","Активен");
            list.OpenRow=row=>{SupplierCard(K(row),S(row,"Supplier"));list.Reload();};list.RowAction("Открыть карточку",list.OpenRow,null,true);
            list.Action("+ Поставщик",()=>{if(StoreSession.IsManager)EditSupplier(null);else Show(new QuickSupplierWindow());list.Reload();},true);
            if(StoreSession.IsManager)
            {
                list.RowAction("Изменить",row=>{EditSupplier(K(row));list.Reload();});
                list.RowAction("В архив / восстановить",row=>{bool a=Flag(row,"Active");if(StoreUi.Confirm("Изменить статус поставщика «"+S(row,"Supplier")+"»?")){Database.StoreSetActive("Suppliers",K(row),!a);list.Reload();}});
            }
            return list;
        }
        private static void EditSupplier(int? id)
        {
            StoreSession.DemandManager();var r=id.HasValue?Database.StoreDetails("Suppliers","id_supplier",id.Value).Rows[0]:null;
            var f=new StoreForm(id.HasValue?"Изменить поставщика":"Новый поставщик");
            var name=f.Input("Наименование *",S(r,"supplier_name"));var inn=f.Input("ИНН",S(r,"tax_number"));var address=f.Input("Адрес *",S(r,"address"));var phone=f.Input("Телефон",S(r,"phone"));var email=f.Input("Электронная почта",S(r,"email"));
            var transport=f.Choice("Вид доставки",Look("Transport_Types","id_transport_type","transport_name"),Val(r,"id_transport_type"),true);
            var terms=f.Choice("Условия оплаты",Look("Payment_Terms","id_payment_term","term_name"),Val(r,"id_payment_term"),true);
            f.Run(()=>Database.StoreSave("Suppliers",id,new Dictionary<string,object>{{"supplier_name",StoreForm.Required(name,"Название")},{"tax_number",StoreForm.Optional(inn)},{"address",StoreForm.Required(address,"Адрес")},{"phone",StoreForm.Optional(phone)},{"email",StoreForm.Optional(email)},{"id_transport_type",StoreForm.OptionalId(transport)},{"id_payment_term",StoreForm.OptionalId(terms)}}));
        }
        private static void SupplierCard(int id,string title)
        {
            var r=R(@"SELECT s.*,t.transport_name AS Transport,p.term_name AS Terms FROM dbo.Suppliers s LEFT JOIN dbo.Transport_Types t ON t.id_transport_type=s.id_transport_type LEFT JOIN dbo.Payment_Terms p ON p.id_payment_term=s.id_payment_term WHERE s.id_supplier=@id;",P("@id",id)).Rows[0];
            Show(new StoreDetailWindow(title,"Поставщик",
                StoreUi.Tab("Контакты",()=>Info("Адрес",S(r,"address"),"Телефон",S(r,"phone"),"Электронная почта",S(r,"email"),"ИНН",S(r,"tax_number"),"Доставка",S(r,"Transport"),"Оплата",S(r,"Terms"))),
                StoreUi.Tab("Ассортимент",()=>SupplierAssortment(id)),
                StoreUi.Tab("Поступления",()=>Receipts(id))));
        }
        private static UIElement SupplierAssortment(int supplier)
        {
            var list=new StoreList(()=>R(@"SELECT p.id_product AS [Key],p.product_name AS Product,p.sku AS Article,sp.supplier_article AS SupplierArticle,sp.minimum_order_quantity AS Minimum,sp.delivery_days AS Days,sp.is_preferred AS Preferred,CASE sp.is_preferred WHEN 1 THEN N'Основной' ELSE N'Дополнительный' END AS State FROM dbo.Supplier_Products sp JOIN dbo.Products p ON p.id_product=sp.id_product WHERE sp.id_supplier=@id ORDER BY p.product_name;",P("@id",supplier)),
                C("Product","Товар",2),C("Article","Артикул"),C("SupplierArticle","Арт. поставщика"),C("Minimum","Мин. заказ",0.9,"0.###"),C("Days","Доставка, дней"),C("State","Приоритет"));
            list.Action("Добавить из каталога",()=>{EditLink(supplier,null);list.Reload();},true);
            list.RowAction("Условия поставки",row=>{EditLink(supplier,row);list.Reload();});
            if(StoreSession.IsManager)list.RowAction("Исключить из ассортимента",row=>{if(StoreUi.Confirm("Исключить товар из ассортимента? История поставок сохранится.")){Database.StoreUnlinkProduct(supplier,K(row));list.Reload();}});
            return list;
        }
        private static void EditLink(int supplier,DataRow row)
        {
            var f=new StoreForm("Ассортимент поставщика","Добавление товара из каталога или изменение условий поставки.",520,460);
            var product=f.Choice("Товар *",Look("Products","id_product","product_name"),Val(row,"Key"));if(row!=null)product.IsEnabled=false;
            var article=f.Input("Артикул поставщика",S(row,"SupplierArticle"));
            var minimum=f.Input("Минимальный заказ",row==null?"1":S(row,"Minimum"));var days=f.Input("Срок доставки, дней",S(row,"Days"));
            var preferred=f.Check("Основной поставщик",Flag(row,"Preferred"));
            f.Run(()=>Database.StoreLinkProduct(supplier,StoreForm.Id(product,"товар"),StoreForm.Optional(article),StoreUi.Decimal(minimum.Text,"Минимальный заказ",0.001m),StoreForm.OptionalInt(days,"Срок доставки"),preferred.IsChecked==true));
        }

        private static StoreList Lots(int? product=null)
        {
            string sql=Database.LotsSql+(product.HasValue?" AND p.id_product=@id":"")+" ORDER BY p.product_name,b.expiry_date;";
            var l=new StoreList(()=>product.HasValue?R(sql,P("@id",product.Value)):R(sql),C("Product","Товар",2),C("Batch","Партия",1.2),C("Location","Место хранения",1.6),C("Qty","Остаток",0.8,"0.###"),C("Unit","Ед.",0.55),C("Expiry","Годен до",1,"dd.MM.yyyy"),C("State","Состояние",1.1));
            return l.Filter("Location");
        }
    }
}
