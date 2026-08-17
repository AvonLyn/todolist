using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using Todolist.Models;

namespace Todolist.Services
{
    /// <summary>
    /// 任务与类别的内存存储 + JSON 持久化（防抖写盘、原子替换、损坏自动备份）。
    /// UI 通过 TasksChanged 事件获知任何增删改，用于主窗口与悬浮窗双向同步。
    /// </summary>
    public class TaskStore
    {
        private static readonly Lazy<TaskStore> _instance =
            new Lazy<TaskStore>(() => new TaskStore(DefaultDataDir()));

        public static TaskStore Instance => _instance.Value;

        public static string DefaultDataDir()
            => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Todolist");

        private readonly string _dir;
        private readonly object _saveLock = new object();
        private Timer _saveTimer;

        public ObservableCollection<TaskItem> Tasks { get; } = new ObservableCollection<TaskItem>();
        public ObservableCollection<Category> Categories { get; } = new ObservableCollection<Category>();
        public Settings Settings { get; private set; } = new Settings();

        /// <summary>任何任务/类别数据变化后触发（Add/Update/Delete/Toggle）。</summary>
        public event EventHandler TasksChanged;

        private string TasksPath => Path.Combine(_dir, "tasks.json");
        private string CategoriesPath => Path.Combine(_dir, "categories.json");
        private string SettingsPath => Path.Combine(_dir, "settings.json");

        public TaskStore(string dir)
        {
            _dir = dir;
            Directory.CreateDirectory(dir);
            Load();
        }

        // ---------- 加载 ----------

        private void Load()
        {
            foreach (var t in LoadList<TaskItem>(TasksPath)) Tasks.Add(t);
            foreach (var c in LoadList<Category>(CategoriesPath)) Categories.Add(c);
            if (Categories.Count == 0)
            {
                // 首次运行：预置男娘风配色类别
                Categories.Add(new Category { Name = "工作任务", Color = "#F8A5C2", Icon = "💼" });
                Categories.Add(new Category { Name = "学习", Color = "#A5D8FF", Icon = "📖" });
                Categories.Add(new Category { Name = "生活", Color = "#FDA7DF", Icon = "🌸" });
            }
            try
            {
                if (File.Exists(SettingsPath))
                    Settings = JsonFile.Read<Settings>(SettingsPath) ?? new Settings();
            }
            catch { Settings = new Settings(); }
        }

        private List<T> LoadList<T>(string path)
        {
            if (!File.Exists(path)) return new List<T>();
            try
            {
                return JsonFile.Read<List<T>>(path) ?? new List<T>();
            }
            catch
            {
                // 数据损坏：备份原文件后从空开始，绝不让应用起不来
                try
                {
                    File.Copy(path, path + ".broken-" + DateTime.Now.ToString("yyyyMMddHHmmss"), false);
                }
                catch { }
                return new List<T>();
            }
        }

        // ---------- 保存（防抖 + 原子写） ----------

        public void SaveSoon()
        {
            lock (_saveLock)
            {
                _saveTimer?.Dispose();
                _saveTimer = new Timer(_ => SaveNow(), null, 400, Timeout.Infinite);
            }
        }

        public void SaveNow()
        {
            List<TaskItem> tasks;
            List<Category> cats;
            lock (_saveLock)
            {
                _saveTimer?.Dispose();
                _saveTimer = null;
                tasks = Tasks.ToList();
                cats = Categories.ToList();
            }
            try
            {
                JsonFile.WriteAtomic(TasksPath, tasks);
                JsonFile.WriteAtomic(CategoriesPath, cats);
            }
            catch { /* 下次变化时再试 */ }
        }

        public void SaveSettings()
        {
            try { JsonFile.WriteAtomic(SettingsPath, Settings); } catch { }
        }

        // ---------- CRUD ----------

        public void Add(TaskItem task)
        {
            Tasks.Add(task);
            if (!Categories.Any(c => c.Name == task.Category) && !string.IsNullOrWhiteSpace(task.Category))
                Categories.Add(new Category { Name = task.Category, Color = "#F8A5C2", Icon = "🏷" });
            Notify();
        }

        public void Update(TaskItem task) => Notify();

        public void Delete(TaskItem task)
        {
            Tasks.Remove(task);
            Notify();
        }

        public void Toggle(TaskItem task)
        {
            task.Completed = !task.Completed;
            Notify();
        }

        public void AddCategory(Category cat)
        {
            if (!Categories.Any(c => c.Name == cat.Name))
            {
                Categories.Add(cat);
                Notify();
            }
        }

        public void RemoveCategory(Category cat)
        {
            Categories.Remove(cat);
            // 该类别下的任务归为未分类，不直接删除用户数据
            foreach (var t in Tasks.Where(t => t.Category == cat.Name))
                t.Category = "";
            Notify();
        }

        private void Notify()
        {
            SaveSoon();
            TasksChanged?.Invoke(this, EventArgs.Empty);
        }

        // ---------- 查询 ----------

        public IEnumerable<TaskItem> ForDate(DateTime date)
            => Tasks.Where(t => t.Date.Date == date.Date)
                    .OrderBy(t => t.Completed).ThenBy(t => t.CreatedAt);

        public IEnumerable<TaskItem> ForCategory(string category)
            => Tasks.Where(t => t.Category == category)
                    .OrderBy(t => t.Completed).ThenBy(t => t.Date);

        public IEnumerable<TaskItem> IncompleteForDate(DateTime date)
            => Tasks.Where(t => t.Date.Date == date.Date && !t.Completed)
                    .OrderBy(t => t.CreatedAt);

        /// <summary>文本匹配标题或描述（子串、忽略大小写）；tags 非空时要求任务包含全部选中标签。</summary>
        public IEnumerable<TaskItem> Search(string text, IEnumerable<string> tags = null)
        {
            var query = Tasks.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(text))
            {
                var kw = text.Trim();
                query = query.Where(t =>
                    (t.Title ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (t.Description ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            var tagList = (tags ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (tagList.Count > 0)
                query = query.Where(t => t.Tags != null && tagList.All(tag => t.Tags.Contains(tag)));
            return query.OrderBy(t => t.Completed).ThenBy(t => t.Date);
        }

        public IEnumerable<string> AllTags()
            => Tasks.SelectMany(t => t.Tags ?? new List<string>())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct()
                    .OrderBy(s => s);
    }
}
