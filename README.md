<p align="center">
  <img src="./DevLab.svg" width="88" height="88" alt="DevLab 图标" />
</p>

<h1 align="center">DevLab</h1>

<p align="center">面向开发者的 Windows 插件工具箱</p>

DevLab 是一个基于 **WPF、C# 10 和 .NET Framework 4.8** 的桌面插件宿主。宿主负责发现、分组、搜索和管理工具，具体功能由独立的插件 DLL 提供。你可以按需安装工具，也可以自己编写插件，而不用修改或重新编译 DevLab 主程序。

## 功能

- **组织工具**：按插件声明的分组浏览，在「全部插件」或当前分组内，按名称、描述和 ID 进行模糊搜索。
- **管理插件**：安装、启用、停用和卸载插件，查看版本号及加载错误。插件可以提供自己的图标。
- **运行时更新**：监视程序目录下的 `Plugins` 文件夹，自动识别插件 DLL 的新增、替换和删除，无需重启宿主来刷新列表。
- **新建插件**：从应用内导出可独立构建的工程，包含 C# 入口、XAML 面板、图标、接口库和 `build.bat`。
- **本机信息**：通过左上角的账户区域进入主页，查看并逐项复制硬件、设备和 Windows 信息。

## 从源码运行

需要 **Windows**、支持 C# 10 的 Visual Studio 或 MSBuild 构建环境，以及 **.NET Framework 4.8 Developer Pack**。在 Visual Studio 开发人员命令提示符中，从仓库根目录运行：

```bat
msbuild DevLab\DevLab.csproj /t:Build /p:Configuration=Release /p:Platform=x64
```

构建后运行 `DevLab\bin\x64\Release\DevLab.exe`。分发时请保留同目录下的 `DevLab.Plugin.Abstractions.dll`，并将要随程序提供的插件 DLL 放到 `Plugins` 子目录。**宿主可以在没有插件时独立启动。**

若检出的源码包含 `DevLab.slnx` 引用的 `Modules` 示例项目，也可以在支持 `.slnx` 的 Visual Studio 中构建整个解决方案，将示例插件一并部署到输出目录：

```bat
msbuild DevLab.slnx /t:Build /p:Configuration=Release /p:Platform=x64
```

## 安装或开发插件

- **安装已有插件**：打开左下角的「插件管理」，选择「安装插件…」并选中兼容的 DLL；也可以把 DLL 复制到 `DevLab.exe` 同目录下的 `Plugins` 文件夹。
- **开发自己的插件**：在「插件管理」中点击「新建插件」，生成工程后编辑 `Plugin.cs`、`Panel.xaml` 和 `Icon.png`。在生成的工程目录运行 `build.bat` 或 `dotnet build -c Release`。使用 .NET SDK 构建插件不要求安装 Visual Studio；仅安装 .NET 运行时不能编译。
- **使用其他 .NET 语言**：向导目前生成 C# 模板，但宿主按接口加载程序集。手动创建兼容 `net48` 的类库、引用 `DevLab.Plugin.Abstractions.dll`，并提供带有 `DevLabPluginAttribute` 的公开 `IDevLabPlugin` 入口即可。当前安装器不会自动部署插件的私有依赖。

详细接口、XAML 面板、版本号、图标和热更新规则见 [插件开发指南](DevLab/Plugins/README.md)。

> **只安装可信来源的插件。** 插件以 DevLab 进程的权限运行，不受沙箱隔离。停用或替换插件会关闭对应的面板，未保存的输入可能丢失。

## 项目结构

| 路径 | 用途 |
| --- | --- |
| [`DevLab/`](DevLab/) | WPF 宿主、主页、插件管理与工程模板 |
| [`DevLab.Plugin.Abstractions/`](DevLab.Plugin.Abstractions/) | 插件接口、元数据特性和 XAML 面板基类 |
| [`Plugins/`](Plugins/) | 示例插件：文件哈希、GUID 生成器、快捷目录、系统维护 |
| [`DevLab.svg`](DevLab.svg) / [`DevLab.ico`](DevLab.ico) | 可编辑的应用图标源文件与 Windows 图标 |

## 许可证

本项目采用 [Apache License 2.0](LICENSE)。
