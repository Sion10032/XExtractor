namespace XExtractor.Parser;

// EMBL: https://datatracker.ietf.org/doc/rfc8794/

public class MkvParser : IFileParser
{
    // EBML 头部标识
    private const ulong EbmlHeaderId = 0x1A45DFA3;
    // Segment 标识
    private const ulong SegmentId = 0x18538067;
    
    public long Parse(Stream stream)
    {
        var originalPosition = stream.Position;
        try
        {
            // 检查 EBML 头部
            if (!CheckEbmlHeader(stream))
            {
                return -1;
            }
            
            // 查找 Segment 元素
            var segmentInfo = FindSegment(stream);
            if (segmentInfo == null)
            {
                return -1;
            }
            
            // 计算 Segment 结束位置
            var segmentEndPosition = segmentInfo.StartPosition + segmentInfo.TotalSize;
            return segmentEndPosition;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
    
    private bool CheckEbmlHeader(Stream stream)
    {
        var startPosition = stream.Position;
        
        // 尝试读取 EBML 头部
        var element = ReadNextElement(stream);
        if (element == null || element.Id != EbmlHeaderId)
        {
            stream.Position = startPosition;
            return false;
        }
        
        // 验证 EBML 头部内容
        var headerData = ReadElementData(stream, (int)element.DataSize);
        if (headerData == null)
        {
            stream.Position = startPosition;
            return false;
        }
        
        stream.Position = startPosition;
        return true;
    }
    
    private ElementInfo? FindSegment(Stream stream)
    {
        var startPosition = stream.Position;
        
        // 跳过 EBML 头部（如果存在）
        var element = ReadNextElement(stream);
        if (element?.Id == EbmlHeaderId)
        {
            stream.Position = element.StartPosition + element.TotalSize;
        }
        else
        {
            // 回退到开始位置，因为可能直接从 Segment 开始
            stream.Position = startPosition;
        }
        
        // 查找 Segment 元素
        while (stream.Position < stream.Length)
        {
            var segmentElement = ReadNextElement(stream);
            if (segmentElement == null)
            {
                break;
            }
            
            if (segmentElement.Id == SegmentId)
            {
                return segmentElement;
            }
            
            // 跳过当前元素
            stream.Position = segmentElement.StartPosition + segmentElement.TotalSize;
        }
        
        stream.Position = startPosition;
        return null;
    }
    
    private ElementInfo? ReadNextElement(Stream stream)
    {
        var startPosition = stream.Position;
        
        // 读取 ID
        var id = ReadVint(stream);
        if (id == null)
        {
            return null;
        }
        
        // 读取大小
        var size = ReadVint(stream);
        if (size == null)
        {
            return null;
        }
        
        return new ElementInfo(id.Raw, (long)size.Data, startPosition, (long)size.Data + id.Width + size.Width);
    }
    
    private byte[] ReadElementData(Stream stream, long size)
    {
        if (size < 0 || stream.Position + size > stream.Length)
        {
            return null;
        }
        
        var buffer = new byte[size];
        var bytesRead = stream.Read(buffer, 0, (int)size);
        return bytesRead == size ? buffer : null;
    }
    
    private VInt? ReadVint(Stream stream)
    {
        if (stream.Position >= stream.Length)
        {
            return null;
        }
        
        var firstByte = stream.ReadByte();
        var firstByteValue = (byte)firstByte;
        
        // 计算前导零的数量以确定 VINT 的长度
        byte length = 1;
        var mask = 0x80;
        while ((firstByteValue & mask) == 0 && mask != 0)
        {
            mask >>= 1;
            length++;
            if (length > 8) // VINT 最大长度为 8 字节
            {
                return null;
            }
        }
        
        if (mask == 0) // 所有位都是 0，无效的 VINT
        {
            return null;
        }
        
        // 重置第一个字节的最高位以获取实际值
        var result = (ulong)(firstByteValue);
        
        // 读取剩余的字节
        for (var i = 1; i < length; i++)
        {
            if (stream.Position >= stream.Length)
            {
                return null;
            }
            
            var nextByte = stream.ReadByte();
            result = (result << 8) | (byte)nextByte;
        }

        var shiftSize = (sizeof(ulong) - length) * 8 + length;
        var data = (result << shiftSize) >> shiftSize;
        
        return new VInt(length, result, data);
    }
    
    private record ElementInfo(ulong Id, long DataSize, long StartPosition, long TotalSize);

    private record VInt(byte Width, ulong Raw, ulong Data);
}