using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Data.Entity.Core.EntityClient;
using System.Globalization;
using System.Linq;

namespace SupermarketDesktop
{
    public sealed class ColumnInfo
    {
        public string Name { get; set; }
        public string SqlType { get; set; }
        public bool IsNullable { get; set; }
        public bool IsIdentity { get; set; }
        public bool IsComputed { get; set; }
        public bool HasDefault { get; set; }
        public int MaxLength { get; set; }
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public string RefTable { get; set; }
        public string RefColumn { get; set; }
        public string CaptionColumn { get; set; }
        public string DisplayName { get; set; }
    }

    public sealed class LookupOption
    {
        public object Value { get; set; }
        public string Caption { get; set; }
        public int? StorageConditionId { get; set; }
        public override string ToString() { return Caption; }
    }

    public sealed class PurchaseProductOption
    {
        public int Id { get; set; }
        public string Caption { get; set; }
        public bool RequiresExpiryTracking { get; set; }
        public int? DefaultShelfLifeDays { get; set; }
        public int? StorageConditionId { get; set; }
        public int? RecommendedLocationId { get; set; }
        public string ProductName { get; set; }
        public string Sku { get; set; }
        public string Barcode { get; set; }
        public string Category { get; set; }
        public string SupplierArticle { get; set; }
        public string UnitSymbol { get; set; }
    }

    public static partial class Database
    {
        private static readonly Dictionary<string,string> CaptionColumns = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            {"Product_Categories","category_name"},{"Units","unit_name"},{"Storage_Conditions","condition_name"},
            {"Tax_Rates","tax_name"},{"Payment_Types","type_name"},{"Transport_Types","transport_name"},
            {"Payment_Terms","term_name"},{"Positions","position_name"},{"Location_Types","type_name"},
            {"Writeoff_Reasons","reason_name"},{"Return_Reasons","reason_name"},{"Products","product_name"},
            {"Suppliers","supplier_name"},{"Employees","last_name"},{"Storage_Locations","location_name"},
            {"Clients","client_name"},{"Purchase_Orders","order_number"},{"Purchase_Order_Items","id_purchase_order_item"},
            {"Product_Batches","batch_code"},{"Goods_Receipts","receipt_number"},{"Goods_Receipt_Items","id_goods_receipt_item"},
            {"Sales","sale_number"},{"Sales_Items","id_sale_item"},{"Cash_Registers","register_code"},
            {"Cash_Shifts","id_cash_shift"},{"Inventory_Transfers","transfer_number"},{"Inventory_Transfer_Items","id_transfer_item"},
            {"Inventory_Writeoffs","writeoff_number"},{"Inventory_Writeoff_Items","id_writeoff_item"},
            {"Stocktakes","stocktake_number"},{"Stocktake_Items","id_stocktake_item"},{"Sales_Returns","return_number"},
            {"Sales_Return_Items","id_sales_return_item"},{"Supplier_Returns","return_number"},{"Supplier_Return_Items","id_supplier_return_item"}
        };

        private static SqlCredential _credential;
        private static System.Security.SecureString _sessionPassword;
        private static string _entityConnectionConfig;

        internal static void PrepareCredentials(string login,System.Security.SecureString password)
        {
            ClearCredentials();
            var setting=ConfigurationManager.ConnectionStrings["SupermarketEntities"];
            if(setting==null)throw new InvalidOperationException("В App.config не найдена строка подключения SupermarketEntities.");
            var entity=new EntityConnectionStringBuilder(setting.ConnectionString);
            var sql=new SqlConnectionStringBuilder(entity.ProviderConnectionString);
            sql.IntegratedSecurity=false;
            sql.Remove("User ID");
            sql.Remove("Password");
            sql.PersistSecurityInfo=false;
            sql.ConnectTimeout=8;
            entity.ProviderConnectionString=sql.ConnectionString;
            _sessionPassword=password.Copy();_sessionPassword.MakeReadOnly();
            _credential=new SqlCredential(login,_sessionPassword);
            _entityConnectionConfig=entity.ConnectionString;
        }
        internal static void ClearCredentials()
        {
            SqlConnection.ClearAllPools();
            _credential=null;_entityConnectionConfig=null;
            if(_sessionPassword!=null){_sessionPassword.Dispose();_sessionPassword=null;}
            _usesRussianPhysicalSchema=null;
        }
        private static EntityConnection OpenEntityConnection()
        {
            if(_credential==null || _entityConnectionConfig==null)
                throw new InvalidOperationException("Войдите в приложение под своей учётной записью.");
            var connection=new EntityConnection(_entityConnectionConfig);
            try
            {
                // SQL credential held in process memory, not in App.config/connection string.
                GetStoreConnection(connection).Credential=_credential;
                connection.Open();
                return connection;
            }
            catch{connection.Dispose();throw;}
        }

        private static SqlConnection GetStoreConnection(EntityConnection entityConnection)
        {
            var sql = entityConnection.StoreConnection as SqlConnection;
            if (sql == null) throw new InvalidOperationException("EDMX-модель должна использовать провайдер System.Data.SqlClient.");
            return sql;
        }

        public static void TestConnection()
        {
            using (var entity = OpenEntityConnection())
            using (var command = GetStoreConnection(entity).CreateCommand())
            {
                command.CommandText = "SELECT DB_NAME()";
                string db = Convert.ToString(command.ExecuteScalar());
                if (!string.Equals(db, "SupermarketDB", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Подключение открыто к базе «" + db + "», ожидалась SupermarketDB.");
                using (var schemaCheck = GetStoreConnection(entity).CreateCommand())
                {
                    schemaCheck.CommandText = @"SELECT CASE WHEN OBJECT_ID(N'dbo.Товары',N'U') IS NOT NULL
                        AND OBJECT_ID(N'dbo.Products',N'V') IS NOT NULL THEN 1 ELSE 0 END;";
                    if (Convert.ToInt32(schemaCheck.ExecuteScalar()) != 1)
                        throw new InvalidOperationException("Физические таблицы ещё не переименованы на русский язык. Выполните один раз SQL-файл 06_Переименование_таблиц_и_столбцов_на_русский.sql.");
                }
            }
        }

        public static DataTable LoadTable(EntityDefinition entity)
        {
            if (entity == null) throw new ArgumentNullException("entity");
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            using (var adapter = new SqlDataAdapter((SqlCommand)command))
            {
                command.CommandText = "SELECT * FROM dbo." + Q(entity.TableName) + ";";
                var table = new DataTable(entity.TableName);
                adapter.Fill(table);
                return table;
            }
        }

        public static DataTable LoadQuery(string query)
        {
            using (var connection=OpenEntityConnection())
            using (var command=GetStoreConnection(connection).CreateCommand())
            using (var adapter=new SqlDataAdapter((SqlCommand)command))
            {
                command.CommandText=query;
                var table=new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public static Dictionary<string, object> LoadDashboard()
        {
            var result=new Dictionary<string,object>();
            using(var connection=OpenEntityConnection())
            using(var command=GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText=@"
SELECT 'products' k, COUNT(*) v FROM dbo.Products WHERE is_active=1
UNION ALL SELECT 'lowstock', COUNT(*) FROM dbo.View_LowStock
UNION ALL SELECT 'expiry7', COUNT(*) FROM dbo.View_ExpiryControl WHERE days_until_expiry BETWEEN 0 AND 7
UNION ALL SELECT 'expired', COUNT(*) FROM dbo.View_ExpiryControl WHERE days_until_expiry < 0
UNION ALL SELECT 'receipts', COUNT(*) FROM dbo.Goods_Receipts WHERE status=N'Draft'
UNION ALL SELECT 'sales', COUNT(*) FROM dbo.Sales WHERE status=N'Draft';";
                using(var reader=command.ExecuteReader())
                    while(reader.Read()) result[Convert.ToString(reader["k"])] = reader["v"];
            }
            return result;
        }

        public static List<ColumnInfo> GetColumns(string tableName)
        {
            EnsureTableKnown(tableName);
            var result=new List<ColumnInfo>();
            using(var connection=OpenEntityConnection())
            using(var command=GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText=@"
SELECT c.name AS ColumnName, ty.name AS SqlType, c.is_nullable, c.is_identity, c.is_computed,
       CASE WHEN dc.object_id IS NULL THEN 0 ELSE 1 END AS HasDefault, c.max_length, c.precision, c.scale,
       rt.name AS RefTable, rc.name AS RefColumn
FROM sys.tables tb
INNER JOIN sys.schemas sc ON sc.schema_id=tb.schema_id
INNER JOIN sys.columns c ON c.object_id=tb.object_id
INNER JOIN sys.types ty ON ty.user_type_id=c.user_type_id
LEFT JOIN sys.default_constraints dc ON dc.parent_object_id=c.object_id AND dc.parent_column_id=c.column_id
LEFT JOIN sys.foreign_key_columns fkc ON fkc.parent_object_id=c.object_id AND fkc.parent_column_id=c.column_id
LEFT JOIN sys.tables rt ON rt.object_id=fkc.referenced_object_id
LEFT JOIN sys.columns rc ON rc.object_id=fkc.referenced_object_id AND rc.column_id=fkc.referenced_column_id
WHERE sc.name='dbo' AND tb.name=@tableName ORDER BY c.column_id;";
                command.Parameters.AddWithValue("@tableName",DbNameMap.GetPhysicalTable(tableName));
                using(var reader=command.ExecuteReader())
                {
                    while(reader.Read())
                    {
                        string physicalColumn=reader.GetString(0);
                        string logicalColumn=DbNameMap.GetLogicalColumn(physicalColumn);
                        string physicalRefTable=reader.IsDBNull(9)?null:reader.GetString(9);
                        string logicalRefTable=physicalRefTable==null?null:DbNameMap.GetLogicalTable(physicalRefTable);
                        string physicalRefColumn=reader.IsDBNull(10)?null:reader.GetString(10);
                        var col=new ColumnInfo {
                            Name=logicalColumn, DisplayName=DbNameMap.GetColumnCaption(tableName,logicalColumn), SqlType=reader.GetString(1), IsNullable=reader.GetBoolean(2),
                            IsIdentity=reader.GetBoolean(3), IsComputed=reader.GetBoolean(4), HasDefault=reader.GetInt32(5)==1,
                            MaxLength=reader.GetInt16(6), Precision=reader.GetByte(7), Scale=reader.GetByte(8),
                            RefTable=logicalRefTable, RefColumn=physicalRefColumn==null?null:DbNameMap.GetLogicalColumn(physicalRefColumn)
                        };
                        if(col.RefTable!=null)
                        {
                            string captionColumn;
                            if(CaptionColumns.TryGetValue(col.RefTable,out captionColumn)) col.CaptionColumn=captionColumn;
                        }
                        result.Add(col);
                    }
                }
            }
            return result;
        }

        public static List<LookupOption> LoadLookup(string table, string idColumn, string captionColumn)
        {
            EnsureTableKnown(table);
            if(string.IsNullOrWhiteSpace(idColumn)) throw new InvalidOperationException("Не определён ключ справочника.");
            if(string.IsNullOrWhiteSpace(captionColumn)) captionColumn=idColumn;
            string expression;
            if(table=="Employees") expression="CONCAT("+Q("last_name")+", N' ', "+Q("first_name")+")";
            else expression="CAST("+Q(captionColumn)+" AS NVARCHAR(250))";
            var list=new List<LookupOption>();
            using(var connection=OpenEntityConnection())
            using(var command=GetStoreConnection(connection).CreateCommand())
            {
                string filter = table=="Employees" ? " WHERE dismissed_at IS NULL" :
                    (table=="Products"||table=="Suppliers"||table=="Storage_Locations"||table=="Clients"||table=="Payment_Types"||table=="Cash_Registers") ? " WHERE is_active=1" : "";
                command.CommandText="SELECT CAST("+Q(idColumn)+" AS NVARCHAR(100)) AS Id, "+expression+" AS Caption FROM dbo."+Q(table)+filter+" ORDER BY Caption;";
                using(var reader=command.ExecuteReader())
                    while(reader.Read()) list.Add(new LookupOption{Value=reader.GetString(0),Caption=reader.IsDBNull(1)?reader.GetString(0):reader.GetString(1)});
            }
            return list;
        }

        public static List<LookupOption> LoadActiveProductLookup()
        {
            var list=new List<LookupOption>();
            using(var connection=OpenEntityConnection()) using(var command=GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText="SELECT CAST(id_product AS NVARCHAR(100)), product_name FROM dbo.Products WHERE is_active=1 ORDER BY product_name;";
                using(var reader=command.ExecuteReader()) while(reader.Read()) list.Add(new LookupOption{Value=reader.GetString(0),Caption=reader.GetString(1)});
            }
            return list;
        }

        public static List<LookupOption> LoadSellableLocationLookup()
        {
            var list=new List<LookupOption>();
            using(var connection=OpenEntityConnection()) using(var command=GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText=@"SELECT CAST(sl.id_storage_location AS NVARCHAR(100)), sl.location_name
FROM dbo.Storage_Locations sl INNER JOIN dbo.Location_Types lt ON lt.id_location_type=sl.id_location_type
WHERE sl.is_active=1 AND lt.can_sell_from=1 AND lt.is_quarantine=0 ORDER BY sl.location_name;";
                using(var reader=command.ExecuteReader()) while(reader.Read()) list.Add(new LookupOption{Value=reader.GetString(0),Caption=reader.GetString(1)});
            }
            return list;
        }

        public static List<LookupOption> LoadCurrentPriceLookup(int productId)
        {
            var list=new List<LookupOption>();
            using(var connection=OpenEntityConnection()) using(var command=GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText=@"SELECT CAST(pp.id_product_price AS NVARCHAR(100)),
CONCAT(pp.unit_sale_price, N' руб. · ', tr.tax_name, N' (ID ', pp.id_product_price, N')')
FROM dbo.Product_Prices pp INNER JOIN dbo.Tax_Rates tr ON tr.id_tax_rate=pp.id_tax_rate
WHERE pp.id_product=@id AND pp.valid_from<=SYSDATETIME() AND (pp.valid_to IS NULL OR pp.valid_to>SYSDATETIME())
AND tr.valid_from<=CONVERT(date,GETDATE()) AND (tr.valid_to IS NULL OR tr.valid_to>=CONVERT(date,GETDATE()))
ORDER BY pp.valid_from DESC;";
                command.Parameters.AddWithValue("@id",productId);
                using(var reader=command.ExecuteReader()) while(reader.Read()) list.Add(new LookupOption{Value=reader.GetString(0),Caption=reader.GetString(1)});
            }
            return list;
        }

        public static List<LookupOption> LoadCurrentTaxRateLookup()
        {
            return LoadFilteredLookup("Tax_Rates","id_tax_rate","tax_name","valid_from<=CONVERT(date,GETDATE()) AND (valid_to IS NULL OR valid_to>=CONVERT(date,GETDATE()))");
        }

        // Friendly workflow lookups use the physical-name map, so the same screen
        // works with both the original and the Russian database schema.
        public static List<LookupOption> LoadQuickLookup(string table, string idColumn, string captionColumn)
        {
            var result = new List<LookupOption>();
            string filter = string.Empty;
            if (table == "Employees") filter = " WHERE " + PC("dismissed_at") + " IS NULL";
            else if (table == "Products" || table == "Suppliers" || table == "Storage_Locations" || table == "Product_Categories" || table == "Payment_Types" || table == "Cash_Registers")
                filter = " WHERE " + PC("is_active") + "=1";

            string captionExpression = table == "Employees"
                ? "CONCAT(" + PC("last_name") + ", N' ', " + PC("first_name") + ")"
                : "CAST(" + PC(captionColumn) + " AS NVARCHAR(250))";

            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT CAST(" + PC(idColumn) + " AS NVARCHAR(100)), " + captionExpression +
                    " FROM " + PT(table) + filter + " ORDER BY 2;";
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new LookupOption { Value = reader.GetString(0), Caption = reader.IsDBNull(1) ? reader.GetString(0) : reader.GetString(1) });
            }
            return result;
        }

        // Without a supplier this is the sales catalog; for purchases the
        // existing supplier assortment is authoritative.
        public static List<PurchaseProductOption> LoadPurchaseProducts(int? supplierId = null)
        {
            var result = new List<PurchaseProductOption>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT p." + PC("id_product") + ", CONCAT(p." + PC("product_name") +
                    ", N' · ', p." + PC("sku") + "), p." + PC("requires_expiry_tracking") + ", p." + PC("default_shelf_life_days") +
                    ", p." + PC("id_storage_condition") + ", p." + PC("product_name") + ", p." + PC("sku") +
                    ", p." + PC("barcode") + ", c." + PC("category_name") +
                    (supplierId.HasValue ? ", sp." + PC("supplier_article") : ", CAST(NULL AS nvarchar(50))") +
                    ", u." + PC("unit_symbol") +
                    " FROM " + PT("Products") + " p INNER JOIN " + PT("Product_Categories") + " c ON c." + PC("id_product_category") +
                    "=p." + PC("id_product_category") +
                    " INNER JOIN " + PT("Units") + " u ON u." + PC("id_unit") + "=p." + PC("id_unit") +
                    (supplierId.HasValue ? " INNER JOIN " + PT("Supplier_Products") + " sp ON sp." + PC("id_product") +
                    "=p." + PC("id_product") + " INNER JOIN " + PT("Suppliers") + " s ON s." + PC("id_supplier") +
                    "=sp." + PC("id_supplier") + " AND s." + PC("is_active") + "=1" : "") +
                    " WHERE p." + PC("is_active") + "=1" +
                    (supplierId.HasValue ? " AND sp." + PC("id_supplier") + "=@supplier" : "") +
                    " ORDER BY p." + PC("product_name") + ";";
                if (supplierId.HasValue) command.Parameters.Add("@supplier", SqlDbType.Int).Value = supplierId.Value;
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read()) result.Add(new PurchaseProductOption
                    {
                        Id = reader.GetInt32(0),
                        Caption = reader.GetString(1),
                        RequiresExpiryTracking = reader.GetBoolean(2),
                        DefaultShelfLifeDays = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
                        StorageConditionId = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                        ProductName = reader.GetString(5), Sku = reader.GetString(6),
                        Barcode = reader.IsDBNull(7) ? "" : reader.GetString(7),
                        Category = reader.GetString(8),
                        SupplierArticle = reader.IsDBNull(9) ? "" : reader.GetString(9),
                        UnitSymbol = reader.IsDBNull(10) ? "" : reader.GetString(10)
                    });
                }
            }
            if (supplierId.HasValue && result.Count > 0)
                RecommendPurchaseLocations(supplierId.Value, result);
            return result;
        }

        private static void RecommendPurchaseLocations(int supplierId, List<PurchaseProductOption> products)
        {
            // Use posted receipts, never names or numeric IDs guessed from demo data.
            // A tied history or ambiguous storage condition requires manual choice.
            var history = new Dictionary<int, Dictionary<int, int>>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT oi." + PC("id_product") + ", ri." + PC("id_storage_location") + ", COUNT(*)" +
                    " FROM " + PT("Goods_Receipt_Items") + " ri INNER JOIN " + PT("Goods_Receipts") + " r ON r." + PC("id_goods_receipt") +
                    "=ri." + PC("id_goods_receipt") + " INNER JOIN " + PT("Purchase_Orders") + " o ON o." + PC("id_purchase_order") +
                    "=r." + PC("id_purchase_order") + " INNER JOIN " + PT("Purchase_Order_Items") + " oi ON oi." + PC("id_purchase_order_item") +
                    "=ri." + PC("id_purchase_order_item") + " WHERE o." + PC("id_supplier") + "=@supplier AND r." + PC("status") +
                    "=N'Posted' GROUP BY oi." + PC("id_product") + ", ri." + PC("id_storage_location") + ";";
                command.Parameters.Add("@supplier", SqlDbType.Int).Value = supplierId;
                using (var reader = command.ExecuteReader())
                    while(reader.Read())
                    {
                        int productId = reader.GetInt32(0);
                        if (!history.ContainsKey(productId)) history[productId] = new Dictionary<int, int>();
                        history[productId][reader.GetInt32(1)] = reader.GetInt32(2);
                    }
            }

            var locations = LoadQuickPurchaseLocations(true);
            foreach (var product in products)
            {
                var compatible = locations.Where(l => !product.StorageConditionId.HasValue ||
                    l.StorageConditionId == product.StorageConditionId).ToList();
                Dictionary<int, int> counts;
                if (history.TryGetValue(product.Id, out counts))
                {
                    var ranked = compatible.Select(l => new { Id = Convert.ToInt32(l.Value), Count = counts.ContainsKey(Convert.ToInt32(l.Value)) ? counts[Convert.ToInt32(l.Value)] : 0 })
                        .Where(l => l.Count > 0).OrderByDescending(l => l.Count).ToList();
                    if (ranked.Count > 0)
                    {
                        if (ranked.Count == 1 || ranked[0].Count > ranked[1].Count)
                            product.RecommendedLocationId = ranked[0].Id;
                        continue;
                    }
                }
                if (product.StorageConditionId.HasValue && compatible.Count == 1)
                    product.RecommendedLocationId = Convert.ToInt32(compatible[0].Value);
            }
        }

        public static List<LookupOption> LoadQuickPurchaseLocations(bool warehouseOnly = false)
        {
            var result = new List<LookupOption>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT CAST(sl." + PC("id_storage_location") + " AS NVARCHAR(100)), sl." + PC("location_name") + ", sl." + PC("id_storage_condition") +
                    " FROM " + PT("Storage_Locations") + " sl INNER JOIN " + PT("Location_Types") + " lt ON lt." + PC("id_location_type") + "=sl." + PC("id_location_type") +
                    " WHERE sl." + PC("is_active") + "=1 AND lt." + PC("can_store_stock") + "=1 AND lt." + PC("is_quarantine") + "=0 AND lt." + PC("type_code") + "<>'IN_TRANSIT'" +
                    (warehouseOnly ? " AND lt." + PC("can_sell_from") + "=0" : "") + " ORDER BY sl." + PC("location_name") + ";";
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new LookupOption { Value = reader.GetString(0), Caption = reader.GetString(1), StorageConditionId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2) });
            }
            return result;
        }

        public static List<LookupOption> LoadQuickPurchaseTaxRates()
        {
            var result = new List<LookupOption>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT CAST(" + PC("id_tax_rate") + " AS NVARCHAR(100)), CONCAT(" + PC("tax_name") +
                    ", N' (', " + PC("rate_percent") + ", N'%)') FROM " + PT("Tax_Rates") +
                    " WHERE " + PC("valid_from") + "<=CONVERT(date,GETDATE()) AND (" + PC("valid_to") + " IS NULL OR " + PC("valid_to") + ">=CONVERT(date,GETDATE())) ORDER BY " + PC("tax_name") + ";";
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new LookupOption { Value = reader.GetString(0), Caption = reader.GetString(1) });
            }
            return result;
        }

        public static List<OpenCashShiftOption> LoadOpenCashShifts()
        {
            var result = new List<OpenCashShiftOption>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT cs." + PC("id_cash_shift") + ", CONCAT(cr." + PC("register_code") + ", N' · ', e." + PC("last_name") +
                    ", N' ', e." + PC("first_name") + ", N' · ', CONVERT(NVARCHAR(16), cs." + PC("opened_at") + ", 120)), cr." + PC("id_storage_location") +
                    " FROM " + PT("Cash_Shifts") + " cs INNER JOIN " + PT("Cash_Registers") + " cr ON cr." + PC("id_cash_register") + "=cs." + PC("id_cash_register") +
                    " INNER JOIN " + PT("Employees") + " e ON e." + PC("id_employee") + "=cs." + PC("id_cashier_employee") +
                    " WHERE cs." + PC("closed_at") + " IS NULL AND cr." + PC("is_active") + "=1 AND cs." + PC("id_cashier_employee") + "=@employee ORDER BY cs." + PC("opened_at") + " DESC;";
                command.Parameters.AddWithValue("@employee",StoreSession.EmployeeId);
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new OpenCashShiftOption { Id = reader.GetInt32(0), Caption = reader.GetString(1), StorageLocationId = reader.GetInt32(2) });
            }
            return result;
        }

        public static List<QuickCashRegisterOption> LoadQuickCashRegisters()
        {
            var result = new List<QuickCashRegisterOption>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT cr." + PC("id_cash_register") + ", CONCAT(cr." + PC("register_code") + ", N' · ', sl." + PC("location_name") + ") " +
                    "FROM " + PT("Cash_Registers") + " cr INNER JOIN " + PT("Storage_Locations") + " sl ON sl." + PC("id_storage_location") + "=cr." + PC("id_storage_location") +
                    " INNER JOIN " + PT("Location_Types") + " lt ON lt." + PC("id_location_type") + "=sl." + PC("id_location_type") +
                    " WHERE cr." + PC("is_active") + "=1 AND sl." + PC("is_active") + "=1 AND lt." + PC("can_sell_from") + "=1 AND lt." + PC("is_quarantine") + "=0 ORDER BY cr." + PC("register_code") + ";";
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new QuickCashRegisterOption { Id = reader.GetInt32(0), Caption = reader.GetString(1) });
            }
            return result;
        }

        public static List<QuickOpenCashShiftRecord> LoadQuickOpenCashShifts()
        {
            var result = new List<QuickOpenCashShiftRecord>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT cs." + PC("id_cash_shift") + ", cr." + PC("register_code") + ", CONCAT(e." + PC("last_name") + ", N' ', e." + PC("first_name") + "), cs." + PC("opened_at") + ", cs." + PC("opening_cash") +
                    " FROM " + PT("Cash_Shifts") + " cs INNER JOIN " + PT("Cash_Registers") + " cr ON cr." + PC("id_cash_register") + "=cs." + PC("id_cash_register") +
                    " INNER JOIN " + PT("Employees") + " e ON e." + PC("id_employee") + "=cs." + PC("id_cashier_employee") +
                    " WHERE cs." + PC("closed_at") + " IS NULL AND cr." + PC("is_active") + "=1 AND (@manager=1 OR cs." + PC("id_cashier_employee") + "=@employee) ORDER BY cs." + PC("opened_at") + " DESC;";
                command.Parameters.AddWithValue("@employee",StoreSession.EmployeeId);
                command.Parameters.AddWithValue("@manager",StoreSession.IsManager);
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new QuickOpenCashShiftRecord
                    {
                        Id = reader.GetInt32(0), RegisterCaption = reader.GetString(1), CashierCaption = reader.GetString(2),
                        OpenedAt = reader.GetDateTime(3), OpeningCash = reader.GetDecimal(4)
                    });
            }
            return result;
        }

        public static int OpenQuickCashShift(int registerId, int employeeId, decimal openingCash)
        {
            StoreSession.DemandCash(); employeeId = StoreSession.EmployeeId;
            if (registerId <= 0 || employeeId <= 0) throw new InvalidOperationException("Выберите кассу и кассира.");
            if (openingCash < 0) throw new InvalidOperationException("Начальная сумма в кассе не может быть отрицательной.");
            UsesRussianPhysicalSchema();
            using (var connection = OpenEntityConnection())
            {
                var store = GetStoreConnection(connection);
                using (var transaction = store.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "IF NOT EXISTS (SELECT 1 FROM " + PT("Cash_Registers") + " cr INNER JOIN " + PT("Storage_Locations") + " sl ON sl." + PC("id_storage_location") + "=cr." + PC("id_storage_location") +
                                " INNER JOIN " + PT("Location_Types") + " lt ON lt." + PC("id_location_type") + "=sl." + PC("id_location_type") +
                                " WHERE cr." + PC("id_cash_register") + "=@register AND cr." + PC("is_active") + "=1 AND sl." + PC("is_active") + "=1 AND lt." + PC("can_sell_from") + "=1 AND lt." + PC("is_quarantine") + "=0) " +
                                "THROW 51160,N'Выбранная касса не найдена, отключена или привязана к неподходящей зоне.',1; " +
                                "IF NOT EXISTS (SELECT 1 FROM " + PT("Employees") + " WHERE " + PC("id_employee") + "=@employee AND " + PC("dismissed_at") + " IS NULL) " +
                                "THROW 51161,N'Выбранный сотрудник не найден или уволен.',1; " +
                                "IF EXISTS (SELECT 1 FROM " + PT("Cash_Shifts") + " WITH (UPDLOCK,HOLDLOCK) WHERE " + PC("id_cash_register") + "=@register AND " + PC("closed_at") + " IS NULL) " +
                                "THROW 51162,N'На этой кассе уже открыта смена. Сначала закройте её.',1; " +
                                "INSERT INTO " + PT("Cash_Shifts") + " (" + PC("id_cash_register") + ", " + PC("id_cashier_employee") + ", " + PC("opening_cash") + ") " +
                                "OUTPUT INSERTED." + PC("id_cash_shift") + " VALUES (@register,@employee,@cash);";
                            command.Parameters.Add("@register", SqlDbType.Int).Value = registerId;
                            command.Parameters.Add("@employee", SqlDbType.Int).Value = employeeId;
                            command.Parameters.Add("@cash", SqlDbType.Decimal).Value = openingCash;
                            command.Parameters["@cash"].Precision = 18; command.Parameters["@cash"].Scale = 2;
                            int shiftId = Convert.ToInt32(command.ExecuteScalar());
                            transaction.Commit();
                            return shiftId;
                        }
                    }
                    catch (SqlException ex)
                    {
                        try { transaction.Rollback(); } catch { }
                        throw new InvalidOperationException(TranslateSqlError(ex), ex);
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public static void CloseQuickCashShift(int shiftId, decimal closingCash)
        {
            StoreSession.DemandCash();
            if (shiftId <= 0) throw new InvalidOperationException("Выберите открытую кассовую смену.");
            if (closingCash < 0) throw new InvalidOperationException("Фактическая сумма в кассе не может быть отрицательной.");
            UsesRussianPhysicalSchema();
            using (var connection = OpenEntityConnection())
            {
                var store = GetStoreConnection(connection);
                using (var transaction = store.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "IF NOT EXISTS (SELECT 1 FROM " + PT("Cash_Shifts") + " WITH (UPDLOCK,HOLDLOCK) WHERE " + PC("id_cash_shift") + "=@shift AND " + PC("closed_at") + " IS NULL AND (@manager=1 OR " + PC("id_cashier_employee") + "=@employee)) " +
                                "THROW 51163,N'Смена уже закрыта или не найдена.',1; " +
                                "IF EXISTS (SELECT 1 FROM " + PT("Sales") + " WHERE " + PC("id_cash_shift") + "=@shift AND " + PC("status") + "=N'Draft') " +
                                "THROW 51164,N'Нельзя закрыть смену: в ней остались незавершённые чеки. Завершите или отмените их.',1; " +
                                "UPDATE " + PT("Cash_Shifts") + " SET " + PC("closed_at") + "=SYSDATETIME(), " + PC("closing_cash") + "=@cash WHERE " + PC("id_cash_shift") + "=@shift AND " + PC("closed_at") + " IS NULL;";
                            command.Parameters.Add("@shift", SqlDbType.Int).Value = shiftId;
                            command.Parameters.AddWithValue("@employee",StoreSession.EmployeeId); command.Parameters.AddWithValue("@manager",StoreSession.IsManager);
                            command.Parameters.Add("@cash", SqlDbType.Decimal).Value = closingCash;
                            command.Parameters["@cash"].Precision = 18; command.Parameters["@cash"].Scale = 2;
                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch (SqlException ex)
                    {
                        try { transaction.Rollback(); } catch { }
                        throw new InvalidOperationException(TranslateSqlError(ex), ex);
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public static List<QuickSalePriceOption> LoadQuickSalePrices(int productId)
        {
            var result = new List<QuickSalePriceOption>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT pp." + PC("id_product_price") + ", pp." + PC("unit_sale_price") + ", CONCAT(pp." + PC("unit_sale_price") +
                    ", N' руб. · ', tr." + PC("tax_name") + ") FROM " + PT("Product_Prices") + " pp INNER JOIN " + PT("Tax_Rates") + " tr ON tr." + PC("id_tax_rate") + "=pp." + PC("id_tax_rate") +
                    " WHERE pp." + PC("id_product") + "=@product AND pp." + PC("valid_from") + "<=SYSDATETIME() AND pp." + PC("valid_to") + " IS NULL" +
                    " AND tr." + PC("valid_from") + "<=CONVERT(date,GETDATE()) AND (tr." + PC("valid_to") + " IS NULL OR tr." + PC("valid_to") + ">=CONVERT(date,GETDATE())) ORDER BY pp." + PC("valid_from") + " DESC;";
                command.Parameters.Add("@product", SqlDbType.Int).Value = productId;
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new QuickSalePriceOption { Id = reader.GetInt32(0), UnitPrice = reader.GetDecimal(1), Caption = reader.GetString(2) });
            }
            return result;
        }

        public static QuickSaleResult CreateAndPostQuickSale(int cashShiftId, int paymentTypeId, IList<QuickSaleLine> lines, decimal? expectedTotal = null)
        {
            StoreSession.DemandCash();
            if (lines == null || lines.Count == 0) throw new InvalidOperationException("Добавьте хотя бы один товар в чек.");
            foreach (var line in lines)
            {
                if (line.ProductId <= 0 || line.ProductPriceId <= 0 || line.Quantity <= 0 || line.DiscountPercent < 0 || line.DiscountPercent >= 100)
                    throw new InvalidOperationException("Проверьте товары, количество и скидки в чеке.");
            }

            UsesRussianPhysicalSchema();
            string saleNumber = "SALE-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            using (var connection = OpenEntityConnection())
            {
                var store = GetStoreConnection(connection);
                using (var transaction = store.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        int root = Convert.ToInt32(StoreScalar(store,transaction,@"SELECT COALESCE(MAX(cr.id_storage_location),0) FROM dbo.Cash_Shifts cs WITH(UPDLOCK,HOLDLOCK) JOIN dbo.Cash_Registers cr ON cr.id_cash_register=cs.id_cash_register WHERE cs.id_cash_shift=@shift AND cs.id_cashier_employee=@employee AND cs.closed_at IS NULL AND cr.is_active=1;",P("@shift",cashShiftId),P("@employee",StoreSession.EmployeeId)));
                        if(root==0) throw new InvalidOperationException("Откройте свою кассовую смену.");
                        foreach(var line in lines)
                            if(Convert.ToInt32(StoreScalar(store,transaction,@";WITH zones AS (SELECT id_storage_location FROM dbo.Storage_Locations WHERE id_storage_location=@root AND is_active=1 UNION ALL SELECT l.id_storage_location FROM dbo.Storage_Locations l JOIN zones z ON z.id_storage_location=l.parent_location_id WHERE l.is_active=1) SELECT COUNT(*) FROM zones WHERE id_storage_location=@location;",P("@root",root),P("@location",line.StorageLocationId)))!=1) throw new InvalidOperationException("Партия находится вне зоны этой кассы.");
                        int saleId;
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "INSERT INTO " + PT("Sales") + " (" + PC("sale_number") + ", " + PC("id_cash_shift") +
                                ") OUTPUT INSERTED." + PC("id_sale") + " VALUES (@number,@shift);";
                            command.Parameters.Add("@number", SqlDbType.NVarChar, 40).Value = saleNumber;
                            command.Parameters.Add("@shift", SqlDbType.Int).Value = cashShiftId;
                            saleId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        foreach (var line in lines)
                        {
                            using (var command = store.CreateCommand())
                            {
                                command.Transaction = transaction;
                                command.CommandType = CommandType.StoredProcedure;
                                command.CommandText = "dbo.usp_AddSaleItemFEFO";
                                command.Parameters.Add("@SaleId", SqlDbType.Int).Value = saleId;
                                command.Parameters.Add("@ProductId", SqlDbType.Int).Value = line.ProductId;
                                command.Parameters.Add("@StorageLocationId", SqlDbType.Int).Value = line.StorageLocationId;
                                command.Parameters.Add("@ProductPriceId", SqlDbType.Int).Value = line.ProductPriceId;
                                command.Parameters.Add("@Quantity", SqlDbType.Decimal).Value = line.Quantity;
                                command.Parameters["@Quantity"].Precision = 18; command.Parameters["@Quantity"].Scale = 3;
                                command.Parameters.Add("@DiscountPercent", SqlDbType.Decimal).Value = line.DiscountPercent;
                                command.Parameters["@DiscountPercent"].Precision = 5; command.Parameters["@DiscountPercent"].Scale = 2;
                                command.ExecuteNonQuery();
                            }
                        }

                        decimal paymentAmount;
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "SELECT COALESCE(SUM(ROUND(si." + PC("quantity") + " * pp." + PC("unit_sale_price") + " * (1 - si." + PC("discount_percent") + " / 100.0), 2)), 0)" +
                                " FROM " + PT("Sales_Items") + " si INNER JOIN " + PT("Product_Prices") + " pp ON pp." + PC("id_product_price") + "=si." + PC("id_product_price") +
                                " WHERE si." + PC("id_sale") + "=@sale;";
                            command.Parameters.Add("@sale", SqlDbType.Int).Value = saleId;
                            paymentAmount = Convert.ToDecimal(command.ExecuteScalar());
                        }
                        if(expectedTotal.HasValue && paymentAmount!=expectedTotal.Value) throw new InvalidOperationException("Цена или распределение по партиям изменились. Обновите чек и проверьте сумму.");
                        if (paymentAmount <= 0) throw new InvalidOperationException("Сумма чека должна быть больше нуля. Проверьте розничные цены товаров.");

                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "INSERT INTO " + PT("Sale_Payments") + " (" + PC("id_sale") + ", " + PC("id_payment_type") + ", " + PC("amount") +
                                ") VALUES (@sale,@type,@amount);";
                            command.Parameters.Add("@sale", SqlDbType.Int).Value = saleId;
                            command.Parameters.Add("@type", SqlDbType.Int).Value = paymentTypeId;
                            command.Parameters.Add("@amount", SqlDbType.Decimal).Value = paymentAmount;
                            command.Parameters["@amount"].Precision = 18; command.Parameters["@amount"].Scale = 2;
                            command.ExecuteNonQuery();
                        }

                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandType = CommandType.StoredProcedure;
                            command.CommandText = "dbo.usp_PostSale";
                            command.Parameters.Add("@SaleId", SqlDbType.Int).Value = saleId;
                            command.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return new QuickSaleResult { SaleNumber = saleNumber, Total = paymentAmount, LineCount = lines.Count };
                    }
                    catch (SqlException ex)
                    {
                        try { transaction.Rollback(); } catch { }
                        throw new InvalidOperationException(TranslateSqlError(ex), ex);
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public static List<LookupOption> LoadQuickOperationLocations(bool includeQuarantine)
        {
            var result = new List<LookupOption>();
            string quarantineFilter = includeQuarantine ? string.Empty : " AND lt." + PC("is_quarantine") + "=0";
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT CAST(sl." + PC("id_storage_location") + " AS NVARCHAR(100)), sl." + PC("location_name") +
                    " FROM " + PT("Storage_Locations") + " sl INNER JOIN " + PT("Location_Types") + " lt ON lt." + PC("id_location_type") + "=sl." + PC("id_location_type") +
                    " WHERE sl." + PC("is_active") + "=1 AND lt." + PC("can_store_stock") + "=1 AND lt." + PC("type_code") + "<>N'IN_TRANSIT'" + quarantineFilter +
                    " ORDER BY sl." + PC("location_name") + ";";
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new LookupOption { Value = reader.GetString(0), Caption = reader.GetString(1) });
            }
            return result;
        }

        public static List<StockLotOption> LoadQuickStockLots(int locationId, bool expiredOnly)
        {
            var result = new List<StockLotOption>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT sb.id_lot_receipt_item, sb.id_storage_location, CONCAT(p." + PC("product_name") +
                    ", N' · партия ', pb." + PC("batch_code") + ", CASE WHEN pb." + PC("expiry_date") + " IS NULL THEN N'' ELSE CONCAT(N' · годен до ', CONVERT(NVARCHAR(10),pb." + PC("expiry_date") + ",104)) END, " +
                    "N' · остаток ', sb.quantity_on_hand), sb.quantity_on_hand, pb." + PC("expiry_date") +
                    " FROM dbo.View_StockBalance sb INNER JOIN " + PT("Goods_Receipt_Items") + " gri ON gri." + PC("id_goods_receipt_item") + "=sb.id_lot_receipt_item" +
                    " INNER JOIN " + PT("Product_Batches") + " pb ON pb." + PC("id_product_batch") + "=gri." + PC("id_product_batch") +
                    " INNER JOIN " + PT("Products") + " p ON p." + PC("id_product") + "=pb." + PC("id_product") +
                    " INNER JOIN " + PT("Storage_Locations") + " sl ON sl." + PC("id_storage_location") + "=sb.id_storage_location" +
                    " INNER JOIN " + PT("Location_Types") + " lt ON lt." + PC("id_location_type") + "=sl." + PC("id_location_type") +
                    " WHERE sb.id_storage_location=@location AND sb.quantity_on_hand>0 AND sl." + PC("is_active") + "=1 AND lt." + PC("can_store_stock") + "=1" +
                    " AND (@expired=0 OR pb." + PC("expiry_date") + "<CONVERT(date,GETDATE()))" +
                    " ORDER BY CASE WHEN pb." + PC("expiry_date") + " IS NULL THEN 1 ELSE 0 END, pb." + PC("expiry_date") + ", p." + PC("product_name") + ", pb." + PC("batch_code") + ";";
                command.Parameters.Add("@location", SqlDbType.Int).Value = locationId;
                command.Parameters.Add("@expired", SqlDbType.Bit).Value = expiredOnly;
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read()) result.Add(new StockLotOption
                    {
                        ReceiptItemId = reader.GetInt32(0),
                        StorageLocationId = reader.GetInt32(1),
                        Caption = reader.GetString(2),
                        AvailableQuantity = reader.GetDecimal(3),
                        ExpiryDate = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4)
                    });
                }
            }
            return result;
        }

        public static List<QuickWriteoffReasonOption> LoadQuickWriteoffReasons()
        {
            var result = new List<QuickWriteoffReasonOption>();
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "SELECT " + PC("id_writeoff_reason") + ", " + PC("reason_name") + ", " + PC("is_expiry_reason") + ", " + PC("requires_approval") +
                    " FROM " + PT("Writeoff_Reasons") + " ORDER BY " + PC("reason_name") + ";";
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(new QuickWriteoffReasonOption
                    {
                        Id = reader.GetInt32(0),
                        Caption = reader.GetString(1),
                        IsExpiryReason = reader.GetBoolean(2),
                        RequiresApproval = reader.GetBoolean(3)
                    });
            }
            return result;
        }

        public static QuickStockOperationResult CreateAndPostQuickTransfer(int employeeId, int sourceLocationId, int destinationLocationId, IList<QuickTransferLine> lines)
        {
            StoreSession.DemandStock(); employeeId = StoreSession.EmployeeId;
            if (employeeId <= 0 || sourceLocationId <= 0 || destinationLocationId <= 0 || sourceLocationId == destinationLocationId)
                throw new InvalidOperationException("Проверьте сотрудника, исходную и целевую зоны. Зоны должны различаться.");
            if (lines == null || lines.Count == 0) throw new InvalidOperationException("Добавьте хотя бы одну позицию для перемещения.");
            foreach (var line in lines)
                if (line.ReceiptItemId <= 0 || line.Quantity <= 0 || line.Quantity > line.AvailableQuantity)
                    throw new InvalidOperationException("Количество перемещения должно быть больше нуля и не превышать остаток партии.");

            UsesRussianPhysicalSchema();
            string transferNumber = "TR-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 5).ToUpperInvariant();
            using (var connection = OpenEntityConnection())
            {
                var store = GetStoreConnection(connection);
                using (var transaction = store.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        int transitLocationId;
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "SELECT TOP(1) sl." + PC("id_storage_location") + " FROM " + PT("Storage_Locations") + " sl INNER JOIN " + PT("Location_Types") +
                                " lt ON lt." + PC("id_location_type") + "=sl." + PC("id_location_type") + " WHERE sl." + PC("is_active") + "=1 AND lt." + PC("type_code") + "=N'IN_TRANSIT' ORDER BY sl." + PC("id_storage_location") + ";";
                            object transit = command.ExecuteScalar();
                            if (transit == null || transit == DBNull.Value) throw new InvalidOperationException("В системе не настроена зона «Товар в пути».");
                            transitLocationId = Convert.ToInt32(transit);
                        }

                        int transferId;
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "INSERT INTO " + PT("Inventory_Transfers") + " (" + PC("transfer_number") + ", " + PC("id_transit_location") + ", " + PC("created_by_employee_id") +
                                ") OUTPUT INSERTED." + PC("id_inventory_transfer") + " VALUES (@number,@transit,@employee);";
                            command.Parameters.Add("@number", SqlDbType.NVarChar, 40).Value = transferNumber;
                            command.Parameters.Add("@transit", SqlDbType.Int).Value = transitLocationId;
                            command.Parameters.Add("@employee", SqlDbType.Int).Value = employeeId;
                            transferId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        foreach (var line in lines)
                        {
                            using (var command = store.CreateCommand())
                            {
                                command.Transaction = transaction;
                                command.CommandText = "INSERT INTO " + PT("Inventory_Transfer_Items") + " (" + PC("id_inventory_transfer") + ", " + PC("id_goods_receipt_item") + ", " +
                                    PC("from_storage_location_id") + ", " + PC("to_storage_location_id") + ", " + PC("quantity") + ") VALUES (@transfer,@receiptItem,@from,@to,@quantity);";
                                command.Parameters.Add("@transfer", SqlDbType.Int).Value = transferId;
                                command.Parameters.Add("@receiptItem", SqlDbType.Int).Value = line.ReceiptItemId;
                                command.Parameters.Add("@from", SqlDbType.Int).Value = sourceLocationId;
                                command.Parameters.Add("@to", SqlDbType.Int).Value = destinationLocationId;
                                command.Parameters.Add("@quantity", SqlDbType.Decimal).Value = line.Quantity;
                                command.Parameters["@quantity"].Precision = 18; command.Parameters["@quantity"].Scale = 3;
                                command.ExecuteNonQuery();
                            }
                        }

                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction; command.CommandType = CommandType.StoredProcedure; command.CommandText = "dbo.usp_SendInventoryTransfer";
                            command.Parameters.Add("@TransferId", SqlDbType.Int).Value = transferId;
                            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employeeId;
                            command.ExecuteNonQuery();
                        }
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction; command.CommandType = CommandType.StoredProcedure; command.CommandText = "dbo.usp_ReceiveInventoryTransfer";
                            command.Parameters.Add("@TransferId", SqlDbType.Int).Value = transferId;
                            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employeeId;
                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                        return new QuickStockOperationResult { DocumentNumber = transferNumber, LineCount = lines.Count };
                    }
                    catch (SqlException ex)
                    {
                        try { transaction.Rollback(); } catch { }
                        throw new InvalidOperationException(TranslateSqlError(ex), ex);
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public static QuickStockOperationResult CreateAndPostQuickWriteoff(int reasonId, int employeeId, IList<QuickWriteoffLine> lines)
        {
            StoreSession.DemandStock(); employeeId = StoreSession.EmployeeId;
            if (reasonId <= 0 || employeeId <= 0) throw new InvalidOperationException("Выберите причину списания и ответственного сотрудника.");
            if (lines == null || lines.Count == 0) throw new InvalidOperationException("Добавьте хотя бы одну позицию для списания.");
            foreach (var line in lines)
                if (line.ReceiptItemId <= 0 || line.StorageLocationId <= 0 || line.Quantity <= 0 || line.Quantity > line.AvailableQuantity)
                    throw new InvalidOperationException("Количество списания должно быть больше нуля и не превышать остаток партии.");

            UsesRussianPhysicalSchema();
            string writeoffNumber = "WO-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 5).ToUpperInvariant();
            using (var connection = OpenEntityConnection())
            {
                var store = GetStoreConnection(connection);
                using (var transaction = store.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        bool post = StoreSession.IsManager || Convert.ToInt32(StoreScalar(store,transaction,"SELECT CONVERT(int,requires_approval) FROM dbo.Writeoff_Reasons WHERE id_writeoff_reason=@reason;",P("@reason",reasonId)))==0;
                        int writeoffId;
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "INSERT INTO " + PT("Inventory_Writeoffs") + " (" + PC("writeoff_number") + ", " + PC("id_writeoff_reason") + ", " + PC("created_by_employee_id") +
                                ") OUTPUT INSERTED." + PC("id_writeoff") + " VALUES (@number,@reason,@employee);";
                            command.Parameters.Add("@number", SqlDbType.NVarChar, 40).Value = writeoffNumber;
                            command.Parameters.Add("@reason", SqlDbType.Int).Value = reasonId;
                            command.Parameters.Add("@employee", SqlDbType.Int).Value = employeeId;
                            writeoffId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        foreach (var line in lines)
                        {
                            using (var command = store.CreateCommand())
                            {
                                command.Transaction = transaction;
                                command.CommandText = "INSERT INTO " + PT("Inventory_Writeoff_Items") + " (" + PC("id_writeoff") + ", " + PC("id_goods_receipt_item") + ", " +
                                    PC("id_storage_location") + ", " + PC("quantity") + ") VALUES (@writeoff,@receiptItem,@location,@quantity);";
                                command.Parameters.Add("@writeoff", SqlDbType.Int).Value = writeoffId;
                                command.Parameters.Add("@receiptItem", SqlDbType.Int).Value = line.ReceiptItemId;
                                command.Parameters.Add("@location", SqlDbType.Int).Value = line.StorageLocationId;
                                command.Parameters.Add("@quantity", SqlDbType.Decimal).Value = line.Quantity;
                                command.Parameters["@quantity"].Precision = 18; command.Parameters["@quantity"].Scale = 3;
                                command.ExecuteNonQuery();
                            }
                        }

                        if(post) using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction; command.CommandType = CommandType.StoredProcedure; command.CommandText = "dbo.usp_StorePostWriteoff";
                            command.Parameters.Add("@WriteoffId", SqlDbType.Int).Value = writeoffId;
                            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employeeId;
                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                        return new QuickStockOperationResult { DocumentNumber = writeoffNumber, LineCount = lines.Count, Posted = post };
                    }
                    catch (SqlException ex)
                    {
                        try { transaction.Rollback(); } catch { }
                        throw new InvalidOperationException(TranslateSqlError(ex), ex);
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public static int CreateQuickProduct(string sku, string productName, int categoryId, int unitId, bool requiresExpiryTracking, int? shelfLifeDays, string barcode, int supplierId, int? storageConditionId)
        {
            StoreSession.DemandStock();
            if (string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(productName))
                throw new InvalidOperationException("Укажите артикул и название товара.");
            if (requiresExpiryTracking && (!shelfLifeDays.HasValue || shelfLifeDays.Value <= 0))
                throw new InvalidOperationException("Для товара с контролем срока годности укажите срок хранения в днях.");

            using (var connection = OpenEntityConnection())
            using (var transaction = GetStoreConnection(connection).BeginTransaction())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "INSERT INTO " + PT("Products") + " (" + PC("sku") + ", " + PC("barcode") + ", " + PC("product_name") +
                    ", " + PC("id_product_category") + ", " + PC("id_unit") + ", " + PC("id_storage_condition") + ", " + PC("default_shelf_life_days") + ", " + PC("requires_expiry_tracking") +
                    ") OUTPUT INSERTED." + PC("id_product") + " VALUES (@sku,@barcode,@name,@category,@unit,@condition,@shelf,@expiry);";
                command.Parameters.Add("@sku", SqlDbType.NVarChar, 50).Value = sku.Trim();
                command.Parameters.Add("@barcode", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(barcode) ? (object)DBNull.Value : barcode.Trim();
                command.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = productName.Trim();
                command.Parameters.Add("@category", SqlDbType.Int).Value = categoryId;
                command.Parameters.Add("@unit", SqlDbType.Int).Value = unitId;
                command.Parameters.Add("@condition", SqlDbType.Int).Value = storageConditionId.HasValue ? (object)storageConditionId.Value : DBNull.Value;
                command.Parameters.Add("@shelf", SqlDbType.Int).Value = shelfLifeDays.HasValue ? (object)shelfLifeDays.Value : DBNull.Value;
                command.Parameters.Add("@expiry", SqlDbType.Bit).Value = requiresExpiryTracking;
                try
                {
                    int productId = Convert.ToInt32(command.ExecuteScalar());
                    command.Parameters.Clear();
                    command.CommandText = "INSERT INTO " + PT("Supplier_Products") + " (" + PC("id_supplier") + ", " + PC("id_product") +
                        ") SELECT " + PC("id_supplier") + ", @product FROM " + PT("Suppliers") + " WHERE " + PC("id_supplier") +
                        "=@supplier AND " + PC("is_active") + "=1;";
                    command.Parameters.Add("@supplier", SqlDbType.Int).Value = supplierId;
                    command.Parameters.Add("@product", SqlDbType.Int).Value = productId;
                    if (command.ExecuteNonQuery() != 1) throw new InvalidOperationException("Поставщик недоступен.");
                    transaction.Commit();
                    return productId;
                }
                catch (SqlException ex) { throw new InvalidOperationException(TranslateSqlError(ex), ex); }
            }
        }

        public static int CreateQuickSupplier(string supplierName, string address, string phone, string taxNumber)
        {
            StoreSession.DemandStock();
            if (string.IsNullOrWhiteSpace(supplierName) || string.IsNullOrWhiteSpace(address))
                throw new InvalidOperationException("Укажите название поставщика и его адрес.");
            using (var connection = OpenEntityConnection())
            using (var command = GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText = "INSERT INTO " + PT("Suppliers") + " (" + PC("supplier_name") + ", " + PC("address") + ", " + PC("phone") + ", " + PC("tax_number") +
                    ") OUTPUT INSERTED." + PC("id_supplier") + " VALUES (@name,@address,@phone,@tax);";
                command.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = supplierName.Trim();
                command.Parameters.Add("@address", SqlDbType.NVarChar, 250).Value = address.Trim();
                command.Parameters.Add("@phone", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone.Trim();
                command.Parameters.Add("@tax", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(taxNumber) ? (object)DBNull.Value : taxNumber.Trim();
                try { return Convert.ToInt32(command.ExecuteScalar()); }
                catch (SqlException ex) { throw new InvalidOperationException(TranslateSqlError(ex), ex); }
            }
        }

        public static PurchaseReceiptResult CreateAndPostPurchaseReceipt(int supplierId, int employeeId, int taxRateId,
            string supplierDocumentNumber, IList<PurchaseReceiptLine> lines)
        {
            StoreSession.DemandStock(); employeeId = StoreSession.EmployeeId;
            UsesRussianPhysicalSchema();
            if (lines == null || lines.Count == 0) throw new InvalidOperationException("Добавьте хотя бы одну товарную позицию.");
            foreach (var line in lines)
            {
                if (line.ProductId <= 0 || line.LocationId <= 0 || line.Quantity <= 0 || line.PurchasePrice < 0)
                    throw new InvalidOperationException("Проверьте товар, количество и закупочную цену во всех строках.");
                if (line.RequiresExpiryTracking && !line.ExpiryDate.HasValue)
                    throw new InvalidOperationException("Для товара «" + line.ProductCaption + "» обязателен срок годности.");
                if (line.ManufactureDate.HasValue && line.ExpiryDate.HasValue && line.ExpiryDate.Value.Date < line.ManufactureDate.Value.Date)
                    throw new InvalidOperationException("Срок годности не может быть раньше даты производства: " + line.ProductCaption);
            }

            string orderNumber = "PO-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture);
            string receiptNumber = "GR-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture);
            using (var connection = OpenEntityConnection())
            {
                var store = GetStoreConnection(connection);
                using (var transaction = store.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        int orderId;
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "INSERT INTO " + PT("Purchase_Orders") + " (" + PC("order_number") + ", " + PC("id_supplier") + ", " + PC("created_by_employee_id") +
                                ") OUTPUT INSERTED." + PC("id_purchase_order") + " VALUES (@number,@supplier,@employee);";
                            command.Parameters.Add("@number", SqlDbType.NVarChar, 40).Value = orderNumber;
                            command.Parameters.Add("@supplier", SqlDbType.Int).Value = supplierId;
                            command.Parameters.Add("@employee", SqlDbType.Int).Value = employeeId;
                            orderId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        int receiptId;
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = "INSERT INTO " + PT("Goods_Receipts") + " (" + PC("receipt_number") + ", " + PC("id_purchase_order") + ", " + PC("supplier_document_number") + ", " + PC("created_by_employee_id") +
                                ") OUTPUT INSERTED." + PC("id_goods_receipt") + " VALUES (@number,@order,@supplierDoc,@employee);";
                            command.Parameters.Add("@number", SqlDbType.NVarChar, 40).Value = receiptNumber;
                            command.Parameters.Add("@order", SqlDbType.Int).Value = orderId;
                            command.Parameters.Add("@supplierDoc", SqlDbType.NVarChar, 80).Value = string.IsNullOrWhiteSpace(supplierDocumentNumber) ? (object)DBNull.Value : supplierDocumentNumber.Trim();
                            command.Parameters.Add("@employee", SqlDbType.Int).Value = employeeId;
                            receiptId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        int lineNumber = 0;
                        foreach (var line in lines)
                        {
                            lineNumber++;
                            using (var command = store.CreateCommand())
                            {
                                command.Transaction = transaction;
                                command.CommandText = "SELECT COUNT(*) FROM " + PT("Supplier_Products") + " sp WITH (UPDLOCK,HOLDLOCK)" +
                                    " INNER JOIN " + PT("Products") + " p WITH (UPDLOCK,HOLDLOCK) ON p." + PC("id_product") + "=sp." + PC("id_product") +
                                    " INNER JOIN " + PT("Suppliers") + " s WITH (UPDLOCK,HOLDLOCK) ON s." + PC("id_supplier") + "=sp." + PC("id_supplier") +
                                    " INNER JOIN " + PT("Storage_Locations") + " l WITH (UPDLOCK,HOLDLOCK) ON l." + PC("id_storage_location") + "=@location" +
                                    " INNER JOIN " + PT("Location_Types") + " t ON t." + PC("id_location_type") + "=l." + PC("id_location_type") +
                                    " WHERE sp." + PC("id_supplier") + "=@supplier AND sp." + PC("id_product") + "=@product AND p." + PC("is_active") +
                                    "=1 AND s." + PC("is_active") + "=1 AND l." + PC("is_active") + "=1 AND t." + PC("can_store_stock") +
                                    "=1 AND t." + PC("is_quarantine") + "=0 AND t." + PC("type_code") + "<>'IN_TRANSIT'" +
                                    " AND (p." + PC("id_storage_condition") + " IS NULL OR p." + PC("id_storage_condition") + "=l." + PC("id_storage_condition") + ");";
                                command.Parameters.Add("@supplier", SqlDbType.Int).Value = supplierId;
                                command.Parameters.Add("@product", SqlDbType.Int).Value = line.ProductId;
                                command.Parameters.Add("@location", SqlDbType.Int).Value = line.LocationId;
                                if (Convert.ToInt32(command.ExecuteScalar()) != 1)
                                    throw new InvalidOperationException("Товар «" + line.ProductCaption + "» больше не входит в ассортимент поставщика или место приёмки недоступно/не подходит по условиям хранения.");
                            }

                            int orderItemId;
                            using (var command = store.CreateCommand())
                            {
                                command.Transaction = transaction;
                                command.CommandText = "INSERT INTO " + PT("Purchase_Order_Items") + " (" + PC("id_purchase_order") + ", " + PC("id_product") + ", " + PC("line_number") + ", " + PC("quantity_ordered") + ", " + PC("agreed_purchase_price") +
                                    ") OUTPUT INSERTED." + PC("id_purchase_order_item") + " VALUES (@order,@product,@line,@quantity,@price);";
                                command.Parameters.Add("@order", SqlDbType.Int).Value = orderId;
                                command.Parameters.Add("@product", SqlDbType.Int).Value = line.ProductId;
                                command.Parameters.Add("@line", SqlDbType.Int).Value = lineNumber;
                                command.Parameters.Add("@quantity", SqlDbType.Decimal).Value = line.Quantity;
                                command.Parameters["@quantity"].Precision = 18; command.Parameters["@quantity"].Scale = 3;
                                command.Parameters.Add("@price", SqlDbType.Decimal).Value = line.PurchasePrice;
                                command.Parameters["@price"].Precision = 18; command.Parameters["@price"].Scale = 4;
                                orderItemId = Convert.ToInt32(command.ExecuteScalar());
                            }

                            StoreValidateQuantity(store,transaction,line.ProductId,line.Quantity);
                            int batchId = StoreFindOrCreateBatch(store,transaction,line.ProductId,line.BatchCode,line.ManufactureDate,line.ExpiryDate);

                            using (var command = store.CreateCommand())
                            {
                                command.Transaction = transaction;
                                command.CommandText = "INSERT INTO " + PT("Goods_Receipt_Items") + " (" + PC("id_goods_receipt") + ", " + PC("id_purchase_order_item") + ", " + PC("id_product_batch") + ", " +
                                    PC("id_storage_location") + ", " + PC("line_number") + ", " + PC("quantity_received") + ", " + PC("purchase_unit_price") + ", " + PC("id_tax_rate") +
                                    ") VALUES (@receipt,@orderItem,@batch,@location,@line,@quantity,@price,@tax);";
                                command.Parameters.Add("@receipt", SqlDbType.Int).Value = receiptId;
                                command.Parameters.Add("@orderItem", SqlDbType.Int).Value = orderItemId;
                                command.Parameters.Add("@batch", SqlDbType.Int).Value = batchId;
                                command.Parameters.Add("@location", SqlDbType.Int).Value = line.LocationId;
                                command.Parameters.Add("@line", SqlDbType.Int).Value = lineNumber;
                                command.Parameters.Add("@quantity", SqlDbType.Decimal).Value = line.Quantity;
                                command.Parameters["@quantity"].Precision = 18; command.Parameters["@quantity"].Scale = 3;
                                command.Parameters.Add("@price", SqlDbType.Decimal).Value = line.PurchasePrice;
                                command.Parameters["@price"].Precision = 18; command.Parameters["@price"].Scale = 4;
                                command.Parameters.Add("@tax", SqlDbType.Int).Value = taxRateId;
                                command.ExecuteNonQuery();
                            }
                        }

                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandType = CommandType.StoredProcedure;
                            command.CommandText = "dbo.usp_ApprovePurchaseOrder";
                            command.Parameters.Add("@PurchaseOrderId", SqlDbType.Int).Value = orderId;
                            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employeeId;
                            command.ExecuteNonQuery();
                        }
                        using (var command = store.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandType = CommandType.StoredProcedure;
                            command.CommandText = "dbo.usp_PostGoodsReceipt";
                            command.Parameters.Add("@GoodsReceiptId", SqlDbType.Int).Value = receiptId;
                            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employeeId;
                            command.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return new PurchaseReceiptResult { OrderNumber = orderNumber, ReceiptNumber = receiptNumber, LineCount = lines.Count };
                    }
                    catch (SqlException ex)
                    {
                        try { transaction.Rollback(); } catch { }
                        throw new InvalidOperationException(TranslateSqlError(ex), ex);
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        private static List<LookupOption> LoadFilteredLookup(string table,string idColumn,string captionColumn,string predicate)
        {
            EnsureTableKnown(table); var list=new List<LookupOption>();
            using(var connection=OpenEntityConnection()) using(var command=GetStoreConnection(connection).CreateCommand())
            {
                command.CommandText="SELECT CAST("+Q(idColumn)+" AS NVARCHAR(100)),CAST("+Q(captionColumn)+" AS NVARCHAR(250)) FROM dbo."+Q(table)+" WHERE "+predicate+" ORDER BY "+Q(captionColumn)+";";
                using(var reader=command.ExecuteReader()) while(reader.Read()) list.Add(new LookupOption{Value=reader.GetString(0),Caption=reader.GetString(1)});
            }
            return list;
        }

        public static void AddSaleItemFefo(int saleId,int productId,int locationId,int productPriceId,decimal quantity,decimal discountPercent)
        {
            using(var connection=OpenEntityConnection()) using(var command=GetStoreConnection(connection).CreateCommand())
            {
                command.CommandType=CommandType.StoredProcedure;command.CommandText="dbo.usp_AddSaleItemFEFO";
                command.Parameters.AddWithValue("@SaleId",saleId);command.Parameters.AddWithValue("@ProductId",productId);
                command.Parameters.AddWithValue("@StorageLocationId",locationId);command.Parameters.AddWithValue("@ProductPriceId",productPriceId);
                command.Parameters.AddWithValue("@Quantity",quantity);command.Parameters.AddWithValue("@DiscountPercent",discountPercent);
                try{command.ExecuteNonQuery();}catch(SqlException ex){throw new InvalidOperationException(TranslateSqlError(ex),ex);}
            }
        }

        public static void SetProductPrice(int productId,int taxRateId,decimal price,int employeeId,string comment)
        {
            StoreSession.DemandManager(); employeeId = StoreSession.EmployeeId;
            using(var connection=OpenEntityConnection()) using(var command=GetStoreConnection(connection).CreateCommand())
            {
                command.CommandType=CommandType.StoredProcedure;command.CommandText="dbo.usp_SetProductPrice";
                command.Parameters.AddWithValue("@ProductId",productId);command.Parameters.AddWithValue("@TaxRateId",taxRateId);
                command.Parameters.AddWithValue("@UnitSalePrice",price);command.Parameters.AddWithValue("@EmployeeId",employeeId);
                command.Parameters.Add(new SqlParameter("@Comment",SqlDbType.NVarChar,300){Value=string.IsNullOrWhiteSpace(comment)?(object)DBNull.Value:comment.Trim()});
                try{command.ExecuteNonQuery();}catch(SqlException ex){throw new InvalidOperationException(TranslateSqlError(ex),ex);}
            }
        }

        public static void SaveRecord(EntityDefinition entity, int? recordId, IDictionary<string,object> values, List<ColumnInfo> columns)
        {
            if(entity==null || !entity.IsEditable || entity.IsView) throw new InvalidOperationException("Этот раздел доступен только для просмотра.");
            if(string.IsNullOrEmpty(entity.IdColumn)) throw new InvalidOperationException("Для составного ключа пока доступен только просмотр.");
            EnsureDocumentHeaderDraft(entity,recordId);
            EnsureDraftEditable(entity,recordId,values);
            var writable=columns.Where(c=>!c.IsIdentity&&!c.IsComputed&&!string.Equals(c.SqlType,"timestamp",StringComparison.OrdinalIgnoreCase)&&!string.Equals(c.Name,"status",StringComparison.OrdinalIgnoreCase)&&values.ContainsKey(c.Name)&&!(recordId.HasValue&&values[c.Name]==null&&c.HasDefault)).ToList();
            if(writable.Count==0) throw new InvalidOperationException("Нет полей для сохранения.");
            foreach(var col in writable)
            {
                object val=values[col.Name];
                if(val==null && !col.IsNullable && !col.HasDefault)
                    throw new InvalidOperationException("Поле «"+col.Name+"» обязательно для заполнения.");
            }
            using(var connection=OpenEntityConnection())
            using(var command=GetStoreConnection(connection).CreateCommand())
            {
                if(recordId.HasValue)
                {
                    var sets=new List<string>(); int i=0;
                    foreach(var col in writable){string p="@p"+i++; sets.Add(Q(col.Name)+"="+p); command.Parameters.AddWithValue(p,values[col.Name]??DBNull.Value);}
                    command.Parameters.AddWithValue("@id",recordId.Value);
                    command.CommandText="UPDATE dbo."+Q(entity.TableName)+" SET "+string.Join(",",sets)+" WHERE "+Q(entity.IdColumn)+"=@id;";
                }
                else
                {
                    var included=writable.Where(c=>!(values[c.Name]==null&&c.HasDefault)).ToList();
                    if(included.Count==0) command.CommandText="INSERT dbo."+Q(entity.TableName)+" DEFAULT VALUES;";
                    else
                    {
                        var names=new List<string>();var pars=new List<string>();int i=0;
                        foreach(var col in included){string p="@p"+i++;names.Add(Q(col.Name));pars.Add(p);command.Parameters.AddWithValue(p,values[col.Name]??DBNull.Value);}
                        command.CommandText="INSERT dbo."+Q(entity.TableName)+" ("+string.Join(",",names)+") VALUES ("+string.Join(",",pars)+");";
                    }
                }
                try{command.ExecuteNonQuery();}
                catch(SqlException ex){throw new InvalidOperationException(TranslateSqlError(ex),ex);}
            }
        }

        private static void EnsureDocumentHeaderDraft(EntityDefinition entity,int? id)
        {
            if(!id.HasValue) return;
            string table=entity.TableName;
            string[] workflowHeaders={"Purchase_Orders","Goods_Receipts","Sales","Inventory_Transfers","Inventory_Writeoffs","Stocktakes","Sales_Returns","Supplier_Returns"};
            if(!workflowHeaders.Contains(table)) return;
            using(var connection=OpenEntityConnection()) using(var cmd=GetStoreConnection(connection).CreateCommand())
            {
                cmd.CommandText="SELECT status FROM dbo."+Q(table)+" WHERE "+Q(entity.IdColumn)+"=@id;";
                cmd.Parameters.AddWithValue("@id",id.Value);object status=cmd.ExecuteScalar();
                if(status==null||status==DBNull.Value) throw new InvalidOperationException("Документ не найден.");
                if(Convert.ToString(status)!="Draft") throw new InvalidOperationException("После проведения документ нельзя редактировать. Используйте корректирующую операцию.");
            }
        }

        private static void EnsureDraftEditable(EntityDefinition entity,int? id,IDictionary<string,object> values)
        {
            if(entity.TableName=="Stock_Movements" || entity.TableName=="Product_Prices")
                throw new InvalidOperationException("Журнал движений и история цен изменяются только процедурами базы данных.");
            string parentTable=null,parentFk=null,parentPk=null;
            switch(entity.TableName)
            {
                case "Purchase_Order_Items": parentTable="Purchase_Orders";parentFk="id_purchase_order";parentPk="id_purchase_order";break;
                case "Goods_Receipt_Items": parentTable="Goods_Receipts";parentFk="id_goods_receipt";parentPk="id_goods_receipt";break;
                case "Sales_Items": case "Sale_Payments": parentTable="Sales";parentFk="id_sale";parentPk="id_sale";break;
                case "Inventory_Transfer_Items": parentTable="Inventory_Transfers";parentFk="id_inventory_transfer";parentPk="id_inventory_transfer";break;
                case "Inventory_Writeoff_Items": parentTable="Inventory_Writeoffs";parentFk="id_writeoff";parentPk="id_writeoff";break;
                case "Stocktake_Items": parentTable="Stocktakes";parentFk="id_stocktake";parentPk="id_stocktake";break;
                case "Sales_Return_Items": parentTable="Sales_Returns";parentFk="id_sales_return";parentPk="id_sales_return";break;
                case "Supplier_Return_Items": parentTable="Supplier_Returns";parentFk="id_supplier_return";parentPk="id_supplier_return";break;
            }
            if(parentTable==null) return;
            object parentId=null;
            if(id.HasValue)
            {
                using(var connection=OpenEntityConnection()) using(var cmd=GetStoreConnection(connection).CreateCommand())
                {
                    cmd.CommandText="SELECT "+Q(parentFk)+" FROM dbo."+Q(entity.TableName)+" WHERE "+Q(entity.IdColumn)+"=@id;";
                    cmd.Parameters.AddWithValue("@id",id.Value);parentId=cmd.ExecuteScalar();
                }
            }
            else if(values!=null && values.ContainsKey(parentFk)) parentId=values[parentFk];
            if(parentId==null||parentId==DBNull.Value) throw new InvalidOperationException("Не указан родительский документ для строки.");
            using(var connection=OpenEntityConnection()) using(var cmd=GetStoreConnection(connection).CreateCommand())
            {
                cmd.CommandText="SELECT status FROM dbo."+Q(parentTable)+" WHERE "+Q(parentPk)+"=@id;";cmd.Parameters.AddWithValue("@id",parentId);
                object status=cmd.ExecuteScalar();
                if(status==null||status==DBNull.Value) throw new InvalidOperationException("Родительский документ не найден.");
                string current=Convert.ToString(status);
                bool allowed=current=="Draft" || (entity.TableName=="Stocktake_Items"&&current=="Counting");
                if(!allowed) throw new InvalidOperationException("Строки документа можно изменять только до проведения. Для инвентаризации доступен статус Counting.");
            }
        }

        public static void DeactivateOrDelete(EntityDefinition entity,int id)
        {
            if(entity==null||entity.IsView||!entity.IsEditable) throw new InvalidOperationException("Раздел доступен только для просмотра.");
            if(entity.TableName=="Stock_Movements"||entity.TableName=="Product_Prices") throw new InvalidOperationException("Эта история не удаляется.");
            EnsureDocumentHeaderDraft(entity,id);
            EnsureDraftEditable(entity,id,new Dictionary<string,object>());
            using(var connection=OpenEntityConnection()) using(var command=GetStoreConnection(connection).CreateCommand())
            {
                var cols=GetColumns(entity.TableName);
                if(cols.Any(c=>c.Name=="is_active"))
                {
                    command.CommandText="UPDATE dbo."+Q(entity.TableName)+" SET is_active=0 WHERE "+Q(entity.IdColumn)+"=@id;";
                }
                else if(entity.TableName=="Employees")
                {
                    command.CommandText="UPDATE dbo.Employees SET dismissed_at=COALESCE(dismissed_at,CONVERT(date,GETDATE())) WHERE id_employee=@id;";
                }
                else
                {
                    command.CommandText="DELETE FROM dbo."+Q(entity.TableName)+" WHERE "+Q(entity.IdColumn)+"=@id;";
                }
                command.Parameters.AddWithValue("@id",id);
                try{int n=command.ExecuteNonQuery();if(n==0)throw new InvalidOperationException("Запись не найдена.");}
                catch(SqlException ex){throw new InvalidOperationException(TranslateSqlError(ex),ex);}
            }
        }

        public static object GetSelectedValue(EntityDefinition entity, int id, string column)
        {
            EnsureTableKnown(entity.TableName);
            using(var connection=OpenEntityConnection()) using(var cmd=GetStoreConnection(connection).CreateCommand())
            {
                cmd.CommandText="SELECT "+Q(column)+" FROM dbo."+Q(entity.TableName)+" WHERE "+Q(entity.IdColumn)+"=@id;";
                cmd.Parameters.AddWithValue("@id",id);
                return cmd.ExecuteScalar();
            }
        }

        public static string ExecuteAction(string action,int id,int? employeeId)
        {
            if(action=="post_writeoff") StoreSession.DemandManager();
            else if(action=="post_sale" || action=="sales_return") StoreSession.DemandCash();
            else StoreSession.DemandStock();
            if(employeeId.HasValue) employeeId=StoreSession.EmployeeId;
            string proc; var parameters=new List<SqlParameter>();
            switch(action)
            {
                case "approve_order": proc="dbo.usp_ApprovePurchaseOrder";parameters.Add(new SqlParameter("@PurchaseOrderId",id));parameters.Add(new SqlParameter("@EmployeeId",employeeId.Value));break;
                case "post_receipt": proc="dbo.usp_PostGoodsReceipt";parameters.Add(new SqlParameter("@GoodsReceiptId",id));if(employeeId.HasValue)parameters.Add(new SqlParameter("@EmployeeId",employeeId.Value));break;
                case "post_sale": proc="dbo.usp_PostSale";parameters.Add(new SqlParameter("@SaleId",id));break;
                case "send_transfer": proc="dbo.usp_SendInventoryTransfer";parameters.Add(new SqlParameter("@TransferId",id));parameters.Add(new SqlParameter("@EmployeeId",employeeId.Value));break;
                case "receive_transfer": proc="dbo.usp_ReceiveInventoryTransfer";parameters.Add(new SqlParameter("@TransferId",id));parameters.Add(new SqlParameter("@EmployeeId",employeeId.Value));break;
                case "post_writeoff": proc="dbo.usp_PostWriteoff";parameters.Add(new SqlParameter("@WriteoffId",id));if(employeeId.HasValue)parameters.Add(new SqlParameter("@EmployeeId",employeeId.Value));break;
                case "start_stocktake": proc="dbo.usp_StartStocktake";parameters.Add(new SqlParameter("@StocktakeId",id));break;
                case "post_stocktake": proc="dbo.usp_PostStocktake";parameters.Add(new SqlParameter("@StocktakeId",id));parameters.Add(new SqlParameter("@EmployeeId",employeeId.Value));break;
                case "sales_return": proc="dbo.usp_ProcessSalesReturn";parameters.Add(new SqlParameter("@SalesReturnId",id));break;
                case "supplier_return": proc="dbo.usp_ProcessSupplierReturn";parameters.Add(new SqlParameter("@SupplierReturnId",id));break;
                default: throw new InvalidOperationException("Неизвестная операция.");
            }
            using(var connection=OpenEntityConnection()) using(var cmd=GetStoreConnection(connection).CreateCommand())
            {
                cmd.CommandType=CommandType.StoredProcedure;cmd.CommandText=proc;cmd.Parameters.AddRange(parameters.ToArray());
                try{cmd.ExecuteNonQuery();return "Операция выполнена успешно.";}
                catch(SqlException ex){throw new InvalidOperationException(TranslateSqlError(ex),ex);}
            }
        }

        public static string WriteoffExpired()
        {
            StoreSession.DemandManager();
            using(var connection=OpenEntityConnection()) using(var cmd=GetStoreConnection(connection).CreateCommand())
            {
                cmd.CommandType=CommandType.StoredProcedure;cmd.CommandText="dbo.usp_WriteoffExpiredGoods";
                using(var reader=cmd.ExecuteReader())
                {
                    if(reader.Read()) return Convert.ToString(reader["result_message"]);
                }
                return "Процедура выполнена.";
            }
        }

        private static string TranslateSqlError(SqlException ex)
        {
            if(ex.Number==547) return "Данные связаны с другими документами или нарушены допустимые значения.";
            if(ex.Number==2601||ex.Number==2627) return "Запись с такими данными уже существует.";
            if(ex.Number==515) return "Не заполнено обязательное поле.";
            if(ex.Number>=51000&&ex.Number<=51999) return ex.Message;
            return "Операцию выполнить не удалось. Проверьте данные и подключение к базе.";
        }

        private static void EnsureTableKnown(string table)
        {
            if(!EntityDefinitions.All.Any(x=>x.TableName==table)) throw new InvalidOperationException("Таблица не входит в разрешённый список приложения.");
        }
        private static bool? _usesRussianPhysicalSchema;
        private static readonly object SchemaDetectionLock = new object();

        private static bool UsesRussianPhysicalSchema()
        {
            if (_usesRussianPhysicalSchema.HasValue) return _usesRussianPhysicalSchema.Value;
            lock (SchemaDetectionLock)
            {
                if (_usesRussianPhysicalSchema.HasValue) return _usesRussianPhysicalSchema.Value;
                using (var connection = OpenEntityConnection())
                using (var command = GetStoreConnection(connection).CreateCommand())
                {
                    command.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.Товары', N'U') IS NOT NULL THEN 1 ELSE 0 END;";
                    _usesRussianPhysicalSchema = Convert.ToInt32(command.ExecuteScalar()) == 1;
                }
            }
            return _usesRussianPhysicalSchema.Value;
        }

        private static string PT(string table)
        {
            return "dbo." + Q(UsesRussianPhysicalSchema() ? DbNameMap.GetPhysicalTable(table) : table);
        }

        private static string PC(string column)
        {
            return Q(UsesRussianPhysicalSchema() ? DbNameMap.GetPhysicalColumn(column) : column);
        }
        private static string Q(string value){return "["+value.Replace("]", "]]" )+"]";}
    }
}
