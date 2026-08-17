using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Todolist.Models;
using Todolist.Services;

namespace Todolist.Widget
{
    /// <summary>桌面悬浮窗：显示今日未完成任务，可直接勾选；与主窗口通过 TaskStore 事件双向同步。</summary>
    public partial class FloatingWidget : Window
    {
        private readonly TaskStore _store;

        public FloatingWidget(TaskStore store)
        {
            InitializeComponent();
            _store = store;
            _store.TasksChanged += (s, e) => Dispatcher.Invoke(Refresh);

            Opacity = store.Settings.WidgetOpacity;
            WindowStartupLocation = WindowStartupLocation.Manual;
            if (!double.IsNaN(store.Settings.WidgetLeft) && !double.IsNaN(store.Settings.WidgetTop))
            {
                Left = store.Settings.WidgetLeft;
                Top = store.Settings.WidgetTop;
            }
            else
            {
                // 默认贴屏幕右上，避免挡住主窗口
                var wa = SystemParameters.WorkArea;
                Left = wa.Right - Width - 24;
                Top = wa.Top + 40;
            }

            Refresh();

            // 仅头部可拖动（避免误吞勾选框/按钮点击）
            header.MouseLeftButtonDown += (s, e) =>
            {
                if (Services.UiUtil.IsOnInteractive(e.OriginalSource)) return;
                try { DragMove(); } catch { }
                _store.Settings.WidgetLeft = Left;
                _store.Settings.WidgetTop = Top;
                _store.SaveSettings();
            };
        }

        public void Refresh()
        {
            dateText.Text = DateTime.Today.ToString("M月d日");
            var list = _store.IncompleteForDate(DateTime.Today).ToList();
            items.ItemsSource = list;
            bool empty = list.Count == 0;
            emptyPanel.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            scroll.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Task_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.DataContext is TaskItem task)
                _store.Toggle(task);
        }

        private void OpenMain_Click(object sender, RoutedEventArgs e) => App.ShowMainWindow();

        private void Hide_Click(object sender, RoutedEventArgs e) => App.ToggleWidget();

        // 位置记忆（拖动结束时在头部拖拽处理里落盘，这里只更新内存值）
        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            _store.Settings.WidgetLeft = Left;
            _store.Settings.WidgetTop = Top;
        }
    }
}
