using System.Collections.Immutable;
using MimeDetective;
using MimeDetective.Definitions;
using MimeDetective.Definitions.Licensing;
using MimeDetective.Storage;
using XExtractor.Parser;

namespace XExtractor;

/// <summary>
/// 二进制文件检测器，用于检测视频/图片 + 压缩文件拼接的文件
/// </summary>
public class BinaryFileDetector
{
    public static readonly ImmutableArray<Definition> AllDefinitions = new CondensedBuilder() {
        UsageType = UsageType.PersonalNonCommercial,
    }.Build();
    public static readonly ImmutableArray<Definition> MediaDefinitions = AllDefinitions
        .Where(it => it.File.Categories.Contains(Category.Image)
            || it.File.Categories.Contains(Category.Video)
            || it.File.Categories.Contains(Category.Audio))
        .TrimMeta()
        .TrimDescription()
        .TrimMimeType()
        .ToImmutableArray();
    public static readonly ImmutableArray<Definition> ArchiveDefinitions = AllDefinitions
        .ScopeExtensions([ "7z", "zip", "rar", "iso", "xz", "txz", "tar", "tgz", "z" ])
        .TrimMeta()
        .TrimDescription()
        .TrimMimeType()
        .ToImmutableArray();
    public static readonly IContentInspector MediaInspector = new ContentInspectorBuilder() {
        Definitions = MediaDefinitions,
    }.Build();
    public static readonly IContentInspector ArchiveInspector = new ContentInspectorBuilder() {
        Definitions = ArchiveDefinitions,
        Parallel = true,
    }.Build();
    public static readonly int MaxArchiveHeaderLength = ArchiveDefinitions
        .Max(it => it.Signature.Prefix[^1].Start + it.Signature.Prefix[^1].Pattern.Length);
    public static readonly int MinArchiveHeaderLength = ArchiveDefinitions
        .Min(it => it.Signature.Prefix[^1].Start + it.Signature.Prefix[^1].Pattern.Length);
    
    /// <summary>
    /// 检测拼接文件
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>检测结果</returns>
    public static DetectionResult DetectConcatenatedFile(string filePath)
    {
        using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        return DetectConcatenatedFile(fileStream);
    }

    /// <summary>
    /// 检测拼接文件
    /// </summary>
    /// <param name="stream">流</param>
    /// <param name="startPosition">应该开始读取的位置</param>
    /// <returns>检测结果</returns>
    public static DetectionResult DetectConcatenatedFile(Stream stream, long startPosition = 0)
    {
        var archiveInspectResult = ArchiveInspector
            .Inspect(stream, true)
            .OrderByDescending(it => it.Points)
            .FirstOrDefault();
        if (archiveInspectResult is not null)
        {
            return new DetectionResult
            {
                Type = EConcatArchiveType.Archive,
                CompressedFileStartIndex = 0,
                CompressedFileType = archiveInspectResult.GetDebuggerDisplay(),
            };
        }

        stream.Position = startPosition;
        // 使用 Mime-Detective 检测原始文件类型
        var inspectionResult = MediaInspector
            .Inspect(stream, true)
            .OrderByDescending(it => it.Points)
            .FirstOrDefault();
        if (inspectionResult is null)
        {
            return DetectionResult.Empty;
        }
            
        stream.Position = startPosition;
        // 使用自定义解析器获取媒体文件长度
        var mediaFileLength = GetMediaFileLength(
            stream,
            [
                ..inspectionResult.Definition.File.Extensions
                    .Select(it => it.ToLower()),
            ]);

        if (0 >= mediaFileLength || mediaFileLength >= stream.Length)
        {
            return DetectionResult.Empty;
        }

        stream.Position = startPosition + mediaFileLength;
        var inspectResult = ArchiveInspector
            .Inspect(stream)
            .OrderByDescending(it => it.Points)
            .FirstOrDefault();
        if (inspectResult is not null)
        {
            return new DetectionResult
            {
                Type = EConcatArchiveType.Concat,
                OriginalFileType = inspectionResult.GetDebuggerDisplay(),
                CompressedFileStartIndex = mediaFileLength,
                CompressedFileType = inspectResult.GetDebuggerDisplay(),
            };
        }

        return DetectionResult.Empty;
    }

    /// <summary>
    /// 使用自定义解析器获取媒体文件长度
    /// </summary>
    /// <param name="stream">文件流</param>
    /// <param name="extensions">文件扩展名</param>
    /// <returns>媒体文件长度（字节）</returns>
    private static long GetMediaFileLength(Stream stream, ImmutableArray<string> extensions)
    {
        // 保存当前流位置
        long originalPosition = stream.Position;
        try
        {
            // 根据文件类型选择适当的解析器
            if (extensions.Contains("mkv") || extensions.Contains("matroska"))
            {
                var mkvParser = new MkvParser();
                stream.Position = 0; // 重置流位置供解析器使用
                var mkvLength = mkvParser.Parse(stream);
                if (mkvLength != -1)
                {
                    return mkvLength;
                }
            }
            else if (extensions.Contains("mp4"))
            {
                var mp4Parser = new Mp4Parser();
                stream.Position = 0; // 重置流位置供解析器使用
                var mp4Length = mp4Parser.Parse(stream);
                if (mp4Length != -1)
                {
                    return mp4Length;
                }
            }
            else if (extensions.Contains("jpeg") || 
                extensions.Contains("jpg") || 
                extensions.Contains("png") || 
                extensions.Contains("gif") || 
                extensions.Contains("bmp") || 
                extensions.Contains("tiff"))
            {
                var imageParser = new ImageParser();
                stream.Position = 0; // 重置流位置供解析器使用
                var imageLength = imageParser.Parse(stream);
                if (imageLength != -1)
                {
                    return imageLength;
                }
            }

            // 如果专用解析器不可用或失败，返回0
            return 0;
        }
        catch (Exception)
        {
            // 如果出现错误，返回0
            return 0;
        }
        finally
        {
            // 恢复流位置
            stream.Position = originalPosition;
        }
    }

    /// <summary>
    /// 检测结果
    /// </summary>
    public class DetectionResult
    {
        public EConcatArchiveType Type { get; init; } = EConcatArchiveType.Other;

        /// <summary>
        /// 压缩文件的起始索引
        /// </summary>
        public long CompressedFileStartIndex { get; init; } = -1;
            
        /// <summary>
        /// 压缩文件类型
        /// </summary>
        public string? CompressedFileType { get; init; }
            
        /// <summary>
        /// 原始文件类型
        /// </summary>
        public string? OriginalFileType { get; init; }
        
        public static DetectionResult Empty { get; } = new();
    }

    public enum EConcatArchiveType
    {
        Other,
        Archive,
        Concat,
    }
}