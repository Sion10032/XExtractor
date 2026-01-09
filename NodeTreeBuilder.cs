using SharpCompress.Archives;
using SharpCompress.Archives.Zip;
using SharpCompress.Archives.Rar;
using SharpCompress.Archives.SevenZip;
using SharpCompress.Readers;

namespace XExtractor;

/// <summary>
/// 从压缩文件构建节点树
/// </summary>
public class NodeTreeBuilder
{
    /// <summary>
    /// 从流构建节点树
    /// </summary>
    /// <param name="stream">压缩文件流</param>
    /// <param name="archiveType">压缩文件类型</param>
    /// <param name="password">密码（如果需要）</param>
    /// <returns>根节点</returns>
    public DirNode BuildFromArchive(Stream stream, string archiveType, string? password = null)
    {
        var rootNode = new DirNode("root", "/");

        IArchive? archive = null;

        try
        {
            archive = archiveType.ToLower() switch
            {
                var t when t.Contains("zip") => ZipArchive.Open(stream, new ReaderOptions
                {
                    Password = password,
                    LookForHeader = true
                }),
                var t when t.Contains("rar") => RarArchive.Open(stream, new ReaderOptions
                {
                    Password = password,
                    LookForHeader = true
                }),
                var t when t.Contains("7z") => SevenZipArchive.Open(stream, new ReaderOptions
                {
                    Password = password,
                    LookForHeader = true
                }),
                _ => throw new NotSupportedException($"不支持的压缩文件类型: {archiveType}")
            };

            foreach (var entry in archive.Entries.OrderBy(e => e.Key))
            {
                AddEntryToTree(rootNode, entry.Key, entry.IsDirectory);
            }

            return rootNode;
        }
        finally
        {
            archive?.Dispose();
        }
    }

    /// <summary>
    /// 添加条目到树中
    /// </summary>
    private void AddEntryToTree(DirNode rootNode, string path, bool isDirectory)
    {
        // 标准化路径分隔符
        path = path.Replace('/', Path.DirectorySeparatorChar);

        var parts = path.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        var currentNode = rootNode;

        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            var isLastPart = i == parts.Length - 1;

            // 查找或创建子节点
            var existingChild = currentNode.Children.FirstOrDefault(c => c.Name == part);

            if (existingChild is null)
            {
                // 如果是最后部分且不是目录，创建文件节点
                if (isLastPart && !isDirectory)
                {
                    var fileNode = new FileNode(part, path, currentNode);
                    currentNode.Children.Add(fileNode);
                }
                else
                {
                    // 创建目录节点
                    var dirNode = new DirNode(part, path, currentNode);
                    currentNode.Children.Add(dirNode);
                    currentNode = dirNode;
                }
            }
            else
            {
                // 节点已存在，移动到下一个
                if (existingChild is DirNode dirNode)
                {
                    currentNode = dirNode;
                }
            }
        }
    }

    /// <summary>
    /// 打印节点树（用于 CLI 模式）
    /// </summary>
    public void PrintTree(DirNode rootNode)
    {
        PrintNode(rootNode, "", true);
    }

    /// <summary>
    /// 递归打印节点
    /// </summary>
    private void PrintNode(Node node, string prefix, bool isLast)
    {
        var connector = isLast ? "└── " : "├── ";
        var icon = node.IsDirectory ? "+" : "-";
        Console.WriteLine($"{prefix}{connector}{icon} {node.Name}");

        if (node is DirNode dirNode && dirNode.Children.Count > 0)
        {
            var newPrefix = prefix + (isLast ? "    " : "│   ");
            for (int i = 0; i < dirNode.Children.Count; i++)
            {
                var child = dirNode.Children[i];
                var childIsLast = i == dirNode.Children.Count - 1;
                PrintNode(child, newPrefix, childIsLast);
            }
        }
    }
}
