using System;
using System.IO;

namespace XExtractor.Parser;

public class ImageParser : IFileParser
{
    public long Parse(Stream stream)
    {
        var originalPosition = stream.Position;
        try
        {
            // 检查图片格式签名
            if (!CheckImageSignature(stream))
            {
                return -1;
            }
            
            // 根据图片格式解析其长度
            stream.Position = originalPosition;
            return ParseImageLength(stream);
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
    
    private bool CheckImageSignature(Stream stream)
    {
        var startPosition = stream.Position;
        
        if (stream.Position + 12 > stream.Length)
        {
            stream.Position = startPosition;
            return false;
        }
        
        var signatureBytes = new byte[12];
        var bytesRead = stream.Read(signatureBytes, 0, 12);
        
        // JPEG: FF D8 FF
        if (bytesRead >= 3 && signatureBytes[0] == 0xFF && signatureBytes[1] == 0xD8 && signatureBytes[2] == 0xFF)
        {
            stream.Position = startPosition;
            return true;
        }
        
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (bytesRead >= 8 && 
            signatureBytes[0] == 0x89 && signatureBytes[1] == 0x50 && 
            signatureBytes[2] == 0x4E && signatureBytes[3] == 0x47 &&
            signatureBytes[4] == 0x0D && signatureBytes[5] == 0x0A && 
            signatureBytes[6] == 0x1A && signatureBytes[7] == 0x0A)
        {
            stream.Position = startPosition;
            return true;
        }
        
        // GIF: 47 49 46 38 (GIF8)
        if (bytesRead >= 4 && 
            signatureBytes[0] == 0x47 && signatureBytes[1] == 0x49 && 
            signatureBytes[2] == 0x46 && signatureBytes[3] == 0x38)
        {
            stream.Position = startPosition;
            return true;
        }
        
        // BMP: 42 4D (BM)
        if (bytesRead >= 2 && signatureBytes[0] == 0x42 && signatureBytes[1] == 0x4D)
        {
            stream.Position = startPosition;
            return true;
        }
        
        // TIFF (little endian): 49 49 2A 00
        if (bytesRead >= 4 && 
            signatureBytes[0] == 0x49 && signatureBytes[1] == 0x49 && 
            signatureBytes[2] == 0x2A && signatureBytes[3] == 0x00)
        {
            stream.Position = startPosition;
            return true;
        }
        
        // TIFF (big endian): 4D 4D 00 2A
        if (bytesRead >= 4 && 
            signatureBytes[0] == 0x4D && signatureBytes[1] == 0x4D && 
            signatureBytes[2] == 0x00 && signatureBytes[3] == 0x2A)
        {
            stream.Position = startPosition;
            return true;
        }
        
        stream.Position = startPosition;
        return false;
    }
    
    private long ParseImageLength(Stream stream)
    {
        var startPosition = stream.Position;
        
        // 读取前几个字节来确定图片格式
        var headerBytes = new byte[12];
        var bytesRead = stream.Read(headerBytes, 0, 12);
        
        if (bytesRead < 2)
        {
            return -1;
        }
        
        // JPEG: 从 FF D8 开始，查找 FF D9 (EOI - End of Image)
        if (headerBytes[0] == 0xFF && headerBytes[1] == 0xD8)
        {
            return FindJpegEnd(stream, startPosition);
        }
        
        // PNG: 解析 PNG 的块结构
        if (headerBytes[0] == 0x89 && headerBytes[1] == 0x50 && headerBytes[2] == 0x4E && headerBytes[3] == 0x47)
        {
            return FindPngEnd(stream, startPosition);
        }
        
        // GIF: 查找文件末尾
        if (headerBytes[0] == 0x47 && headerBytes[1] == 0x49 && headerBytes[2] == 0x46)
        {
            return FindGifEnd(stream, startPosition);
        }
        
        // BMP: 从文件头读取文件大小
        if (headerBytes[0] == 0x42 && headerBytes[1] == 0x4D)
        {
            // BMP 文件头的第 2-5 字节是文件大小（小端序）
            if (bytesRead >= 5)
            {
                var fileSize = BitConverter.ToInt32(headerBytes, 2);
                return Math.Min(fileSize, stream.Length);
            }
        }
        
        // TIFF: 解析 TIFF 结构
        if ((headerBytes[0] == 0x49 && headerBytes[1] == 0x49 && headerBytes[2] == 0x2A && headerBytes[3] == 0x00) ||  // Little endian
            (headerBytes[0] == 0x4D && headerBytes[1] == 0x4D && headerBytes[2] == 0x00 && headerBytes[3] == 0x2A))    // Big endian
        {
            return FindTiffEnd(stream, startPosition, headerBytes[0] == 0x49);
        }
        
        stream.Position = startPosition;
        return -1;
    }
    
    private long FindJpegEnd(Stream stream, long startPosition)
    {
        // JPEG 以 FF D9 结束，我们需要搜索这个模式
        const int bufferSize = 8192;
        var buffer = new byte[bufferSize];
        var prevByte = -1;
        
        stream.Position = startPosition;
        
        while (stream.Position < stream.Length)
        {
            var bytesRead = stream.Read(buffer, 0, bufferSize);
            if (bytesRead == 0)
                break;
                
            for (int i = 0; i < bytesRead; i++)
            {
                var currentByte = buffer[i];
                
                if (prevByte == 0xFF && currentByte == 0xD9)
                {
                    // 找到 JPEG 结束标记，返回当前位置
                    return stream.Position - bytesRead + i + 1;
                }
                
                prevByte = currentByte;
            }
        }
        
        // 如果没有找到结束标记，返回 -1
        return -1;
    }
    
    private long FindPngEnd(Stream stream, long startPosition)
    {
        // PNG 以 IEND 块结束
        stream.Position = startPosition + 8; // 跳过 PNG 签名
        
        while (stream.Position < stream.Length)
        {
            // 读取块长度 (4字节) + 块类型 (4字节)
            var chunkHeader = new byte[8];
            var bytesRead = stream.Read(chunkHeader, 0, 8);
            
            if (bytesRead < 8)
                break;
                
            // 解析长度 (大端序)
            var length = (chunkHeader[0] << 24) | (chunkHeader[1] << 16) | (chunkHeader[2] << 8) | chunkHeader[3];
            
            // 读取块类型
            var chunkType = System.Text.Encoding.ASCII.GetString(chunkHeader, 4, 4);
            
            // 检查是否是 IEND 块
            if (chunkType == "IEND")
            {
                // IEND 块后还有 4 字节的 CRC
                return stream.Position + 4;
            }
            
            // 跳过块数据和 CRC (4字节)
            stream.Position += length + 4;
        }
        
        return -1;
    }
    
    private long FindGifEnd(Stream stream, long startPosition)
    {
        // GIF 以 0x3B (分号) 结束
        var endMarkerPosition = FindByteInStream(stream, 0x3B, startPosition);
        if (endMarkerPosition != -1)
        {
            return endMarkerPosition + 1; // 包含结束字节
        }
        return -1;
    }
    
    private long FindTiffEnd(Stream stream, long startPosition, bool littleEndian)
    {
        // TIFF 格式比较复杂，这里简单处理 - 返回整个文件长度或根据IFD结构计算
        // TIFF 文件结构包含偏移量，需要解析整个结构
        // 简单实现：返回文件大小
        return stream.Length;
    }
    
    private long FindByteInStream(Stream stream, byte targetByte, long startPosition)
    {
        const int bufferSize = 8192;
        var buffer = new byte[bufferSize];
        
        stream.Position = startPosition;
        
        while (stream.Position < stream.Length)
        {
            var bytesRead = stream.Read(buffer, 0, bufferSize);
            if (bytesRead == 0)
                break;
                
            for (int i = 0; i < bytesRead; i++)
            {
                if (buffer[i] == targetByte)
                {
                    return stream.Position - bytesRead + i;
                }
            }
        }
        
        return -1;
    }
}