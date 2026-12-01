namespace DevSweep.Core.DataAccess;

/// <summary>One value kept in one file, read whole and written whole.</summary>
public interface IFileRepository<T> where T : class
{
    /// <summary>The stored value, or null when the file is missing or cannot be read.</summary>
    T? Read();

    /// <summary>Writes the value; the old file is replaced only once the new one is complete.</summary>
    void Write(T value);
}
