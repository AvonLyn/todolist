using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Todolist.Models;
using Todolist.Services;

namespace Todolist.Views
{
    public partial class CategoryManagerDialog : Window
    {
        private static readonly string[] Palette =
            { "#F8A5C2", "#FDA7DF", "#A5D8FF", "#74B9FF", "#FFD6A5", "#B8F1CC", "#E6C6FF", "#FFB3BA" };

        private readonly TaskStore _store;
        private string _selectedColor;
        private Border _selectedSwatch;

        public CategoryManagerDialog(TaskStore store)
        {
            InitializeComponent();
            _store = store;
            catList.ItemsSource = store.Categories;
            BuildPalette();
        }

        private void BuildPalette()
        {
            foreach (var hex in Palette)
            {
                var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
                var swatch = new Border
                {
                    Width = 24,
                    Height = 24,
                    CornerRadius = new CornerRadius(12),
                    Background = brush,
                    Margin = new Thickness(3),
                    Cursor = Cursors.Hand,
                    BorderThickness = new Thickness(2),
                    BorderBrush = System.Windows.Media.Brushes.Transparent,
                    Tag = hex,
                    ToolTip = hex
                };
                swatch.MouseLeftButtonDown += (s, e) => SelectColor(swatch);
                colorPanel.Children.Add(swatch);
            }
            SelectColor((Border)colorPanel.Children[0]);
        }

        private void SelectColor(Border swatch)
        {
            if (_selectedSwatch != null)
                _selectedSwatch.BorderBrush = System.Windows.Media.Brushes.Transparent;
            _selectedSwatch = swatch;
            _selectedSwatch.BorderBrush = (SolidColorBrush)FindResource("PinkDeepBrush");
            _selectedColor = (string)swatch.Tag;
        }

        private void AddCategory_Click(object sender, RoutedEventArgs e)
        {
            var name = nameBox.Text.Trim();
            if (string.IsNullOrEmpty(name)) { nameBox.Focus(); return; }
            if (_store.Categories.Any(c => c.Name == name))
            {
                ConfirmDialog.Show(this, "这个类别已经存在啦");
                return;
            }
            _store.AddCategory(new Category
            {
                Name = name,
                Icon = string.IsNullOrWhiteSpace(iconBox.Text) ? "🏷" : iconBox.Text.Trim(),
                Color = _selectedColor
            });
            nameBox.Text = "";
            iconBox.Text = "🏷";
        }

        private void DeleteCategory_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is Category cat)
            {
                if (ConfirmDialog.Show(this, $"删除类别「{cat.Name}」？\n里面的任务不会被删，只会变成未分类哦", "删除"))
                    _store.RemoveCategory(cat);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (e.GetPosition(this).Y < 40 && !Services.UiUtil.IsOnInteractive(e.OriginalSource))
            {
                try { DragMove(); } catch { }
            }
        }
    }
}
