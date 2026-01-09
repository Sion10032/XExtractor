using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using Terminal.Gui.App;
using System.Collections.ObjectModel;
using Terminal.Gui.Input;

namespace XExtractor.Tui;

/// <summary>
/// 文件浏览器窗口 - 使用 Terminal.Gui v2 模式
/// </summary>
public class FileBrowserView : Window
{
    private readonly ListView _listView;
    private readonly Label _currentPathLabel;
    private readonly IApplication _application;
    private string _currentPath;

    public event EventHandler<string>? DirChanged; 
    public event EventHandler<string>? FileSelected;

    /// <summary>
    /// 创建文件浏览器窗口
    /// </summary>
    /// <param name="application">Application 实例</param>
    /// <param name="title">窗口标题</param>
    /// <param name="initialPath">初始路径</param>
    public FileBrowserView(IApplication application, string title, string initialPath)
    {
        _application = application;
        _currentPath = initialPath;
        
        Title = "Files";

        X = 0;
        Y = 0;
        Width = Dim.Fill(); 
        Height = Dim.Fill();
        
        // 创建当前路径标签
        _currentPathLabel = new Label()
        {
            Text = initialPath,
            X = 1,
            Y = 0,
            Width = Dim.Fill() - 2,
            Height = 1,
        };

        // 创建文件列表视图
        _listView = new ListView()
        {
            X = 1,
            Y = 2,
            Width = Dim.Fill() - 2,
            Height = Dim.Fill() - 2,
        };

        // 设置源（显式类型参数）
        UpdateListView(initialPath);

        _listView.OpenSelectedItem += HandleItemSelected;

        // 添加控件到窗口
        Add(_currentPathLabel, _listView);
        
        // AddCommand(Command.);
        // KeyBindings.Add(Key.CursorLeft, Command.Accept);
        
        // 使列表视图获得焦点
        _listView.SetFocus();
    }

    /// <summary>
    /// 获取目录内容
    /// </summary>
    private List<FileSystemNode> GetDirectoryContents(string path)
    {
        var items = new List<FileSystemNode>();

        try
        {
            if (!Directory.Exists(path))
            {
                return items;
            }
            
            // 添加父目录选项（如果不是根目录）
            var dirInfo = new DirectoryInfo(path);
            if (dirInfo.Parent is not null)
            {
                items.Add(new FileSystemNode("..", dirInfo.Parent.FullName, true));
            }

            // 添加目录
            items.AddRange(dirInfo
                .GetDirectories()
                .OrderBy(it => it.Name)
                .Select(it => new FileSystemNode(it.Name, it.FullName, true)));

            // 添加文件
            items.AddRange(dirInfo
                .GetFiles()
                .OrderBy(it => it.Name)
                .Select(it => new FileSystemNode(it.Name, it.FullName, false)));
        }
        catch (UnauthorizedAccessException)
        {
            items.Add(new FileSystemNode("[访问被拒绝]", "", false));
        }
        catch (Exception ex)
        {
            items.Add(new FileSystemNode($"[错误: {ex.Message}]", "", false));
        }

        return items;
    }

    /// <summary>
    /// 处理项目选中
    /// </summary>
    private void HandleItemSelected(object? sender, ListViewItemEventArgs args)
    {
        if (args.Value is not FileSystemNode item)
        {
            return;
        }

        if (!item.IsDirectory)
        {
            FileSelected?.Invoke(this, item.Path);
            return;
        }

        UpdateListView(item.Path);
    }
    
    /// <summary>
    /// 刷新当前目录
    /// </summary>
    public void UpdateListView(string path)
    {
        _currentPath = path;
        _currentPathLabel.Text = path;
        var items = GetDirectoryContents(path);
        _listView.SetSource(new ObservableCollection<FileSystemNode>(items));
        _listView.SelectedItem = 0;
        
        DirChanged?.Invoke(this, path);
    }

    private record FileSystemNode(string Name, string Path, bool IsDirectory)
    {
        public override string ToString()
        {
            return $"{(IsDirectory ? ">" : "-")} {Name}";
        }
    }   
}
