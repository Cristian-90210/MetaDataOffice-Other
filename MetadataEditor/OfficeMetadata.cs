using System.IO.Packaging;
using System.Xml.Linq;

namespace MetadataEditor;

/// <summary>
/// Proprietățile stocate ÎN interiorul documentelor Office (Open XML: .docx, .xlsx, .pptx ...):
/// docProps/core.xml  -> autor, modificat de, titlu, revizie, date create/modificate
/// docProps/app.xml   -> companie, timp total de editare (TotalTime, în minute)
/// </summary>
public sealed class OfficeMetadata
{
    public string? Author { get; set; }
    public string? LastModifiedBy { get; set; }
    public string? Title { get; set; }
    public string? Company { get; set; }
    public string? Revision { get; set; }
    /// <summary>Ora locală.</summary>
    public DateTime? Created { get; set; }
    /// <summary>Ora locală.</summary>
    public DateTime? Modified { get; set; }
    /// <summary>Timpul total de editare, în minute (Word: Fișier → Informații → Timp total de editare).</summary>
    public int? TotalMinutes { get; set; }

    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".docx", ".docm", ".dotx", ".dotm",
        ".xlsx", ".xlsm", ".xltx", ".xltm",
        ".pptx", ".pptm", ".potx", ".potm", ".ppsx",
    };

    private const string ExtPropsRelType =
        "http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties";
    private const string ExtPropsContentType =
        "application/vnd.openxmlformats-officedocument.extended-properties+xml";
    private static readonly XNamespace Ep =
        "http://schemas.openxmlformats.org/officeDocument/2006/extended-properties";
    private static readonly XNamespace Vt =
        "http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes";

    public static bool IsSupported(string path) => Extensions.Contains(Path.GetExtension(path));

    public static OfficeMetadata Read(string path)
    {
        using var pkg = Package.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var p = pkg.PackageProperties;
        var m = new OfficeMetadata
        {
            Author = p.Creator,
            LastModifiedBy = p.LastModifiedBy,
            Title = p.Title,
            Revision = p.Revision,
            Created = ToLocal(p.Created),
            Modified = ToLocal(p.Modified),
        };

        var part = GetAppPart(pkg);
        if (part != null)
        {
            var root = Load(part).Root;
            m.Company = root?.Element(Ep + "Company")?.Value;
            if (int.TryParse(root?.Element(Ep + "TotalTime")?.Value, out var minutes))
                m.TotalMinutes = minutes;
        }
        return m;
    }

    public void Write(string path)
    {
        using var pkg = Package.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var p = pkg.PackageProperties;
        p.Creator = NullIfEmpty(Author);
        p.LastModifiedBy = NullIfEmpty(LastModifiedBy);
        p.Title = NullIfEmpty(Title);
        p.Revision = NullIfEmpty(Revision);
        p.Created = ToUtc(Created);
        p.Modified = ToUtc(Modified);

        var part = GetAppPart(pkg);
        XDocument doc;
        if (part == null)
        {
            var uri = new Uri("/docProps/app.xml", UriKind.Relative);
            part = pkg.PartExists(uri) ? pkg.GetPart(uri) : pkg.CreatePart(uri, ExtPropsContentType, CompressionOption.Normal);
            pkg.CreateRelationship(uri, TargetMode.Internal, ExtPropsRelType);
            doc = new XDocument(new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(Ep + "Properties", new XAttribute(XNamespace.Xmlns + "vt", Vt)));
        }
        else
        {
            doc = Load(part);
        }

        var root = doc.Root!;
        SetElement(root, "TotalTime", TotalMinutes?.ToString());
        SetElement(root, "Company", NullIfEmpty(Company));

        using var s = part.GetStream(FileMode.Create, FileAccess.Write);
        doc.Save(s);
    }

    private static PackagePart? GetAppPart(Package pkg)
    {
        var rel = pkg.GetRelationshipsByType(ExtPropsRelType).FirstOrDefault();
        if (rel == null) return null;
        var uri = PackUriHelper.ResolvePartUri(new Uri("/", UriKind.Relative), rel.TargetUri);
        return pkg.PartExists(uri) ? pkg.GetPart(uri) : null;
    }

    private static XDocument Load(PackagePart part)
    {
        using var s = part.GetStream(FileMode.Open, FileAccess.Read);
        return XDocument.Load(s);
    }

    private static void SetElement(XElement root, string name, string? value)
    {
        var el = root.Element(Ep + name);
        if (value == null) { el?.Remove(); return; }
        if (el == null) root.Add(new XElement(Ep + name, value));
        else el.Value = value;
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static DateTime? ToLocal(DateTime? d) => d switch
    {
        null => null,
        { Kind: DateTimeKind.Local } v => v,
        var v => DateTime.SpecifyKind(v.Value, DateTimeKind.Utc).ToLocalTime(),
    };

    private static DateTime? ToUtc(DateTime? d) => d?.ToUniversalTime();
}
