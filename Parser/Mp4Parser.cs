using System;
using System.IO;

namespace XExtractor.Parser;

public class Mp4Parser : IFileParser
{
    public long Parse(Stream stream)
    {
        var originalPosition = stream.Position;
        try
        {
            // 检查 MP4 签名
            var lastBox = ReadNextBox(stream);
            if (lastBox is not { Type: "ftyp" })
            {
                return -1;
            }

            while (true)
            {
                var box = ReadNextBox(stream);
                if (box is null)
                {
                    break;
                }
                lastBox = box;
            }
            
            return lastBox.StartPosition + lastBox.Size;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
    
    private BoxInfo? ReadNextBox(Stream stream)
    {
        var startPosition = stream.Position;
        
        if (stream.Position + 8 > stream.Length)
        {
            return null;
        }
        
        // 读取 box 大小
        var sizeBytes = new byte[4];
        var bytesRead = stream.Read(sizeBytes, 0, 4);
        if (bytesRead != 4) return null;
        
        uint size = sizeBytes[0];
        for (var i = 1; i < 4; ++i)
        {
            size <<= 8;
            size += sizeBytes[i];
        }

        if (size < 8)
        {
            return null;
        }
        
        // 读取 box 类型
        var typeBytes = new byte[4];
        bytesRead = stream.Read(typeBytes, 0, 4);
        if (bytesRead != 4) return null;
        
        var type = System.Text.Encoding.ASCII.GetString(typeBytes);
        if (!Mp4BoxTypes.Contains(type))
        {
            return null;
        }

        stream.Seek(size - 8, SeekOrigin.Current);
        return new BoxInfo(size, type, startPosition);
    }

    private static IReadOnlyList<string> Mp4BoxTypes =
    [
        "avc1",
        "co64",
        "ctts",
        "data",
        "dinf",
        "edts",
        "elst",
        "emsg",
        "free",
        "ftyp",
        "hdlr",
        "hev1",
        "ilst",
        "mdat",
        "mdhd",
        "mdia",
        "mehd",
        "meta",
        "mfhd",
        "minf",
        "moof",
        "moov",
        "mp4a",
        "mvex",
        "mvhd",
        "skip",
        "smhd",
        "stbl",
        "stco",
        "stsc",
        "stsd",
        "stss",
        "stsz",
        "stts",
        "tfdt",
        "tfhd",
        "tkhd",
        "traf",
        "trak",
        "trex",
        "trun",
        "tx3g",
        "udta",
        "vmhd",
        "vp09",
        "vpcc",
    ];
    
    private record BoxInfo(uint Size, string Type, long StartPosition);
}