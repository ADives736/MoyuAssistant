<div align="center">

# 摸鱼助手 · MoyuAssistant

在 Windows 桌面上读几页书、记点东西，或趁休息时间来一局。

[**下载 Windows x64 版**](https://github.com/ADives736/MoyuAssistant/releases/latest) · [使用说明](使用说明.md) · [插件开发](插件开发指南.md) · [更新记录](CHANGELOG.md)

[![Windows CI](https://github.com/ADives736/MoyuAssistant/actions/workflows/windows-ci.yml/badge.svg?branch=main)](https://github.com/ADives736/MoyuAssistant/actions/workflows/windows-ci.yml)
[![MIT](https://img.shields.io/badge/license-MIT-087f72)](LICENSE)

<img src="docs/screenshots/home0.png" alt="助手桌面与海景壁纸" width="30%">
<img src="docs/screenshots/reversi-folder.png" alt="迷你游戏文件夹中的九款游戏" width="30%">
<img src="docs/screenshots/wood-app.png" alt="电子木鱼" width="30%">

</div>

## 快速开始

1. 在 [Releases](https://github.com/ADives736/MoyuAssistant/releases) 的 **Assets** 中下载文件名以 `win-x64.zip` 结尾的运行版。
2. 完整解压到可写目录，保留 `Apps` 文件夹和所有 DLL，双击 `摸鱼助手.exe`。
3. 按 **Alt + Q** 隐藏或恢复窗口。要彻底退出，在系统托盘右键点击小鱼，选择「退出摸鱼助手」。

推荐使用 64 位 Windows 10 / 11 和 .NET Framework 4.8。阅读窗口需要 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。首次打开阅读窗口时可以选择离线试读，访问微信读书网页版需要联网。

## 桌面上的小工具

| 功能 | 用法 |
| --- | --- |
| 桌面 | 长按图标拖动排序，拖到另一个图标中心即可建文件夹。底栏可切换三套壁纸。 |
| 阅读 | 在微信读书网页版打开书页，选择阅读区域，调整文字颜色和透明度。按 **Alt + X** 切换鼠标穿透。 |
| 摸鱼时钟 | 看下班倒计时，支持跨夜班次和午休。工资可以留空，也可以按月、日或小时估算收入。 |
| 备忘录 | 按 **Ctrl + N** 新建，输入后自动保存，支持搜索。 |
| 电子木鱼 | 点击或按空格敲击，按 **M** 切换音效。 |

## 九款迷你游戏

打开「迷你游戏」文件夹即可游玩。象棋支持明棋和揭棋，斗地主支持经典与癞子玩法。还有黑白棋、数独、扫雷、连连看、蜘蛛纸牌、星港弹球和星潮弹珠。

蜘蛛纸牌按 **F2** 即可选规则。简单版可以整串移动连续递减的混花色明牌，原版要求整串同花色。两版都要集齐同花色的 K 到 A 才会自动收牌。

<div align="center">
<img src="docs/screenshots/xiangqi-start.png" alt="单机象棋开局" width="32%">
<img src="docs/screenshots/reversi-hint.png" alt="黑白棋合法落子与提示" width="32%">
<img src="docs/screenshots/sudoku-standard.png" alt="数独标准难度新局" width="32%">
</div>

## 数据与插件

个人设置、游戏进度、备忘录和阅读会话保存在当前 Windows 用户的 `%LOCALAPPDATA%\MoyuReader` 目录。换一个解压目录仍会沿用同一用户的存档。时钟设置和备忘录内容使用 Windows 当前用户的数据保护功能加密。反馈问题时请勿上传这个目录。

**只安装可信来源的插件。** 插件与主程序在同一进程中运行，具有当前 Windows 用户的权限。可从「应用管理」安装、更新或卸载插件。开发者可以从[秒表示例](examples/Stopwatch)开始。

## 从源码构建

在 64 位 Windows 的 PowerShell 中执行以下命令。首次构建会从 NuGet 下载并校验固定版本的 WebView2 SDK。

```powershell
git clone https://github.com/ADives736/MoyuAssistant.git
cd MoyuAssistant
.\build.ps1
& '.\dist\摸鱼助手.exe'
```

运行 `.\build.ps1 -Test` 可编译测试版，并按两种规则分别回放蜘蛛纸牌的 2,304 副基础牌局。完整离线测试见 [Windows CI](.github/workflows/windows-ci.yml)。运行 `.\tools\PackageRelease.ps1` 可在独立目录构建运行版，压缩包输出到 `build\release`。

欢迎[反馈问题](https://github.com/ADives736/MoyuAssistant/issues)或提交改进。开发和测试流程见[贡献指南](CONTRIBUTING.md)。

## 许可

本项目采用 [MIT 许可证](LICENSE)。摸鱼助手由社区独立开发，与微信读书官方无隶属关系。WebView2 组件与第三方服务的说明见[第三方声明](THIRD_PARTY_NOTICES.md)。
