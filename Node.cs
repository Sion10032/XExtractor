namespace XExtractor;

/// <summary>
/// 文件系统节点基类
/// </summary>
public abstract class Node
{
    public string Name { get; }
    public string Path { get; }
    public Node? Parent { get; }

    protected Node(string name, string path, Node? parent = null)
    {
        Name = name;
        Path = path;
        Parent = parent;
    }

    public abstract bool IsDirectory { get; }
}

/// <summary>
/// 文件节点
/// </summary>
public class FileNode(string name, string path, Node? parent = null) : Node(name, path, parent)
{
    public override bool IsDirectory => false;
}

/// <summary>
/// 目录节点
/// </summary>
public class DirNode(string name, string path, Node? parent = null) : Node(name, path, parent)
{
    public List<Node> Children { get; } = [];

    public override bool IsDirectory => true;
}

