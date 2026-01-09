namespace XExtractor;

/// <summary>
/// CLI 模式处理器
/// </summary>
public class CliModeHandler
{
    private readonly FileProcessor _processor;

    public CliModeHandler()
    {
        _processor = new FileProcessor();
    }

    /// <summary>
    /// CLI 选项
    /// </summary>
    public class CliOptions
    {
        public string Path { get; set; } = string.Empty;
        public int Depth { get; set; } = 0;
        public string? Password { get; set; }
        public bool SmartMode { get; set; }
        public bool Yes { get; set; }
    }

    /// <summary>
    /// 处理 CLI 模式
    /// </summary>
    public async Task Handle(CliOptions options)
    {
        var path = options.Path;

        if (File.Exists(path))
        {
            // 处理单个文件
            await ProcessFile(path, options);
        }
        else if (Directory.Exists(path))
        {
            // 处理文件夹
            await ProcessDirectory(path, options);
        }
        else
        {
            Console.WriteLine($"错误: 路径不存在: {path}");
        }
    }

    /// <summary>
    /// 处理单个文件
    /// </summary>
    private async Task ProcessFile(string filePath, CliOptions options)
    {
        Console.WriteLine($"正在处理文件: {filePath}");
        Console.WriteLine();

        // 获取文件所在目录作为输出目录
        var fileDirectory = Path.GetDirectoryName(filePath) ?? Directory.GetCurrentDirectory();

        // 用于存储用户输入的密码
        string? actualPassword = options.Password;

        // 创建密码查询函数
        Func<Task<string>> queryPasswordFunc = async () =>
        {
            Console.Write("请输入密码: ");
            actualPassword = Console.ReadLine();
            return actualPassword ?? "";
        };

        // 处理文件并获取结果
        var result = await _processor.ProcessFile(filePath, options.Password, queryPasswordFunc);

        // 显示检测信息
        DisplayDetectionResult(result);

        // 如果没有检测到压缩文件，返回
        if (result.ArchiveTree is null)
        {
            Console.WriteLine("未检测到有效的压缩文件或需要密码。");
            return;
        }

        // 打印文件树
        Console.WriteLine("\n文件结构:");
        _processor.GetTreeBuilder().PrintTree(result.ArchiveTree);

        // 确认提取
        Console.WriteLine($"\n将提取到: {fileDirectory}");

        bool shouldExtract = options.Yes;
        if (!shouldExtract)
        {
            Console.Write("确认提取? (y/n): ");
            var confirm = Console.ReadLine();
            shouldExtract = confirm?.ToLower() == "y";
        }

        if (shouldExtract)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                await _processor.ExtractFile(
                    filePath,
                    fileDirectory,
                    actualPassword,
                    options.SmartMode,
                    queryPassword: queryPasswordFunc,
                    progressCallback: progress => DisplayExtractionProgress(progress, stopwatch)
                );

                stopwatch.Stop();
                Console.WriteLine(); // New line after progress

                Console.WriteLine($"\n提取完成! 耗时: {stopwatch.Elapsed.TotalSeconds:F2}秒");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n提取失败: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// 处理目录
    /// </summary>
    private async Task ProcessDirectory(string directoryPath, CliOptions options)
    {
        Console.WriteLine($"正在处理目录: {directoryPath}");
        Console.WriteLine($"递归深度: {(options.Depth == 0 ? "无限制" : options.Depth.ToString())}");
        Console.WriteLine();

        var files = GetFilesRecursively(directoryPath, options.Depth);

        if (files.Count == 0)
        {
            Console.WriteLine("未找到任何文件。");
            return;
        }

        Console.WriteLine($"找到 {files.Count} 个文件\n");

        int processedCount = 0;
        int extractedCount = 0;

        foreach (var file in files)
        {
            processedCount++;

            Console.WriteLine($"[{processedCount}/{files.Count}] 处理: {Path.GetFileName(file)}");

            // 获取文件所在目录
            var fileDirectory = Path.GetDirectoryName(file) ?? Directory.GetCurrentDirectory();

            // 用于存储用户输入的密码
            string? actualPassword = options.Password;

            // 创建密码查询函数
            Func<Task<string>> queryPasswordFunc = async () =>
            {
                Console.Write("  请输入密码: ");
                actualPassword = Console.ReadLine();
                return actualPassword ?? "";
            };

            // 处理文件
            var result = await _processor.ProcessFile(file, options.Password, queryPasswordFunc);

            // 只有检测到压缩文件才提取
            if (result.ArchiveTree is not null)
            {
                Console.WriteLine($"  类型: {result.ArchiveFileType}");

                // 打印文件树
                _processor.GetTreeBuilder().PrintTree(result.ArchiveTree);

                var fileStopwatch = System.Diagnostics.Stopwatch.StartNew();

                try
                {
                    // Extract with progress
                    await _processor.ExtractFile(
                        file,
                        fileDirectory,
                        actualPassword,
                        options.SmartMode,
                        queryPassword: queryPasswordFunc,
                        progressCallback: progress => DisplayExtractionProgress(progress, fileStopwatch)
                    );

                    fileStopwatch.Stop();
                    var elapsed = fileStopwatch.Elapsed;
                    string timeStr = $"{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
                    Console.WriteLine($"  ✓ 提取到: {fileDirectory} ({timeStr})");
                    extractedCount++;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  ✗ 提取失败: {ex.Message}");
                }
            }

            Console.WriteLine();
        }

        Console.WriteLine($"\n处理完成: {processedCount} 个文件, {extractedCount} 个已提取");
    }

    /// <summary>
    /// 递归获取文件
    /// </summary>
    private List<string> GetFilesRecursively(string directoryPath, int depth)
    {
        var files = new List<string>();

        try
        {
            // 获取当前目录的所有文件
            var currentFiles = Directory.GetFiles(directoryPath);
            files.AddRange(currentFiles);

            // 如果深度允许，递归处理子目录
            if (depth == 0 || depth > 1)
            {
                var subDirectories = Directory.GetDirectories(directoryPath);
                var nextDepth = depth == 0 ? 0 : depth - 1;

                foreach (var subDir in subDirectories)
                {
                    files.AddRange(GetFilesRecursively(subDir, nextDepth));
                }
            }
        }
        catch (UnauthorizedAccessException)
        {
            // 跳过无法访问的目录
        }

        return files;
    }

    /// <summary>
    /// 显示检测结果
    /// </summary>
    private void DisplayDetectionResult(FileProcessor.ProcessResult result)
    {
        if (result.IsArchive)
        {
            Console.WriteLine("检测到压缩文件:");
            Console.WriteLine($"  压缩文件类型: {result.ArchiveFileType}");
        }
        else
        {
            Console.WriteLine("未检测到已知的压缩文件格式。");
        }
    }

    /// <summary>
    /// 显示提取进度
    /// </summary>
    private void DisplayExtractionProgress(ExtractionProgress progress, System.Diagnostics.Stopwatch stopwatch)
    {
        int percentage = (int)((double)progress.CurrentFileIndex / progress.TotalFiles * 100);

        // Format elapsed time as MM:SS
        var elapsed = stopwatch.Elapsed;
        string timeStr = $"{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";

        // Format: 30% | 01:02 | 1/12 files | aaa/bbb.ext
        Console.Write($"\r{percentage}% | {timeStr} | {progress.CurrentFileIndex}/{progress.TotalFiles} files | {progress.CurrentFile}");
    }

}
