using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Todolist.Models;
using Todolist.Services;

namespace Todolist.ViewModels
{
    /// <summary>左侧导航项：kind = today / calendar / category。</summary>
    public class NavItem : ObservableObject
    {
        public string Kind { get; set; }
        public string Title { get; set; }
        public string Icon { get; set; }
        public string Color { get; set; }

        public static IEnumerable<NavItem> Build(TaskStore store)
        {
            yield return new NavItem { Kind = "today", Title = "今天", Icon = "🌸" };
            yield return new NavItem { Kind = "calendar", Title = "日历", Icon = "🗓" };
            foreach (var c in store.Categories)
                yield return new NavItem { Kind = "category", Title = c.Name, Icon = c.Icon, Color = c.Color };
        }
    }

    /// <summary>标签筛选 chip。</summary>
    public class TagFilterItem : ObservableObject
    {
        private bool _isSelected;
        public string Name { get; set; }
        public bool IsSelected
        {
            get => _isSelected;
            set { if (Set(ref _isSelected, value)) SelectionChanged?.Invoke(this, EventArgs.Empty); }
        }
        public event EventHandler SelectionChanged;
    }

    /// <summary>日历格子。</summary>
    public class DayCell
    {
        public DateTime Date { get; set; }
        public bool IsCurrentMonth { get; set; }
        public bool IsToday { get; set; }
        public List<TaskItem> Previews { get; set; } = new List<TaskItem>();
        public int ExtraCount { get; set; }
    }

    public class MainViewModel : ObservableObject
    {
        private readonly TaskStore _store;

        public MainViewModel(TaskStore store)
        {
            _store = store;
            _store.TasksChanged += (s, e) => Application.Current?.Dispatcher.Invoke(RefreshAll);

            RebuildNav();
            SelectedNav = NavItems.First();

            RefreshAll();
        }

        // ---------- 导航 ----------

        public ObservableCollection<NavItem> NavItems { get; } = new ObservableCollection<NavItem>();

        private NavItem _selectedNav;
        public NavItem SelectedNav
        {
            get => _selectedNav;
            set
            {
                if (Set(ref _selectedNav, value))
                {
                    OnPropertyChanged(nameof(ShowToday));
                    OnPropertyChanged(nameof(ShowCalendar));
                    OnPropertyChanged(nameof(ShowCategory));
                    OnPropertyChanged(nameof(ShowSearch));
                    RefreshLists();
                }
            }
        }

        public bool ShowToday => !IsSearching && _selectedNav?.Kind == "today";
        public bool ShowCalendar => !IsSearching && _selectedNav?.Kind == "calendar";
        public bool ShowCategory => !IsSearching && _selectedNav?.Kind == "category";
        public bool ShowSearch => IsSearching;

        // ---------- 搜索与标签筛选 ----------

        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (Set(ref _searchText, value))
                {
                    OnPropertyChanged(nameof(ShowToday));
                    OnPropertyChanged(nameof(ShowCalendar));
                    OnPropertyChanged(nameof(ShowCategory));
                    OnPropertyChanged(nameof(ShowSearch));
                    RefreshLists();
                }
            }
        }

        public bool IsSearching => !string.IsNullOrWhiteSpace(_searchText);

        public ObservableCollection<TagFilterItem> TagFilters { get; } = new ObservableCollection<TagFilterItem>();

        public IEnumerable<string> SelectedTags => TagFilters.Where(t => t.IsSelected).Select(t => t.Name);

        private bool TagMatch(TaskItem t)
        {
            var sel = SelectedTags.ToList();
            return sel.Count == 0 || (t.Tags != null && sel.All(tag => t.Tags.Contains(tag)));
        }

        // ---------- 今日视图 ----------

        private DateTime _currentDate = DateTime.Today;
        public DateTime CurrentDate
        {
            get => _currentDate;
            set { if (Set(ref _currentDate, value)) RefreshLists(); }
        }

        public ObservableCollection<TaskItem> TodayItems { get; } = new ObservableCollection<TaskItem>();

        public ICommand PrevDayCommand => new RelayCommand(_ => CurrentDate = CurrentDate.AddDays(-1));
        public ICommand NextDayCommand => new RelayCommand(_ => CurrentDate = CurrentDate.AddDays(1));
        public ICommand GoTodayCommand => new RelayCommand(_ => CurrentDate = DateTime.Today);

        // ---------- 类别视图 ----------

        public ObservableCollection<TaskItem> CategoryItems { get; } = new ObservableCollection<TaskItem>();

        // ---------- 搜索结果 ----------

        public ObservableCollection<TaskItem> SearchResults { get; } = new ObservableCollection<TaskItem>();

        // ---------- 日历 ----------

        private DateTime _currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        public DateTime CurrentMonth
        {
            get => _currentMonth;
            set { if (Set(ref _currentMonth, value)) RefreshCalendar(); }
        }

        public ObservableCollection<DayCell> MonthDays { get; } = new ObservableCollection<DayCell>();

        public ICommand PrevMonthCommand => new RelayCommand(_ => CurrentMonth = CurrentMonth.AddMonths(-1));
        public ICommand NextMonthCommand => new RelayCommand(_ => CurrentMonth = CurrentMonth.AddMonths(1));
        public ICommand GoThisMonthCommand => new RelayCommand(_ => CurrentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));

        public ICommand OpenDayCommand => new RelayCommand(p =>
        {
            if (p is DayCell cell)
            {
                CurrentDate = cell.Date;
                SelectedNav = NavItems.First(n => n.Kind == "today");
            }
        });

        // ---------- 任务操作命令 ----------

        public ICommand ToggleCommand => new RelayCommand(p =>
        {
            if (p is TaskItem t) _store.Toggle(t);
        });

        public ICommand AddTaskCommand => new RelayCommand(p =>
        {
            var presetCategory = _selectedNav?.Kind == "category" ? _selectedNav.Title : "";
            var dialog = new Views.TaskEditDialog(_store, null, CurrentDate, presetCategory)
            {
                Owner = Application.Current.MainWindow
            };
            dialog.ShowDialog();
        });

        public ICommand EditTaskCommand => new RelayCommand(p =>
        {
            if (p is TaskItem t)
            {
                var dialog = new Views.TaskEditDialog(_store, t, t.Date, t.Category)
                {
                    Owner = Application.Current.MainWindow
                };
                dialog.ShowDialog();
            }
        });

        public ICommand DeleteTaskCommand => new RelayCommand(p =>
        {
            if (p is TaskItem t &&
                Views.ConfirmDialog.Show(Application.Current.MainWindow, $"确定要删掉「{t.Title}」吗？", "删除"))
                _store.Delete(t);
        });

        public ICommand AddCategoryCommand => new RelayCommand(_ =>
        {
            var dialog = new Views.CategoryManagerDialog(_store) { Owner = Application.Current.MainWindow };
            dialog.ShowDialog();
        });

        // ---------- 刷新 ----------

        public void RebuildNav()
        {
            var selectedTitle = _selectedNav?.Title;
            var selectedKind = _selectedNav?.Kind;
            NavItems.Clear();
            foreach (var n in NavItem.Build(_store)) NavItems.Add(n);
            _selectedNav = NavItems.FirstOrDefault(n => n.Kind == selectedKind && n.Title == selectedTitle)
                           ?? NavItems.First();
            OnPropertyChanged(nameof(SelectedNav));
        }

        public void RefreshAll()
        {
            // 同步标签筛选器（保留已选状态）
            var allTags = _store.AllTags().ToList();
            var existing = TagFilters.ToDictionary(t => t.Name);
            TagFilters.Clear();
            foreach (var tag in allTags)
            {
                TagFilterItem item;
                if (existing.TryGetValue(tag, out var old)) item = old;
                else
                {
                    item = new TagFilterItem { Name = tag };
                    item.SelectionChanged += (s, e) => RefreshLists();
                }
                TagFilters.Add(item);
            }

            RebuildNav();
            RefreshLists();
            RefreshCalendar();
        }

        public void RefreshLists()
        {
            Replace(TodayItems, _store.ForDate(CurrentDate).Where(TagMatch));
            if (_selectedNav?.Kind == "category")
                Replace(CategoryItems, _store.ForCategory(_selectedNav.Title).Where(TagMatch));
            if (IsSearching)
                Replace(SearchResults, _store.Search(SearchText, SelectedTags));
            OnPropertyChanged(nameof(ShowToday));
            OnPropertyChanged(nameof(ShowCalendar));
            OnPropertyChanged(nameof(ShowCategory));
            OnPropertyChanged(nameof(ShowSearch));
        }

        public void RefreshCalendar()
        {
            MonthDays.Clear();
            var first = new DateTime(CurrentMonth.Year, CurrentMonth.Month, 1);
            // 周一开头
            int offset = ((int)first.DayOfWeek + 6) % 7;
            var start = first.AddDays(-offset);
            for (int i = 0; i < 42; i++)
            {
                var date = start.AddDays(i);
                var dayTasks = _store.ForDate(date).Where(TagMatch).ToList();
                MonthDays.Add(new DayCell
                {
                    Date = date,
                    IsCurrentMonth = date.Month == CurrentMonth.Month,
                    IsToday = date.Date == DateTime.Today,
                    Previews = dayTasks.Take(3).ToList(),
                    ExtraCount = Math.Max(0, dayTasks.Count - 3)
                });
            }
        }

        private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
        {
            target.Clear();
            foreach (var item in source) target.Add(item);
        }
    }
}
