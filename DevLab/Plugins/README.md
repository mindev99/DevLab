# DevLab 模块化插件

> 品牌更名后，旧版插件 DLL 与新接口不兼容。请将已有插件的项目引用换成 `DevLab.Plugin.Abstractions.dll`，使用 `DevLab.Plugins` 命名空间，更新旧版接口和入口特性引用（`IDevLabPlugin`、`DevLabPluginAttribute`），重新编译后安装。仅修改 DLL 文件名不能完成迁移。

## 构建与目录

使用 Visual Studio 打开 `DevLab.slnx`，首次生成整个解决方案（.NET Framework 4.8、C# 10）。也可在 VS 开发人员命令行中运行：

```bat
msbuild DevLab.slnx /t:Build /p:Configuration=Release /p:Platform=x64
```

`DevLab/bin/x64/Release/` 的布局如下。主程序不引用任何工具项目；即使没有 Plugins 目录，也可以启动并从管理页安装插件。

```text
DevLab.exe
DevLab.Plugin.Abstractions.dll      公共接口，随宿主一起部署
Plugins/
  DevLab.Plugin.Guid.dll
  DevLab.Plugin.TextStatistics.dll
  DevLab.Plugin.DistinctLines.dll
```

源码放在 `Modules/`，每个工具独立编译。`Modules/Module.targets` 只在模块输出更新或重新生成时将 DLL 复制到对应配置的 Plugins 目录；已停用的模块仍以 `.dll.disabled` 部署。普通增量生成不会主动恢复已卸载的插件。需要恢复所有示例时选择“重新生成解决方案”。只构建 `DevLab.csproj` 会生成宿主及接口，不构建示例插件。向用户发布时请使用独立的可写目录，不要让开发构建直接写入用户的安装目录。

## 从管理页创建插件

在左下角进入“插件管理”，点击右上角“新建插件”。填写插件 ID、名称、分组、版本与说明，可以自选 PNG。插件 ID 同时用于工程名和 DLL 名，使用英文字母开头，后续可使用字母、数字、点、短横线和下划线。向导会在选定的上级目录创建 `DevLab.Plugin.<ID>`，不覆盖同名工程，也不会自行执行脚本。

```text
DevLab.Plugin.my.tool/
  DevLab.Plugin.my.tool.csproj
  Plugin.cs                     入口、属性、命令及版本
  Panel.xaml                    WPF 面板
  Icon.png                      图标
  lib/DevLab.Plugin.Abstractions.dll
  build.bat                     独立生成脚本
  README.md
```

**独立插件不需要 Visual Studio。** 在 Windows 上用任意编辑器修改代码，双击 `build.bat`（自动化可用 `build.bat --no-pause`），或在生成的工程目录直接执行 `dotnet build -c Release`。

- 脚本优先使用当前目录选中的 .NET SDK（支持 C# 10 的 6.0 或更高版本）。`dotnet --version` 可查看实际版本。只有运行时不能编译。
- 目标仍为 .NET Framework 4.8。没有本地 4.8 目标包时，SDK 自动通过 NuGet 还原微软的 `Microsoft.NETFramework.ReferenceAssemblies`，未缓存时需要可访问的包源。离线环境可预装 .NET Framework 4.8 Developer Pack 或预缓存这些引用程序集。
- 无兼容 SDK 时，脚本尝试桌面 MSBuild 17+ 和本地 4.8 目标包。已选定编译器后的代码或还原错误会原样返回，不会改用另一种工具掩盖错误。
- 选择 `bin\Release` 下的插件 DLL 安装。无需发布 `lib` 或引用包。以上仅针对新建向导导出的独立工程，不改变 DevLab 主解决方案的构建方式。

旧工程不会被自动改写。需要迁移时，用任意未使用的 ID 导出一个临时工程，参考其 `build.bat` 和 `.csproj` 更新旧工程，注意保留原工程的项目名、GUID、自定义编译项及引用，并让脚本中的项目名与之匹配。

## 自定义图标

插件图标通过嵌入的 PNG 随工具 DLL 一起发布。将向导生成的 `Icon.png` 替换后重新构建即可。推荐使用带透明背景的 128 × 128 方形 PNG，最大 1024 × 1024，大小不超过 1 MB。旧插件、缺少图标或无法解码时显示默认图标。图标在扫描阶段读取，无需创建工具界面。

一个 DLL 提供多个入口时可以为各入口指定不同的逻辑资源名，管理页使用第一个入口的图标：

```xml
<EmbeddedResource Include="Icons\Example.png">
  <LogicalName>Example.png</LogicalName>
</EmbeddedResource>
```

```csharp
[DevLabPlugin("example.hello", "示例分组", "问候", "显示问候语", IconResource = "Example.png")]
```

## 插件管理

- **安装**：左下角“插件管理 → 安装插件…”，选择可信 DLL。确认后会检查入口、文件名和工具 ID，复制到当前运行目录的 `Plugins`，立即启用。也可在资源管理器中直接复制到该目录，运行时自动识别。目录顶层只放插件 DLL，不要放公共接口或其它依赖。
- **分组**：左侧只显示“全部插件”和启用工具所属的非空分组。点击右侧入口才创建视图；返回或切换分组保留输入。
- **停用 / 启用**：以 DLL 为单位。停用时文件改名为 `.dll.disabled`，移除该 DLL 的全部工具入口并释放已打开的实例；启用时还原文件名。状态跟随当前安装目录，重启后保留。停用也保留 ID，避免与新插件冲突。
- **卸载**：确认后删除当前 Plugins 目录中该插件的文件（包括停用的文件），释放实例并刷新分组；不会删除安装来源、其它插件或插件自己写入的用户数据。同名更新也可直接在资源管理器中覆盖 DLL。
- **生命周期**：扫描在临时 AppDomain 内完成，扫描后卸载该域。首次打开时 WPF 视图在宿主域运行，使用字节加载避免锁住源 DLL。已运行过的程序集不能从 .NET Framework 的主域单独卸载；停用和卸载会立即关闭工具、清理缓存并调用 `IDisposable.Dispose`，程序集内存和静态状态在退出进程时彻底释放。请自行停止线程、计时器，取消事件订阅。插件与宿主权限相同，临时域不是安全沙箱，只安装可信代码。

## 版本号与错误提示

每个插件 DLL 使用程序集的 `AssemblyVersion` 作为唯一版本来源，DLL 内的所有入口共用该版本。可以把下面的声明写在插件入口文件的 `using` 之后、`namespace` 之前，或者写在项目已有的 `Properties/AssemblyInfo.cs` 中。每个程序集只声明一次。

```csharp
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
```

- `PluginPackage.Version` 是 `System.Version`，后续升级可按数字比较，例如 `1.10.0.0` 高于 `1.2.0.0`。界面只省略为零的末位修订号：`1.0.0.0` 显示为 `v1.0.0`，`1.0.0.2` 显示为 `v1.0.0.2`。老插件的 `0.0.0.0` 显示为“未声明版本”，仍可加载。
- 热替换仍以文件内容判断，不强制版本递增，也不会自动下载或安装更新。发布新版本时，请保持原有工具 ID，修改程序集版本并重新生成插件。
- 后台发现损坏的文件、重复 ID 或缺少有效入口时，插件管理页保留异常文件行，但不会注册该文件的入口。悬停红色图标查看原因，点击图标打开详细提示。覆盖失败时，若保留了上次识别的插件，显示“更新失败”和旧版本；修复或移除问题文件后自动刷新。
- 手动安装、打开、启停或卸载失败使用消息框。面板创建失败时，工具行标记错误并允许再次点击重试。

## 运行时更新

`PluginMonitor` 监视运行目录的 `Plugins` 顶层，合并连续约 450 ms 的文件事件后，在后台扫描并校验 DLL 内容。工具入口以 ID 区分，文件名不是工具 ID。管理页“刷新”可手动触发同一套检查。

- 新增或移入 `.dll`：验证后增加入口和分组。移走、删除或把后缀改为 `.dll.disabled`：移除入口，清理对应会话，最后一个工具被移除时分组一起消失。
- 覆盖 DLL：保留 ID 的活动工具自动重新创建面板；其余未修改的工具仍使用原有实例。更新会丢弃被替换工具的未保存输入，重要数据请由插件自行持久化。更新已停用的工具时应覆盖 `.dll.disabled` 而不是另外添加同名 `.dll`。
- 建议先写到 `.tmp`，再改名或替换目标 DLL，避免写入一半的文件被读取。若覆盖文件无效，宿主会提示错误，并尽量保留已打开的旧视图。修复后可继续覆盖或点击“刷新”。
- DLL 内容变化才重新加载；仅更改时间或复制相同内容不会丢弃视图。公共接口或宿主本身发生更改仍需重启。插件和宿主同权限运行，请限制 Plugins 目录的写入权限。

## 用 XAML 开发独立插件

可直接复制 `Modules/DevLab.Plugin.Guid` 作为模板，修改项目名称、项目 GUID 和插件 ID。新项目引用 **DevLab.Plugin.Abstractions.dll**、PresentationFramework、PresentationCore、WindowsBase、System.Xaml；目标为 .NET Framework 4.8、C# 10。无需引用 DevLab.exe。安装器面向单文件托管插件，不自动安装私有依赖。

1. 将 `Panel.xaml` 作为嵌入资源加入插件项目，设置明确的逻辑名，避免受项目默认命名空间影响。

```xml
<ItemGroup>
  <EmbeddedResource Include="Panel.xaml">
    <LogicalName>Panel.xaml</LogicalName>
  </EmbeddedResource>
</ItemGroup>
```

2. 在 `Panel.xaml` 中写界面。根节点可以是 `UserControl`、`Grid` 等可嵌入元素。这里是运行时加载的 XAML，不使用 `x:Class`、代码隐藏事件或 `InitializeComponent()`；使用 Binding 和 Command。

```xml
<UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
    <StackPanel>
        <TextBlock Text="{Binding Message}" />
        <Button Content="问候" Command="{Binding HelloCommand}" />
    </StackPanel>
</UserControl>
```

3. 插件入口继承 `XamlPlugin`。它从当前实例所属的程序集读取 `Panel.xaml`，并将实例作为 `DataContext`，不依赖同名 DLL 的全局资源路径。

```csharp
using System.Windows.Input;
using DevLab.Plugins;

[DevLabPlugin("example.hello", "示例分组", "问候", "显示问候语")]
public sealed class HelloPlugin : XamlPlugin
{
    public string Message { get; private set; } = "准备就绪";
    public ICommand HelloCommand { get; }

    public HelloPlugin()
    {
        HelloCommand = new RelayCommand(_ =>
        {
            Message = "你好，DevLab！";
            Notify(nameof(Message));
        });
    }
}
```

4. 仅编译该类库并复制插件 DLL 即可，无需发布额外的 XAML 文件。多入口插件可分别重写 `ResourceName` 指向不同的逻辑资源名。旧的 `IDevLabPlugin.CreateView()` 方式仍然支持。

公开、非抽象、非泛型的入口类需提供公共无参构造函数。特性参数为全局唯一 ID（不区分大小写）、分组、名称和可选说明。“全部插件”为保留分组。一个 DLL 的多个入口统一安装、启停和卸载。若要独立管理，请分别编译为不同 DLL。不要在入口构造或创建面板时执行长时间阻塞操作。
