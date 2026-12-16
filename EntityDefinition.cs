using System.Collections.Generic;
namespace SupermarketDesktop
{
    public sealed class EntityDefinition
    {
        public string Group { get; set; }
        public string TableName { get; set; }
        public string DisplayName { get; set; }
        public string IdColumn { get; set; }
        public bool IsView { get; set; }
        public bool IsEditable { get; set; }
        public string ActionName { get; set; }
        public string ActionLabel { get; set; }
    }

    public static class EntityDefinitions
    {
        public static readonly List<EntityDefinition> All = new List<EntityDefinition>
        {
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Product_Categories", DisplayName = "Категории товаров", IdColumn = "id_product_category", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Units", DisplayName = "Единицы измерения", IdColumn = "id_unit", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Storage_Conditions", DisplayName = "Условия хранения", IdColumn = "id_storage_condition", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Tax_Rates", DisplayName = "Налоговые ставки", IdColumn = "id_tax_rate", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Payment_Types", DisplayName = "Способы оплаты", IdColumn = "id_payment_type", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Transport_Types", DisplayName = "Способы доставки", IdColumn = "id_transport_type", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Payment_Terms", DisplayName = "Условия оплаты поставщикам", IdColumn = "id_payment_term", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Positions", DisplayName = "Должности", IdColumn = "id_position", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Location_Types", DisplayName = "Типы складских зон", IdColumn = "id_location_type", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Writeoff_Reasons", DisplayName = "Причины списания", IdColumn = "id_writeoff_reason", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Return_Reasons", DisplayName = "Причины возвратов", IdColumn = "id_return_reason", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Products", DisplayName = "Товары", IdColumn = "id_product", IsView = false, IsEditable = true, ActionName = "set_price", ActionLabel = "Установить розничную цену" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Product_Prices", DisplayName = "История розничных цен", IdColumn = "id_product_price", IsView = false, IsEditable = false, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Suppliers", DisplayName = "Поставщики", IdColumn = "id_supplier", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Supplier_Products", DisplayName = "Ассортимент поставщиков", IdColumn = "id_supplier_product", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Каталог и справочники", TableName = "Clients", DisplayName = "Покупатели", IdColumn = "id_client", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Сотрудники и инфраструктура", TableName = "Employees", DisplayName = "Сотрудники", IdColumn = "id_employee", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Сотрудники и инфраструктура", TableName = "Storage_Locations", DisplayName = "Склады и торговые зоны", IdColumn = "id_storage_location", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Сотрудники и инфраструктура", TableName = "Cash_Registers", DisplayName = "Кассы", IdColumn = "id_cash_register", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Сотрудники и инфраструктура", TableName = "Cash_Shifts", DisplayName = "Кассовые смены", IdColumn = "id_cash_shift", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Складские нормы", TableName = "Product_Location_Min_Stock", DisplayName = "Минимальные остатки", IdColumn = "id_product_location_min_stock", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Закупки и поступления", TableName = "Purchase_Orders", DisplayName = "Заказы поставщикам", IdColumn = "id_purchase_order", IsView = false, IsEditable = true, ActionName = "approve_order", ActionLabel = "Утвердить заказ" },
            new EntityDefinition { Group = "Закупки и поступления", TableName = "Purchase_Order_Items", DisplayName = "Состав заказов поставщикам", IdColumn = "id_purchase_order_item", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Закупки и поступления", TableName = "Product_Batches", DisplayName = "Партии товаров", IdColumn = "id_product_batch", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Закупки и поступления", TableName = "Goods_Receipts", DisplayName = "Поступления товаров", IdColumn = "id_goods_receipt", IsView = false, IsEditable = true, ActionName = "post_receipt", ActionLabel = "Провести поступление" },
            new EntityDefinition { Group = "Закупки и поступления", TableName = "Goods_Receipt_Items", DisplayName = "Строки поступлений", IdColumn = "id_goods_receipt_item", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Продажи", TableName = "Sales", DisplayName = "Чеки и продажи", IdColumn = "id_sale", IsView = false, IsEditable = true, ActionName = "post_sale", ActionLabel = "Провести чек" },
            new EntityDefinition { Group = "Продажи", TableName = "Sales_Items", DisplayName = "Состав продаж", IdColumn = "id_sale_item", IsView = false, IsEditable = false, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Продажи", TableName = "Sale_Payments", DisplayName = "Оплаты чеков", IdColumn = "id_sale_payment", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Складские операции", TableName = "Inventory_Transfers", DisplayName = "Перемещения", IdColumn = "id_inventory_transfer", IsView = false, IsEditable = true, ActionName = "transfer", ActionLabel = "Отправить / принять" },
            new EntityDefinition { Group = "Складские операции", TableName = "Inventory_Transfer_Items", DisplayName = "Строки перемещений", IdColumn = "id_transfer_item", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Складские операции", TableName = "Inventory_Writeoffs", DisplayName = "Списания", IdColumn = "id_writeoff", IsView = false, IsEditable = true, ActionName = "post_writeoff", ActionLabel = "Провести списание" },
            new EntityDefinition { Group = "Складские операции", TableName = "Inventory_Writeoff_Items", DisplayName = "Строки списаний", IdColumn = "id_writeoff_item", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Складские операции", TableName = "Stocktakes", DisplayName = "Инвентаризации", IdColumn = "id_stocktake", IsView = false, IsEditable = true, ActionName = "stocktake", ActionLabel = "Начать / завершить пересчёт" },
            new EntityDefinition { Group = "Складские операции", TableName = "Stocktake_Items", DisplayName = "Строки инвентаризации", IdColumn = "id_stocktake_item", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Возвраты", TableName = "Sales_Returns", DisplayName = "Возвраты покупателей", IdColumn = "id_sales_return", IsView = false, IsEditable = true, ActionName = "sales_return", ActionLabel = "Провести возврат покупателя" },
            new EntityDefinition { Group = "Возвраты", TableName = "Sales_Return_Items", DisplayName = "Строки возвратов покупателей", IdColumn = "id_sales_return_item", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Возвраты", TableName = "Supplier_Returns", DisplayName = "Возвраты поставщикам", IdColumn = "id_supplier_return", IsView = false, IsEditable = true, ActionName = "supplier_return", ActionLabel = "Провести возврат поставщику" },
            new EntityDefinition { Group = "Возвраты", TableName = "Supplier_Return_Items", DisplayName = "Строки возвратов поставщикам", IdColumn = "id_supplier_return_item", IsView = false, IsEditable = true, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Складские операции", TableName = "Stock_Movements", DisplayName = "Журнал складских движений", IdColumn = "id_stock_movement", IsView = false, IsEditable = false, ActionName = "", ActionLabel = "" },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_StockBalance", DisplayName = "Остатки по партиям и местам хранения", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_ProductStock", DisplayName = "Общие остатки товаров", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_AvailableStock", DisplayName = "Доступно для продажи", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_ExpiryControl", DisplayName = "Контроль сроков годности", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_LowStock", DisplayName = "Товары ниже минимального остатка", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_ProductsWithSuppliers", DisplayName = "Товары и поставщики", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_PurchaseOrders", DisplayName = "Заказы поставщикам", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_GoodsReceipts", DisplayName = "Поступления", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_Sales", DisplayName = "Продажи и суммы", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_SalesDetails", DisplayName = "Состав чеков", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_Writeoffs", DisplayName = "История списаний", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_InventoryTransfers", DisplayName = "История перемещений", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_Stocktakes", DisplayName = "Результаты инвентаризаций", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
            new EntityDefinition { Group = "Отчёты и представления", TableName = "View_Returns", DisplayName = "История возвратов", IdColumn = null, IsView = true, IsEditable = false, ActionName = null, ActionLabel = null },
        };
    }
}