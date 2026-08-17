using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows;
using System.Windows.Forms;
using Todolist.Services;
using Todolist.ViewModels;
using Todolist.Widget;

namespace Todolist
{
    public partial class App : System.Windows.Application
    {
        public static TaskStore Store { get; private set; }
        public static MainViewModel MainViewModel { get; private set; }

        private static MainWindow _mainWindow;
        private static FloatingWidget _widget;
        private NotifyIcon _tray;
        private ToolStripMenuItem _widgetMenuItem;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            Store = TaskStore.Instance;
            MainViewModel = new MainViewModel(Store);

            _mainWindow = new MainWindow();
            MainWindow = _mainWindow;
            _mainWindow.Show();

            if (Store.Settings.WidgetVisible)
                ShowWidget();

            SetupTray();
        }

        // ---------- 主窗口 ----------

        public static void ShowMainWindow()
        {
            if (_mainWindow == null) return;
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }

        // ---------- 悬浮窗 ----------

        public static void ToggleWidget()
        {
            if (_widget != null && _widget.IsVisible)
            {
                _widget.Hide();
                Store.Settings.WidgetVisible = false;
            }
            else
            {
                ShowWidget();
            }
            Store.SaveSettings();
            (Current as App)?.UpdateWidgetMenu();
        }

        private static void ShowWidget()
        {
            if (_widget == null)
            {
                _widget = new FloatingWidget(Store);
                _widget.Closed += (s, e2) => _widget = null;
            }
            _widget.Refresh();
            _widget.Show();
            Store.Settings.WidgetVisible = true;
        }

        private void UpdateWidgetMenu()
        {
            if (_widgetMenuItem != null)
                _widgetMenuItem.Checked = _widget != null && _widget.IsVisible;
        }

        // ---------- 托盘 ----------

        private void SetupTray()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("🌸 打开 Todolist", null, (s, e) => ShowMainWindow());
            _widgetMenuItem = new ToolStripMenuItem("📌 桌面悬浮窗") { CheckOnClick = true };
            _widgetMenuItem.CheckedChanged += (s, e) =>
            {
                if (_widgetMenuItem.Checked != (_widget != null && _widget.IsVisible))
                    ToggleWidget();
            };
            _widgetMenuItem.Checked = Store.Settings.WidgetVisible;
            menu.Items.Add(_widgetMenuItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => ExitApp());

            _tray = new NotifyIcon
            {
                Icon = CreateHeartIcon(),
                Text = "Todolist - 今日待办",
                Visible = true,
                ContextMenuStrip = menu
            };
            _tray.DoubleClick += (s, e) => ShowMainWindow();
        }

        /// <summary>运行时绘制托盘图标：粉底圆 + 白爱心。</summary>
        private static Icon CreateHeartIcon()
        {
            const int size = 64;
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var brush = new SolidBrush(Color.FromArgb(248, 165, 194)))
                    g.FillEllipse(brush, 2, 2, size - 4, size - 4);
                using (var font = new System.Drawing.Font(new FontFamily("Segoe UI Symbol"), 30, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel))
                using (var white = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("♥", font, white, new RectangleF(0, -3, size, size), sf);
                }
            }
            var icon = Icon.FromHandle(bmp.GetHicon());
            return icon;
        }

        private void ExitApp()
        {
            Store.SaveNow();
            Store.SaveSettings();
            _tray.Visible = false;
            _tray.Dispose();
            Shutdown();
        }

        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            Store.SaveNow();
            Store.SaveSettings();
            base.OnSessionEnding(e);
        }
    }
}
