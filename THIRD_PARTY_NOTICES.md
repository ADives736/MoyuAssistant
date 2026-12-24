# 第三方组件与服务

摸鱼助手的项目许可见 `LICENSE`。第三方组件分别适用各自的许可。

## Microsoft Edge WebView2

构建脚本从 [NuGet](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.2365.46) 下载 Microsoft.Web.WebView2 1.0.2365.46，校验 SHA-256 后使用其中的 SDK。Windows x64 压缩包包含以下文件。

- `Microsoft.Web.WebView2.Core.dll`
- `Microsoft.Web.WebView2.WinForms.dll`
- `WebView2Loader.dll`

Copyright (C) Microsoft Corporation. All rights reserved.

压缩包内的 `LICENSE.txt` 和 `NOTICE.txt` 是该 SDK 的原始许可和第三方声明。再分发请一并保留。系统安装的 .NET Framework 和 [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) 单独提供，未打入压缩包。

## 微信读书

阅读窗口通过 WebView2 打开 [微信读书网页版](https://weread.qq.com/)。本项目独立开发，未获腾讯或微信读书官方背书。相关名称、商标和网站内容归各自权利人所有。使用在线阅读服务时请遵守该服务的协议和版权要求。项目许可不授予对第三方服务、书籍或商标的权利。
