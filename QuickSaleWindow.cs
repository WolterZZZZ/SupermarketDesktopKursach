using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace SupermarketDesktop
{
    public sealed class OpenCashShiftOption
    {
        public int Id { get; set; }
        public string Caption { get; set; }
        public int StorageLocationId { get; set; }
    }

    public sealed class QuickSalePriceOption
    {
        public int Id { get; set; }
        public decimal UnitPrice { get; set; }
        public string Caption { get; set; }
    }

    public sealed class QuickSaleLine
    {
        public int ProductId { get; set; }
        public string ProductCaption { get; set; }
        public int ProductPriceId { get; set; }
        public int StorageLocationId { get; set; }
        public decimal Quantity { get; set; }
        public string UnitSymbol { get; set; }
        public string QuantityCaption { get {return Quantity.ToString("0.###",CultureInfo.CurrentCulture)+(string.IsNullOrWhiteSpace(UnitSymbol)?"":" "+UnitSymbol);} }
        public decimal UnitPrice { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal? QuotedTotal { get; set; }
        public decimal LineTotal { get { return QuotedTotal ?? decimal.Round(Quantity * UnitPrice * (100m - DiscountPercent) / 100m, 2, MidpointRounding.AwayFromZero); } }
    }

    public sealed class QuickSaleResult
    {
        public string SaleNumber { get; set; }
        public decimal Total { get; set; }
        public int LineCount { get; set; }
    }

    public sealed class QuickSaleWindow : Window
    {
        private readonly ComboBox _shift=new ComboBox{DisplayMemberPath="Caption",SelectedValuePath="Id",Height=42};
        private readonly ComboBox _source=new ComboBox{DisplayMemberPath="Caption",SelectedValuePath="Id"};
        private readonly ComboBox _payment=new ComboBox{DisplayMemberPath="Caption",SelectedValuePath="Value",Height=40};
        private readonly TextBox _barcode=new TextBox{Height=42,FontSize=16};
        private readonly TextBox _qty=new TextBox{Text="1",Height=42,FontSize=16,TextAlignment=TextAlignment.Center,Padding=new Thickness(10,6,10,6)};
        private readonly TextBox _cash=new TextBox{Height=40,FontSize=16};
        private readonly TextBlock _total=StoreUi.Text("0,00 ₽",35,true,"#16803D");
        private readonly TextBlock _change=StoreUi.Text("",15,true);
        private readonly TextBlock _notice=StoreUi.Text("",13,false,"#667085");
        private readonly TextBlock _price=StoreUi.Text("—",16,true);
        private readonly TextBlock _qtyLabel=StoreUi.Text("Количество",13,true);
        private readonly TextBlock _priceLabel=StoreUi.Text("Цена за ед.",13,true);
        private readonly DataGrid _grid=new DataGrid{AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,SelectionMode=DataGridSelectionMode.Single};
        private readonly ObservableCollection<QuickSaleLine> _lines=new ObservableCollection<QuickSaleLine>();
        private List<PurchaseProductOption> _products;
        private Button _finish,_shifts,_scanAdd,_catalogAdd;
        private bool _hasPrice;
        private StoreSaleQuote _quote=new StoreSaleQuote();
        private bool _busy;
        public QuickSaleWindow()
        {
            StoreSession.DemandCash();Title="Касса · Новая продажа";Width=Math.Min(1230,SystemParameters.WorkArea.Width-30);Height=Math.Min(820,SystemParameters.WorkArea.Height-35);MinWidth=Math.Min(860,SystemParameters.WorkArea.Width-20);MinHeight=Math.Min(650,SystemParameters.WorkArea.Height-35);Owner=Application.Current.MainWindow;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=StoreUi.Paint("#F3F6FA");
            _products=Database.LoadPurchaseProducts();_source.ItemsSource=_products;
            _payment.ItemsSource=Database.LoadQuickLookup("Payment_Types","id_payment_type","type_name");
            Build();ReloadShifts();Loaded+=(s,e)=>_barcode.Focus();
            Closing+=(s,e)=>{if(DialogResult!=true&&_lines.Count>0&&!StoreUi.Confirm("Закрыть незавершённый чек без сохранения?"))e.Cancel=true;};
        }
        private void Build()
        {
            var root=StoreUi.Layout();root.Children.Add(StoreUi.Heading("Новая продажа",StoreSession.Name+" · Введите штрихкод и нажмите Enter или найдите товар в каталоге."));
            var body=new Grid();body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2.5,GridUnitType.Star)});body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(290)});Grid.SetRow(body,1);root.Children.Add(body);
            var left=new Grid{Margin=new Thickness(0,0,14,0)};left.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});left.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});left.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});left.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            // The input and action cells never share layout bounds. Unlike a DockPanel
            // with mismatched margins, explicit columns leave a visible gap at every DPI.
            var top=new StackPanel();
            _shifts=StoreUi.Button("Управление сменой",()=>{StoreUi.ShowWindow(new QuickCashShiftWindow());ReloadShifts();});
            top.Children.Add(Field(StoreUi.Text("Кассовая смена",13,true),SpacedAction(_shift,_shifts)));
            _notice.Margin=new Thickness(0,8,0,0);top.Children.Add(_notice);left.Children.Add(StoreUi.Card(top));
            var editor=new StackPanel();
            _scanAdd=StoreUi.Button("Добавить 1 ед.",Scan,true);
            editor.Children.Add(Field(StoreUi.Text("Штрихкод или артикул",13,true),SpacedAction(_barcode,_scanAdd)));
            var separator=new Border{Height=1,Background=StoreUi.Paint("#E1E7EF"),Margin=new Thickness(0,14,0,12)};
            editor.Children.Add(separator);
            editor.Children.Add(BuildCatalogEntry());
            var editCard=StoreUi.Card(editor);editCard.Margin=new Thickness(0,10,0,10);Grid.SetRow(editCard,1);left.Children.Add(editCard);
            _grid.ItemsSource=_lines;_grid.RowHeight=43;_grid.SelectionUnit=DataGridSelectionUnit.FullRow;
            GridCol("ProductCaption","Товар",2.4);GridCol("QuantityCaption","Количество",0.9);GridCol("UnitPrice","Цена, ₽",1,"N2");GridCol("DiscountPercent","Скидка, %",0.9,"0.##");GridCol("LineTotal","Сумма, ₽",1,"N2");
            var list=StoreUi.Card(_grid,0);Grid.SetRow(list,2);left.Children.Add(list);
            var actions=new WrapPanel{Margin=new Thickness(0,8,0,0)};actions.Children.Add(StoreUi.Button("Изменить количество / скидку",Edit));actions.Children.Add(StoreUi.Button("Убрать товар",()=>{var selected=_grid.SelectedItem as QuickSaleLine;if(selected!=null){_lines.Remove(selected);Requote();}}));Grid.SetRow(actions,3);left.Children.Add(actions);body.Children.Add(left);
            var right=new StackPanel();right.Children.Add(StoreUi.Text("К оплате",16,true));_total.Margin=new Thickness(0,8,0,18);right.Children.Add(_total);
            right.Children.Add(StoreUi.Text("Способ оплаты",13,true));_payment.Margin=new Thickness(0,6,0,18);right.Children.Add(_payment);
            var cashLabel=StoreUi.Text("Получено наличными, ₽",13,true);right.Children.Add(cashLabel);_cash.Margin=new Thickness(0,6,0,12);right.Children.Add(_cash);right.Children.Add(_change);
            _finish=StoreUi.Button("Подтвердить оплату",Complete,true);_finish.Margin=new Thickness(0,24,0,8);_finish.MinHeight=48;right.Children.Add(_finish);
            right.Children.Add(StoreUi.Text("Проводится учётный чек. ККТ и банковский терминал не подключены.",12,false,"#667085"));
            var panel=StoreUi.Card(right,18);Grid.SetColumn(panel,1);body.Children.Add(panel);Content=root;
            _barcode.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;StoreUi.Try(Scan);}};
            _grid.MouseDoubleClick+=(s,e)=>StoreUi.Try(Edit);
            _source.SelectionChanged+=(s,e)=>StoreUi.Try(UpdateProductPreview);
            _barcode.TextChanged+=(s,e)=>Ready();
            _shift.SelectionChanged+=(s,e)=>Ready();_payment.SelectionChanged+=(s,e)=>{bool cash=IsCash();_cash.Visibility=cash?Visibility.Visible:Visibility.Collapsed;cashLabel.Visibility=_cash.Visibility;Ready();};_cash.TextChanged+=(s,e)=>Ready();
            _cash.Visibility=Visibility.Collapsed;cashLabel.Visibility=Visibility.Collapsed;UpdateProductPreview();Ready();
        }
        private static StackPanel Field(TextBlock label, FrameworkElement control)
        {
            var field=new StackPanel();label.Margin=new Thickness(0,0,0,6);field.Children.Add(label);field.Children.Add(control);return field;
        }
        private static Grid SpacedAction(FrameworkElement input,Button action)
        {
            var grid=new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(12)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            input.Height=42;input.MinWidth=0;input.Margin=new Thickness(0);input.HorizontalAlignment=HorizontalAlignment.Stretch;input.VerticalAlignment=VerticalAlignment.Center;
            action.Height=42;action.MinHeight=42;action.Margin=new Thickness(0);action.VerticalAlignment=VerticalAlignment.Center;
            grid.Children.Add(input);Grid.SetColumn(action,2);grid.Children.Add(action);
            return grid;
        }
        private Grid BuildCatalogEntry()
        {
            var grid=new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(134)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(130)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var picker=new LookupPicker(_source,"Найти товар",true){Height=42,MinHeight=42};
            var product=Field(StoreUi.Text("Товар из каталога",13,true),picker);
            _price.Margin=new Thickness(10,0,10,0);_price.VerticalAlignment=VerticalAlignment.Center;
            var priceFrame=new Border{Height=42,CornerRadius=new CornerRadius(8),Background=StoreUi.Paint("#EFF4FA"),Child=_price};
            var price=Field(_priceLabel,priceFrame);
            var qty=Field(_qtyLabel,_qty);
            price.VerticalAlignment=VerticalAlignment.Bottom;qty.VerticalAlignment=VerticalAlignment.Bottom;
            _qty.ToolTip="Сколько выбранного товара добавить в чек, в указанной единице измерения.";
            System.Windows.Automation.AutomationProperties.SetName(_qty,"Количество товара");
            _catalogAdd=StoreUi.Button("В чек",()=>AddProduct(_source.SelectedItem as PurchaseProductOption,StoreUi.Decimal(_qty.Text,"Количество",0.001m)),true);
            _catalogAdd.Height=42;_catalogAdd.MinHeight=42;_catalogAdd.MinWidth=90;_catalogAdd.Margin=new Thickness(0);_catalogAdd.VerticalAlignment=VerticalAlignment.Bottom;
            grid.Children.Add(product);grid.Children.Add(price);grid.Children.Add(qty);grid.Children.Add(_catalogAdd);
            // The compact layout puts the picker on its own row. Switching at a measured
            // width (not screen pixels) also works when Windows DPI scaling changes.
            bool? previousWide=null;
            Action layout=()=>{
                bool wide=grid.ActualWidth>=620;
                if(previousWide==wide)return;previousWide=wide;
                grid.ColumnDefinitions[1].Width=new GridLength(wide?134:0);
                grid.ColumnDefinitions[2].Width=wide?new GridLength(130):new GridLength(1,GridUnitType.Star);
                Grid.SetRow(product,0);Grid.SetColumn(product,0);Grid.SetColumnSpan(product,wide?1:4);
                product.Margin=wide?new Thickness(0,0,12,0):new Thickness(0,0,0,10);
                int detailsRow=wide?0:1;
                Grid.SetRow(price,detailsRow);Grid.SetColumn(price,wide?1:0);Grid.SetColumnSpan(price,wide?1:2);
                price.Margin=new Thickness(0,0,12,0);
                Grid.SetRow(qty,detailsRow);Grid.SetColumn(qty,2);qty.Margin=new Thickness(0,0,12,0);
                Grid.SetRow(_catalogAdd,detailsRow);Grid.SetColumn(_catalogAdd,3);
            };
            grid.SizeChanged+=(s,e)=>layout();layout();
            return grid;
        }
        private void UpdateProductPreview()
        {
            var product=_source.SelectedItem as PurchaseProductOption;
            string unit=product==null?"":product.UnitSymbol;
            _qtyLabel.Text=string.IsNullOrWhiteSpace(unit)?"Количество":"Количество, "+unit;
            _priceLabel.Text=string.IsNullOrWhiteSpace(unit)?"Цена за ед.":"Цена за "+unit;
            _qty.Text="1";_hasPrice=false;_price.Text="—";Ready();
            if(product==null)return;
            var price=Database.LoadQuickSalePrices(product.Id).FirstOrDefault();
            _hasPrice=price!=null;
            _price.Text=price==null?"Нет цены":price.UnitPrice.ToString("N2")+" ₽";
            Ready();
        }
        private bool IsCash(){var p=_payment.SelectedItem as LookupOption;return p!=null&&string.Equals(p.Caption.Trim(),"Наличные",StringComparison.CurrentCultureIgnoreCase);}
        private void GridCol(string name,string label,double weight,string format=null)
        {
            var b=new Binding(name);if(format!=null)b.StringFormat=format;_grid.Columns.Add(new DataGridTextColumn{Header=label,Binding=b,Width=new DataGridLength(weight,DataGridLengthUnitType.Star),MinWidth=80});
        }
        private void ReloadShifts()
        {
            _shift.ItemsSource=Database.LoadOpenCashShifts();_shift.SelectedIndex=_shift.Items.Count>0?0:-1;
            _notice.Text=_shift.Items.Count==0?"Нет вашей открытой смены. Откройте смену перед продажей.":"Смена сотрудника открыта. Система подбирает товар из торговых зон кассы.";Ready();
        }
        private void Scan()
        {
            string code=_barcode.Text.Trim();if(code.Length==0)throw new InvalidOperationException("Введите штрихкод или артикул.");
            var product=_products.FirstOrDefault(x=>string.Equals(x.Barcode,code,StringComparison.OrdinalIgnoreCase)||string.Equals(x.Sku,code,StringComparison.OrdinalIgnoreCase));
            if(product==null)throw new InvalidOperationException("Товар не найден. Проверьте код или воспользуйтесь поиском.");
            AddProduct(product,1);_barcode.Clear();_barcode.Focus();
        }
        private void AddProduct(PurchaseProductOption product,decimal qty)
        {
            var shift=_shift.SelectedItem as OpenCashShiftOption;if(shift==null)throw new InvalidOperationException("Сначала откройте кассовую смену.");
            if(product==null)throw new InvalidOperationException("Выберите товар.");
            var price=Database.LoadQuickSalePrices(product.Id).FirstOrDefault();if(price==null)throw new InvalidOperationException("У товара не задана действующая цена. Обратитесь к управляющему.");
            var old=_lines.FirstOrDefault(x=>x.ProductId==product.Id&&x.ProductPriceId==price.Id&&x.DiscountPercent==0);
            var line=new QuickSaleLine{ProductId=product.Id,ProductCaption=product.ProductName,UnitSymbol=product.UnitSymbol,ProductPriceId=price.Id,Quantity=qty+(old==null?0:old.Quantity),UnitPrice=price.UnitPrice};
            var candidate=_lines.ToList();if(old!=null)candidate[candidate.IndexOf(old)]=line;else candidate.Add(line);
            ApplyCandidate(candidate,Database.QuoteSale(shift.StorageLocationId,candidate));_qty.Text="1";_barcode.Focus();
        }
        private void Edit()
        {
            var item=_grid.SelectedItem as QuickSaleLine;if(item==null)return;var shift=(OpenCashShiftOption)_shift.SelectedItem;
            var form=new StoreForm("Изменить позицию",item.ProductCaption,500,370);var qty=form.Input(string.IsNullOrWhiteSpace(item.UnitSymbol)?"Количество":"Количество, "+item.UnitSymbol,item.Quantity.ToString("0.###"));var discount=form.Input("Скидка, %",item.DiscountPercent.ToString("0.##"));
            form.Run(()=>{decimal d=StoreUi.Decimal(discount.Text,"Скидка");if(d>=100)throw new InvalidOperationException("Скидка должна быть меньше 100%.");
                var next=new QuickSaleLine{ProductId=item.ProductId,ProductCaption=item.ProductCaption,UnitSymbol=item.UnitSymbol,ProductPriceId=item.ProductPriceId,UnitPrice=item.UnitPrice,Quantity=StoreUi.Decimal(qty.Text,"Количество",0.001m),DiscountPercent=d};var candidate=_lines.ToList();candidate[candidate.IndexOf(item)]=next;ApplyCandidate(candidate,Database.QuoteSale(shift.StorageLocationId,candidate));});
        }
        private void ApplyCandidate(List<QuickSaleLine> candidate,StoreSaleQuote quote)
        {
            _quote=quote;_lines.Clear();for(int i=0;i<candidate.Count;i++){candidate[i].QuotedTotal=quote.Totals[i];_lines.Add(candidate[i]);}Ready();
        }
        private void Requote()
        {
            if(_lines.Count==0){_quote=new StoreSaleQuote();Ready();return;}
            var shift=(OpenCashShiftOption)_shift.SelectedItem;try{var candidate=_lines.ToList();ApplyCandidate(candidate,Database.QuoteSale(shift.StorageLocationId,candidate));}catch{_quote=null;Ready();throw;}
        }
        private void Ready()
        {
            if(_finish==null)return;
            decimal total=_quote==null?0:_quote.Total;_total.Text=_quote==null?"—":total.ToString("N2")+" ₽";
            decimal paid=0;bool validCash=!IsCash();if(IsCash()){try{paid=StoreUi.Decimal(_cash.Text,"Получено");validCash=paid>=total;}catch{validCash=false;}}
            _change.Text=IsCash()?(validCash?"Сдача: "+(paid-total).ToString("N2")+" ₽":"Укажите полученную сумму"):"";
            _shift.IsEnabled=_lines.Count==0;_shifts.IsEnabled=_lines.Count==0;
            bool canAdd=!_busy&&_shift.SelectedItem!=null;
            if(_scanAdd!=null)_scanAdd.IsEnabled=canAdd&&!string.IsNullOrWhiteSpace(_barcode.Text);
            _qty.IsEnabled=canAdd&&_source.SelectedItem!=null&&_hasPrice;
            if(_catalogAdd!=null)_catalogAdd.IsEnabled=_qty.IsEnabled;
            _finish.IsEnabled=!_busy&&_shift.SelectedItem!=null&&_payment.SelectedItem!=null&&_lines.Count>0&&_quote!=null&&total>0&&validCash;
        }
        private void Complete()
        {
            var shift=(OpenCashShiftOption)_shift.SelectedItem;if(shift==null||_quote==null)return;
            var candidate=_lines.ToList();var updated=Database.QuoteSale(shift.StorageLocationId,candidate);
            if(updated.Total!=_quote.Total){ApplyCandidate(candidate,updated);MessageBox.Show("Остатки изменились. Проверьте новую итоговую сумму.","Сумма обновлена");return;}
            if(!StoreUi.Confirm("Подтвердить полученную оплату "+updated.Total.ToString("N2")+" ₽?"))return;
            _busy=true;Ready();try{var result=Database.CreateAndPostQuickSale(shift.Id,StoreForm.Id(_payment,"способ оплаты"),updated.Allocated,updated.Total);
                MessageBox.Show("Учётный чек "+result.SaleNumber+" проведён.\nСумма: "+result.Total.ToString("N2")+" ₽","Продажа завершена");DialogResult=true;
            }finally{_busy=false;Ready();}
        }
    }
}
