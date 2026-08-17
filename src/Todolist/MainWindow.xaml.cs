using System;
using System.Windows;
using System.Windows.Input;

namespace Todolist
{
    public partial class MainWindow : Window
    {
        private bool _maximized;
        private Rect _restoreBounds;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = App.MainViewModel;
        }

        // ---------- 自定义标题栏 ----------

        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            // 关闭 = 隐藏到托盘（托盘菜单可真正退出）
            Hide();
        }

        private void Max_Click(object sender, RoutedEventArgs e)
        {
            if (_maximized)
            {
                Left = _restoreBounds.Left;
                Top = _restoreBounds.Top;
                Width = _restoreBounds.Width;
                Height = _restoreBounds.Height;
                rootBorder.Margin = new Thickness(10);
                rootBorder.CornerRadius = new CornerRadius(16);
                _maximized = false;
            }
            else
            {
                _restoreBounds = new Rect(Left, Top, Width, Height);
                var wa = SystemParameters.WorkArea;
                Left = wa.Left;
                Top = wa.Top;
                Width = wa.Width;
                Height = wa.Height;
                rootBorder.Margin = new Thickness(0);
                rootBorder.CornerRadius = new CornerRadius(0);
                _maximized = true;
            }
        }

        private void ResizeThumb_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
        {
            if (_maximized) return;
            Width = Math.Max(MinWidth, Width + e.HorizontalChange);
            Height = Math.Max(MinHeight, Height + e.VerticalChange);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (e.GetPosition(this).Y < 46 && !_maximized
                && !Services.UiUtil.IsOnInteractive(e.OriginalSource))
            {
                try { DragMove(); } catch { }
            }
        }

        // ---------- 悬浮窗开关 ----------

        private void ToggleWidget_Click(object sender, RoutedEventArgs e) => App.ToggleWidget();
    }
}
