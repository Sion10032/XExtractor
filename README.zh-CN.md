# XExtractor

[English](README.md) | 简体中文

一个用于检测和提取拼接二进制文件中嵌入的压缩包的工具。XExtractor 可以处理附加了压缩文件（ZIP、RAR、7Z 等）的媒体文件（图片、视频）。

## 功能特性

- **智能检测**：通过在媒体数据后查找压缩包签名来自动检测拼接文件
- **格式支持**：支持 ZIP、RAR、7Z、ISO、XZ、TAR、GZ 等多种压缩格式
- **媒体解析**：精确解析 MKV、MP4 和常见图片格式以定位文件边界
- **CLI 模式**：功能齐全的命令行界面，支持批量处理
- **TUI 模式**：*(待完成)* 交互式终端用户界面，可视化文件浏览和提取
- **智能提取**：可选的智能模式，当压缩包内容不明确时自动创建目录
- **密码保护**：支持加密压缩包，提供交互式密码输入
- **进度追踪**：提取操作实时进度显示

## 系统要求

- .NET 10.0 SDK

## 安装

### 从源代码构建

```bash
git clone <repository-url>
cd XExtractor
dotnet build
```

## 使用方法

### CLI 模式

```bash
# 处理单个文件
dotnet run -- <file-path>

# 使用选项处理
dotnet run -- <file-path> --depth 2 --password mypass --smart --yes

# 递归处理目录
dotnet run -- <directory-path>

# 显示帮助
dotnet run -- --help
```

#### 选项说明

- `<path>` - 文件或目录路径（不指定则启动 TUI 模式）
- `--depth, -d <level>` - 子目录处理深度（0 表示无限制，默认：0）
- `--password, -p <password>` - 压缩包密码
- `--smart, -s` - 智能模式：如果压缩包顶层不是单文件/单文件夹，则创建同名目录
- `--yes, -y` - 跳过确认提示

#### 使用示例

```bash
# 从视频文件中提取压缩包
dotnet run -- video.mp4

# 处理下载文件夹中的所有文件
dotnet run -- ~/Downloads

# 使用密码提取并自动确认
dotnet run -- archive.zip -p mypassword -y
```

### TUI 模式

*(待完成 - 开发中)*

不添加参数运行即可启动 TUI 模式：
```bash
dotnet run
```

#### 计划中的 TUI 功能

- [ ] 交互式文件浏览器，支持目录导航
- [ ] 可视化压缩包内容树状视图
- [ ] 交互式文件选择和提取
- [ ] 密码输入对话框
- [ ] 实时提取进度显示
- [ ] 键盘快捷键（Q 退出，Enter 选择等）

**注意**：TUI 模式当前使用 Terminal.Gui v2.0.0-develop（预发布版本）。实现中。

## 架构设计

### 核心组件

#### BinaryFileDetector
主要检测引擎，通过以下步骤识别拼接文件：
1. 使用 `MediaInspector` 扫描文件头以识别媒体类型
2. 使用相应的解析器确定媒体文件长度
3. 使用 `ArchiveInspector` 从媒体结束位置逐字节扫描
4. 当找到压缩包签名时返回分割位置（置信度 >= 4000 分）

#### 文件解析器
- **MkvParser** - 解析 Matroska/EBML 结构，按照 RFC 8794 解码变长整数
- **Mp4Parser** - 解析 MP4 box 结构（ISO BMFF 格式），使用已知 box 类型白名单
- **ImageParser** - 解析 JPEG、PNG、GIF、BMP、TIFF 格式，使用格式特定的结束检测

#### 处理流程
- **FileProcessor** - 协调检测、提取和树状结构构建
- **ArchiveExtractor** - 使用 SharpCompress 处理压缩包提取
- **NodeTreeBuilder** - 构建用于显示的文件树状表示

#### 用户界面
- **CliModeHandler** - CLI 模式，支持进度追踪和批量处理
- **TuiModeHandler** *(待完成)* - 使用 Terminal.Gui v2 的 TUI 模式
- **FileBrowserView** *(待完成)* - 文件浏览器组件
- **ExtractorView** *(待完成)* - 提取界面组件

### 检测流程

1. 扫描文件头的媒体类型签名
2. 解析媒体文件结构以找到精确的媒体数据结束位置
3. 从媒体结束位置开始逐字节扫描压缩包签名
4. 找到压缩包头时，提取并显示内容
5. 提供提取到合适位置的选项

## 依赖项

- **Mime-Detective** + **Mime-Detective.Definitions.Condensed** - 从魔术字节检测文件类型
- **SharpCompress** - 压缩包提取库
- **Terminal.Gui** (v2.0.0-develop) - TUI 框架 *（预发布版本）*
- **System.CommandLine** - CLI 参数解析

## 开发

### 项目结构

```
XExtractor/
├── Parser/
│   ├── IFileParser.cs      # 解析器接口
│   ├── MkvParser.cs        # Matroska/EBML 解析器
│   ├── Mp4Parser.cs        # MP4 box 解析器
│   └── ImageParser.cs      # 图片格式解析器
├── Tui/
│   ├── TuiModeHandler.cs   # TUI 模式处理器
│   ├── FileBrowserView.cs  # 文件浏览器组件
│   └── ExtractorView.cs    # 提取界面
├── BinaryFileDetector.cs   # 检测引擎
├── FileProcessor.cs        # 处理流程
├── ArchiveExtractor.cs     # 压缩包提取
├── CliModeHandler.cs       # CLI 模式处理器
└── Program.cs              # 入口点
```

### 构建和运行

```bash
# 构建
dotnet build

# 运行
dotnet run

# 一键构建并运行
dotnet run --project XExtractor.csproj
```

## 开发状态

- [x] 核心检测引擎
- [x] MKV 解析器
- [x] MP4 解析器
- [x] 图片解析器
- [x] 压缩包提取
- [x] CLI 模式
- [ ] TUI 模式 *(开发中)*
- [ ] 配置文件支持
- [ ] 多线程批量处理

## 开发路线图

### v0.2
- [ ] 完成 TUI 模式实现
- [ ] 添加配置文件支持
- [ ] 改进错误处理

### v0.3
- [ ] 多线程批量处理
- [ ] 自定义提取路径选项
- [ ] 文件类型过滤器

### v1.0
- [ ] 完整的测试覆盖
- [ ] 性能优化
- [ ] 完善文档
