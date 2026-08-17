using System;
using System.IO;
using System.Linq;
using Todolist.Models;
using Todolist.Services;

namespace Todolist.SmokeTests
{
    /// <summary>TaskStore 冒烟测试：覆盖需求关键路径。任一断言失败则退出码非零。</summary>
    internal static class Program
    {
        private static int _failures;

        private static void Check(bool condition, string name)
        {
            Console.WriteLine((condition ? "PASS " : "FAIL ") + name);
            if (!condition) _failures++;
        }

        private static int Main()
        {
            var dir = Path.Combine(Path.GetTempPath(), "todolist-smoke-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new TaskStore(dir);

                // 预置类别
                Check(store.Categories.Any(c => c.Name == "工作任务"), "首次运行预置类别[工作任务]");

                // 1. 新建任务：日期 + 类别 + 标签 + 描述（需求中的示例）
                var task = new TaskItem
                {
                    Title = "搜集AI资料",
                    Date = DateTime.Today,
                    Category = "工作任务",
                    Tags = { "AI", "调研" },
                    Description = "收集大模型与Agent的最新进展资料"
                };
                store.Add(task);
                Check(store.Tasks.Count == 1, "添加任务");

                // 2. 按日期 / 按类别可见
                Check(store.ForDate(DateTime.Today).Any(t => t.Title == "搜集AI资料"), "今日视图可见");
                Check(store.ForCategory("工作任务").Any(t => t.Title == "搜集AI资料"), "类别视图可见");

                // 3. 描述的部分文本可搜索到任务
                Check(store.Search("大模型").Any(t => t.Title == "搜集AI资料"), "按描述子串搜索命中");
                Check(store.Search("agent").Any(), "描述搜索忽略大小写");
                Check(!store.Search("不存在的词").Any(), "搜索无命中时为空");

                // 4. 标签筛选
                Check(store.Search(null, new[] { "AI" }).Any(), "单标签筛选命中");
                Check(!store.Search(null, new[] { "AI", "其他" }).Any(), "多标签需全部匹配");
                Check(store.AllTags().Contains("AI") && store.AllTags().Contains("调研"), "AllTags 汇总");

                // 5. 勾选完成
                store.Toggle(task);
                Check(task.Completed && task.CompletedAt.HasValue, "勾选完成");
                Check(!store.IncompleteForDate(DateTime.Today).Any(), "悬浮窗列表不再显示已完成");
                store.Toggle(task);
                Check(!task.Completed && !task.CompletedAt.HasValue, "取消勾选");

                // 6. 持久化：保存后重新加载
                store.SaveNow();
                var store2 = new TaskStore(dir);
                Check(store2.Tasks.Count == 1 && store2.Tasks[0].Title == "搜集AI资料", "重启后数据仍在");
                Check(store2.Tasks[0].Description.Contains("大模型"), "描述持久化");
                Check(store2.Tasks[0].Tags.Contains("调研"), "标签持久化");

                // 7. 损坏文件自动备份，不崩溃
                File.WriteAllText(Path.Combine(dir, "tasks.json"), "{ 这不是合法JSON !!!");
                var store3 = new TaskStore(dir);
                Check(store3.Tasks.Count == 0, "损坏文件从空开始");
                Check(Directory.GetFiles(dir, "tasks.json.broken-*").Length == 1, "损坏文件被备份");

                // 8. 删除类别：任务保留并归为未分类
                store.Add(new TaskItem { Title = "临时", Category = "临时类", Date = DateTime.Today });
                var tmpCat = store.Categories.First(c => c.Name == "临时类");
                store.RemoveCategory(tmpCat);
                Check(store.Tasks.Any(t => t.Title == "临时" && t.Category == ""), "删除类别后任务保留且未分类");

                store.SaveNow();
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL 异常: " + ex);
                _failures++;
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }

            Console.WriteLine(_failures == 0 ? "ALL PASS" : $"{_failures} FAILED");
            return _failures == 0 ? 0 : 1;
        }
    }
}
