// free signals: https://194-242-56-10.sslip.io/m/gh
using System.Globalization;
using System.Xml.Linq;
using DevSweep.Core.Utilities.Commands;

namespace DevSweep.Core.Utilities.Formats;

/// <summary>
/// Reads the values of a property list (Info.plist) into a flat dictionary: nested dictionaries use
/// dotted keys ("ApplicationProperties.CFBundleShortVersionString"). Binary plists are converted with
/// plutil first, which exists on every Mac.
/// </summary>
public static class Plist
{
    public static Dictionary<string, string> Read(string path, ICommandRunner? runner)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            if (!File.Exists(path)) return values;
            var bytes = File.ReadAllBytes(path);
            string xml;
            if (bytes.Length > 6 && System.Text.Encoding.ASCII.GetString(bytes, 0, 6) == "bplist")
            {
                if (runner is null) return values;
                var r = runner.Run("/usr/bin/plutil", ["-convert", "xml1", "-o", "-", path], TimeSpan.FromSeconds(10));
                if (!r.Ok) return values;
                xml = r.Output;
            }
            else xml = System.Text.Encoding.UTF8.GetString(bytes);
            return Parse(xml);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return values;
        }
    }

    public static Dictionary<string, string> Parse(string xml)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        // Plists carry a DOCTYPE pointing at apple.com; it is skipped, never fetched.
        var settings = new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Ignore, XmlResolver = null };
        using var reader = System.Xml.XmlReader.Create(new StringReader(xml), settings);
        var doc = XDocument.Load(reader);
        var root = doc.Root?.Element("dict");
        if (root is not null) Walk(root, "", values);
        return values;
    }

    private static void Walk(XElement dict, string prefix, Dictionary<string, string> values)
    {
        string? key = null;
        foreach (var e in dict.Elements())
        {
            if (e.Name.LocalName == "key") { key = e.Value; continue; }
            if (key is null) continue;
            var full = prefix + key;
            switch (e.Name.LocalName)
            {
                case "dict": Walk(e, full + ".", values); break;
                case "true": values[full] = "true"; break;
                case "false": values[full] = "false"; break;
                case "array": break;
                default: values[full] = e.Value; break;
            }
            key = null;
        }
    }

    public static DateTimeOffset? Date(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var s) && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d) ? d : null;
}
