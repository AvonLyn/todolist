using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Todolist.Models;
using Todolist.Services;

namespace Todolist.Widget
{
    /// <summary>
    /// 桌面悬浮窗：显示今日未完成任务，可直接勾选；与主窗口通过 TaskStore 事件双向同步。
    /// 窗口沉在所有普通窗口之下（贴桌面层），回到桌面时即可看到；点击/拖动也不会浮上来。
    /// </summary>
    public partial class FloatingWidget : Window
    {
        private readonly TaskStore _store;

        // ---------- 沉底所需的 Win32 ----------
        private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        private const int WM_WINDOWPOSCHANGING = 0x0046;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOACTIVATE = 0x0010;

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x, y, cx, cy;
            public uint flags;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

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

        // ---------- 保持在桌面最底层 ----------

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            SinkToBottom(hwnd);
            HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        }

        /// <summary>任何 z-order 变动（点击、拖动、显示）都强制沉回底层。</summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_WINDOWPOSCHANGING)
            {
                var pos = Marshal.PtrToStructure<WINDOWPOS>(lParam);
                pos.hwndInsertAfter = HWND_BOTTOM;
                Marshal.StructureToPtr(pos, lParam, false);
            }
            return IntPtr.Zero;
        }

        /// <summary>Win+D / Win+M 会最小化所有窗口，这里立刻还原，保证回到桌面就能看到。</summary>
        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
                var hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero) SinkToBottom(hwnd);
            }
        }

        private static void SinkToBottom(IntPtr hwnd)
        {
            SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        // 位置记忆（拖动结束时在头部拖拽处理里落盘，这里只更新内存值）
        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            _store.Settings.WidgetLeft = Left;
            _store.Settings.WidgetTop = Top;
        }
    }
}
