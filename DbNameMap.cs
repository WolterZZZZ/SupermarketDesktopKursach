using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Data;

namespace SupermarketDesktop
{
    public static class DbNameMap
    {
        private static readonly Dictionary<string,string> Tables = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Product_Categories", "Категории_товаров" },
            { "Units", "Единицы_измерения" },
            { "Storage_Conditions", "Условия_хранения" },
            { "Tax_Rates", "Налоговые_ставки" },
            { "Payment_Types", "Способы_оплаты" },
            { "Transport_Types", "Виды_транспорта" },
            { "Payment_Terms", "Условия_оплаты" },
            { "Positions", "Должности" },
            { "Location_Types", "Типы_складских_зон" },
            { "Writeoff_Reasons", "Причины_списания" },
            { "Return_Reasons", "Причины_возврата" },
            { "Products", "Товары" },
            { "Suppliers", "Поставщики" },
            { "Employees", "Сотрудники" },
            { "Storage_Locations", "Места_хранения" },
            { "Clients", "Покупатели" },
            { "Product_Prices", "Цены_товаров" },
            { "Supplier_Products", "Ассортимент_поставщиков" },
            { "Product_Location_Min_Stock", "Нормативы_остатков" },
            { "Cash_Registers", "Кассы" },
            { "Cash_Shifts", "Кассовые_смены" },
            { "Purchase_Orders", "Заказы_поставщикам" },
            { "Purchase_Order_Items", "Строки_заказов" },
            { "Product_Batches", "Партии_товаров" },
            { "Goods_Receipts", "Поступления_товаров" },
            { "Goods_Receipt_Items", "Строки_поступлений" },
            { "Sales", "Продажи" },
            { "Sales_Items", "Строки_продаж" },
            { "Sale_Payments", "Оплаты_продаж" },
            { "Inventory_Transfers", "Перемещения_товаров" },
            { "Inventory_Transfer_Items", "Строки_перемещений" },
            { "Inventory_Writeoffs", "Списания_товаров" },
            { "Inventory_Writeoff_Items", "Строки_списаний" },
            { "Stocktakes", "Инвентаризации" },
            { "Stocktake_Items", "Строки_инвентаризаций" },
            { "Sales_Returns", "Возвраты_покупателей" },
            { "Sales_Return_Items", "Строки_возвратов_покупателей" },
            { "Supplier_Returns", "Возвраты_поставщикам" },
            { "Supplier_Return_Items", "Строки_возвратов_поставщикам" },
            { "Stock_Movements", "Движения_товаров" },
        };
        private static readonly Dictionary<string,string> Columns = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            { "accepted_by_employee_id", "ИД_принявшего_сотрудника" },
            { "address", "Адрес" },
            { "agreed_purchase_price", "Согласованная_закупочная_цена" },
            { "allows_fractional", "Разрешены_дробные_значения" },
            { "amount", "Сумма" },
            { "approved_by_employee_id", "ИД_утвердившего_сотрудника" },
            { "barcode", "Штрихкод" },
            { "batch_code", "Код_партии" },
            { "can_sell_from", "Разрешена_продажа" },
            { "can_store_stock", "Разрешено_хранение" },
            { "category_name", "Название_категории" },
            { "changed_by_employee_id", "ИД_изменившего_сотрудника" },
            { "client_name", "Покупатель" },
            { "closed_at", "Дата_закрытия" },
            { "closing_cash", "Наличные_при_закрытии" },
            { "comment", "Комментарий" },
            { "completed_at", "Дата_завершения" },
            { "condition_name", "Название_условия_хранения" },
            { "counted_at", "Дата_пересчета" },
            { "counted_by_employee_id", "ИД_пересчитавшего_сотрудника" },
            { "counted_quantity", "Фактическое_количество" },
            { "created_at", "Дата_создания" },
            { "created_by_employee_id", "ИД_создавшего_сотрудника" },
            { "days_to_pay", "Дней_до_оплаты" },
            { "decimal_places", "Знаков_после_запятой" },
            { "default_shelf_life_days", "Срок_хранения_по_умолчанию_дней" },
            { "delivery_days", "Срок_доставки_дней" },
            { "description", "Описание" },
            { "discount_percent", "Скидка_процентов" },
            { "dismissed_at", "Дата_увольнения" },
            { "email", "Электронная_почта" },
            { "expected_delivery_at", "Ожидаемая_дата_поставки" },
            { "expiry_date", "Годен_до" },
            { "first_name", "Имя" },
            { "from_storage_location_id", "ИД_места_отправления" },
            { "hired_at", "Дата_приема_на_работу" },
            { "id_cash_register", "ИД_кассы" },
            { "id_cash_shift", "ИД_кассовой_смены" },
            { "id_cashier_employee", "ИД_кассира" },
            { "id_client", "ИД_покупателя" },
            { "id_destination_storage_location", "ИД_места_приема_возврата" },
            { "id_employee", "ИД_сотрудника" },
            { "id_goods_receipt", "ИД_поступления" },
            { "id_goods_receipt_item", "ИД_строки_поступления" },
            { "id_inventory_transfer", "ИД_перемещения" },
            { "id_location_type", "ИД_типа_места" },
            { "id_lot_receipt_item", "ИД_строки_учетной_партии" },
            { "id_payment_term", "ИД_условия_оплаты" },
            { "id_payment_type", "ИД_способа_оплаты" },
            { "id_position", "ИД_должности" },
            { "id_product", "ИД_товара" },
            { "id_product_batch", "ИД_партии_товара" },
            { "id_product_category", "ИД_категории_товара" },
            { "id_product_location_min_stock", "ИД_норматива_остатка" },
            { "id_product_price", "ИД_цены_товара" },
            { "id_purchase_order", "ИД_заказа_поставщику" },
            { "id_purchase_order_item", "ИД_строки_заказа" },
            { "id_receipt_item_source", "ИД_исходной_строки_поступления" },
            { "id_return_reason", "ИД_причины_возврата" },
            { "id_sale", "ИД_продажи" },
            { "id_sale_item", "ИД_строки_продажи" },
            { "id_sale_payment", "ИД_платежа_продажи" },
            { "id_sales_item_source", "ИД_исходной_строки_продажи" },
            { "id_sales_return", "ИД_возврата_покупателя" },
            { "id_sales_return_item", "ИД_строки_возврата_покупателя" },
            { "id_sales_return_item_source", "ИД_исходной_строки_возврата_покупателя" },
            { "id_stock_movement", "ИД_складского_движения" },
            { "id_stocktake", "ИД_инвентаризации" },
            { "id_stocktake_item", "ИД_строки_инвентаризации" },
            { "id_stocktake_item_source", "ИД_исходной_строки_инвентаризации" },
            { "id_storage_condition", "ИД_условия_хранения" },
            { "id_storage_location", "ИД_места_хранения" },
            { "id_supplier", "ИД_поставщика" },
            { "id_supplier_product", "ИД_связи_товара_поставщика" },
            { "id_supplier_return", "ИД_возврата_поставщику" },
            { "id_supplier_return_item", "ИД_строки_возврата_поставщику" },
            { "id_supplier_return_item_source", "ИД_исходной_строки_возврата_поставщику" },
            { "id_tax_rate", "ИД_налоговой_ставки" },
            { "id_transfer_item", "ИД_строки_перемещения" },
            { "id_transfer_item_source", "ИД_исходной_строки_перемещения" },
            { "id_transit_location", "ИД_транзитного_места" },
            { "id_transport_type", "ИД_вида_транспорта" },
            { "id_unit", "ИД_единицы_измерения" },
            { "id_writeoff", "ИД_списания" },
            { "id_writeoff_item", "ИД_строки_списания" },
            { "id_writeoff_item_source", "ИД_исходной_строки_списания" },
            { "id_writeoff_reason", "ИД_причины_списания" },
            { "is_active", "Активен" },
            { "is_automatic", "Автоматическое_списание" },
            { "is_expiry_reason", "Списание_по_сроку_годности" },
            { "is_preferred", "Основной_поставщик" },
            { "is_quarantine", "Карантинная_зона" },
            { "is_restockable", "Допускается_возврат_на_склад" },
            { "is_weighted", "Весовой_товар" },
            { "last_name", "Фамилия" },
            { "line_number", "Номер_строки" },
            { "location_code", "Код_места" },
            { "location_name", "Название_места" },
            { "manufacture_date", "Дата_производства" },
            { "manufacturer_batch_number", "Номер_партии_производителя" },
            { "max_temperature_c", "Максимальная_температура_Ц" },
            { "min_temperature_c", "Минимальная_температура_Ц" },
            { "minimum_order_quantity", "Минимальное_количество_заказа" },
            { "minimum_quantity", "Минимальный_остаток" },
            { "movement_at", "Дата_движения" },
            { "movement_type", "Тип_движения" },
            { "notes", "Примечания" },
            { "opened_at", "Дата_открытия" },
            { "opening_cash", "Начальная_сумма_наличных" },
            { "order_number", "Номер_заказа" },
            { "ordered_at", "Дата_заказа" },
            { "paid_at", "Дата_оплаты" },
            { "parent_category_id", "ИД_родительской_категории" },
            { "parent_location_id", "ИД_родительского_места" },
            { "patronymic", "Отчество" },
            { "personnel_number", "Табельный_номер" },
            { "phone", "Телефон" },
            { "position_name", "Название_должности" },
            { "prepayment_percent", "Предоплата_процентов" },
            { "product_name", "Название_товара" },
            { "purchase_unit_price", "Закупочная_цена_единицы" },
            { "quantity", "Количество" },
            { "quantity_delta", "Изменение_количества" },
            { "quantity_ordered", "Заказанное_количество" },
            { "quantity_received", "Принятое_количество" },
            { "rate_percent", "Ставка_процентов" },
            { "reason_name", "Название_причины" },
            { "receipt_number", "Номер_поступления" },
            { "received_at", "Дата_поступления" },
            { "received_by_employee_id", "ИД_получившего_сотрудника" },
            { "register_code", "Код_кассы" },
            { "registered_at", "Дата_регистрации" },
            { "requires_approval", "Требуется_подтверждение" },
            { "requires_expiry_tracking", "Контролировать_срок_годности" },
            { "return_number", "Номер_возврата" },
            { "return_scope", "Вид_возврата" },
            { "returned_at", "Дата_возврата" },
            { "sale_number", "Номер_чека" },
            { "sent_by_employee_id", "ИД_отправившего_сотрудника" },
            { "serial_number", "Серийный_номер" },
            { "sku", "Артикул" },
            { "sold_at", "Дата_продажи" },
            { "started_at", "Дата_начала" },
            { "status", "Статус" },
            { "stocktake_number", "Номер_инвентаризации" },
            { "supplier_article", "Артикул_поставщика" },
            { "supplier_document_number", "Номер_накладной_поставщика" },
            { "supplier_name", "Название_поставщика" },
            { "system_quantity", "Количество_по_учету" },
            { "tax_name", "Название_налоговой_ставки" },
            { "tax_number", "ИНН" },
            { "term_name", "Название_условий_оплаты" },
            { "to_storage_location_id", "ИД_места_назначения" },
            { "transaction_reference", "Идентификатор_транзакции" },
            { "transfer_number", "Номер_перемещения" },
            { "transferred_at", "Дата_перемещения" },
            { "transport_name", "Название_вида_транспорта" },
            { "type_code", "Код_типа" },
            { "type_name", "Название_типа" },
            { "unit_name", "Название_единицы_измерения" },
            { "unit_sale_price", "Розничная_цена_единицы" },
            { "unit_symbol", "Обозначение_единицы" },
            { "valid_from", "Действует_с" },
            { "valid_to", "Действует_до" },
            { "writeoff_number", "Номер_списания" },
            { "written_off_at", "Дата_списания" },
        };
        private static readonly Dictionary<string,string> ReverseTables = BuildReverse(Tables);
        private static readonly Dictionary<string,string> ReverseColumns = BuildReverse(Columns);
        private static Dictionary<string,string> BuildReverse(Dictionary<string,string> source) { var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); foreach(var p in source) d[p.Value]=p.Key; return d; }
        public static string GetPhysicalTable(string logical) { string v; if(!Tables.TryGetValue(logical,out v)) throw new InvalidOperationException("Неизвестная таблица: "+logical); return v; }
        public static string GetLogicalTable(string physical) { string v; return ReverseTables.TryGetValue(physical,out v)?v:physical; }
        public static string GetPhysicalColumn(string logical) { string v; if(!Columns.TryGetValue(logical,out v)) throw new InvalidOperationException("Неизвестный столбец: "+logical); return v; }
        public static string GetLogicalColumn(string physical) { string v; return ReverseColumns.TryGetValue(physical,out v)?v:physical; }
        public static string GetColumnCaption(string table, string column)
        {
            if (string.IsNullOrWhiteSpace(column)) return "Поле";
            string value;
            if (Columns.TryGetValue(column, out value)) return FormatCaption(value);
            if (CaptionFallback.TryGetValue(column, out value)) return FormatCaption(value);
            // Never expose an unmapped technical identifier directly in the UI.
            return FormatCaption(HumanizeIdentifier(column));
        }

        private static string FormatCaption(string caption)
        {
            return (caption ?? string.Empty).Replace('_', ' ').Trim();
        }

        private static string HumanizeIdentifier(string identifier)
        {
            string[] parts = identifier.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
            var translated = new List<string>();
            foreach (string part in parts)
            {
                string word;
                if (IdentifierWords.TryGetValue(part, out word)) translated.Add(word);
                else translated.Add("дополнительное");
            }
            string result = string.Join(" ", translated);
            if (result.Length == 0) return "Дополнительное поле";
            return char.ToUpper(result[0], CultureInfo.GetCultureInfo("ru-RU")) + result.Substring(1);
        }

        private static readonly Dictionary<string,string> IdentifierWords = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            { "id", "идентификатор" }, { "product", "товара" }, { "products", "товары" },
            { "category", "категории" }, { "categories", "категории" }, { "unit", "единицы" },
            { "storage", "хранения" }, { "condition", "условия" }, { "tax", "налоговой" },
            { "rate", "ставки" }, { "payment", "оплаты" }, { "type", "тип" },
            { "transport", "транспорта" }, { "term", "условия" }, { "position", "должности" },
            { "writeoff", "списания" }, { "return", "возврата" },
            { "reason", "причины" }, { "supplier", "поставщика" }, { "suppliers", "поставщики" },
            { "employee", "сотрудника" }, { "employees", "сотрудники" }, { "client", "покупателя" },
            { "clients", "покупатели" }, { "batch", "партии" }, { "batches", "партии" },
            { "quantity", "количество" }, { "amount", "сумма" }, { "price", "цена" },
            { "date", "дата" }, { "time", "время" }, { "name", "название" },
            { "number", "номер" }, { "code", "код" }, { "status", "статус" },
            { "active", "активность" }, { "is", "признак" }, { "created", "создания" },
            { "updated", "изменения" }, { "received", "поступления" }, { "sold", "продажи" },
            { "sale", "продажи" }, { "sales", "продаж" }, { "order", "заказа" },
            { "orders", "заказы" }, { "receipt", "поступления" }, { "receipts", "поступления" },
            { "movement", "движения" }, { "stock", "склада" }, { "transfer", "перемещения" },
            { "inventory", "инвентаризации" }, { "cash", "кассы" }, { "register", "кассы" },
            { "shift", "смены" }, { "expiry", "годности" }, { "days", "дней" },
            { "until", "до" }, { "total", "итого" }, { "available", "доступно" },
            { "minimum", "минимум" }, { "maximum", "максимум" }, { "location", "места" },
            { "parent", "родительский" }, { "child", "дочерний" }, { "from", "откуда" },
            { "to", "куда" }, { "discount", "скидка" }, { "percent", "процентов" },
            { "percentage", "процентов" }, { "reference", "ссылка" }, { "description", "описание" },
            { "notes", "примечания" }, { "email", "электронная почта" }, { "phone", "телефон" },
            { "address", "адрес" }, { "barcode", "штрихкод" }, { "sku", "артикул" },
            { "weight", "вес" }, { "weighted", "весовой" }
        };

        public static string GetValueCaption(string column, object value)
        {
            if (value == null || value == DBNull.Value) return string.Empty;
            string text = Convert.ToString(value, CultureInfo.CurrentCulture);
            if (string.Equals(column, "status", StringComparison.OrdinalIgnoreCase))
            {
                string caption;
                if (Statuses.TryGetValue(text, out caption)) return caption;
            }
            if (string.Equals(column, "movement_type", StringComparison.OrdinalIgnoreCase))
            {
                string caption;
                if (MovementTypes.TryGetValue(text, out caption)) return caption;
            }
            if (string.Equals(column, "return_scope", StringComparison.OrdinalIgnoreCase))
            {
                if (text == "CUSTOMER") return "Покупатель";
                if (text == "SUPPLIER") return "Поставщик";
            }
            if (string.Equals(column, "type_code", StringComparison.OrdinalIgnoreCase))
            {
                string caption;
                if (LocationTypes.TryGetValue(text, out caption)) return caption;
            }
            if (value is bool && (string.Equals(column, "is_active", StringComparison.OrdinalIgnoreCase) ||
                column.StartsWith("is_", StringComparison.OrdinalIgnoreCase) || column.StartsWith("can_", StringComparison.OrdinalIgnoreCase) ||
                column.StartsWith("requires_", StringComparison.OrdinalIgnoreCase) || column.StartsWith("allows_", StringComparison.OrdinalIgnoreCase)))
                return (bool)value ? "Да" : "Нет";
            return text;
        }

        private static readonly Dictionary<string,string> Statuses = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Draft", "Черновик" }, { "Approved", "Утверждён" }, { "PartiallyReceived", "Частично получен" },
            { "Completed", "Завершён" }, { "Cancelled", "Отменён" }, { "Posted", "Проведён" },
            { "Paid", "Оплачен" }, { "Voided", "Аннулирован" }, { "Sent", "Отправлен" },
            { "Received", "Принят" }, { "Counting", "Выполняется пересчёт" }
        };

        private static readonly Dictionary<string,string> MovementTypes = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            { "RECEIPT", "Поступление" }, { "SALE", "Продажа" }, { "TRANSFER_OUT", "Отправка перемещения" },
            { "TRANSFER_IN", "Перемещение в пути" }, { "TRANSFER_RECEIVE_OUT", "Передача из транзита" },
            { "TRANSFER_RECEIVE_IN", "Приёмка перемещения" }, { "WRITEOFF", "Списание" },
            { "STOCKTAKE", "Корректировка инвентаризации" }, { "CUSTOMER_RETURN", "Возврат от покупателя" },
            { "SUPPLIER_RETURN", "Возврат поставщику" }
        };

        private static readonly Dictionary<string,string> LocationTypes = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            { "WAREHOUSE", "Склад" }, { "SALES_FLOOR", "Торговый зал" }, { "SHELF", "Полка / стеллаж" },
            { "COLD_STORAGE", "Холодильная камера" }, { "FREEZER", "Морозильная камера" },
            { "TRANSIT", "Зона перемещения" }, { "QUARANTINE", "Карантинная зона" }
        };

        public static readonly LocalizedValueConverter ValueConverter = new LocalizedValueConverter();

        private static readonly Dictionary<string,string> CaptionFallback = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            { "days_until_expiry", "Дней_до_окончания_срока" },
            { "quantity_on_hand", "Остаток_на_руках" },
            { "product_count", "Количество_товаров" },
            { "total_quantity", "Общее_количество" },
            { "total_amount", "Итоговая_сумма" },
            { "sale_total", "Сумма_чека" },
            { "payment_name", "Способ_оплаты" },
            { "available_quantity", "Доступно_для_продажи" },
            { "amount_paid", "Оплачено" },
            { "days_to_expiry", "Дней_до_годности" },
            { "id_lot_receipt_item", "ИД_строки_учетной_партии" },
            { "quantity_total", "Общий_остаток" },
            { "quantity_available_for_sale", "Доступно_для_продажи" },
            { "quantity_to_replenish", "Количество_для_пополнения" },
            { "line_count", "Количество_строк" },
            { "order_amount", "Сумма_заказа" },
            { "receipt_amount", "Сумма_поступления" },
            { "cashier", "Кассир" },
            { "paid_total", "Оплачено_по_чеку" },
            { "uncounted_lines", "Непересчитанные_строки" },
            { "difference_total", "Общее_расхождение" },
            { "return_type", "Тип_возврата" },
            { "id_return", "ИД_возврата" },
            { "created_by", "Создал_сотрудник" },
            { "supplier_document_number", "Номер_накладной_поставщика" },
            { "register_code", "Код_кассы" },
            { "expiry_status", "Статус_срока_годности" },
            { "line_total", "Сумма_строки" },
        };
    }

    public sealed class LocalizedValueConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return DbNameMap.GetValueCaption(parameter == null ? string.Empty : parameter.ToString(), value);
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value;
        }
    }

}