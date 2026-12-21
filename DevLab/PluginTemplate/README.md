# __PROJECT__

## 构建插件（Windows）

可以使用 VS Code、Rider 或任意文本编辑器，无需安装 Visual Studio。推荐安装支持 C# 10 的 .NET SDK（6.0 或更高版本），而不是仅安装运行时。请在工程目录执行 `dotnet --version` 确认当前目录选用的 SDK。

双击 `build.bat`，或从工程目录运行以下任一命令：

```bat
build.bat --no-pause
dotnet build "__PROJECT__.csproj" -c Release
```

- 脚本优先使用 `dotnet build`。插件仍面向 .NET Framework 4.8（net48）。如果本机没有 4.8 目标包，SDK 将通过 NuGet 还原微软的 `Microsoft.NETFramework.ReferenceAssemblies`。首次无缓存时需要可访问的包源；离线可预装 .NET Framework 4.8 Developer Pack，或提前缓存相应引用程序集。这些文件不随插件发布。
- 如果找不到兼容 SDK，脚本将尝试桌面版 MSBuild 17+（Visual Studio 或 Build Tools）和本机 .NET Framework 4.8 目标包。只有 .NET Runtime 无法编译。脚本返回编译器退出码，不会自动安装或执行插件。

## 编写与安装

1. 修改 `Plugin.cs`（入口、版本和逻辑）、`Panel.xaml`（界面）和 `Icon.png`。面板通过绑定与命令交互，不需要 `x:Class` 或后台事件。图标建议 128 × 128 的透明 PNG，最大 1024 × 1024、1 MB。新增源文件需要在 `.csproj` 中加入对应的 `Compile` 项。
2. 保留 `lib\DevLab.Plugin.Abstractions.dll`，按上述方式构建。仅发布 `bin\Release\__PROJECT__.dll`。
3. 在 DevLab 左下角“插件管理 → 安装插件…”中选择该 DLL，或将它复制到运行目录的 `Plugins` 文件夹。不要把 `lib` 中的接口库放入 `Plugins`。
4. 更新时保留 ID，修改 `AssemblyVersion` 并重新构建，再用新 DLL 覆盖旧 DLL。更新可能会清除该工具未保存的输入。
