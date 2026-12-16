using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace SupermarketDesktop
{
    public static partial class Database
    {
        internal static DataTable StoreRead(string sql, params SqlParameter[] parameters)
        {
            using (var connection = OpenEntityConnection())
            using (var cmd = GetStoreConnection(connection).CreateCommand())
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.CommandText = sql; if (parameters.Length > 0) cmd.Parameters.AddRange(parameters);
                var result = new DataTable(); adapter.Fill(result); return result;
            }
        }
        internal static SqlParameter P(string name, object value) { return new SqlParameter(name, value ?? DBNull.Value); }
        internal static DataTable StoreIdentity()
        {
            return StoreRead("EXEC dbo.usp_StoreAppIdentity;");
        }

        internal static int StoreExec(SqlConnection conn, SqlTransaction tran, string sql, params SqlParameter[] parameters)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tran; cmd.CommandText = sql; cmd.Parameters.AddRange(parameters); return cmd.ExecuteNonQuery();
            }
        }
        internal static int StoreInsert(SqlConnection conn, SqlTransaction tran, string table, string key, string[] fields, object[] values)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tran;
                string[] args = fields.Select((f, i) => "@v" + i).ToArray();
                cmd.CommandText = "INSERT INTO " + PT(table) + " (" + string.Join(",", fields.Select(PC)) + ") OUTPUT INSERTED." + PC(key) + " VALUES (" + string.Join(",", args) + ");";
                for (int i = 0; i < fields.Length; i++) cmd.Parameters.Add(P(args[i], values[i]));
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }
        internal static T StoreTransaction<T>(Func<SqlConnection, SqlTransaction, T> action)
        {
            UsesRussianPhysicalSchema();
            using (var ec = OpenEntityConnection())
            using (var transaction = GetStoreConnection(ec).BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try { T result = action(GetStoreConnection(ec), transaction); transaction.Commit(); return result; }
                catch { try { transaction.Rollback(); } catch { } throw; }
            }
        }
        internal static void StoreProc(SqlConnection conn, SqlTransaction tran, string name, params SqlParameter[] args)
        {
            using (var cmd = conn.CreateCommand()) { cmd.Transaction = tran; cmd.CommandType = CommandType.StoredProcedure; cmd.CommandText = "dbo." + name; cmd.Parameters.AddRange(args); cmd.ExecuteNonQuery(); }
        }
        internal static string StoreNumber(string prefix) { return prefix + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(); }
        internal static EntityDefinition StoreEntity(string table)
        {
            return EntityDefinitions.All.Single(x => x.TableName == table);
        }
        internal static void StoreSave(string table, int? id, IDictionary<string, object> values)
        {
            StoreSession.DemandManager();
            SaveRecord(StoreEntity(table), id, values, GetColumns(table));
        }
        internal static void StoreSetActive(string table, int id, bool active)
        {
            StoreSession.DemandManager();
            if (table != "Products" && table != "Suppliers" && table != "Storage_Locations" && table != "Cash_Registers" && table != "Clients" && table != "Product_Categories" && table != "Payment_Types") throw new InvalidOperationException("Недоступная операция.");
            StoreTransaction((c,t) => StoreExec(c,t,"UPDATE dbo."+Q(table)+" SET is_active=@active WHERE "+Q(StoreEntity(table).IdColumn)+"=@id;",P("@active",active),P("@id",id)));
        }
        internal static void StoreLinkProduct(int supplier, int product, string article, decimal minimum, int? days, bool preferred)
        {
            StoreSession.DemandStock();
            StoreTransaction((c,t) => StoreExec(c,t,@"IF EXISTS(SELECT 1 FROM dbo.Supplier_Products WITH(UPDLOCK,HOLDLOCK) WHERE id_supplier=@supplier AND id_product=@product)
UPDATE dbo.Supplier_Products SET supplier_article=@article, minimum_order_quantity=@minimum, delivery_days=@days, is_preferred=@preferred WHERE id_supplier=@supplier AND id_product=@product;
ELSE INSERT dbo.Supplier_Products(id_supplier,id_product,supplier_article,minimum_order_quantity,delivery_days,is_preferred) VALUES(@supplier,@product,@article,@minimum,@days,@preferred);",
            P("@supplier",supplier),P("@product",product),P("@article",article),P("@minimum",minimum),P("@days",days),P("@preferred",preferred)));
        }
        internal static void StoreUnlinkProduct(int supplier, int product)
        {
            StoreSession.DemandManager();
            StoreTransaction((c,t) => StoreExec(c,t,"DELETE FROM dbo.Supplier_Products WHERE id_supplier=@supplier AND id_product=@product;",P("@supplier",supplier),P("@product",product)));
        }
        internal static decimal StoreSaleAvailable(int product, int location)
        {
            return Convert.ToDecimal(StoreRead("SELECT COALESCE(SUM(quantity_on_hand),0) AS qty FROM dbo.View_AvailableStock WHERE id_product=@p AND id_storage_location=@l;",P("@p",product),P("@l",location)).Rows[0]["qty"]);
        }
        internal static DataTable StoreDashboard()
        {
            // Different roles only query the information that they need.
            if (StoreSession.Role == "cashier")
                return StoreRead(@"SELECT COALESCE(SUM(v.sale_total),0) AS revenue, COUNT(*) AS sales FROM dbo.View_Sales v JOIN dbo.Sales s ON s.id_sale=v.id_sale JOIN dbo.Cash_Shifts cs ON cs.id_cash_shift=s.id_cash_shift WHERE v.status=N'Paid' AND v.sold_at>=CONVERT(date,GETDATE()) AND cs.id_cashier_employee=@employee;",P("@employee",StoreSession.EmployeeId));
            return StoreRead(@"SELECT (SELECT COUNT(*) FROM dbo.Products WHERE is_active=1) AS products,
                (SELECT COUNT(*) FROM dbo.View_LowStock) AS lowstock,
                (SELECT COUNT(*) FROM dbo.View_ExpiryControl WHERE days_until_expiry BETWEEN 0 AND 7) AS nearExpiry,
                (SELECT COUNT(*) FROM dbo.View_ExpiryControl WHERE days_until_expiry<0) AS expired,
                (SELECT COUNT(*) FROM dbo.Goods_Receipts WHERE status=N'Draft') AS receipts;");
        }
        internal const string CatalogSql = @"SELECT p.id_product AS [Key],p.product_name AS Product,p.sku AS Article,p.barcode AS Barcode,c.category_name AS Category,
            currentPrice.unit_sale_price AS Price,
            COALESCE(available.qty,0) AS Available, u.unit_symbol AS Unit,
            CASE p.is_active WHEN 1 THEN N'Активен' ELSE N'В архиве' END AS State,
            p.is_active AS Active
            FROM dbo.Products p JOIN dbo.Product_Categories c ON c.id_product_category=p.id_product_category
            JOIN dbo.Units u ON u.id_unit=p.id_unit
            OUTER APPLY(SELECT TOP(1) pp.unit_sale_price FROM dbo.Product_Prices pp JOIN dbo.Tax_Rates tx ON tx.id_tax_rate=pp.id_tax_rate WHERE pp.id_product=p.id_product
                AND pp.valid_from<=SYSDATETIME() AND (pp.valid_to IS NULL OR pp.valid_to>SYSDATETIME()) AND tx.valid_from<=CONVERT(date,GETDATE()) AND (tx.valid_to IS NULL OR tx.valid_to>=CONVERT(date,GETDATE())) ORDER BY pp.valid_from DESC) currentPrice
            OUTER APPLY(SELECT SUM(s.quantity_on_hand) AS qty FROM dbo.View_AvailableStock s WHERE s.id_product=p.id_product) available ORDER BY p.product_name;";
        internal const string LotsSql = @"SELECT sb.id_lot_receipt_item AS [Key],p.product_name AS Product,b.batch_code AS Batch,l.location_name AS Location,
          sb.quantity_on_hand AS Qty,u.unit_symbol AS Unit,b.expiry_date AS Expiry,
          CASE WHEN b.expiry_date IS NULL THEN N'Без срока' WHEN b.expiry_date<CONVERT(date,GETDATE()) THEN N'Просрочен' WHEN b.expiry_date<=DATEADD(day,7,CONVERT(date,GETDATE())) THEN N'Истекает' ELSE N'В норме' END AS State,
          p.id_product AS ProductKey,l.id_storage_location AS LocationKey
          FROM dbo.View_StockBalance sb JOIN dbo.Goods_Receipt_Items ri ON ri.id_goods_receipt_item=sb.id_lot_receipt_item JOIN dbo.Product_Batches b ON b.id_product_batch=ri.id_product_batch
          JOIN dbo.Products p ON p.id_product=b.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.Storage_Locations l ON l.id_storage_location=sb.id_storage_location WHERE sb.quantity_on_hand>0";
        internal const string Status = "CASE status WHEN N'Draft' THEN N'Черновик' WHEN N'Posted' THEN N'Проведён' WHEN N'Paid' THEN N'Оплачен' WHEN N'Approved' THEN N'Утверждён' WHEN N'Completed' THEN N'Завершён' WHEN N'PartiallyReceived' THEN N'Частично принят' WHEN N'Sent' THEN N'Отправлен' WHEN N'Received' THEN N'Принят' WHEN N'Counting' THEN N'Пересчёт' WHEN N'Voided' THEN N'Аннулирован' WHEN N'Cancelled' THEN N'Отменён' ELSE N'Неизвестен' END";
        internal static DataTable StoreDetails(string table, string key, int id)
        {
            // Only used by explicitly authored editor forms, not by employee list screens.
            return StoreRead("SELECT * FROM dbo."+Q(table)+" WHERE "+Q(key)+"=@id;",P("@id",id));
        }
    }
}
