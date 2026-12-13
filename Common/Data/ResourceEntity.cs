namespace HyacineCore.Server.Data;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class ResourceEntity : Attribute
{
    [Obsolete("No effect")]
    public ResourceEntity(string fileName, bool isCritical = false, bool isMultifile = false)
    {
        if (isMultifile)
            FileName = new List<string>(fileName.Split(','));
        else
            FileName = [fileName];
        IsCritical = isCritical;
    }


    public ResourceEntity(string fileName, bool isMultifile = false)
    {
        if (isMultifile)
            FileName = new List<string>(fileName.Split(','));
        else
            FileName = [fileName];
    }

    public ResourceEntity(string fileName)
    {
        FileName = [fileName];
    }

    public List<string> FileName { get; private set; }

    /// <summary>
    ///     Comma separated file names that may legitimately be absent from a client dump
    ///     (tables the game version dropped from ExcelOutput). Missing optional files are skipped
    ///     without marking the resource cache incomplete.
    /// </summary>
    public string? OptionalFileNames { get; set; }

    [Obsolete("No effect")] public bool IsCritical { get; private set; } // deprecated

    public bool IsOptional(string fileName)
    {
        return OptionalFileNames != null &&
               OptionalFileNames.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .Contains(fileName);
    }
}