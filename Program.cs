using System.CommandLine;
using XExtractor;
using XExtractor.Tui;

args = [ "D:\\downloads\\mp4+zip.zip" ];

// 创建根命令                         
RootCommand rootCommand = new("XExtractor - 检测并提取拼接文件中的压缩内容");

// 路径参数
Argument<string> pathArgument = new("path")
{
    Description = "文件或文件夹路径（不指定则启动 TUI 模式）",
    Arity = ArgumentArity.ZeroOrOne,
};
rootCommand.Arguments.Add(pathArgument);

// 深度选项
Option<int> depthOption = new("--depth", "-d")
{
    Description = "子文件夹处理层数（0 表示无限制）"
};
rootCommand.Options.Add(depthOption);

// 密码选项
Option<string> passwordOption = new("--password", "-p")
{
    Description = "压缩文件密码"
};
rootCommand.Options.Add(passwordOption);

// 智能模式选项
Option<bool> smartOption = new("--smart", "-s")
{
    Description = "智能模式：如果压缩包顶层不是单文件/单文件夹，则创建同名目录"
};
rootCommand.Options.Add(smartOption);

// 确认选项
Option<bool> yesOption = new("--yes", "-y")
{
    Description = "跳过确认提示，直接提取"
};
rootCommand.Options.Add(yesOption);

// 设置命令处理器
rootCommand.SetAction(async parseResult =>
{
    string? path = parseResult.GetValue(pathArgument);
    int depth = parseResult.GetValue(depthOption);
    string? password = parseResult.GetValue(passwordOption);
    bool smart = parseResult.GetValue(smartOption);
    bool yes = parseResult.GetValue(yesOption);

    // 如果没有指定路径，启动 TUI 模式
    if (string.IsNullOrEmpty(path))
    {
        try
        {
            var tuiHandler = new TuiModeHandler();
            tuiHandler.Run();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"TUI 模式启动失败: {ex.Message}");
            Console.WriteLine("请尝试使用 CLI 模式指定文件路径。");
            return 1;
        }
        return 0;
    }

    // CLI 模式
    var cliHandler = new CliModeHandler();
    var options = new CliModeHandler.CliOptions
    {
        Path = path,
        Depth = depth,
        Password = password,
        SmartMode = smart,
        Yes = yes,
    };

    try
    {
        await cliHandler.Handle(options);
        return 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"发生错误: {ex.Message}");
        return 1;
    }
});

var parseResult = rootCommand.Parse(args);
return parseResult.Invoke();
