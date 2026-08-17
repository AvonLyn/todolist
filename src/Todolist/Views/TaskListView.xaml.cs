using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace Todolist.Views
{
    public partial class TaskListView : UserControl
    {
        public TaskListView()
        {
            InitializeComponent();
            UpdateEmpty();
        }

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(TaskListView),
                new PropertyMetadata(null, (d, e) => ((TaskListView)d).OnItemsChanged()));

        public IEnumerable ItemsSource
        {
            get => (IEnumerable)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public static readonly DependencyProperty EmptyTextProperty =
            DependencyProperty.Register(nameof(EmptyText), typeof(string), typeof(TaskListView),
                new PropertyMetadata("这里空空的呢", (d, e) => ((TaskListView)d).UpdateEmpty()));

        public string EmptyText
        {
            get => (string)GetValue(EmptyTextProperty);
            set => SetValue(EmptyTextProperty, value);
        }

        private void OnItemsChanged()
        {
            items.ItemsSource = ItemsSource;
            if (ItemsSource is System.Collections.Specialized.INotifyCollectionChanged cc)
                cc.CollectionChanged += (s, e) => UpdateEmpty();
            UpdateEmpty();
        }

        private void UpdateEmpty()
        {
            bool empty = true;
            var src = items.ItemsSource;
            if (src != null)
            {
                var en = src.GetEnumerator();
                empty = !en.MoveNext();
                if (en is System.IDisposable disp) disp.Dispose();
            }
            emptyPanel.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            emptyText.Text = EmptyText;
        }
    }
}
