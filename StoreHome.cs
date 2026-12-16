using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketDesktop
{
    internal static partial class StorePages
    {
        public static Page Home()
        {
            var root=new StackPanel();
            var welcome=StoreUi.Text("Здравствуйте, "+StoreSession.Name,22,true);welcome.Margin=new Thickness(0,0,0,5);root.Children.Add(welcome);
            var cards=new WrapPanel{Margin=new Thickness(0,10,0,16)};root.Children.Add(cards);
            Action refresh=()=>{cards.Children.Clear();var row=Database.StoreDashboard().Rows[0];
                if(StoreSession.Role=="cashier"){Metric(cards,"Продажи за сегодня",S(row,"sales"),"Ваши оплаченные чеки");Metric(cards,"Выручка за сегодня",StoreUi.Number(row["revenue"])+" ₽","До учёта возвратов");}
                else{Metric(cards,"Товары в каталоге",S(row,"products"),"Активные");Metric(cards,"Нужно пополнить",S(row,"lowstock"),"Позиций по зонам");Metric(cards,"Истекает срок",S(row,"nearExpiry"),"Партий до 7 дней");Metric(cards,"Просрочено",S(row,"expired"),"Партий и мест хранения");Metric(cards,"Черновики поступлений",S(row,"receipts"),"Требуют проверки");}
            };
            root.Children.Add(StoreUi.Heading("Быстрые операции"));
            var actions=new WrapPanel();root.Children.Add(actions);
            Action<Window> run=window=>{Show(window);refresh();};
            if(StoreSession.CanCash)
            {
                HomeAction(actions,"Новая продажа","Добавить товары и провести чек",()=>run(new QuickSaleWindow()));
                HomeAction(actions,"Кассовая смена","Открыть или закрыть смену",()=>run(new QuickCashShiftWindow()));
                HomeAction(actions,"Возврат покупателя","Выбрать оплаченный чек",()=>{SelectReturnSource(true);refresh();});
            }
            if(StoreSession.CanStock)
            {
                HomeAction(actions,"Принять поставку","Поставщик, товары и место приёмки",()=>run(new PurchaseReceiptWindow()));
                HomeAction(actions,"Создать заказ","Подготовить заказ поставщику",()=>run(new StoreOrderWindow()));
                HomeAction(actions,"Переместить товар","Со склада в торговый зал",()=>run(new QuickTransferWindow()));
                HomeAction(actions,"Списать товар","Порча и истечение срока",()=>run(new QuickWriteoffWindow()));
                HomeAction(actions,"Инвентаризация","Начать пересчёт в выбранной зоне",()=>{StartStocktake();refresh();});
            }
            actions.Children.Add(StoreUi.Button("Обновить показатели",refresh));
            StoreUi.Try(refresh);return StoreUi.Page("Рабочий стол","Сегодня · "+StoreSession.RoleCaption,new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        }
        private static void Metric(Panel panel,string title,string value,string detail)
        {
            var p=new StackPanel();p.Children.Add(StoreUi.Text(title,13,true,"#475467"));
            var v=StoreUi.Text(value,29,true);v.Margin=new Thickness(0,8,0,4);p.Children.Add(v);p.Children.Add(StoreUi.Text(detail,12,false,"#667085"));
            var card=StoreUi.Card(p);card.Width=205;card.Margin=new Thickness(0,0,12,10);panel.Children.Add(card);
        }
        private static void HomeAction(Panel panel,string title,string description,Action action)
        {
            var button=StoreUi.Button(title,action);var content=new StackPanel();content.Children.Add(StoreUi.Text(title,16,true));var sub=StoreUi.Text(description,12,false,"#667085");sub.Margin=new Thickness(0,3,0,0);content.Children.Add(sub);button.Content=content;button.Background=StoreUi.Paint("#FFFFFF");button.BorderBrush=StoreUi.Paint("#DCE4EF");button.BorderThickness=new Thickness(1);button.Width=250;button.MinHeight=82;button.HorizontalContentAlignment=HorizontalAlignment.Left;button.Margin=new Thickness(0,0,12,12);panel.Children.Add(button);
        }
    }
}
