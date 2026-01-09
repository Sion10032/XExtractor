namespace XExtractor;

/// <summary>
/// 文件处理器，处理检测和提取的完整流程
/// </summary>
public class FileProcessor
{
    private readonly ArchiveExtractor _extractor;
    private readonly NodeTreeBuilder _treeBuilder;

    public FileProcessor()
    {
        _extractor = new ArchiveExtractor();
        _treeBuilder = new NodeTreeBuilder();
    }

    /// <summary>
    /// 处理结果
    /// </summary>
    public class ProcessResult
    {
        public bool IsArchive { get; init; } = false;
        public string? ArchiveFileType { get; init; }
        public long StartIndex { get; init; } = -1;
        public DirNode? ArchiveTree { get; init; }

        public static ProcessResult Empty { get; } = new ProcessResult();
    }

    /// <summary>
    /// 处理文件（检测并构建树）
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <param name="password">密码（可选）</param>
    /// <param name="queryPassword">查询密码的回调函数（需要密码但未提供时调用）</param>
    /// <returns>处理结果</returns>
    public async Task<ProcessResult> ProcessFile(string filePath, string? password = null, Func<Task<string>>? queryPassword = null)
    {
        // 检测拼接文件
        await using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        
        var detectionResult = BinaryFileDetector.DetectConcatenatedFile(fs);
        if (detectionResult.Type == BinaryFileDetector.EConcatArchiveType.Other)
        {
            return ProcessResult.Empty;
        }

        var startPosition = detectionResult.Type == BinaryFileDetector.EConcatArchiveType.Concat
            ? detectionResult.CompressedFileStartIndex
            : 0;

        Stream stream = startPosition <= 0 ? fs : new OffsetStream(fs, startPosition);
        
        DirNode? tree = null;
        Exception? firstException = null;

        // 首次尝试处理
        try
        {
            tree = _treeBuilder.BuildFromArchive(
                stream,
                detectionResult.CompressedFileType ?? "",
                password
            );
        }
        catch (Exception ex)
        {
            firstException = ex;
        }

        // 如果首次失败且没有提供密码，尝试通过 queryPassword 获取
        if (tree is null && password is null && queryPassword is not null)
        {
            password = await queryPassword();

            // 如果返回空字符串，跳过处理
            if (string.IsNullOrEmpty(password))
            {
                return ProcessResult.Empty;
            }

            // 重新定位流并再次尝试
            try
            {
                tree = _treeBuilder.BuildFromArchive(
                    stream,
                    detectionResult.CompressedFileType ?? "",
                    password
                );
            }
            catch
            {
                return ProcessResult.Empty;
            }
        }

        // 如果仍然失败，返回空结果
        if (tree is null)
        {
            return ProcessResult.Empty;
        }

        return new ProcessResult
        {
            IsArchive = true,
            ArchiveFileType = detectionResult.CompressedFileType,
            StartIndex = detectionResult.CompressedFileStartIndex,
            ArchiveTree = tree,
        };
    }

    /// <summary>
    /// 提取文件
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <param name="outputDir">输出目录</param>
    /// <param name="password">密码（可选）</param>
    /// <param name="smartMode">是否使用智能模式</param>
    /// <param name="nodesToExtract">要提取的特定节点（null表示提取全部）</param>
    /// <param name="queryPassword">查询密码的回调函数（需要密码但未提供时调用）</param>
    /// <param name="progressCallback">进度报告回调函数</param>
    public async Task ExtractFile(
        string filePath,
        string outputDir,
        string? password = null,
        bool smartMode = false,
        List<Node>? nodesToExtract = null,
        Func<Task<string>>? queryPassword = null,
        Action<ExtractionProgress>? progressCallback = null)
    {
        // 检测拼接文件
        await using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        var detectionResult = BinaryFileDetector.DetectConcatenatedFile(fs);

        // 如果是拼接文件，定位到压缩文件起始位置
        var startPosition = detectionResult.Type == BinaryFileDetector.EConcatArchiveType.Concat 
            ? detectionResult.CompressedFileStartIndex
            : 0;

        var options = new ArchiveExtractor.ArchiveExtractionOptions
        {
            OutputDirectory = outputDir,
            Password = password,
            SmartMode = smartMode,
            NodesToExtract = nodesToExtract,
            QueryPassword = queryPassword,
            ProgressCallback = progressCallback,
        };

        await _extractor.Extract(
            startPosition <= 0 ? fs : new OffsetStream(fs, startPosition), 
            detectionResult.CompressedFileType ?? "", options);
    }

    /// <summary>
    /// 测试密码是否正确
    /// </summary>
    public bool TestPassword(string filePath, string password)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        
        var detectionResult = BinaryFileDetector.DetectConcatenatedFile(fs);
        var startPosition = detectionResult.Type == BinaryFileDetector.EConcatArchiveType.Concat
            ? detectionResult.CompressedFileStartIndex
            : 0;
        
        return _extractor.TestPassword(
            startPosition <= 0 ? fs : new OffsetStream(fs, startPosition), 
            detectionResult.CompressedFileType ?? "", password);
    }

    /// <summary>
    /// 获取节点树构建器（用于 TUI 显示）
    /// </summary>
    public NodeTreeBuilder GetTreeBuilder() => _treeBuilder;
}
