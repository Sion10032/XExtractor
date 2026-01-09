using System.IO;

namespace XExtractor.Parser;

public interface IFileParser
{
    long Parse(Stream stream);
}