using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace SupermarketDesktop
{
    internal sealed class StoreSaleQuote
    {
        public List<QuickSaleLine> Allocated=new List<QuickSaleLine>();
        public List<decimal> Totals=new List<decimal>();
        public decimal Total { get {return Totals.Sum();} }
    }
    public static partial class Database
    {
        // A cash register linked to the sales hall can sell stock on its child
        // shelves. Respect the register branch and allocate FEFO across zones.
        internal static StoreSaleQuote QuoteSale(int root,IList<QuickSaleLine> lines)
        {
            StoreSession.DemandCash();
            var quote=new StoreSaleQuote();
            if(lines.Count==0)return quote;
            var lots=StoreRead(@";WITH zones AS (SELECT id_storage_location FROM dbo.Storage_Locations WHERE id_storage_location=@root AND is_active=1 UNION ALL SELECT l.id_storage_location FROM dbo.Storage_Locations l JOIN zones z ON z.id_storage_location=l.parent_location_id WHERE l.is_active=1)
SELECT a.id_product AS Product,a.id_storage_location AS Location,a.id_lot_receipt_item AS Lot,a.quantity_on_hand AS Qty,a.expiry_date AS Expiry FROM dbo.View_AvailableStock a JOIN zones z ON z.id_storage_location=a.id_storage_location ORDER BY CASE WHEN a.expiry_date IS NULL THEN 1 ELSE 0 END,a.expiry_date,a.id_lot_receipt_item,a.id_storage_location;",P("@root",root));
            var rest=lots.AsEnumerable().ToDictionary(r=>Tuple.Create(Convert.ToInt32(r["Lot"]),Convert.ToInt32(r["Location"])),r=>Convert.ToDecimal(r["Qty"]));
            foreach(var l in lines)
            {
                var current=StoreRead(@"SELECT u.decimal_places,u.allows_fractional,pp.unit_sale_price FROM dbo.Products p JOIN dbo.Units u ON u.id_unit=p.id_unit JOIN dbo.Product_Prices pp ON pp.id_product=p.id_product JOIN dbo.Tax_Rates tx ON tx.id_tax_rate=pp.id_tax_rate WHERE p.id_product=@p AND p.is_active=1 AND pp.id_product_price=@price AND pp.valid_to IS NULL AND pp.valid_from<=SYSDATETIME() AND tx.valid_from<=CONVERT(date,GETDATE()) AND (tx.valid_to IS NULL OR tx.valid_to>=CONVERT(date,GETDATE()));",P("@p",l.ProductId),P("@price",l.ProductPriceId));
                if(current.Rows.Count!=1 || Convert.ToDecimal(current.Rows[0]["unit_sale_price"])!=l.UnitPrice)throw new InvalidOperationException("Цена товара «"+l.ProductCaption+"» изменилась. Удалите позицию и добавьте заново.");
                int digits=Convert.ToBoolean(current.Rows[0]["allows_fractional"])?Convert.ToInt32(current.Rows[0]["decimal_places"]):0;
                if(l.Quantity<=0||Math.Round(l.Quantity,digits)!=l.Quantity||Math.Round(l.DiscountPercent,2)!=l.DiscountPercent)throw new InvalidOperationException("Проверьте количество и скидку товара «"+l.ProductCaption+"».");
                decimal still=l.Quantity,total=0;
                var byLocation=new Dictionary<int,QuickSaleLine>();var order=new List<int>();
                foreach(var lot in lots.AsEnumerable().Where(r=>Convert.ToInt32(r["Product"])==l.ProductId))
                {
                    if(still<=0)break;
                    int loc=Convert.ToInt32(lot["Location"]);var key=Tuple.Create(Convert.ToInt32(lot["Lot"]),loc);
                    decimal taken=Math.Min(still,rest[key]);if(taken<=0)continue;rest[key]-=taken;still-=taken;
                    total+=Math.Round(taken*l.UnitPrice*(1-l.DiscountPercent/100m),2,MidpointRounding.AwayFromZero);
                    if(!byLocation.ContainsKey(loc))
                    {
                        byLocation[loc]=new QuickSaleLine{ProductId=l.ProductId,ProductCaption=l.ProductCaption,ProductPriceId=l.ProductPriceId,StorageLocationId=loc,UnitPrice=l.UnitPrice,DiscountPercent=l.DiscountPercent};order.Add(loc);
                    }
                    byLocation[loc].Quantity+=taken;
                }
                if(still>0)throw new InvalidOperationException("Недостаточно товара «"+l.ProductCaption+"» в доступной зоне продажи.");
                foreach(int location in order)quote.Allocated.Add(byLocation[location]);
                quote.Totals.Add(total);
            }
            return quote;
        }
    }
}
