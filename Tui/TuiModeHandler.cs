using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace XExtractor.Tui;

/// <summary>
/// TUI 模式处理器 - 使用 Terminal.Gui v2 模式
/// </summary>
public class TuiModeHandler : IDisposable
{
    private readonly FileProcessor _processor;
    
    private readonly IApplication _application;
    private readonly Window _mainWindow;
    
    private readonly FileBrowserView _fileBrowser;
    private readonly ExtractorView _extractorView;
    
    private string _currentDirectory;
    
    public TuiModeHandler()
    {
        _processor = new FileProcessor();
        _application = Application.Create();
        _mainWindow =  new Window
        {
            BorderStyle = LineStyle.None,
        };

        _currentDirectory = Directory.GetCurrentDirectory();
        
        _fileBrowser = new FileBrowserView(_application, "Files", _currentDirectory);
        _fileBrowser.DirChanged += (s, e) => _currentDirectory = e;
        _fileBrowser.FileSelected += OnFileSelected;

        _extractorView = new ExtractorView(_application);
        
        Application.QuitKey = Key.Q;
    }

    /// <summary>
    /// 启动 TUI 模式
    /// </summary>
    public void Run()
    {
        _application.Init();
        ChangeWindow(_fileBrowser);
        // 运行应用（会自动处理清理）
        _application.Run(_mainWindow);
    }

    /// <summary>
    /// 处理文件选择
    /// </summary>
    private async void OnFileSelected(object? sender, string filePath)
    {
        // 处理文件
        var result = await _processor.ProcessFile(filePath, null, async () =>
        {
            var password = PromptPassword();
            return password ?? "";
        });

        if (result.ArchiveTree is null)
        {
            MessageBox.ErrorQuery(_application, "错误", "无法打开文件或密码错误", "确定");
            return;
        }

        // 显示检测结果
        if (!result.IsArchive)
        {
            MessageBox.Query(_application, "Error", "未检测到压缩文件。", "OK");
            return;
        }

        // 显示提取界面
        ShowExtractionView(filePath, result);
    }
    
    /// <summary>
    /// 显示提取窗口
    /// </summary>
    private void ShowExtractionView(string filePath, FileProcessor.ProcessResult result)
    {
        if (result.ArchiveTree is null) return;

        // 创建提取窗口
        _extractorView.SetFile(filePath, result);
        ChangeWindow(_extractorView);
    }
    
    /// <summary>
    /// 提示输入密码
    /// </summary>
    private string? PromptPassword()
    {
        string? password = null;

        var dialog = new Dialog
        {
            Title = "输入密码",
            X = Pos.Center(),
            Y = Pos.Center(),
            Width = 50,
            Height = 5,
        };

        var passwordField = new TextField()
        {
            X = 1,
            Y = 2,
            Width = Dim.Fill() - 10,
            Secret = true,
        };

        var okButton = new Button()
        {
            Text = "确定",
            X = Pos.Center(),
            Y = 4,
            IsDefault = true,
        };

        okButton.Accepting += (s, e) =>
        {
            password = passwordField.Text?.ToString();
            _application.RequestStop(dialog);
            e.Handled = true;
        };

        dialog.Add(
            new Label()
            {
                Text = "密码:",
                X = 1,
                Y = 1,
            },
            passwordField,
            okButton
        );

        // 运行对话框
        _application.Run(dialog);

        return password;
    }
    
    private void ChangeWindow(View window)
    {
        _mainWindow.RemoveAll();
        _mainWindow.Add(window);
    }
    
    public void Dispose()
    {
        _application.Dispose();
    }
}