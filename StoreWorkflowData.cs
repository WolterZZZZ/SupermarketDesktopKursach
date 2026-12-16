using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace SupermarketDesktop
{
    internal sealed class StoreOrderLine
    {
        public int ProductId{get;set;} public string Product{get;set;} public decimal Quantity{get;set;} public decimal Price{get;set;} public decimal Amount{get{return Quantity*Price;}}
    }
    internal sealed class StoreArrivalLine
    {
        public int OrderLineId{get;set;} public int ProductId{get;set;} public string Product{get;set;} public int LocationId{get;set;} public string Location{get;set;}
        public decimal Quantity{get;set;} public decimal Price{get;set;} public string Batch{get;set;} public DateTime? Made{get;set;} public DateTime? Expiry{get;set;}
    }
    internal sealed class StoreReturnLine
    {
        public int SourceId{get;set;} public int LocationId{get;set;} public string Product{get;set;} public string Location{get;set;} public string Batch{get;set;} public decimal Quantity{get;set;} public decimal UnitPrice{get;set;} public decimal Amount{get{return Math.Round(Quantity*UnitPrice,2,MidpointRounding.AwayFromZero);}}
    }

    public static partial class Database
    {
        private static object StoreScalar(SqlConnection c,SqlTransaction t,string sql,params SqlParameter[] args)
        {
            using(var cmd=c.CreateCommand()){cmd.Transaction=t;cmd.CommandText=sql;cmd.Parameters.AddRange(args);return cmd.ExecuteScalar();}
        }
        internal static int StoreStartStocktake(int location)
        {
            StoreSession.DemandStock();
            return StoreTransaction((c,t)=>{
                if(Convert.ToInt32(StoreScalar(c,t,@"SELECT COUNT(*) FROM dbo.Storage_Locations l JOIN dbo.Location_Types lt ON lt.id_location_type=l.id_location_type WHERE l.id_storage_location=@l AND l.is_active=1 AND lt.can_store_stock=1 AND lt.type_code<>'IN_TRANSIT';",P("@l",location)))!=1)throw new InvalidOperationException("Место хранения недоступно.");
                if(Convert.ToInt32(StoreScalar(c,t,"SELECT COUNT(*) FROM dbo.Stocktakes WITH(UPDLOCK,HOLDLOCK) WHERE id_storage_location=@l AND status IN(N'Draft',N'Counting');",P("@l",location)))>0)throw new InvalidOperationException("В этой зоне уже есть незавершённая инвентаризация.");
                if(Convert.ToInt32(StoreScalar(c,t,"SELECT COUNT(*) FROM dbo.View_StockBalance WHERE id_storage_location=@l AND quantity_on_hand>0;",P("@l",location)))==0)throw new InvalidOperationException("В выбранной зоне нет товаров для пересчёта.");
                int id=StoreInsert(c,t,"Stocktakes","id_stocktake",new[]{"stocktake_number","id_storage_location","created_by_employee_id"},new object[]{StoreNumber("INV"),location,StoreSession.EmployeeId});
                StoreProc(c,t,"usp_StartStocktake",P("@StocktakeId",id));return id;
            });
        }
        internal static DataTable StoreCountRows(int id)
        {
            return StoreRead(@"SELECT si.id_stocktake_item AS [Key],p.product_name AS Product,b.batch_code AS Batch,b.expiry_date AS Expiry,u.unit_symbol AS Unit,si.system_quantity AS Expected,si.counted_quantity AS Counted,si.counted_quantity-si.system_quantity AS Difference FROM dbo.Stocktake_Items si JOIN dbo.Goods_Receipt_Items ri ON ri.id_goods_receipt_item=si.id_goods_receipt_item JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit WHERE si.id_stocktake=@id ORDER BY p.product_name,b.batch_code;",P("@id",id));
        }
        internal static string StoreCountStatus(int id){return Convert.ToString(StoreRead("SELECT status FROM dbo.Stocktakes WHERE id_stocktake=@id;",P("@id",id)).Rows[0]["status"]);}
        internal static void StoreCountSave(int id,int item,decimal qty)
        {
            StoreSession.DemandStock();if(qty<0)throw new InvalidOperationException("Количество не может быть отрицательным.");
            StoreTransaction((c,t)=>{
                if(StoreExec(c,t,@"UPDATE i SET counted_quantity=@qty,counted_at=SYSDATETIME() FROM dbo.Stocktake_Items i JOIN dbo.Stocktakes s ON s.id_stocktake=i.id_stocktake WHERE s.id_stocktake=@id AND i.id_stocktake_item=@item AND s.status=N'Counting';",P("@qty",qty),P("@id",id),P("@item",item))!=1)throw new InvalidOperationException("Инвентаризация уже завершена или строка недоступна.");return 0;
            });
        }
        internal static void StoreCountPost(int id)
        {
            StoreSession.DemandStock();StoreTransaction((c,t)=>{
                if(Convert.ToInt32(StoreScalar(c,t,@"SELECT COUNT(*) FROM dbo.Stocktakes st JOIN dbo.Stock_Movements sm ON sm.id_storage_location=st.id_storage_location AND sm.movement_at>=st.started_at WHERE st.id_stocktake=@id;",P("@id",id)))>0)throw new InvalidOperationException("После начала пересчёта в зоне были движения товара. Отмените этот пересчёт и начните новый после остановки операций.");
                StoreProc(c,t,"usp_PostStocktake",P("@StocktakeId",id),P("@EmployeeId",StoreSession.EmployeeId));return 0;
            });
        }
        internal static void StoreCountCancel(int id)
        {
            StoreSession.DemandStock();
            StoreTransaction((c,t)=>StoreExec(c,t,"UPDATE dbo.Stocktakes SET status=N'Cancelled' WHERE id_stocktake=@id AND status IN(N'Draft',N'Counting');",P("@id",id)));
        }
        internal static List<LookupOption> StoreReturnSources(bool customer)
        {
            var data=customer?StoreRead(@"SELECT v.id_sale AS Id,CONCAT(v.sale_number,N' · ',CONVERT(nvarchar(16),v.sold_at,120),N' · ',v.sale_total,N' ₽') AS Caption FROM dbo.View_Sales v JOIN dbo.Sales s ON s.id_sale=v.id_sale JOIN dbo.Cash_Shifts cs ON cs.id_cash_shift=s.id_cash_shift WHERE v.status=N'Paid' AND (@manager=1 OR cs.id_cashier_employee=@employee) ORDER BY v.sold_at DESC;",P("@manager",StoreSession.IsManager),P("@employee",StoreSession.EmployeeId)):
                StoreRead(@"SELECT id_goods_receipt AS Id,CONCAT(receipt_number,N' · ',supplier_name,N' · ',CONVERT(nvarchar(10),received_at,104)) AS Caption FROM dbo.View_GoodsReceipts WHERE status=N'Posted' ORDER BY received_at DESC;");
            return data.AsEnumerable().Select(r=>new LookupOption{Value=Convert.ToString(r["Id"]),Caption=Convert.ToString(r["Caption"])}).ToList();
        }
        internal static List<LookupOption> StoreReturnReasons(bool customer)
        {
            return StoreRead("SELECT id_return_reason AS Id,reason_name AS Caption FROM dbo.Return_Reasons WHERE return_scope=@scope ORDER BY reason_name;",P("@scope",customer?"CUSTOMER":"SUPPLIER"))
                .AsEnumerable().Select(r=>new LookupOption{Value=Convert.ToString(r["Id"]),Caption=Convert.ToString(r["Caption"])}).ToList();
        }
        internal static DataTable StoreReturnCandidates(bool customer,int doc)
        {
            if(customer)
                return StoreRead(@"SELECT si.id_sale_item AS [Key],p.product_name AS Product,b.batch_code AS Batch,b.expiry_date AS Expiry,u.unit_symbol AS Unit,si.quantity-COALESCE(a.Qty,0) AS Available,si.id_storage_location AS LocationKey,l.location_name AS Location,pp.unit_sale_price*(1-si.discount_percent/100.0) AS Price,p.id_storage_condition AS ConditionKey
FROM dbo.Sales_Items si JOIN dbo.Sales s ON s.id_sale=si.id_sale JOIN dbo.Cash_Shifts cs ON cs.id_cash_shift=s.id_cash_shift JOIN dbo.Goods_Receipt_Items ri ON ri.id_goods_receipt_item=si.id_goods_receipt_item JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.Product_Prices pp ON pp.id_product_price=si.id_product_price JOIN dbo.Storage_Locations l ON l.id_storage_location=si.id_storage_location OUTER APPLY(SELECT SUM(i.quantity) AS Qty FROM dbo.Sales_Return_Items i JOIN dbo.Sales_Returns h ON h.id_sales_return=i.id_sales_return WHERE i.id_sale_item=si.id_sale_item AND h.status IN(N'Draft',N'Posted')) a
WHERE s.id_sale=@id AND s.status=N'Paid' AND (@manager=1 OR cs.id_cashier_employee=@employee) AND si.quantity>COALESCE(a.Qty,0) ORDER BY p.product_name;",P("@id",doc),P("@manager",StoreSession.IsManager),P("@employee",StoreSession.EmployeeId));
            return StoreRead(@"SELECT ri.id_goods_receipt_item AS [Key],p.product_name AS Product,b.batch_code AS Batch,b.expiry_date AS Expiry,u.unit_symbol AS Unit,sb.quantity_on_hand AS Available,sb.id_storage_location AS LocationKey,l.location_name AS Location,ri.purchase_unit_price AS Price,p.id_storage_condition AS ConditionKey FROM dbo.Goods_Receipt_Items ri JOIN dbo.Goods_Receipts g ON g.id_goods_receipt=ri.id_goods_receipt JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.View_StockBalance sb ON sb.id_lot_receipt_item=ri.id_goods_receipt_item JOIN dbo.Storage_Locations l ON l.id_storage_location=sb.id_storage_location JOIN dbo.Location_Types lt ON lt.id_location_type=l.id_location_type WHERE g.id_goods_receipt=@id AND g.status=N'Posted' AND sb.quantity_on_hand>0 AND l.is_active=1 AND lt.type_code<>'IN_TRANSIT' ORDER BY p.product_name,l.location_name;",P("@id",doc));
        }
        internal static List<LookupOption> StoreReturnLocations(int reason,DataRow item)
        {
            var result=StoreRead(@"SELECT l.id_storage_location AS Id,l.location_name AS Caption FROM dbo.Storage_Locations l JOIN dbo.Location_Types lt ON lt.id_location_type=l.id_location_type CROSS JOIN dbo.Return_Reasons r WHERE r.id_return_reason=@reason AND r.return_scope='CUSTOMER' AND l.is_active=1 AND lt.can_store_stock=1 AND ((r.is_restockable=1 AND lt.can_sell_from=1 AND lt.is_quarantine=0 AND (@expiry IS NULL OR @expiry>=CONVERT(date,GETDATE())) AND (@condition IS NULL OR l.id_storage_condition=@condition)) OR (r.is_restockable=0 AND lt.is_quarantine=1)) ORDER BY CASE WHEN l.id_storage_location=@original THEN 0 ELSE 1 END,l.location_name;",P("@reason",reason),P("@expiry",item["Expiry"]),P("@condition",item["ConditionKey"]),P("@original",item["LocationKey"]));
            return result.AsEnumerable().Select(r=>new LookupOption{Value=Convert.ToString(r["Id"]),Caption=Convert.ToString(r["Caption"])}).ToList();
        }
        internal static string StorePostReturn(bool customer,int source,int reason,IList<StoreReturnLine> lines)
        {
            if(customer)StoreSession.DemandCash();else StoreSession.DemandStock();
            if(lines==null||lines.Count==0||lines.Any(l=>l.Quantity<=0))throw new InvalidOperationException("Добавьте товары для возврата.");
            string number=StoreNumber(customer?"RET":"SUP-RET");
            return StoreTransaction((c,t)=>{
                if(customer && Convert.ToInt32(StoreScalar(c,t,@"SELECT COUNT(*) FROM dbo.Sales s JOIN dbo.Cash_Shifts cs ON cs.id_cash_shift=s.id_cash_shift WHERE s.id_sale=@source AND s.status=N'Paid' AND (@manager=1 OR cs.id_cashier_employee=@employee);",P("@source",source),P("@manager",StoreSession.IsManager),P("@employee",StoreSession.EmployeeId)))!=1)throw new InvalidOperationException("Чек недоступен.");
                int id=customer?StoreInsert(c,t,"Sales_Returns","id_sales_return",new[]{"return_number","id_sale","id_return_reason","received_by_employee_id"},new object[]{number,source,reason,StoreSession.EmployeeId}):
                    StoreInsert(c,t,"Supplier_Returns","id_supplier_return",new[]{"return_number","id_goods_receipt","id_return_reason","created_by_employee_id"},new object[]{number,source,reason,StoreSession.EmployeeId});
                foreach(var line in lines)
                {
                    if(customer)
                    {
                        if(Convert.ToInt32(StoreScalar(c,t,@"SELECT COUNT(*) FROM dbo.Sales_Items si JOIN dbo.Goods_Receipt_Items ri ON ri.id_goods_receipt_item=si.id_goods_receipt_item JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Storage_Locations l ON l.id_storage_location=@location JOIN dbo.Location_Types lt ON lt.id_location_type=l.id_location_type JOIN dbo.Return_Reasons r ON r.id_return_reason=@reason WHERE si.id_sale_item=@item AND si.id_sale=@source AND l.is_active=1 AND lt.can_store_stock=1 AND ((r.is_restockable=1 AND lt.can_sell_from=1 AND lt.is_quarantine=0 AND (b.expiry_date IS NULL OR b.expiry_date>=CONVERT(date,GETDATE())) AND (p.id_storage_condition IS NULL OR p.id_storage_condition=l.id_storage_condition)) OR (r.is_restockable=0 AND lt.is_quarantine=1));",P("@location",line.LocationId),P("@reason",reason),P("@item",line.SourceId),P("@source",source)))!=1)throw new InvalidOperationException("Товар или место возврата недоступны.");
                        StoreInsert(c,t,"Sales_Return_Items","id_sales_return_item",new[]{"id_sales_return","id_sale_item","id_destination_storage_location","quantity"},new object[]{id,line.SourceId,line.LocationId,line.Quantity});
                    }
                    else StoreInsert(c,t,"Supplier_Return_Items","id_supplier_return_item",new[]{"id_supplier_return","id_goods_receipt_item","id_storage_location","quantity"},new object[]{id,line.SourceId,line.LocationId,line.Quantity});
                }
                StoreProc(c,t,customer?"usp_ProcessSalesReturn":"usp_ProcessSupplierReturn",P(customer?"@SalesReturnId":"@SupplierReturnId",id));return number;
            });
        }
        internal static DataTable StoreReturnDetail(bool customer,int id)
        {
            string sql=customer?@"SELECT p.product_name AS Product,b.batch_code AS Batch,l.location_name AS Location,i.quantity AS Qty,u.unit_symbol AS Unit FROM dbo.Sales_Return_Items i JOIN dbo.Sales_Items si ON si.id_sale_item=i.id_sale_item JOIN dbo.Goods_Receipt_Items ri ON ri.id_goods_receipt_item=si.id_goods_receipt_item JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.Storage_Locations l ON l.id_storage_location=i.id_destination_storage_location WHERE i.id_sales_return=@id;":
                @"SELECT p.product_name AS Product,b.batch_code AS Batch,l.location_name AS Location,i.quantity AS Qty,u.unit_symbol AS Unit FROM dbo.Supplier_Return_Items i JOIN dbo.Goods_Receipt_Items ri ON ri.id_goods_receipt_item=i.id_goods_receipt_item JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.Storage_Locations l ON l.id_storage_location=i.id_storage_location WHERE i.id_supplier_return=@id;";
            return StoreRead(sql,P("@id",id));
        }
        // Preserve the manufacturer lot on repeat/partial arrivals. Do not silently
        // change its production or expiry date when the lot is already in use.
        private static int StoreFindOrCreateBatch(SqlConnection c,SqlTransaction t,int product,string code,DateTime? made,DateTime? expiry)
        {
            code=string.IsNullOrWhiteSpace(code)?StoreNumber("LOT"):code.Trim();
            using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=t;cmd.CommandText=@"SELECT id_product_batch,manufacture_date,expiry_date FROM dbo.Product_Batches WITH(UPDLOCK,HOLDLOCK) WHERE id_product=@product AND batch_code=@code;";
                cmd.Parameters.AddWithValue("@product",product);cmd.Parameters.AddWithValue("@code",code);
                using(var reader=cmd.ExecuteReader())
                {
                    if(reader.Read())
                    {
                        DateTime? oldMade=reader.IsDBNull(1)?(DateTime?)null:reader.GetDateTime(1);
                        DateTime? oldExpiry=reader.IsDBNull(2)?(DateTime?)null:reader.GetDateTime(2);
                        if(oldMade!=made||oldExpiry!=expiry)throw new InvalidOperationException("Партия с таким кодом уже есть, но даты отличаются. Сверьте данные с упаковкой.");
                        return reader.GetInt32(0);
                    }
                }
            }
            return StoreInsert(c,t,"Product_Batches","id_product_batch",new[]{"id_product","batch_code","manufacture_date","expiry_date"},new object[]{product,code,made,expiry});
        }
        private static void StoreValidateQuantity(SqlConnection c,SqlTransaction t,int product,decimal qty,bool zero=false)
        {
            int digits=Convert.ToInt32(StoreScalar(c,t,@"SELECT CASE WHEN u.allows_fractional=1 THEN CONVERT(int,u.decimal_places) ELSE 0 END FROM dbo.Products p JOIN dbo.Units u ON u.id_unit=p.id_unit WHERE p.id_product=@id;",P("@id",product)));
            if((zero?qty<0:qty<=0)||Math.Round(qty,digits)!=qty)throw new InvalidOperationException("Количество не соответствует единице измерения товара.");
        }
        internal static string StoreCreateOrder(int supplier,DateTime? expected,IList<StoreOrderLine> lines)
        {
            StoreSession.DemandStock();if(lines.Count==0||lines.Any(l=>l.Quantity<=0||l.Price<0))throw new InvalidOperationException("Добавьте товары, количество и цены.");
            if(expected.HasValue&&expected.Value.Date<DateTime.Today)throw new InvalidOperationException("Дата доставки уже прошла.");
            string number=StoreNumber("PO");
            return StoreTransaction((c,t)=>{
                int order=StoreInsert(c,t,"Purchase_Orders","id_purchase_order",new[]{"order_number","id_supplier","created_by_employee_id","expected_delivery_at"},new object[]{number,supplier,StoreSession.EmployeeId,expected.HasValue?(object)expected.Value.Date.AddHours(23).AddMinutes(59):null});
                int n=0;foreach(var line in lines)
                {
                    if(Convert.ToInt32(StoreScalar(c,t,@"SELECT COUNT(*) FROM dbo.Supplier_Products sp JOIN dbo.Products p ON p.id_product=sp.id_product JOIN dbo.Suppliers s ON s.id_supplier=sp.id_supplier WHERE sp.id_supplier=@supplier AND sp.id_product=@product AND p.is_active=1 AND s.is_active=1;",P("@supplier",supplier),P("@product",line.ProductId)))!=1)throw new InvalidOperationException("Товар больше не входит в действующий ассортимент поставщика.");
                    StoreValidateQuantity(c,t,line.ProductId,line.Quantity);
                    StoreInsert(c,t,"Purchase_Order_Items","id_purchase_order_item",new[]{"id_purchase_order","id_product","line_number","quantity_ordered","agreed_purchase_price"},new object[]{order,line.ProductId,++n,line.Quantity,line.Price});
                }
                return number;
            });
        }
        internal static DataTable StoreOrderPending(int order)
        {
            return StoreRead(@"SELECT oi.id_purchase_order_item AS [Key],p.id_product AS ProductKey,p.product_name AS Product,u.unit_symbol AS Unit,oi.quantity_ordered-COALESCE(a.Qty,0) AS Available,oi.agreed_purchase_price AS Price,po.id_supplier AS SupplierKey,p.requires_expiry_tracking AS ExpiryRequired,p.default_shelf_life_days AS Days,p.id_storage_condition AS ConditionKey FROM dbo.Purchase_Order_Items oi JOIN dbo.Purchase_Orders po ON po.id_purchase_order=oi.id_purchase_order JOIN dbo.Products p ON p.id_product=oi.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit OUTER APPLY(SELECT SUM(ri.quantity_received) AS Qty FROM dbo.Goods_Receipt_Items ri JOIN dbo.Goods_Receipts gr ON gr.id_goods_receipt=ri.id_goods_receipt WHERE ri.id_purchase_order_item=oi.id_purchase_order_item AND gr.status=N'Posted') a WHERE oi.id_purchase_order=@order AND po.status IN(N'Approved',N'PartiallyReceived') AND oi.quantity_ordered>COALESCE(a.Qty,0) ORDER BY oi.line_number;",P("@order",order));
        }
        internal static string StoreReceiveOrder(int order,int tax,string invoice,IList<StoreArrivalLine> lines)
        {
            StoreSession.DemandStock();if(lines.Count==0||lines.Any(l=>l.Quantity<=0||l.Price<0))throw new InvalidOperationException("Добавьте принимаемые товары.");
            string number=StoreNumber("GR");
            return StoreTransaction((c,t)=>{
                if(Convert.ToInt32(StoreScalar(c,t,"SELECT COUNT(*) FROM dbo.Purchase_Orders WITH(UPDLOCK,HOLDLOCK) WHERE id_purchase_order=@id AND status IN(N'Approved',N'PartiallyReceived');",P("@id",order)))!=1)throw new InvalidOperationException("Заказ уже закрыт или не утверждён.");
                int receipt=StoreInsert(c,t,"Goods_Receipts","id_goods_receipt",new[]{"receipt_number","id_purchase_order","supplier_document_number","created_by_employee_id"},new object[]{number,order,invoice,StoreSession.EmployeeId});
                int n=0;foreach(var line in lines)
                {
                    if(Convert.ToInt32(StoreScalar(c,t,@"SELECT COUNT(*) FROM dbo.Purchase_Order_Items oi JOIN dbo.Purchase_Orders po ON po.id_purchase_order=oi.id_purchase_order JOIN dbo.Supplier_Products sp ON sp.id_supplier=po.id_supplier AND sp.id_product=oi.id_product JOIN dbo.Suppliers s ON s.id_supplier=sp.id_supplier JOIN dbo.Products p ON p.id_product=oi.id_product JOIN dbo.Storage_Locations l ON l.id_storage_location=@location JOIN dbo.Location_Types lt ON lt.id_location_type=l.id_location_type WHERE oi.id_purchase_order_item=@line AND oi.id_purchase_order=@order AND oi.id_product=@product AND p.is_active=1 AND s.is_active=1 AND l.is_active=1 AND lt.can_store_stock=1 AND lt.is_quarantine=0 AND lt.type_code<>'IN_TRANSIT' AND (p.id_storage_condition IS NULL OR p.id_storage_condition=l.id_storage_condition) AND (p.requires_expiry_tracking=0 OR @expiry IS NOT NULL);",P("@location",line.LocationId),P("@line",line.OrderLineId),P("@order",order),P("@product",line.ProductId),P("@expiry",line.Expiry)))!=1)throw new InvalidOperationException("Не подходят товар, поставщик, срок годности или складская зона.");
                    if(line.Expiry.HasValue&&line.Expiry.Value.Date<DateTime.Today)throw new InvalidOperationException("Нельзя принять просроченный товар.");
                    StoreValidateQuantity(c,t,line.ProductId,line.Quantity);
                    int batch=StoreFindOrCreateBatch(c,t,line.ProductId,line.Batch,line.Made,line.Expiry);
                    StoreInsert(c,t,"Goods_Receipt_Items","id_goods_receipt_item",new[]{"id_goods_receipt","id_purchase_order_item","id_product_batch","id_storage_location","line_number","quantity_received","purchase_unit_price","id_tax_rate"},new object[]{receipt,line.OrderLineId,batch,line.LocationId,++n,line.Quantity,line.Price,tax});
                }
                StoreProc(c,t,"usp_PostGoodsReceipt",P("@GoodsReceiptId",receipt),P("@EmployeeId",StoreSession.EmployeeId));return number;
            });
        }
    }
}
