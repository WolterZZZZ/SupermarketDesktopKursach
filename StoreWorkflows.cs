using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace SupermarketDesktop
{
    internal abstract class StoreStagingWindow<T> : Window
    {
        protected readonly ObservableCollection<T> Lines=new ObservableCollection<T>();
        protected readonly StackPanel Header=new StackPanel();
        protected readonly DataGrid Cart=new DataGrid{AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,SelectionMode=DataGridSelectionMode.Single};
        protected readonly TextBlock Summary=StoreUi.Text("",15,true);
        protected StoreList Source;
        protected Button Finish;
        protected StoreStagingWindow(string title)
        {
            Title=title;Width=Math.Min(1100,SystemParameters.WorkArea.Width-36);Height=Math.Min(850,SystemParameters.WorkArea.Height-35);MinWidth=720;MinHeight=570;Owner=Application.Current.MainWindow;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=StoreUi.Paint("#F3F6FA");
            Cart.ItemsSource=Lines;Cart.RowHeight = 40;Cart.SelectionUnit=DataGridSelectionUnit.FullRow;
        }
        protected void Column(string property,string label,double weight=1,string format=null)
        {
            var b=new Binding(property);if(format!=null)b.StringFormat=format;Cart.Columns.Add(new DataGridTextColumn{Header=label,Binding=b,Width=new DataGridLength(weight,DataGridLengthUnitType.Star),MinWidth=80});
        }
        protected void Build(string subtitle,string finish,Action commit)
        {
            var root=new Grid{Margin=new Thickness(20)};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(5,GridUnitType.Star)});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(3,GridUnitType.Star)});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var top=new StackPanel();top.Children.Add(StoreUi.Heading(Title,subtitle));top.Children.Add(Header);root.Children.Add(top);
            Grid.SetRow(Source,1);root.Children.Add(Source);
            var mid=new DockPanel{Margin=new Thickness(0,8,0,4)};var remove=StoreUi.Button("Убрать выбранную позицию",()=>{if(Cart.SelectedItem is T)Lines.Remove((T)Cart.SelectedItem);});DockPanel.SetDock(remove,Dock.Right);mid.Children.Add(remove);mid.Children.Add(StoreUi.Text("Подготовленные позиции",16,true));Grid.SetRow(mid,2);root.Children.Add(mid);
            var card=StoreUi.Card(Cart,0);Grid.SetRow(card,3);root.Children.Add(card);
            var footer=new DockPanel{Margin=new Thickness(0,10,0,0)};var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
            buttons.Children.Add(StoreUi.Button("Отмена",()=>DialogResult=false));
            Finish=StoreUi.Button(finish,()=>{try{Finish.IsEnabled=false;commit();}catch(Exception ex){StoreUi.Error(ex);}finally{Finish.IsEnabled=Lines.Count>0;}},true);buttons.Children.Add(Finish);DockPanel.SetDock(buttons,Dock.Right);footer.Children.Add(buttons);footer.Children.Add(Summary);Grid.SetRow(footer,4);root.Children.Add(footer);Content=root;
            Lines.CollectionChanged+=(s,e)=>Changed();Changed();
            Closing+=(s,e)=>{if(DialogResult!=true&&Lines.Count>0&&!StoreUi.Confirm("Закрыть окно без сохранения подготовленных позиций?"))e.Cancel=true;};
        }
        protected virtual void Changed(){if(Finish!=null)Finish.IsEnabled=Lines.Count>0;Summary.Text="Позиций: "+Lines.Count;}
        protected static ComboBox Combo(IEnumerable<LookupOption> values,double width=280)
        {
            return new ComboBox{ItemsSource=values,SelectedValuePath="Value",DisplayMemberPath="Caption",MinWidth=width,Height = 38,Margin=new Thickness(0,0,10,8)};
        }
        protected static void Field(Panel panel,string title,FrameworkElement input)
        {
            var p=new StackPanel{Margin=new Thickness(0,0,8,0)};p.Children.Add(StoreUi.Text(title,12,true,"#475467"));p.Children.Add(input);panel.Children.Add(p);
        }
        protected static int K(DataRow r,string key="Key"){return StoreUi.Key(r,key);}
        protected static string S(DataRow r,string name){return StoreUi.Str(r,name);}
        protected static StoreColumn C(string name,string caption,double width=1,string format=null){return new StoreColumn(name,caption,width,format);}
    }

    internal sealed class StoreOrderWindow : StoreStagingWindow<StoreOrderLine>
    {
        private readonly ComboBox _supplier;
        private readonly DatePicker _expected=new DatePicker{Width=160,Height = 38};
        public StoreOrderWindow():base("Новый заказ поставщику")
        {
            StoreSession.DemandStock();_supplier=Combo(Database.LoadQuickLookup("Suppliers","id_supplier","supplier_name"));
            var fields=new WrapPanel();Field(fields,"Поставщик *",_supplier);Field(fields,"Ожидаемая поставка",_expected);Header.Children.Add(fields);
            Source=new StoreList(()=>Database.StoreRead(@"SELECT p.id_product AS [Key],p.product_name AS Product,p.sku AS Article,p.barcode AS Barcode,u.unit_symbol AS Unit,sp.minimum_order_quantity AS Minimum,sp.delivery_days AS Days FROM dbo.Supplier_Products sp JOIN dbo.Products p ON p.id_product=sp.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit WHERE sp.id_supplier=@id AND p.is_active=1 ORDER BY p.product_name;",Database.P("@id",_supplier.SelectedValue??"0")),C("Product","Товар",2.4),C("Article","Артикул"),C("Barcode","Штрихкод"),C("Unit","Ед.",0.6),C("Minimum","Мин. заказ",0.9,"0.###"),C("Days","Доставка, дней"));
            Source.OpenRow=Add;Source.RowAction("Добавить в заказ",Add,null,true);
            _supplier.SelectionChanged+=(s,e)=>Source.Reload();
            Lines.CollectionChanged+=(s,e)=>_supplier.IsEnabled=Lines.Count==0;
            Column("Product","Товар",2.5);Column("Quantity","Количество",1,"0.###");Column("Price","Цена, ₽",1,"N2");Column("Amount","Сумма, ₽",1,"N2");
            Build("Выберите поставщика и добавьте товары из его ассортимента.","Сохранить заказ",()=>{
                string number=Database.StoreCreateOrder(StoreForm.Id(_supplier,"поставщика"),_expected.SelectedDate,Lines.ToList());
                MessageBox.Show("Заказ "+number+" сохранён как черновик. Утвердите его в журнале заказов.","Готово");DialogResult=true;
            });
        }
        private void Add(DataRow r)
        {
            var existing=Lines.FirstOrDefault(x=>x.ProductId==K(r));
            var f=new StoreForm("Добавить в заказ",S(r,"Product"),500,370);
            var qty=f.Input("Количество, "+S(r,"Unit"),existing==null?Math.Max(1,Convert.ToDecimal(r["Minimum"])).ToString("0.###"):existing.Quantity.ToString("0.###"));
            var price=f.Input("Согласованная цена за единицу, ₽",existing==null?"":existing.Price.ToString("0.00"));
            f.Run(()=>{var line=new StoreOrderLine{ProductId=K(r),Product=S(r,"Product"),Quantity=StoreUi.Decimal(qty.Text,"Количество",0.001m),Price=StoreUi.Decimal(price.Text,"Цена")};if(existing!=null)Lines.Remove(existing);Lines.Add(line);},"Добавить");
        }
        protected override void Changed(){base.Changed();_supplier.IsEnabled=Lines.Count==0;Summary.Text="Позиций: "+Lines.Count+" · "+Lines.Sum(x=>x.Amount).ToString("N2")+" ₽";}
    }

    internal sealed class StoreOrderedReceiptWindow : StoreStagingWindow<StoreArrivalLine>
    {
        private readonly int _order;
        private readonly ComboBox _tax;
        private readonly TextBox _invoice=new TextBox{MinWidth=240,Height = 38,Margin=new Thickness(0,0,10,8)};
        public StoreOrderedReceiptWindow(int order,string number):base("Приёмка заказа "+number)
        {
            StoreSession.DemandStock();_order=order;_tax=Combo(Database.LoadQuickPurchaseTaxRates(),200);if(_tax.Items.Count==1)_tax.SelectedIndex=0;
            var fields=new WrapPanel();Field(fields,"Накладная поставщика",_invoice);Field(fields,"Налоговая ставка *",_tax);Header.Children.Add(fields);
            Source=new StoreList(()=>Database.StoreOrderPending(_order),C("Product","Товар",2.4),C("Available","Осталось принять",1.3,"0.###"),C("Unit","Ед.",0.6),C("Price","Цена по заказу, ₽",1,"N2"));
            Source.OpenRow=Add;Source.RowAction("Принять позицию",Add,null,true);
            Column("Product","Товар",2);Column("Location","Место хранения",1.5);Column("Quantity","К приёмке",0.9,"0.###");Column("Price","Цена, ₽",0.9,"N2");Column("Expiry","Годен до",1,"dd.MM.yyyy");
            Build("Укажите фактическое количество и сроки. Можно принять часть заказа.","Провести поступление",()=>{
                if(!StoreUi.Confirm("Подтвердить приёмку и увеличить складские остатки?"))return;
                var numberSaved=Database.StoreReceiveOrder(_order,StoreForm.Id(_tax,"налоговую ставку"),StoreForm.Optional(_invoice),Lines.ToList());MessageBox.Show("Поступление "+numberSaved+" проведено.","Готово");DialogResult=true;
            });
        }
        private void Add(DataRow r)
        {
            decimal remaining=Convert.ToDecimal(r["Available"])-Lines.Where(x=>x.OrderLineId==K(r)).Sum(x=>x.Quantity);if(remaining<=0)throw new InvalidOperationException("Вся оставшаяся партия уже добавлена.");
            var option=Database.LoadPurchaseProducts(K(r,"SupplierKey")).FirstOrDefault(x=>x.Id==K(r,"ProductKey"));
            if(option==null)throw new InvalidOperationException("Товар больше не входит в ассортимент поставщика.");
            var f=new StoreForm("Фактическая приёмка",S(r,"Product"));
            var qty=f.Input("Принять, "+S(r,"Unit")+" (до "+remaining.ToString("0.###")+")",remaining.ToString("0.###"));
            var price=f.Input("Закупочная цена, ₽",Convert.ToDecimal(r["Price"]).ToString("0.00"));
            var batch=f.Input("Код партии (если есть)");
            var made=f.Date("Дата производства");var expiry=f.Date("Годен до"+(option.RequiresExpiryTracking?" *":""));
            made.SelectedDateChanged+=(s,e)=>{if(made.SelectedDate.HasValue&&option.DefaultShelfLifeDays.HasValue)expiry.SelectedDate=made.SelectedDate.Value.AddDays(option.DefaultShelfLifeDays.Value);};
            var locations=Database.LoadQuickPurchaseLocations().Where(l=>!option.StorageConditionId.HasValue||l.StorageConditionId==option.StorageConditionId).ToList();
            var location=f.Choice("Место приёмки *",locations,option.RecommendedLocationId);
            if(option.RecommendedLocationId.HasValue&&location.SelectedValue!=null)
            {
                location.IsEnabled=false; var manual=f.Check("Изменить рекомендованное место вручную");manual.Checked+=(s,e)=>location.IsEnabled=true;manual.Unchecked+=(s,e)=>{location.SelectedValue=option.RecommendedLocationId.Value.ToString();location.IsEnabled=false;};
            }
            f.Run(()=>{
                decimal q=StoreUi.Decimal(qty.Text,"Количество",0.001m);if(q>remaining)throw new InvalidOperationException("Количество превышает остаток заказа.");
                if(option.RequiresExpiryTracking&&!expiry.SelectedDate.HasValue)throw new InvalidOperationException("Укажите срок годности с упаковки.");
                if(expiry.SelectedDate.HasValue&&expiry.SelectedDate.Value.Date<DateTime.Today)throw new InvalidOperationException("Просроченный товар нельзя принять.");
                if(made.SelectedDate.HasValue&&expiry.SelectedDate.HasValue&&expiry.SelectedDate<made.SelectedDate)throw new InvalidOperationException("Проверьте даты партии.");
                Lines.Add(new StoreArrivalLine{OrderLineId=K(r),ProductId=K(r,"ProductKey"),Product=S(r,"Product"),LocationId=StoreForm.Id(location,"место хранения"),Location=((LookupOption)location.SelectedItem).Caption,Quantity=q,Price=StoreUi.Decimal(price.Text,"Цена"),Batch=StoreForm.Optional(batch),Made=made.SelectedDate,Expiry=expiry.SelectedDate});
            },"Добавить");
        }
        protected override void Changed(){base.Changed();Summary.Text="Позиций: "+Lines.Count+" · "+Lines.Sum(x=>x.Quantity*x.Price).ToString("N2")+" ₽";}
    }

    internal sealed class StoreReturnWindow : StoreStagingWindow<StoreReturnLine>
    {
        private readonly bool _customer;
        private readonly int _doc;
        private readonly ComboBox _reason;
        public StoreReturnWindow(bool customer,int doc,string caption):base(customer?"Возврат покупателя":"Возврат поставщику")
        {
            if(customer)StoreSession.DemandCash();else StoreSession.DemandStock();
            _customer=customer;_doc=doc;_reason=Combo(Database.StoreReturnReasons(customer));
            var fields=new WrapPanel();Field(fields,"Причина возврата *",_reason);Header.Children.Add(fields);
            Source=new StoreList(()=>Database.StoreReturnCandidates(_customer,_doc),C("Product","Товар",2.1),C("Batch","Партия"),C("Location","Место хранения",1.4),C("Available","Доступно к возврату",1.25,"0.###"),C("Unit","Ед.",0.6),C("Price","Цена, ₽",0.9,"N2"));
            Source.OpenRow=Add;Source.RowAction("Добавить к возврату",Add,null,true);
            Column("Product","Товар",2.2);Column("Batch","Партия");Column("Location","Место хранения",1.5);Column("Quantity","Количество",1,"0.###");Column("Amount","Сумма, ₽",1,"N2");
            Build("Исходный документ: "+caption+(customer?" · Возврат денег выполняется отдельно, в платёжном оборудовании.":""),"Провести возврат",()=>{
                if(!StoreUi.Confirm(customer?"Провести товарный возврат? Сумма указана для расчёта; деньги автоматически не перечисляются.":"Подтвердить возврат поставщику и уменьшить остатки?"))return;
                string result=Database.StorePostReturn(_customer,_doc,StoreForm.Id(_reason,"причину возврата"),Lines.ToList());MessageBox.Show("Документ "+result+" проведён.","Готово");DialogResult=true;
            });
        }
        private void Add(DataRow r)
        {
            int reason=StoreForm.Id(_reason,"причину возврата");
            decimal max=Convert.ToDecimal(r["Available"])-Lines.Where(x=>x.SourceId==K(r)&&(_customer||x.LocationId==K(r,"LocationKey"))).Sum(x=>x.Quantity);
            if(max<=0)throw new InvalidOperationException("Всё доступное количество уже добавлено.");
            var f=new StoreForm("Возврат товара",S(r,"Product")+" · партия "+S(r,"Batch"),540,390);
            var qty=f.Input("Количество (до "+max.ToString("0.###")+" "+S(r,"Unit")+")",max.ToString("0.###"));ComboBox location=null;
            if(_customer)
            {
                var locations=Database.StoreReturnLocations(reason,r);if(locations.Count==0)throw new InvalidOperationException("Нет подходящего места для данной причины возврата. Проверьте срок годности и наличие карантинной зоны.");
                location=f.Choice("Место возврата",locations,locations.First().Value);
            }
            f.Run(()=>{decimal quantity=StoreUi.Decimal(qty.Text,"Количество",0.001m);if(quantity>max)throw new InvalidOperationException("Количество превышает доступное для возврата.");
                Lines.Add(new StoreReturnLine{SourceId=K(r),Product=S(r,"Product"),Batch=S(r,"Batch"),Quantity=quantity,LocationId=_customer?StoreForm.Id(location,"место возврата"):K(r,"LocationKey"),Location=_customer?((LookupOption)location.SelectedItem).Caption:S(r,"Location"),UnitPrice=Convert.ToDecimal(r["Price"])});
            },"Добавить");
        }
        protected override void Changed(){base.Changed();_reason.IsEnabled=Lines.Count==0;Summary.Text="Позиций: "+Lines.Count+" · Расчётная сумма: "+Lines.Sum(x=>x.Amount).ToString("N2")+" ₽";}
    }

    internal sealed class StoreStocktakeWindow : Window
    {
        public StoreStocktakeWindow(int id,string number,string status)
        {
            StoreSession.DemandStock();Title=number;Width=1020;Height=Math.Min(750,SystemParameters.WorkArea.Height-35);MinWidth=730;MinHeight=460;Owner=Application.Current.MainWindow;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=StoreUi.Paint("#F3F6FA");
            var list=new StoreList(()=>Database.StoreCountRows(id),new StoreColumn("Product","Товар",2.3),new StoreColumn("Batch","Партия"),new StoreColumn("Expiry","Годен до",1,"dd.MM.yyyy"),new StoreColumn("Unit","Ед.",0.6),new StoreColumn("Expected","По учёту",0.9,"0.###"),new StoreColumn("Counted","Фактически",0.9,"0.###"),new StoreColumn("Difference","Разница",0.9,"0.###"));
            Action<DataRow> count=r=>{
                if(Database.StoreCountStatus(id)!="Counting")throw new InvalidOperationException("Пересчёт уже закрыт.");
                var f=new StoreForm("Фактический остаток",StoreUi.Str(r,"Product")+" · "+StoreUi.Str(r,"Batch"),500,310);
                var qty=f.Input("Пересчитанное количество, "+StoreUi.Str(r,"Unit"),StoreUi.Str(r,"Counted"));
                if(f.Run(()=>Database.StoreCountSave(id,StoreUi.Key(r),StoreUi.Decimal(qty.Text,"Фактическое количество")),"Сохранить пересчёт"))list.Reload();
            };
            if(status=="Counting")
            {
                list.OpenRow=count;list.RowAction("Внести количество",count,null,true);
                list.Action("Завершить пересчёт",()=>{if(StoreUi.Confirm("Подтвердить пересчёт? Система внесёт разницы в складские остатки.")){Database.StoreCountPost(id);MessageBox.Show("Инвентаризация проведена.","Готово");DialogResult=true;}},true);
                list.Action("Отменить инвентаризацию",()=>{if(StoreUi.Confirm("Отменить этот пересчёт? Остатки не изменятся.")){Database.StoreCountCancel(id);DialogResult=true;}});
            }
            else if(status=="Draft")list.Action("Начать пересчёт",()=>{Database.ExecuteAction("start_stocktake",id,null);MessageBox.Show("Пересчёт начат. Откройте документ снова.");DialogResult=true;},true);
            var root=StoreUi.Layout();root.Children.Add(StoreUi.Heading("Инвентаризация "+number,DbNameMap.GetValueCaption("status",status)+" · Вводите фактическое количество для каждой партии, включая ноль."));Grid.SetRow(list,1);root.Children.Add(list);Content=root;
        }
    }
}
