# 参与贡献

欢迎提交问题、修复和改进建议。描述问题时请提供 Windows 版本、复现步骤、预期结果和实际结果。分享日志前请删除账号信息、Cookie、个人文件路径等敏感内容。

## 准备环境

项目使用 Windows PowerShell 和 .NET Framework C# 编译器。完整构建的首次运行在本机缺少 WebView2 SDK 缓存时，会从 NuGet 下载固定版本的 SDK 并校验文件。运行主程序需要 Microsoft Edge WebView2 Runtime。

## 构建和测试

在仓库根目录构建主程序和随附应用，构建结果写入 `dist`。

```powershell
.\build.ps1
```

编译测试版本并回放蜘蛛纸牌基础牌局。

```powershell
.\build.ps1 -Test
```

测试版位于 `build\test`。插件管理测试需要秒表示例包，可先用测试版 SDK 生成：

```powershell
.\examples\Stopwatch\build.ps1 -SdkPath '..\..\build\test\Moyu.Sdk.dll'
```

之后可运行与修改相关的单项测试，下面演示黑白棋与插件管理测试。

```powershell
Start-Process -FilePath '.\build\test\摸鱼助手.exe' -ArgumentList '--test reversi' -WindowStyle Hidden -Wait
Start-Process -FilePath '.\build\test\摸鱼助手.exe' -ArgumentList '--test plugins' -WindowStyle Hidden -Wait
```

测试日志写入 `build\test`。

执行以下命令重建随附应用并生成 `.moyu` 包。

```powershell
.\build.ps1 -App all -Pack
```

生成的插件包位于 `build\packages`。单独构建某个随附应用时，将 `all` 换成该应用目录名，例如 `sudoku`。自定义插件的目录结构、清单和接口要求见[插件开发指南](插件开发指南.md)。

## 提交修改

- 尽量让每次修改聚焦于一个问题，并为行为变化补充或更新对应测试。
- 新插件放在 `plugins` 下的独立目录中，目录名与清单中的 `id` 保持一致。不要提交构建输出、个人存档或生成的插件包。
- 插件在助手进程内运行，并拥有当前 Windows 账户的权限。只构建和测试可信代码。
