namespace MetadataEditor;

/// <summary>Datele din sistemul de fișiere (NTFS) – valabile pentru orice fișier.</summary>
public sealed record FileTimes(DateTime Created, DateTime Modified, DateTime Accessed)
{
    public static FileTimes Read(string path) => new(
        File.GetCreationTime(path),
        File.GetLastWriteTime(path),
        File.GetLastAccessTime(path));

    /// <summary>Scrie datele. Atributul ReadOnly este eliminat temporar și restaurat apoi.</summary>
    public void Write(string path)
    {
        WithWritable(path, () =>
        {
            File.SetCreationTime(path, Created);
            File.SetLastAccessTime(path, Accessed);
            File.SetLastWriteTime(path, Modified);
        });
    }

    public static void WithWritable(string path, Action action)
    {
        var attrs = File.GetAttributes(path);
        bool readOnly = attrs.HasFlag(FileAttributes.ReadOnly);
        if (readOnly) File.SetAttributes(path, attrs & ~FileAttributes.ReadOnly);
        try { action(); }
        finally { if (readOnly) File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly); }
    }
}
