using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    internal static partial class StorePages
    {
        public static Page Cash()
        {
            StoreSession.DemandCash();
            return StoreUi.Tabs("Касса","Продажи, смены, история чеков и возвраты покупателей.",
                StoreUi.Tab("Продажи",()=>Sales()),StoreUi.Tab("Кассовые смены",()=>Shifts()),StoreUi.Tab("Возвраты",()=>Returns(true)));
        }
        public static Page Procurement()
        {
            StoreSession.DemandStock();
            return StoreUi.Tabs("Закупки","Поступления, заказы и работа с поставщиками.",
                StoreUi.Tab("Поступления",()=>Receipts()),StoreUi.Tab("Заказы",()=>Orders()),StoreUi.Tab("Поставщики",Suppliers),StoreUi.Tab("Возвраты поставщикам",()=>Returns(false)));
        }
        public static Page Warehouse()
        {
            StoreSession.DemandStock();
            return StoreUi.Tabs("Склад","Остатки, партии и складские операции.",
                StoreUi.Tab("Остатки",()=>StockOverview()),StoreUi.Tab("Партии",()=>Lots()),StoreUi.Tab("Пополнение",()=>LowStock()),StoreUi.Tab("Сроки годности",()=>Expiry()),StoreUi.Tab("Перемещения",()=>Transfers()),StoreUi.Tab("Списания",()=>Writeoffs()),StoreUi.Tab("Инвентаризация",()=>Stocktakes()));
        }
        private static StoreList Sales()
        {
            string sql=@"SELECT v.id_sale AS [Key],v.sale_number AS Number,v.sold_at AS Date,v.cashier AS Employee,v.register_code AS Register,v.sale_total AS Amount,"+Database.Status+@" AS State,v.status AS Code
FROM dbo.View_Sales v "+(StoreSession.IsManager?"":" WHERE EXISTS(SELECT 1 FROM dbo.Sales s JOIN dbo.Cash_Shifts cs ON cs.id_cash_shift=s.id_cash_shift WHERE s.id_sale=v.id_sale AND cs.id_cashier_employee=@employee)")+" ORDER BY v.sold_at DESC;";
            var l=new StoreList(()=>StoreSession.IsManager?R(sql):R(sql,P("@employee",StoreSession.EmployeeId)),C("Number","Чек",1.65),C("Date","Дата и время",1.4,"dd.MM.yyyy HH:mm"),C("Register","Касса",1),C("Employee","Кассир",1.5),C("Amount","Сумма, ₽",1,"N2"),C("State","Статус",1)).Filter("State");
            l.Action("+ Новая продажа",()=>{Show(new QuickSaleWindow());l.Reload();},true);
            l.OpenRow=r=>ShowSale(K(r),S(r,"Number"),S(r,"Code"));
            l.RowAction("Открыть чек",l.OpenRow);
            l.RowAction("Оформить возврат",r=>{Show(new StoreReturnWindow(true,K(r),S(r,"Number")));l.Reload();},r=>S(r,"Code")=="Paid");
            return l;
        }
        private static void ShowSale(int id,string number,string code)
        {
            Show(new StoreDetailWindow("Чек "+number,DbNameMap.GetValueCaption("status",code),
                StoreUi.Tab("Состав чека",()=>new StoreList(()=>R(@"SELECT product_name AS Product,sku AS Article,quantity AS Qty,unit_sale_price AS Price,discount_percent AS Discount,line_total AS Amount FROM dbo.View_SalesDetails WHERE id_sale=@id;",P("@id",id)),C("Product","Товар",2.5),C("Article","Артикул"),C("Qty","Количество",1,"0.###"),C("Price","Цена, ₽",1,"N2"),C("Discount","Скидка, %",0.9,"0.##"),C("Amount","Сумма, ₽",1,"N2"))),
                StoreUi.Tab("Оплата",()=>new StoreList(()=>R(@"SELECT pt.type_name AS Method,p.amount AS Amount,p.paid_at AS Date FROM dbo.Sale_Payments p JOIN dbo.Payment_Types pt ON pt.id_payment_type=p.id_payment_type WHERE p.id_sale=@id;",P("@id",id)),C("Method","Способ оплаты",2),C("Amount","Оплачено, ₽",1,"N2"),C("Date","Дата",1.5,"dd.MM.yyyy HH:mm")))));
        }
        private static StoreList Shifts()
        {
            string sql=@"SELECT cs.id_cash_shift AS [Key],cr.register_code AS Register,CONCAT(e.last_name,N' ',e.first_name) AS Cashier,cs.opened_at AS Opened,cs.closed_at AS Closed,cs.opening_cash AS Opening,cs.closing_cash AS Closing,
CASE WHEN cs.closed_at IS NULL THEN N'Открыта' ELSE N'Закрыта' END AS State FROM dbo.Cash_Shifts cs JOIN dbo.Cash_Registers cr ON cr.id_cash_register=cs.id_cash_register JOIN dbo.Employees e ON e.id_employee=cs.id_cashier_employee "+(StoreSession.IsManager?"":" WHERE cs.id_cashier_employee=@employee")+" ORDER BY cs.opened_at DESC;";
            var l=new StoreList(()=>StoreSession.IsManager?R(sql):R(sql,P("@employee",StoreSession.EmployeeId)),C("Register","Касса"),C("Cashier","Кассир",1.5),C("Opened","Открыта",1.2,"dd.MM.yyyy HH:mm"),C("Closed","Закрыта",1.2,"dd.MM.yyyy HH:mm"),C("Opening","На начало, ₽",1,"N2"),C("Closing","На конец, ₽",1,"N2"),C("State","Статус")).Filter("State");
            l.Action("Управление сменой",()=>{Show(new QuickCashShiftWindow());l.Reload();},true);return l;
        }
        private static StoreList Receipts(int? supplier=null)
        {
            string sql=@"SELECT v.id_goods_receipt AS [Key],v.receipt_number AS Number,v.received_at AS Date,v.supplier_name AS Supplier,v.supplier_document_number AS Invoice,v.line_count AS Lines,v.receipt_amount AS Amount,"+Database.Status+@" AS State,v.status AS Code FROM dbo.View_GoodsReceipts v"+(supplier.HasValue?" WHERE EXISTS(SELECT 1 FROM dbo.Goods_Receipts g JOIN dbo.Purchase_Orders p ON p.id_purchase_order=g.id_purchase_order WHERE g.id_goods_receipt=v.id_goods_receipt AND p.id_supplier=@supplier)":"")+" ORDER BY v.received_at DESC;";
            var l=new StoreList(()=>supplier.HasValue?R(sql,P("@supplier",supplier.Value)):R(sql),C("Number","Поступление",1.5),C("Date","Дата",1.1,"dd.MM.yyyy HH:mm"),C("Supplier","Поставщик",2),C("Invoice","Накладная",1.2),C("Lines","Позиций",0.7),C("Amount","Сумма, ₽",1,"N2"),C("State","Статус")).Filter("State");
            l.Action("+ Принять поставку",()=>{Show(new PurchaseReceiptWindow(supplier));l.Reload();},true);
            l.OpenRow=r=>ShowReceipt(K(r),S(r,"Number"),S(r,"Supplier"));
            l.RowAction("Открыть поступление",l.OpenRow);
            l.RowAction("Вернуть поставщику",r=>{Show(new StoreReturnWindow(false,K(r),S(r,"Number")));l.Reload();},r=>S(r,"Code")=="Posted");
            if(StoreSession.IsManager)l.RowAction("Провести черновик",r=>{if(StoreUi.Confirm("Провести ранее созданное поступление?")){Database.ExecuteAction("post_receipt",K(r),StoreSession.EmployeeId);l.Reload();}},r=>S(r,"Code")=="Draft");
            return l;
        }
        private static void ShowReceipt(int id,string number,string supplier)
        {
            Show(new StoreDetailWindow("Поступление "+number,supplier,StoreUi.Tab("Товары",()=>new StoreList(()=>R(@"SELECT p.product_name AS Product,b.batch_code AS Batch,b.expiry_date AS Expiry,l.location_name AS Location,ri.quantity_received AS Qty,u.unit_symbol AS Unit,ri.purchase_unit_price AS Price,ri.quantity_received*ri.purchase_unit_price AS Amount FROM dbo.Goods_Receipt_Items ri JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.Storage_Locations l ON l.id_storage_location=ri.id_storage_location WHERE ri.id_goods_receipt=@id ORDER BY ri.line_number;",P("@id",id)),C("Product","Товар",2.2),C("Batch","Партия"),C("Expiry","Годен до",1,"dd.MM.yyyy"),C("Location","Место хранения",1.7),C("Qty","Количество",0.9,"0.###"),C("Unit","Ед.",0.5),C("Price","Цена, ₽",1,"N2"),C("Amount","Сумма, ₽",1,"N2")))));
        }
        private static StoreList Orders()
        {
            var l=new StoreList(()=>R("SELECT id_purchase_order AS [Key],order_number AS Number,ordered_at AS Date,supplier_name AS Supplier,expected_delivery_at AS Expected,line_count AS Lines,order_amount AS Amount,"+Database.Status+" AS State,status AS Code FROM dbo.View_PurchaseOrders ORDER BY ordered_at DESC;"),C("Number","Заказ",1.5),C("Date","Дата",1,"dd.MM.yyyy"),C("Supplier","Поставщик",2),C("Expected","Ожидается",1,"dd.MM.yyyy"),C("Lines","Позиций",0.7),C("Amount","Сумма, ₽",1,"N2"),C("State","Статус",1.2)).Filter("State");
            l.OpenRow=r=>Show(new StoreDetailWindow("Заказ "+S(r,"Number"),S(r,"Supplier"),StoreUi.Tab("Состав заказа",()=>new StoreList(()=>R(@"SELECT p.product_name AS Product,u.unit_symbol AS Unit,oi.quantity_ordered AS Qty,COALESCE(a.Qty,0) AS Received,oi.agreed_purchase_price AS Price FROM dbo.Purchase_Order_Items oi JOIN dbo.Products p ON p.id_product=oi.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit OUTER APPLY(SELECT SUM(ri.quantity_received) AS Qty FROM dbo.Goods_Receipt_Items ri JOIN dbo.Goods_Receipts gr ON gr.id_goods_receipt=ri.id_goods_receipt WHERE ri.id_purchase_order_item=oi.id_purchase_order_item AND gr.status=N'Posted') a WHERE oi.id_purchase_order=@id ORDER BY oi.line_number;",P("@id",K(r))),C("Product","Товар",2),C("Qty","Заказано",1,"0.###"),C("Received","Получено",1,"0.###"),C("Unit","Ед.",0.6),C("Price","Цена, ₽",1,"N2")))));
            l.RowAction("Открыть заказ",l.OpenRow);
            l.Action("+ Новый заказ",()=>{Show(new StoreOrderWindow());l.Reload();},true);
            l.RowAction("Утвердить",r=>{if(StoreUi.Confirm("Утвердить заказ "+S(r,"Number")+"?")){Database.ExecuteAction("approve_order",K(r),StoreSession.EmployeeId);l.Reload();}},r=>S(r,"Code")=="Draft");
            l.RowAction("Принять по заказу",r=>{Show(new StoreOrderedReceiptWindow(K(r),S(r,"Number")));l.Reload();},r=>S(r,"Code")=="Approved"||S(r,"Code")=="PartiallyReceived");
            return l;
        }
        private static StoreList StockOverview()
        {
            var l=new StoreList(()=>R(@"SELECT p.id_product AS [Key],p.product_name AS Product,p.sku AS Article,c.category_name AS Category,u.unit_symbol AS Unit,COALESCE(x.qty,0) AS Total,COALESCE(y.qty,0) AS Available,CASE WHEN COALESCE(x.qty,0)=0 THEN N'Нет в наличии' WHEN EXISTS(SELECT 1 FROM dbo.View_LowStock v WHERE v.id_product=p.id_product) THEN N'Требует пополнения' ELSE N'В наличии' END AS State
FROM dbo.Products p JOIN dbo.Product_Categories c ON c.id_product_category=p.id_product_category JOIN dbo.Units u ON u.id_unit=p.id_unit OUTER APPLY(SELECT SUM(quantity_on_hand) AS qty FROM dbo.View_StockBalance WHERE id_product=p.id_product) x OUTER APPLY(SELECT SUM(quantity_on_hand) AS qty FROM dbo.View_AvailableStock WHERE id_product=p.id_product) y WHERE p.is_active=1 ORDER BY p.product_name;"),C("Product","Товар",2.5),C("Category","Категория",1.2),C("Article","Артикул"),C("Total","Всего",0.9,"0.###"),C("Available","В продаже",1,"0.###"),C("Unit","Ед.",0.55),C("State","Состояние",1.3)).Filter("State");
            l.OpenRow=r=>ProductCard(K(r));l.RowAction("Открыть товар",l.OpenRow);
            l.Action("Переместить товар",()=>{Show(new QuickTransferWindow());l.Reload();},true);
            l.Action("Списать товар",()=>{Show(new QuickWriteoffWindow());l.Reload();});return l;
        }
        private static StoreList LowStock()
        {
            var l=new StoreList(()=>R(@"SELECT id_product AS [Key],product_name AS Product,location_name AS Location,quantity_on_hand AS Qty,minimum_quantity AS Minimum,quantity_to_replenish AS Need,unit_symbol AS Unit FROM dbo.View_LowStock ORDER BY product_name,location_name;"),C("Product","Товар",2),C("Location","Место хранения",1.6),C("Qty","Остаток",1,"0.###"),C("Minimum","Минимум",1,"0.###"),C("Need","Пополнить",1,"0.###"),C("Unit","Ед.",0.6)).Filter("Location");
            l.RowAction("Открыть товар",r=>ProductCard(K(r)));l.Action("Принять поставку",()=>{Show(new PurchaseReceiptWindow());l.Reload();},true);return l;
        }
        private static StoreList Expiry()
        {
            var l=new StoreList(()=>R(Database.LotsSql+" AND b.expiry_date IS NOT NULL AND b.expiry_date<=DATEADD(day,7,CONVERT(date,GETDATE())) ORDER BY b.expiry_date,p.product_name;"),C("Product","Товар",2),C("Batch","Партия"),C("Location","Место хранения",1.5),C("Qty","Остаток",0.8,"0.###"),C("Unit","Ед.",0.5),C("Expiry","Годен до",1,"dd.MM.yyyy"),C("State","Состояние",1)).Filter("State");
            l.Action("Оформить списание",()=>{Show(new QuickWriteoffWindow());l.Reload();},true);return l;
        }
        private static StoreList Transfers()
        {
            var l=new StoreList(()=>R("SELECT id_inventory_transfer AS [Key],transfer_number AS Number,transferred_at AS Date,line_count AS Lines,"+Database.Status+" AS State,status AS Code FROM dbo.View_InventoryTransfers ORDER BY transferred_at DESC;"),C("Number","Перемещение",2),C("Date","Дата",1.5,"dd.MM.yyyy HH:mm"),C("Lines","Позиций",1),C("State","Статус",1.2)).Filter("State");
            l.Action("+ Переместить товар",()=>{Show(new QuickTransferWindow());l.Reload();},true);
            l.OpenRow=r=>Show(new StoreDetailWindow("Перемещение "+S(r,"Number"),S(r,"State"),StoreUi.Tab("Состав",()=>new StoreList(()=>R(@"SELECT p.product_name AS Product,b.batch_code AS Batch,a.location_name AS Source,z.location_name AS Target,i.quantity AS Qty,u.unit_symbol AS Unit FROM dbo.Inventory_Transfer_Items i JOIN dbo.Goods_Receipt_Items ri ON ri.id_goods_receipt_item=i.id_goods_receipt_item JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.Storage_Locations a ON a.id_storage_location=i.from_storage_location_id JOIN dbo.Storage_Locations z ON z.id_storage_location=i.to_storage_location_id WHERE i.id_inventory_transfer=@id;",P("@id",K(r))),C("Product","Товар",2),C("Batch","Партия"),C("Source","Откуда",1.5),C("Target","Куда",1.5),C("Qty","Количество",1,"0.###"),C("Unit","Ед.",0.6)))));
            l.RowAction("Открыть документ",l.OpenRow);
            l.RowAction("Принять",r=>{if(StoreUi.Confirm("Подтвердить получение перемещения?")){Database.ExecuteAction("receive_transfer",K(r),StoreSession.EmployeeId);l.Reload();}},r=>S(r,"Code")=="Sent");return l;
        }
        private static StoreList Writeoffs()
        {
            var l=new StoreList(()=>R("SELECT id_writeoff AS [Key],writeoff_number AS Number,written_off_at AS Date,reason_name AS Reason,line_count AS Lines,"+Database.Status+" AS State,status AS Code FROM dbo.View_Writeoffs ORDER BY written_off_at DESC;"),C("Number","Списание",1.6),C("Date","Дата",1.4,"dd.MM.yyyy HH:mm"),C("Reason","Причина",1.5),C("Lines","Позиций",0.8),C("State","Статус",1)).Filter("State");
            l.Action("+ Списать товар",()=>{Show(new QuickWriteoffWindow());l.Reload();},true);
            l.OpenRow=r=>Show(new StoreDetailWindow("Списание "+S(r,"Number"),S(r,"Reason"),StoreUi.Tab("Состав",()=>new StoreList(()=>R(@"SELECT p.product_name AS Product,b.batch_code AS Batch,l.location_name AS Location,i.quantity AS Qty,u.unit_symbol AS Unit FROM dbo.Inventory_Writeoff_Items i JOIN dbo.Goods_Receipt_Items ri ON ri.id_goods_receipt_item=i.id_goods_receipt_item JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.Storage_Locations l ON l.id_storage_location=i.id_storage_location WHERE i.id_writeoff=@id;",P("@id",K(r))),C("Product","Товар",2),C("Batch","Партия"),C("Location","Место хранения",1.5),C("Qty","Количество",1,"0.###"),C("Unit","Ед.",0.6)))));
            l.RowAction("Открыть документ",l.OpenRow);
            if(StoreSession.IsManager)l.RowAction("Провести списание",r=>{if(StoreUi.Confirm("Подтвердить списание?")){Database.ExecuteAction("post_writeoff",K(r),StoreSession.EmployeeId);l.Reload();}},r=>S(r,"Code")=="Draft");
            return l;
        }
        private static StoreList Stocktakes()
        {
            var l=new StoreList(()=>R("SELECT id_stocktake AS [Key],stocktake_number AS Number,location_name AS Location,started_at AS Started,completed_at AS Closed,line_count AS Lines,uncounted_lines AS Uncounted,"+Database.Status+" AS State,status AS Code FROM dbo.View_Stocktakes ORDER BY id_stocktake DESC;"),C("Number","Инвентаризация",1.5),C("Location","Место хранения",1.8),C("Started","Начата",1.2,"dd.MM.yyyy HH:mm"),C("Closed","Завершена",1.2,"dd.MM.yyyy HH:mm"),C("Lines","Позиций",0.7),C("Uncounted","Не пересчитано",1),C("State","Статус",1)).Filter("State");
            l.Action("+ Начать пересчёт",()=>{StartStocktake();l.Reload();},true);
            l.OpenRow=r=>{Show(new StoreStocktakeWindow(K(r),S(r,"Number"),S(r,"Code")));l.Reload();};
            l.RowAction("Открыть инвентаризацию",l.OpenRow);
            return l;
        }
        private static void StartStocktake()
        {
            var f=new StoreForm("Новая инвентаризация","Остановите перемещение и продажу товаров из выбранной зоны на время пересчёта.",530,330);
            var location=f.Choice("Место хранения",Database.LoadQuickOperationLocations(true));
            int id=0;if(f.Run(()=>id=Database.StoreStartStocktake(StoreForm.Id(location,"место хранения")),"Начать пересчёт"))Show(new StoreStocktakeWindow(id,"Новая инвентаризация","Counting"));
        }
        private static StoreList Returns(bool customer)
        {
            string sql=@"SELECT id_return AS [Key],return_number AS Number,returned_at AS Date,reason_name AS Reason,line_count AS Lines,"+Database.Status+" AS State,status AS Code FROM dbo.View_Returns WHERE return_type=@type ORDER BY returned_at DESC;";
            if(customer&&!StoreSession.IsManager)sql=sql.Replace(" ORDER BY"," AND EXISTS(SELECT 1 FROM dbo.Sales_Returns sr JOIN dbo.Sales s ON s.id_sale=sr.id_sale JOIN dbo.Cash_Shifts cs ON cs.id_cash_shift=s.id_cash_shift WHERE sr.id_sales_return=id_return AND cs.id_cashier_employee=@employee) ORDER BY");
            var l=new StoreList(()=>R(sql,P("@type",customer?"Возврат покупателя":"Возврат поставщику"),P("@employee",StoreSession.EmployeeId)),C("Number","Возврат",2),C("Date","Дата",1.5,"dd.MM.yyyy HH:mm"),C("Reason","Причина",2),C("Lines","Позиций",0.8),C("State","Статус",1)).Filter("State");
            l.Action("+ Оформить возврат",()=>{SelectReturnSource(customer);l.Reload();},true);
            l.OpenRow=r=>Show(new StoreDetailWindow("Возврат "+S(r,"Number"),S(r,"Reason"),StoreUi.Tab("Товары",()=>new StoreList(()=>Database.StoreReturnDetail(customer,K(r)),C("Product","Товар",2),C("Batch","Партия"),C("Location","Место хранения",1.4),C("Qty","Количество",1,"0.###"),C("Unit","Ед.",0.5)))));
            l.RowAction("Открыть возврат",l.OpenRow);return l;
        }
        private static void SelectReturnSource(bool customer)
        {
            var source=Database.StoreReturnSources(customer);
            var f=new StoreForm(customer?"Возврат по чеку":"Возврат по поступлению","Выберите исходный документ.",640,410);
            var combo=f.Choice("Документ",source);int id=0;string caption="";
            if(f.Run(()=>{id=StoreForm.Id(combo,"документ");caption=((LookupOption)combo.SelectedItem).Caption;},"Продолжить"))Show(new StoreReturnWindow(customer,id,caption));
        }
    }
}
