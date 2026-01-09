using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace XExtractor.Tui;

/// <summary>
/// 提取窗口
/// </summary>
public class ExtractorView : Window
{
    private readonly FileProcessor _processor;
    
    private readonly IApplication _application;

    private readonly TreeView<Node> _treeView;
    private readonly View _buttons;
    
    private string? _filePath;
    private FileProcessor.ProcessResult? _result;
    
    public ExtractorView(IApplication application)
    {
        _application = application;
        _processor = new FileProcessor();

        Title = "Extractor";

        X = 0;
        Y = 0;
        Width = Dim.Fill(); 
        Height = Dim.Fill();
        
        // 创建文件树视图
        _treeView = CreateTreeView();
        _treeView.X = 0;
        _treeView.Y = 0;
        _treeView.Width = Dim.Fill();
        _treeView.Height = Dim.Fill(2); // 留出底部空间给按钮
        
        _buttons = CreateButtons();
        _buttons.X = Pos.Center();
        _buttons.Y = Pos.Bottom(_treeView);
        _buttons.Width = Dim.Auto();
        _buttons.Height = 1;
        
        // 添加控件到窗口
        Add(_treeView, _buttons);

        _treeView.SetFocus();
    }

    private View CreateButtons()
    {
        var buttons = new View();
        
        var extractAllButton = new Button()
        {
            Text = "提取全部",
            X = 0,
            Y = 0,
            Width = 20,
        };
        var extractButton = new Button()
        {
            Text = "提取",
            X = Pos.Right(extractAllButton),
            Y = 0,
            Width = 20,
        };
        var backButton = new Button()
        {
            Text = "返回",
            X = Pos.Right(extractButton),
            Y = 0,
            Width = 20,
        };

        buttons.Add(extractButton, extractAllButton, backButton);
        
        // 提取选中文件事件
        extractButton.Accepting += async (_, e) =>
        {
            var selectedNode = _treeView.SelectedObject;
            if (selectedNode is null)
            {
                MessageBox.Query(_application, "提示", "没有选择任何文件，将提取全部", "确定");
                await ExtractFiles(null);
            }
            else
            {
                var nodes = new List<Node> { selectedNode };
                await ExtractFiles(nodes);
            }
            e.Handled = true;
        };

        // 提取全部事件
        extractAllButton.Accepting += async (_, e) =>
        {
            await ExtractFiles(null);
            e.Handled = true;
        };

        // 返回事件
        backButton.Accepting += (_, e) =>
        {
            // todo _application.RequestStop(this);
            e.Handled = true;
        };
        
        return buttons;
    }
    
    private TreeView<Node> CreateTreeView()
    {
        var treeView = new TreeView<Node>
        {
            CanFocus = true,
            TreeBuilder = new DelegateTreeBuilder<Node>(
                node => node is DirNode dir ? dir.Children : [],
                node => node.IsDirectory),
            AspectGetter = node => node.Name,
        };

        return treeView;
    }

    public void SetFile(string path, FileProcessor.ProcessResult result)
    {
        _filePath = path;
        foreach (var o in _treeView.Objects)
        {
            _treeView.Remove(o);
        }
        _treeView.AddObject(result.ArchiveTree!);
    }
    
    /// <summary>
    /// 提取文件
    /// </summary>
    private async Task ExtractFiles(List<Node>? nodes)
    {
        if (string.IsNullOrWhiteSpace(_filePath))
        {
            return;
        }
        
        try
        {
            var outputDir = PromptOutputDirectory();
            if (string.IsNullOrEmpty(outputDir)) return;

            await _processor.ExtractFile(
                _filePath,
                outputDir,
                null,
                false,
                nodes,
                async () =>
                {
                    var password = PromptPassword();
                    return password ?? "";
                }
            );

            MessageBox.Query(_application, "成功", $"文件已提取到:\n{outputDir}", "确定");
            // todo _application.RequestStop(this);
        }
        catch (Exception ex)
        {
            MessageBox.ErrorQuery(_application, "错误", $"提取失败:\n{ex.Message}", "确定");
        }
    }

    /// <summary>
    /// 提示输出目录
    /// </summary>
    private string? PromptOutputDirectory()
    {
        string? outputDir = null;

        var dialog = new Dialog
        {
            Title = "选择输出目录",
            X = Pos.Center(),
            Y = Pos.Center(),
            Width = 60,
            Height = 5,
        };

        var dirField = new TextField()
        {
            Text = Directory.GetCurrentDirectory(),
            X = 1,
            Y = 1,
            Width = Dim.Fill() - 1,
            Height = 1,
        };

        var cancelButton = new Button()
        {
            Text = "取消",
            X = 1,
            Y = 3,
            Width = Dim.Percent(50),
            Height = 1,
        };
        var okButton = new Button()
        {
            Text = "确定",
            X = Pos.Right(cancelButton),
            Y = 3,
            Width = Dim.Percent(50),
            Height = 1,
            IsDefault = true,
        };

        cancelButton.Accepted += (_, _) =>
        {
            outputDir = null;
            _application.RequestStop(dialog);
        };
        okButton.Accepted += (_, _) =>
        {
            outputDir = dirField.Text;
            _application.RequestStop(dialog);
        };

        dialog.Add(
            new Label()
            {
                Text = "输出目录:",
                X = 1,
                Y = 1,
            },
            dirField,
            okButton
        );

        // 运行对话框
        _application.Run(dialog);

        return outputDir;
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

        okButton.Accepting += (_, e) =>
        {
            password = passwordField.Text;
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
}
