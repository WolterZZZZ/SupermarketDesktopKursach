using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace SupermarketDesktop
{
    internal static class StoreUi
    {
        public static Brush Paint(string hex) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
        public static TextBlock Text(string text, double size = 14, bool bold = false, string color = "#172B4D")
        {
            return new TextBlock { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = Paint(color), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        }
        public static Button Button(string text, Action action, bool primary = false)
        {
            var b = new Button { Content = text, MinHeight = 40, Padding = new Thickness(15,9,15,9), Background = Paint(primary ? "#2463B5" : "#FFFFFF"), Foreground = Paint(primary ? "#FFFFFF" : "#25466D"), BorderBrush = Paint(primary ? "#2463B5" : "#D5DFEC"), Margin = new Thickness(0,0,8,8) };
            b.Click += (s,e) => Try(action); return b;
        }
        public static void Try(Action action) { try { action(); } catch(Exception ex) { Error(ex); } }
        public static void Error(Exception ex)
        {
            var sql = ex.GetBaseException() as System.Data.SqlClient.SqlException;
            string message = ex is InvalidOperationException ? ex.Message : sql == null ? ex.Message :
                sql.Number >= 51000 && sql.Number < 52000 ? sql.Message :
                sql.Number == 2601 || sql.Number == 2627 ? "Запись с такими данными уже существует." :
                sql.Number == 547 ? "Данные связаны с другими документами или нарушены допустимые значения." :
                sql.Number == 229 ? "У вашей учётной записи нет разрешения на действие." : "Не удалось выполнить операцию. Проверьте подключение и обратитесь к администратору.";
            // Full diagnostic details remain in the local diagnostic trace, not employee dialogs.
            System.Diagnostics.Trace.WriteLine(DateTime.Now.ToString("s") + " " + ex.GetType().Name + ": " + ex.Message);
            MessageBox.Show(message, "Не удалось выполнить действие", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        public static bool Confirm(string message) { return MessageBox.Show(message,"Подтверждение",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes; }
        public static Border Card(UIElement child, double padding = 16)
        {
            return new Border { Background = Brushes.White, BorderBrush = Paint("#E1E7EF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(padding), Child = child };
        }
        public static StackPanel Heading(string title, string subtitle = "")
        {
            var p = new StackPanel { Margin = new Thickness(0,0,0,16) };
            p.Children.Add(Text(title,26,true));
            if(!string.IsNullOrEmpty(subtitle)) { var s=Text(subtitle,13,false,"#667085"); s.Margin=new Thickness(0,4,0,0); p.Children.Add(s); }
            return p;
        }
        public static Grid Layout()
        {
            var root = new Grid { Margin = new Thickness(28,24,28,22) };
            root.RowDefinitions.Add(new RowDefinition { Height=GridLength.Auto }); root.RowDefinitions.Add(new RowDefinition { Height=new GridLength(1,GridUnitType.Star) });
            return root;
        }
        public static Page Page(string title, string subtitle, UIElement body)
        {
            var root=Layout(); root.Children.Add(Heading(title,subtitle)); Grid.SetRow(body,1); root.Children.Add(body);
            return new Page { Background=Paint("#F3F6FA"), Content=root, Title=title };
        }
        public static Page Tabs(string title, string subtitle, params Tuple<string,Func<UIElement>>[] sections)
        {
            var tabs = new TabControl { Background=Brushes.Transparent, BorderThickness=new Thickness(0), Padding=new Thickness(0) };
            foreach(var section in sections)
            {
                var tab = new TabItem { Header=section.Item1, Tag=section.Item2, Padding=new Thickness(16,10,16,10) };
                tabs.Items.Add(tab);
            }
            Action load=() => {
                var selected=tabs.SelectedItem as TabItem; if(selected==null || selected.Content!=null) return;
                try { selected.Content=((Func<UIElement>)selected.Tag)(); }
                catch(Exception ex) { var p=new StackPanel(); p.Children.Add(Text("Не удалось загрузить раздел.",16,true)); p.Children.Add(Button("Повторить",()=>{selected.Content=null; loadLater(tabs);},true)); selected.Content=p; Error(ex); }
            };
            tabs.SelectionChanged+=(s,e)=>{if(e.Source==tabs)load();}; tabs.SelectedIndex=0; load();
            return Page(title,subtitle,tabs);
        }
        private static void loadLater(TabControl tabs)
        {
            var t=tabs.SelectedItem as TabItem; if(t!=null) Try(()=>t.Content=((Func<UIElement>)t.Tag)());
        }
        public static Tuple<string,Func<UIElement>> Tab(string title, Func<UIElement> builder) { return Tuple.Create(title,builder); }
        public static int Key(DataRow row, string name = "Key") { if(row==null) throw new InvalidOperationException("Выберите строку в списке."); return Convert.ToInt32(row[name]); }
        public static string Str(DataRow row, string column) { return row==null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? "" : Convert.ToString(row[column],CultureInfo.CurrentCulture); }
        public static string Number(object value, string format="N2") { return value==null || value==DBNull.Value ? "—" : Convert.ToDecimal(value).ToString(format,CultureInfo.CurrentCulture); }
        public static decimal Decimal(string value, string label, decimal min=0)
        {
            decimal number;
            string clean=(value??"").Trim().Replace(" ", "").Replace("\u00a0","").Replace(",",".");
            if(!decimal.TryParse(clean, NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out number) || number<min)
                throw new InvalidOperationException("Проверьте поле «"+label+"».");
            return number;
        }
        public static void ShowWindow(Window window) { window.Owner=Application.Current.MainWindow; window.ShowDialog(); }
    }

    internal sealed class StoreColumn
    {
        public string Name, Caption, Format; public double Weight;
        public StoreColumn(string name,string caption,double weight=1,string format=null) {Name=name;Caption=caption;Weight=weight;Format=format;}
    }
    internal sealed class StoreList : Grid
    {
        private readonly Func<DataTable> _query;
        private readonly StoreColumn[] _cols;
        private DataTable _data;
        private readonly DataGrid _grid=new DataGrid();
        private readonly TextBox _search=new TextBox { MinWidth=240,Height=40,Margin=new Thickness(0,0,10,8) };
        private readonly ComboBox _category=new ComboBox{MinWidth=185,Height=40,Margin=new Thickness(0,0,10,8),Visibility=Visibility.Collapsed};
        private string _categoryColumn;
        private string[] _searchExtra=new string[0];
        private readonly ComboBox _filter=new ComboBox { MinWidth=175,Height=40, Margin=new Thickness(0,0,10,8) };
        private readonly TextBlock _count=StoreUi.Text("",12,false,"#667085");
        private readonly TextBlock _empty=StoreUi.Text("Нет подходящих записей",16,true,"#667085");
        private readonly WrapPanel _actions=new WrapPanel();
        private readonly List<Tuple<Button,Predicate<DataRow>>> _rowActions=new List<Tuple<Button,Predicate<DataRow>>>();
        private string _filterColumn, _defaultFilter;
        private bool _loading;
        public DataRow Selected { get { var r=_grid.SelectedItem as DataRowView; return r==null?null:r.Row; } }
        public Action<DataRow> OpenRow { get; set; }
        public StoreList(Func<DataTable> query, params StoreColumn[] cols)
        {
            _query=query;_cols=cols;
            RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var controls=new DockPanel { Margin=new Thickness(0,0,0,12) };
            var searchArea=new WrapPanel { VerticalAlignment=VerticalAlignment.Center };
            var label=StoreUi.Text("Поиск",13,true);label.Margin=new Thickness(0,0,10,8);searchArea.Children.Add(label);
            _search.ToolTip="Поиск по отображаемым данным, названию, артикулу или штрихкоду"; searchArea.Children.Add(_search);
            _filter.Visibility=Visibility.Collapsed;searchArea.Children.Add(_filter);searchArea.Children.Add(_category);
            controls.Children.Add(searchArea);var filtersCard=StoreUi.Card(controls,12);filtersCard.Margin=new Thickness(0,0,0,12);controls.Margin=new Thickness(0);Children.Add(filtersCard);
            _actions.Margin=new Thickness(0,0,0,8);_actions.Children.Add(StoreUi.Button("Обновить",Reload));Grid.SetRow(_actions,1);Children.Add(_actions);
            _grid.AutoGenerateColumns=false;_grid.IsReadOnly=true;_grid.CanUserAddRows=false;_grid.SelectionUnit=DataGridSelectionUnit.FullRow;
            _grid.SelectionMode=DataGridSelectionMode.Single;_grid.CanUserReorderColumns=false; _grid.EnableRowVirtualization=true;_grid.EnableColumnVirtualization=true;
            _grid.RowHeight=40;_grid.FontSize=13;_grid.HeadersVisibility=DataGridHeadersVisibility.Column;_grid.HorizontalGridLinesBrush=StoreUi.Paint("#E8EDF2");
            foreach(var c in cols)
            {
                var binding=new Binding("["+c.Name+"]"){TargetNullValue="—"};
                if(c.Format!=null)binding.StringFormat=c.Format;
                var cellStyle=new Style(typeof(TextBlock)); cellStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty,VerticalAlignment.Center));cellStyle.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));cellStyle.Setters.Add(new Setter(TextBlock.MarginProperty,new Thickness(8,0,8,0)));
                var line=new DataGridTextColumn{Header=c.Caption,Binding=binding,SortMemberPath=c.Name, Width=new DataGridLength(c.Weight,DataGridLengthUnitType.Star),MinWidth=86,ElementStyle=cellStyle};
                if(c.Name=="State"||c.Name=="Priority")
                {
                    cellStyle.Setters.Add(new Setter(TextBlock.FontWeightProperty,FontWeights.SemiBold));
                    foreach(var state in new[]{"Просрочен","Истекает","Нет в наличии","Требует пополнения","Нет цены","В архиве","Отменён","Разрешён","Отключён","Не настроен","Уволен"})
                    {
                        var trigger=new DataTrigger{Binding=new Binding("["+c.Name+"]"),Value=state};
                        trigger.Setters.Add(new Setter(TextBlock.ForegroundProperty,StoreUi.Paint(state=="Просрочен"||state=="Отключён"?"#B42318":state=="Истекает"||state=="Не настроен"?"#B54708":state=="Разрешён"?"#137A51":"#667085")));cellStyle.Triggers.Add(trigger);
                    }
                }
                _grid.Columns.Add(line);
            }
            var overlay=new Grid();overlay.Children.Add(_grid);_empty.HorizontalAlignment=HorizontalAlignment.Center;_empty.VerticalAlignment=VerticalAlignment.Center;_empty.IsHitTestVisible=false;overlay.Children.Add(_empty);
            var card=StoreUi.Card(overlay,8);_grid.BorderThickness=new Thickness(0);Grid.SetRow(card,2);Children.Add(card);
            _count.Margin=new Thickness(2,8,0,0);Grid.SetRow(_count,3);Children.Add(_count);
            _search.TextChanged+=(s,e)=>Apply();_filter.SelectionChanged+=(s,e)=>Apply();_category.SelectionChanged+=(s,e)=>Apply();
            _grid.SelectionChanged+=(s,e)=>UpdateActions();
            _grid.MouseDoubleClick+=(s,e)=>{if(Selected!=null && OpenRow!=null)StoreUi.Try(()=>OpenRow(Selected));};
            _grid.KeyDown+=(s,e)=>{if(e.Key==Key.Enter && Selected!=null&&OpenRow!=null){e.Handled=true;StoreUi.Try(()=>OpenRow(Selected));}};
            Reload();
        }
        public StoreList Filter(string column, string defaultValue=null)
        {
            _filterColumn=column;_defaultFilter=defaultValue;_filter.Visibility=Visibility.Visible;FillFilter();Apply();return this;
        }
        public StoreList SearchAlso(params string[] columns){_searchExtra=columns;Apply();return this;}
        public StoreList CategoryFilter(string column) { _categoryColumn=column;_category.Visibility=Visibility.Visible;FillFilter();Apply();return this; }
        public StoreList Action(string caption, Action handler, bool primary=false)
        {
            _actions.Children.Insert(Math.Max(0,_actions.Children.Count-1),StoreUi.Button(caption,handler,primary));return this;
        }
        public StoreList RowAction(string caption, Action<DataRow> handler, Predicate<DataRow> allowed=null, bool primary=false)
        {
            var button=StoreUi.Button(caption,()=>{var row=Selected;if(row==null)return;if(allowed!=null&&!allowed(row))return;handler(row);},primary);
            _actions.Children.Insert(Math.Max(0,_actions.Children.Count-1),button);_rowActions.Add(Tuple.Create(button,allowed));UpdateActions();return this;
        }
        private void UpdateActions() { foreach(var pair in _rowActions) pair.Item1.IsEnabled=Selected!=null&&(pair.Item2==null||pair.Item2(Selected)); }
        public void Reload()
        {
            try { _data=_query();FillFilter();Apply(); }
            catch(Exception ex){_data=null;_grid.ItemsSource=null;_empty.Text="Не удалось загрузить данные";_empty.Visibility=Visibility.Visible;_count.Text="";UpdateActions();StoreUi.Error(ex);}
        }
        private void FillFilter()
        {
            if(_data==null)return;
            _loading=true;
            Fill(_category,_categoryColumn,"Все категории");
            if(_filterColumn==null||!_data.Columns.Contains(_filterColumn)){_loading=false;return;}
            _loading=true;string selected=Convert.ToString(_filter.SelectedItem);_filter.Items.Clear();_filter.Items.Add("Все");
            foreach(var item in _data.AsEnumerable().Select(r=>StoreUi.Str(r,_filterColumn)).Where(x=>x.Length>0).Distinct().OrderBy(x=>x))_filter.Items.Add(item);
            _filter.SelectedItem=_filter.Items.Contains(selected)?selected:_filter.Items.Contains(_defaultFilter??"")?_defaultFilter:"Все";_loading=false;
        }
        private void Fill(ComboBox box,string col,string all) { if(col==null||!_data.Columns.Contains(col))return;string selected=Convert.ToString(box.SelectedItem);box.Items.Clear();box.Items.Add(all);foreach(var x in _data.AsEnumerable().Select(r=>StoreUi.Str(r,col)).Where(x=>x.Length>0).Distinct().OrderBy(x=>x))box.Items.Add(x);box.SelectedItem=box.Items.Contains(selected)?selected:all; }
        private void Apply()
        {
            if(_data==null||_loading)return;
            string[] terms=(_search.Text??"").Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);string filter=Convert.ToString(_filter.SelectedItem);
            string category=Convert.ToString(_category.SelectedItem);
            var rows=_data.AsEnumerable().Where(r=>(_categoryColumn==null||category=="Все категории"||string.IsNullOrEmpty(category)||StoreUi.Str(r,_categoryColumn)==category)&&(_filterColumn==null||filter=="Все"||string.IsNullOrEmpty(filter)||StoreUi.Str(r,_filterColumn)==filter)&&terms.All(t=>_cols.Select(c=>c.Name).Concat(_searchExtra).Any(c=>StoreUi.Str(r,c).IndexOf(t,StringComparison.CurrentCultureIgnoreCase)>=0)));
            var result=_data.Clone();foreach(var row in rows)result.ImportRow(row);
            _grid.ItemsSource=result.DefaultView;_count.Text="Показано: "+result.Rows.Count+" из "+_data.Rows.Count;
            _empty.Text="Нет подходящих записей";_empty.Visibility=result.Rows.Count==0?Visibility.Visible:Visibility.Collapsed;UpdateActions();
        }
    }

    internal sealed class StoreForm : Window
    {
        private readonly StackPanel _fields=new StackPanel();
        private readonly Button _save;
        private readonly TextBlock _error=StoreUi.Text("",13,false,"#B42318");
        private Action _onSave;
        public StoreForm(string title,string description="",double width=580,double height=650)
        {
            Title=title;Width=width;Height=Math.Min(height,SystemParameters.WorkArea.Height-35);MinWidth=420;MinHeight=300;WindowStartupLocation=WindowStartupLocation.CenterOwner;Owner=Application.Current.MainWindow;Background=StoreUi.Paint("#F3F6FA");FontFamily=new FontFamily("Segoe UI");
            var root=new Grid{Margin=new Thickness(22)};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            root.Children.Add(StoreUi.Heading(title,description));var scroll=new ScrollViewer{Content=_fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Grid.SetRow(scroll,1);root.Children.Add(scroll);
            var footer=new StackPanel{Margin=new Thickness(0,10,0,0)};footer.Children.Add(_error);var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
            buttons.Children.Add(StoreUi.Button("Отмена",()=>DialogResult=false));
            _save=StoreUi.Button("Сохранить",()=>{try{_save.IsEnabled=false;_onSave();DialogResult=true;}catch(Exception ex){_error.Text="Проверьте данные и повторите.";StoreUi.Error(ex);_save.IsEnabled=true;}},true);
            buttons.Children.Add(_save);footer.Children.Add(buttons);Grid.SetRow(footer,2);root.Children.Add(footer);Content=root;
        }
        public void Add(string label,FrameworkElement element)
        {
            var heading=StoreUi.Text(label,13,true,"#475467");heading.Margin=new Thickness(0,6,0,6);_fields.Children.Add(heading);element.Margin=new Thickness(0,0,0,6);_fields.Children.Add(element);
        }
        public TextBox Input(string label,string value="",bool multiline=false)
        {
            var box=new TextBox{Text=value??"",MinHeight=36,AcceptsReturn=multiline,TextWrapping=multiline?TextWrapping.Wrap:TextWrapping.NoWrap};if(multiline){box.Height=80;box.VerticalContentAlignment=VerticalAlignment.Top;}Add(label,box);return box;
        }
        public CheckBox Check(string label,bool value=false){var box=new CheckBox{Content=label,IsChecked=value,Margin=new Thickness(0,8,0,8)};_fields.Children.Add(box);return box;}
        public ComboBox Choice(string label,IEnumerable<LookupOption> values,object selected=null,bool optional=false)
        {
            var options=values.ToList();if(optional)options.Insert(0,new LookupOption{Value=null,Caption="Не указано"});
            var box=new ComboBox{ItemsSource=options,DisplayMemberPath="Caption",SelectedValuePath="Value",Height=36};
            if(selected!=null&&selected!=DBNull.Value)box.SelectedValue=Convert.ToString(selected,CultureInfo.InvariantCulture);else box.SelectedIndex=optional?0:-1;
            Add(label,box);return box;
        }
        public DatePicker Date(string label,DateTime? value=null){var box=new DatePicker{SelectedDate=value,Height=36};Add(label,box);return box;}
        public bool Run(Action save,string caption="Сохранить"){_onSave=save;_save.Content=caption;return ShowDialog()==true;}
        public static int Id(ComboBox box,string field){int id;if(box.SelectedValue==null||!int.TryParse(Convert.ToString(box.SelectedValue),out id))throw new InvalidOperationException("Выберите "+field+".");return id;}
        public static int? OptionalId(ComboBox box){int id;return box.SelectedValue!=null&&int.TryParse(Convert.ToString(box.SelectedValue),out id)?(int?)id:null;}
        public static string Required(TextBox box,string label){string value=box.Text.Trim();if(value.Length==0)throw new InvalidOperationException("Заполните поле «"+label+"».");return value;}
        public static string Optional(TextBox box){string value=box.Text.Trim();return value.Length==0?null:value;}
        public static int? OptionalInt(TextBox box,string label){if(string.IsNullOrWhiteSpace(box.Text))return null;int n;if(!int.TryParse(box.Text,out n)||n<0)throw new InvalidOperationException("Проверьте поле «"+label+"».");return n;}
    }

    internal sealed class StoreDetailWindow : Window
    {
        public StoreDetailWindow(string title,string subtitle,params Tuple<string,Func<UIElement>>[] tabs)
        {
            Title=title;Width=Math.Min(1100,SystemParameters.WorkArea.Width-30);Height=Math.Min(720,SystemParameters.WorkArea.Height-40);MinWidth=650;MinHeight=400;WindowStartupLocation=WindowStartupLocation.CenterOwner;Owner=Application.Current.MainWindow;Background=StoreUi.Paint("#F3F6FA");
            // Page can be hosted in a Frame inside an ordinary dialog.
            var frame=new Frame{NavigationUIVisibility=System.Windows.Navigation.NavigationUIVisibility.Hidden};Content=frame;frame.Navigate(StoreUi.Tabs(title,subtitle,tabs));
        }
    }
}
