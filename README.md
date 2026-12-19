# FzLib v3

FzLib是一套本人开发过程中逐渐形成的工具库，包含数据、IO、加密解密、应用、界面等各方面的重复性代码。

仓库包含以下项目：
- **FzLib**为一个 .NET 通用工具库，涵盖数据处理、文件操作、加密解密、安全、配置与应用逻辑等常用开发辅助功能
- **FzLib.Avalonia**为基于Avalonia框架的扩展库，为跨平台桌面应用提供 MVVM 支持、控件扩展与界面交互辅助
- **FzLib.Samples**包含了各模块的示例代码。
- **FzLib.Tests**包含了FzLib的单元测试
- **FzLib.Avalonia.Tests**包含了FzLib.Avalonia的单元测试


[![FzLib NuGet](https://img.shields.io/nuget/v/FzLib.svg?label=FzLib%20Nuget)](https://www.nuget.org/packages/FzLib/)
[![FzLib.Avalonia NuGet](https://img.shields.io/nuget/v/FzLib.Avalonia.svg?label=FzLib.Avalonia%20Nuget)](https://www.nuget.org/packages/FzLib.Avalonia/)
![Size](https://img.shields.io/github/repo-size/f-shake/FzLib.svg?label=Size)
![License](https://img.shields.io/github/license/f-shake/FzLib.svg)

## 分支

| 分支    | 包含的内容                                                   |
| ----------- | ------------------------------------------------------------ |
| `master`    | 2018~2022年形成的库，主要涵盖.NET通用开发、地理信息开发、WPF开发等，支持.NET Framework和.NET Core |
| `master_v2` | 2022~2025年形成的库，同时服务于.NET通用开发、Windows（WPF）开发和Avalonia开发，仅支持.NET |
| `master_v3` | 2025年以后形成的库，同时服务于.NET通用开发和Avalonia开发，仅支持.NET |
| `dev`       | 尚处于开发过程中的最新代码                                   |

## 项目结构

### FzLib

一个.NET通用工具库，涵盖数据处理、文件操作、加密、安全、配置与应用逻辑等常用开发辅助功能

| 命名空间                  | 包含的内容     |
|-----------------------|-----------|
| `Application`         | 应用程序信息    |
| `Application.Startup` | 应用程序开机启动  |
| `Collections`         | 集合辅助      |
| `Cryptography`        | 加密解密辅助    |     
| `IO`                | 文件目录及输入输出 |
|`IO.Pipes`| 管道通信相关    |
|`Web`| 网络请求辅助    |
|`Numeric`| 数值计算与转换   |
|`Programming`| 编程辅助      |
|`Text`| 文本处理      |

### FzLib.Avalonia

基于Avalonia框架的扩展库，为跨平台桌面应用提供MVVM支持、控件扩展与界面交互辅助

| 命名空间                  | 包含的内容     |
|-----------------------|-----------|
| `Behaviors`           | 控件行为      |
| `Controls`            | 自定义控件     |
| `Converters`          | 值转换器      |
| `DependencyInjection` | 依赖注入辅助    |
| `Dialogs`             | 对话框       |
|`MarkupExtensions`| XAML标记扩展  |
|`Services`| 辅助MVVM的服务 |
|`Styles`| 样式和主题     |

### FzLib.Tests与FzLib.Avalonia.Tests

两个测试项目分别验证核心库和Avalonia扩展库。测试覆盖数值、集合、文本、IO、加密、网络、应用逻辑、控件行为、转换器、对话框和服务层。

## 构建

- 执行`build.ps1`构建类库
- 执行`build_samples.ps1`构建示例程序。指定`-w`仅构建Windows示例，指定`-m`仅构建MacOS示例，指定`-l`仅构建Linux示例。默认会自动检测当前系统（需要PowerShell7+），对本系统的程序启用AOT。
- 执行`dotnet test FzLib.Tests/FzLib.Tests.csproj`运行核心库单元测试
- 执行`dotnet test FzLib.Avalonia.Tests/FzLib.Avalonia.Tests.csproj`运行Avalonia扩展库单元测试

## 文档

- [FzLib文档](Assets/doc_FzLib.md)
- [FzLib.Avalonia文档](Assets/doc_FzLib_Avalonia.md)

## AI修改声明

本仓库中以下代码文件由AI修改过：

- 2026-12-19修复批次：`FzLib`与`FzLib.Avalonia`下本轮涉及的文件，以及`build.ps1`、`build_samples.ps1`、`README.md`、`Assets/doc_FzLib_Avalonia.md`（完整清单见该批提交）
- `FzLib/Cryptography/AesExtension.cs`
- `FzLib.Avalonia/Controls/Windows/ExtendedWindow.cs`
- `FzLib.Avalonia/Dialogs/Containers/WindowDialogContainer.cs`
- `FzLib.Avalonia/Styles/ExtendedWindowThemes.axaml`

本仓库中由AI新增的代码文件：

- `FzLib.Avalonia/Converters/Times/DateTimeConverter.cs`
- `FzLib.Tests/`与`FzLib.Avalonia.Tests/`项目下的全部文件
