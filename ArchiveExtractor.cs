using SharpCompress.Archives;
using SharpCompress.Archives.Zip;
using SharpCompress.Archives.Rar;
using SharpCompress.Archives.SevenZip;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace XExtractor;

/// <summary>
/// 提取进度信息
/// </summary>
public class ExtractionProgress
{
    /// <summary>
    /// 当前文件索引（从1开始）
    /// </summary>
    public int CurrentFileIndex { get; set; }

    /// <summary>
    /// 总文件数
    /// </summary>
    public int TotalFiles { get; set; }

    /// <summary>
    /// 当前文件路径
    /// </summary>
    public string CurrentFile { get; set; } = string.Empty;
}

/// <summary>
/// 压缩文件提取器
/// </summary>
public class ArchiveExtractor
{
    /// <summary>
    /// 提取选项
    /// </summary>
    public class ArchiveExtractionOptions
    {
        /// <summary>
        /// 输出目录
        /// </summary>
        public string OutputDirectory { get; set; } = string.Empty;

        /// <summary>
        /// 密码（如果需要）
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// 是否使用智能模式（创建同名目录）
        /// </summary>
        public bool SmartMode { get; set; }

        /// <summary>
        /// 要提取的特定文件（null表示提取全部）
        /// </summary>
        public List<Node>? NodesToExtract { get; set; }

        /// <summary>
        /// 查询密码的回调函数（需要密码但未提供时调用）
        /// </summary>
        public Func<Task<string>>? QueryPassword { get; set; }

        /// <summary>
        /// 进度报告回调函数
        /// </summary>
        public Action<ExtractionProgress>? ProgressCallback { get; set; }
    }

    /// <summary>
    /// 从流中提取压缩文件
    /// </summary>
    /// <param name="stream">压缩文件流</param>
    /// <param name="archiveType">压缩文件类型</param>
    /// <param name="options">提取选项</param>
    public async Task Extract(Stream stream, string archiveType, ArchiveExtractionOptions options)
    {
        string outputDir = options.OutputDirectory;

        // 确保输出目录存在
        if (!string.IsNullOrEmpty(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        // 首次尝试提取
        if (TryExtract(stream, archiveType, options.Password, outputDir, options))
        {
            return;
        }

        if (!string.IsNullOrEmpty(options.Password) || options.QueryPassword is null)
        {
            return;
        }
        
        // 首次失败且没有提供密码，尝试通过 QueryPassword 获取
        var password = await options.QueryPassword();
        // 如果返回空字符串，跳过处理
        if (string.IsNullOrEmpty(password))
        {
            return;
        }
        
        // 更新密码并重试
        options.Password = password;
        TryExtract(stream, archiveType, options.Password, outputDir, options, throwOnError: true);
    }

    /// <summary>
    /// 尝试提取文件
    /// </summary>
    /// <returns>是否提取成功</returns>
    private bool TryExtract(Stream stream, string archiveType, string? password, string outputDir, ArchiveExtractionOptions options, bool throwOnError = false)
    {
        var currPos = stream.Position;
        IArchive? archive = null;
        try
        {
            archive = OpenArchive(stream, archiveType, password);
            PerformExtraction(archive, outputDir, options);
            return true;
        }
        catch
        {
            if (throwOnError)
            {
                throw;
            }
            return false;
        }
        finally
        {
            archive?.Dispose();
            stream.Position = currPos;
        }
    }

    /// <summary>
    /// 打开归档文件
    /// </summary>
    private static IArchive OpenArchive(Stream stream, string archiveType, string? password)
    {
        return ArchiveFactory.Open(stream, new ReaderOptions
        {
            Password = password,
            LookForHeader = true,
        });
    }

    /// <summary>
    /// 执行提取操作
    /// </summary>
    private void PerformExtraction(IArchive archive, string outputDir, ArchiveExtractionOptions options)
    {
        if (archive is null)
        {
            throw new InvalidOperationException("无法打开压缩文件");
        }

        // 检查是否需要智能模式
        if (options.SmartMode && options.NodesToExtract is null)
        {
            outputDir = GetSmartOutputDirectory(archive, outputDir);
        }

        // 如果指定了要提取的特定节点
        if (options.NodesToExtract is not null && options.NodesToExtract.Count > 0)
        {
            ExtractSpecificNodes(archive, outputDir, options.NodesToExtract, options.Password, options);
        }
        else
        {
            // 提取全部
            ExtractAll(archive, outputDir, options);
        }
    }

    /// <summary>
    /// 提取全部文件
    /// </summary>
    private void ExtractAll(IArchive archive, string outputDir, ArchiveExtractionOptions options)
    {
        var entries = archive.Entries.Where(entry => !entry.IsDirectory).ToList();
        int totalFiles = entries.Count;

        for (int i = 0; i < totalFiles; i++)
        {
            var entry = entries[i];

            // Report progress
            options.ProgressCallback?.Invoke(new ExtractionProgress
            {
                CurrentFileIndex = i + 1,
                TotalFiles = totalFiles,
                CurrentFile = entry.Key.Replace('/', Path.DirectorySeparatorChar)
            });

            entry.WriteToDirectory(outputDir, new ExtractionOptions
            {
                ExtractFullPath = true,
                Overwrite = true,
            });
        }
    }

    /// <summary>
    /// 提取特定节点
    /// </summary>
    private void ExtractSpecificNodes(IArchive archive, string outputDir, List<Node> nodes, string? password, ArchiveExtractionOptions options)
    {
        var pathsToExtract = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var node in nodes)
        {
            if (node is FileNode fileNode)
            {
                pathsToExtract.Add(fileNode.Path);
            }
            else if (node is DirNode dirNode)
            {
                // 添加目录及其所有子文件
                CollectPathsInNode(dirNode, pathsToExtract);
            }
        }

        var entriesToExtract = archive.Entries
            .Where(entry => !entry.IsDirectory)
            .Where(entry =>
            {
                string entryPath = entry.Key.Replace('/', Path.DirectorySeparatorChar);
                return pathsToExtract.Any(path =>
                    entryPath.Equals(path, StringComparison.OrdinalIgnoreCase) ||
                    entryPath.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            })
            .ToList();

        int totalFiles = entriesToExtract.Count;

        for (int i = 0; i < totalFiles; i++)
        {
            var entry = entriesToExtract[i];

            // Report progress
            options.ProgressCallback?.Invoke(new ExtractionProgress
            {
                CurrentFileIndex = i + 1,
                TotalFiles = totalFiles,
                CurrentFile = entry.Key.Replace('/', Path.DirectorySeparatorChar)
            });

            entry.WriteToDirectory(outputDir, new SharpCompress.Common.ExtractionOptions
            {
                ExtractFullPath = true,
                Overwrite = true
            });
        }
    }

    /// <summary>
    /// 收集节点中的所有路径
    /// </summary>
    private void CollectPathsInNode(DirNode dirNode, HashSet<string> paths)
    {
        foreach (var child in dirNode.Children)
        {
            if (child is FileNode fileNode)
            {
                paths.Add(fileNode.Path);
            }
            else if (child is DirNode subDirNode)
            {
                paths.Add(subDirNode.Path);
                CollectPathsInNode(subDirNode, paths);
            }
        }
    }

    /// <summary>
    /// 获取智能模式输出目录
    /// </summary>
    private string GetSmartOutputDirectory(IArchive archive, string baseOutputDir)
    {
        var topLevelEntries = archive.Entries
            .Where(e => !e.IsDirectory)
            .Select(e => GetTopLevelPath(e.Key))
            .Distinct()
            .ToList();

        // 如果顶层不是单文件或单文件夹，则创建同名目录
        if (topLevelEntries.Count > 1)
        {
            return baseOutputDir;
        }

        return Path.Combine(baseOutputDir, topLevelEntries[0]);
    }

    /// <summary>
    /// 获取顶层路径
    /// </summary>
    private string GetTopLevelPath(string key)
    {
        var parts = key.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0] : key;
    }

    /// <summary>
    /// 测试密码是否正确
    /// </summary>
    public bool TestPassword(Stream stream, string archiveType, string password)
    {
        try
        {
            IArchive? archive = null;

            if (archiveType.ToLower().Contains("zip"))
            {
                archive = ZipArchive.Open(stream, new ReaderOptions
                {
                    Password = password,
                    LookForHeader = true
                });
            }
            else if (archiveType.ToLower().Contains("rar"))
            {
                archive = RarArchive.Open(stream, new ReaderOptions
                {
                    Password = password,
                    LookForHeader = true
                });
            }
            else if (archiveType.ToLower().Contains("7z"))
            {
                archive = SevenZipArchive.Open(stream, new ReaderOptions
                {
                    Password = password,
                    LookForHeader = true
                });
            }

            if (archive is null)
                return false;

            // 尝试访问第一个条目来验证密码
            var firstEntry = archive.Entries.FirstOrDefault();
            if (firstEntry is not null)
            {
                // 如果能成功打开，密码就是正确的
                archive.Dispose();
                return true;
            }

            archive.Dispose();
            return false;
        }
        catch
        {
            return false;
        }
    }
}
