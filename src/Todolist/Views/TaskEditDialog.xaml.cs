using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Todolist.Models;
using Todolist.Services;

namespace Todolist.Views
{
    public partial class TaskEditDialog : Window, INotifyPropertyChanged
    {
        private readonly TaskStore _store;
        private readonly TaskItem _editing;   // null = 新建

        public event PropertyChangedEventHandler PropertyChanged;

        private DateTime _selectedDate;
        public DateTime SelectedDate
        {
            get => _selectedDate;
            set { _selectedDate = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedDate))); }
        }

        public ObservableCollection<string> Tags { get; } = new ObservableCollection<string>();

        /// <param name="existing">编辑已有任务时传入；否则为新建。</param>
        public TaskEditDialog(TaskStore store, TaskItem existing, DateTime defaultDate, string defaultCategory)
        {
            InitializeComponent();
            DataContext = this;
            _store = store;
            _editing = existing;

            categoryBox.ItemsSource = store.Categories.Select(c => c.Name).ToList();

            if (existing != null)
            {
                titleText.Text = "编辑任务 ♡";
                titleBox.Text = existing.Title;
                SelectedDate = existing.Date.Date;
                categoryBox.Text = existing.Category;
                foreach (var t in existing.Tags ?? new List<string>()) Tags.Add(t);
                descBox.Text = existing.Description;
            }
            else
            {
                SelectedDate = defaultDate.Date;
                categoryBox.Text = defaultCategory ?? "";
            }
            calendar.SelectedDate = SelectedDate;
            calendar.DisplayDate = SelectedDate;
            tagChips.ItemsSource = Tags;

            Loaded += (s, e) => titleBox.Focus();
        }

        private void DateButton_Click(object sender, RoutedEventArgs e) => datePopup.IsOpen = true;

        private void Calendar_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
        {
            if (calendar.SelectedDate.HasValue)
            {
                SelectedDate = calendar.SelectedDate.Value.Date;
                datePopup.IsOpen = false;
            }
        }

        private void TagInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter || e.Key == Key.Space)
            {
                var tag = tagInput.Text.Trim();
                if (!string.IsNullOrEmpty(tag) && !Tags.Contains(tag))
                    Tags.Add(tag);
                tagInput.Text = "";
                e.Handled = true;
            }
        }

        private void RemoveTag_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is string tag)
                Tags.Remove(tag);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var title = titleBox.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                titleBox.Focus();
                titleBox.BorderBrush = System.Windows.Media.Brushes.DeepPink;
                return;
            }

            if (_editing == null)
            {
                _store.Add(new TaskItem
                {
                    Title = title,
                    Date = SelectedDate,
                    Category = categoryBox.Text.Trim(),
                    Tags = Tags.ToList(),
                    Description = descBox.Text.Trim()
                });
            }
            else
            {
                _editing.Title = title;
                _editing.Date = SelectedDate;
                _editing.Category = categoryBox.Text.Trim();
                _editing.Tags = Tags.ToList();
                _editing.Description = descBox.Text.Trim();
                _store.Update(_editing);
            }
            Close();
        }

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
