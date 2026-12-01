// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using System.Text.Json;

namespace DevSweep.Core.DataAccess.Json;

/// <summary>
/// Keeps one value as a JSON file. Reads never throw: a broken or unreadable file reads as null,
/// so a bad file costs a default value, not a crash. Writes go to a temporary file first.
/// </summary>
public abstract class JsonFileRepositoryBase<T>(string filePath, JsonSerializerOptions options) : IFileRepository<T> where T : class
{
    private readonly Lock _gate = new();

    protected string FilePath { get; } = filePath;

    public T? Read()
    {
        lock (_gate)
        {
            try
            {
                return File.Exists(FilePath) ? JsonSerializer.Deserialize<T>(File.ReadAllText(FilePath), options) : null;
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or NotSupportedException)
            {
                return null;
            }
        }
    }

    public void Write(T value)
    {
        lock (_gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(value, options));
            File.Move(tmp, FilePath, overwrite: true);
        }
    }
}
