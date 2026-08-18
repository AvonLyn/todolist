# 🌸 Todolist

哈喽～这里是人家给自己写的 Windows 待办小工具 (◕‿◕)♡

粉粉蓝蓝的那种。单文件 exe，不用安装，也不用装什么运行时（Win10 1903 往后的系统都自带），解压出来双击就能用。

![主界面](docs/screenshot-main.png)

## 能做什么

- 「今天」这一页就是每天要干的事，打勾的时候会有小爱心弹一下，日期可以前后翻
- 类别可以自己建，名字、图标、颜色随你挑，比如「工作任务」「学习」各一页
- 日历视图能看到这个月的任务落在哪几天，点格子就跳过去
- 任务除了标题还能写描述、贴标签，标签在列表顶上点一下就能筛
- 搜索不只搜标题，描述里出现过的字也能搜到
- 点标题栏的 📌 可以贴一个小窗在桌面上。它乖乖待在所有窗户底下，绝不挡你干活，回到桌面才冒出来，今天的任务直接在上面打勾就行，位置它会自己记住
- 关掉主窗口程序不会退，缩在托盘里蹲着，托盘菜单能开关悬浮窗、能退出

![悬浮窗](docs/screenshot-widget.png)

## 下载

去 [Releases](../../releases) 拿 `Todolist-v1.1.0-win-x64.zip`，解压，双击 `Todolist.exe`，就这样。

数据放在 `%APPDATA%\Todolist`，是 `tasks.json`、`categories.json`、`settings.json` 三个普普通通的 JSON 文件。想备份就把文件夹复制走，手痒了拿记事本直接改也行。
删类别不会删任务，任务只会变成「未分类」，所以放心整理。

## 自己构建

构建机上要有 .NET 8 SDK（编出来的 exe 面向 net48，跑它的机器什么都不用装）：

```bash
dotnet build src/Todolist/Todolist.csproj -c Release
# 产物在 src/Todolist/bin/Release/net48/Todolist.exe
```

另外还有个冒烟测试，验存储层的关键路径，一共 19 项断言：

```bash
dotnet run --project tests/SmokeTests/SmokeTests.csproj
```

## 碎碎念

技术上是 C# + WPF，.NET Framework 4.8，PerMonitorV2 DPI 感知。人家故意一个第三方库都没引：JSON 用框架自带的 `DataContractJsonSerializer`，托盘用 `System.Windows.Forms.NotifyIcon`，主题全是手写的 XAML。配色是粉 `#F8A5C2`、浅蓝 `#A5D8FF`、奶白 `#FFF9FB`，人家挑了很久，可爱吧 ♡

## License

[MIT](LICENSE)，随便用。
