# 🌸 Todolist

一个粉蓝白配色的轻量 Windows 桌面待办工具 (◕‿◕)♡

单文件 exe、免安装、零依赖 —— 基于 .NET Framework 4.8（Win10 1903+ / Win11 系统自带），下载即用。

![主界面](docs/screenshot-main.png)

## 功能

- **今日视图**：按日期查看/勾选任务，可前后翻页切换日期
- **类别页面**：每个类别一个独立页面（如「工作任务」），类别可自定义名称、图标、配色
- **日历视图**：月历总览，任务落在对应日期格子里，点击日期跳转
- **任务属性**：日期、类别、标签（可多选，用于筛选）、描述
- **搜索**：输入标题或**描述中的部分文字**即可关联到任务
- **标签筛选**：顶部标签 chip，点击即过滤当前列表
- **桌面悬浮窗** 📌：类 Rainmeter 的置顶小窗，回到桌面就能勾选今天的任务，与主窗口实时同步、位置记忆
- **系统托盘**：关闭主窗口不退程序，托盘菜单可开关悬浮窗 / 退出

![悬浮窗](docs/screenshot-widget.png)

## 下载与使用

到 [Releases](../../releases) 下载 `Todolist-v1.0.0-win-x64.zip`，解压后双击 `Todolist.exe` 即可。

- 数据保存在 `%APPDATA%\Todolist\`（`tasks.json` / `categories.json` / `settings.json`）
- 数据文件是人类可读的 JSON（ISO 日期），可直接备份或手工编辑
- 删除类别不会删任务，任务只会变为「未分类」

## 从源码构建

需要 .NET 8 SDK（仅构建机需要；生成的 exe 面向 net48，运行机器无需安装任何东西）：

```bash
dotnet build src/Todolist/Todolist.csproj -c Release
# 产物：src/Todolist/bin/Release/net48/Todolist.exe（单文件）
```

运行冒烟测试（存储层关键路径 19 项断言）：

```bash
dotnet run --project tests/SmokeTests/SmokeTests.csproj
```

## 技术栈

- C# / WPF（.NET Framework 4.8，PerMonitorV2 DPI 感知）
- 零第三方运行时依赖：JSON 序列化使用内置 `DataContractJsonSerializer`，托盘使用 `System.Windows.Forms.NotifyIcon`
- 手写 XAML 主题：粉 `#F8A5C2` / 浅蓝 `#A5D8FF` / 奶白 `#FFF9FB`

## License

[MIT](LICENSE)
