using System;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    internal static partial class StorePages
    {
        public static Page Reports()
        {
            StoreSession.DemandManager();
            var root=new Grid();root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            var filters=new WrapPanel{Margin=new Thickness(0,0,0,12)};var from=new DatePicker{SelectedDate=DateTime.Today.AddDays(-6),Width=145,Height = 38,Margin=new Thickness(6,0,14,0)};var to=new DatePicker{SelectedDate=DateTime.Today,Width=145,Height = 38,Margin=new Thickness(6,0,14,0)};
            filters.Children.Add(StoreUi.Text("Период с",13,true));filters.Children.Add(from);filters.Children.Add(StoreUi.Text("по",13,true));filters.Children.Add(to);
            var content=new ContentControl();Grid.SetRow(content,1);root.Children.Add(content);
            Action refresh=()=>{
                if(!from.SelectedDate.HasValue||!to.SelectedDate.HasValue||from.SelectedDate.Value.Date>to.SelectedDate.Value.Date)throw new InvalidOperationException("Укажите правильный период.");
                DateTime start=from.SelectedDate.Value.Date,end=to.SelectedDate.Value.Date.AddDays(1);content.Content=ReportPanel(start,end);
            };
            filters.Children.Add(StoreUi.Button("Применить",refresh,true));root.Children.Add(filters);StoreUi.Try(refresh);
            return StoreUi.Page("Отчёты и аналитика","Только проведённые документы. Период включает обе выбранные даты.",root);
        }
        private static UIElement ReportPanel(DateTime from,DateTime to)
        {
            var tabs=new TabControl{Background=StoreUi.Paint("#F3F6FA"),BorderThickness=new Thickness(0)};
            Func<string,DataTable> query=sql=>R(sql,P("@from",from),P("@to",to));
            var stats=query(@"SELECT COALESCE(SUM(v.sale_total),0) AS Gross,COUNT(*) AS Checks,COALESCE((SELECT SUM(ROUND(i.quantity*pp.unit_sale_price*(1-si.discount_percent/100.0),2)) FROM dbo.Sales_Return_Items i JOIN dbo.Sales_Returns h ON h.id_sales_return=i.id_sales_return JOIN dbo.Sales_Items si ON si.id_sale_item=i.id_sale_item JOIN dbo.Product_Prices pp ON pp.id_product_price=si.id_product_price WHERE h.status=N'Posted' AND h.returned_at>=@from AND h.returned_at<@to),0) AS Refund FROM dbo.View_Sales v WHERE v.status=N'Paid' AND v.sold_at>=@from AND v.sold_at<@to;").Rows[0];
            var sales=new Grid();sales.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});sales.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            var metrics=new WrapPanel();decimal gross=Convert.ToDecimal(stats["Gross"]),refund=Convert.ToDecimal(stats["Refund"]);int checks=Convert.ToInt32(stats["Checks"]);
            Metric(metrics,"Выручка",gross.ToString("N2")+" ₽","Оплаченные чеки");Metric(metrics,"Возвраты",(refund).ToString("N2")+" ₽","Товарные возвраты");Metric(metrics,"Чистые продажи",(gross-refund).ToString("N2")+" ₽","Выручка минус возвраты");Metric(metrics,"Средний чек",(checks==0?0:gross/checks).ToString("N2")+" ₽",checks+" чеков");
            sales.Children.Add(metrics);
            var day=query(@"SELECT CONVERT(date,sold_at) AS Day,SUM(sale_total) AS Amount,COUNT(*) AS Checks FROM dbo.View_Sales WHERE status=N'Paid' AND sold_at>=@from AND sold_at<@to GROUP BY CONVERT(date,sold_at) ORDER BY Day;");
            var graph=new StackPanel{Margin=new Thickness(0,6,0,0)};graph.Children.Add(StoreUi.Text("Продажи по дням",18,true));decimal max=day.Rows.Count==0?1:Math.Max(1,day.AsEnumerable().Max(r=>Convert.ToDecimal(r["Amount"])));
            if(day.Rows.Count==0)graph.Children.Add(StoreUi.Text("Нет оплаченных чеков за период.",14,false,"#667085"));
            foreach(DataRow r in day.Rows)
            {
                var row=new Grid{Margin=new Thickness(0,8,0,0)};row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(110)});row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(160)});
                row.Children.Add(StoreUi.Text(Convert.ToDateTime(r["Day"]).ToString("dd.MM.yyyy"),13));var bar=new ProgressBar{Minimum=0,Maximum=(double)max,Value=Convert.ToDouble(r["Amount"]),Height=15,Foreground=StoreUi.Paint("#2677B5"),Background=StoreUi.Paint("#E8EFF7"),VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(bar,1);row.Children.Add(bar);
                var amount=StoreUi.Text(StoreUi.Number(r["Amount"])+" ₽",13,true);amount.HorizontalAlignment=HorizontalAlignment.Right;Grid.SetColumn(amount,2);row.Children.Add(amount);graph.Children.Add(row);
            }
            var chart=StoreUi.Card(new ScrollViewer{Content=graph,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});Grid.SetRow(chart,1);sales.Children.Add(chart);
            tabs.Items.Add(new TabItem{Header="Выручка",Content=sales});
            tabs.Items.Add(new TabItem{Header="По товарам",Content=new StoreList(()=>query(@"SELECT v.product_name AS Product,v.sku AS Article,u.unit_symbol AS Unit,SUM(v.quantity) AS Qty,SUM(v.line_total) AS Amount FROM dbo.View_SalesDetails v JOIN dbo.Sales s ON s.id_sale=v.id_sale JOIN dbo.Products p ON p.id_product=v.id_product JOIN dbo.Units u ON u.id_unit=p.id_unit WHERE s.status=N'Paid' AND v.sold_at>=@from AND v.sold_at<@to GROUP BY v.product_name,v.sku,u.unit_symbol ORDER BY Amount DESC;"),C("Product","Товар",2.5),C("Article","Артикул"),C("Qty","Продано",1,"0.###"),C("Unit","Ед.",0.6),C("Amount","Выручка, ₽",1,"N2"))});
            tabs.Items.Add(new TabItem{Header="Закупки",Content=new StoreList(()=>query(@"SELECT supplier_name AS Supplier,COUNT(*) AS Receipts,SUM(line_count) AS Lines,SUM(receipt_amount) AS Amount FROM dbo.View_GoodsReceipts WHERE status=N'Posted' AND received_at>=@from AND received_at<@to GROUP BY supplier_name ORDER BY Amount DESC;"),C("Supplier","Поставщик",2.5),C("Receipts","Поступлений"),C("Lines","Позиций"),C("Amount","Закуплено, ₽",1.3,"N2"))});
            tabs.Items.Add(new TabItem{Header="Списания",Content=new StoreList(()=>query(@"SELECT reason_name AS Reason,COUNT(*) AS Documents,SUM(line_count) AS Lines FROM dbo.View_Writeoffs WHERE status=N'Posted' AND written_off_at>=@from AND written_off_at<@to GROUP BY reason_name ORDER BY Documents DESC;"),C("Reason","Причина",2.5),C("Documents","Документов"),C("Lines","Позиций"))});
            tabs.Items.Add(new TabItem{Header="Дефицит сейчас",Content=LowStock()});
            tabs.Items.Add(new TabItem{Header="Сроки сейчас",Content=Expiry()});return tabs;
        }
    }
}
