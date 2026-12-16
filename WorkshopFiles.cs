using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace Ikehack;

internal static class WorkshopFiles
{
    internal const int ProjectLimit = 1024 * 1024;

    internal static JsonElement ReadProject(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > ProjectLimit) throw new InvalidDataException("Projet trop volumineux.");
        using var doc = JsonDocument.Parse(file, new JsonDocumentOptions { MaxDepth = 12 });
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out var v)
            || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out int version) || version != 1)
            throw new InvalidDataException("Version de projet inconnue.");
        return root.Clone();
    }

    private static void Entry(ZipArchive zip, string name, string content, bool bom = false)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(bom));
        writer.Write(content);
    }

    private static string F(double n) => n.ToString("0.####", CultureInfo.InvariantCulture);

    // Plan origin is top left. DXF uses a bottom-left origin.
    private static void Rectangle(StringBuilder dxf, string layer, double x, double y, double w, double h)
    {
        var xs = new[] { x, x+w, x+w, x, x };
        var ys = new[] { y, y, y+h, y+h, y };
        for (int i = 0; i < 4; i++)
            dxf.Append($"0\nLINE\n8\n{layer}\n10\n{F(xs[i])}\n20\n{F(ys[i])}\n30\n0\n11\n{F(xs[i+1])}\n21\n{F(ys[i+1])}\n31\n0\n");
    }

    internal static void WriteCutPack(string path, JsonElement sheets)
    {
        if (sheets.GetArrayLength() is < 1 or > 600) throw new InvalidDataException("Nombre de plans incorrect.");
        string[] finishes = { "Mélaminé blanc", "Chêne", "Contreplaqué", "MDF", "HDF" };
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        var csv = new StringBuilder("Plan;Repère;Pièce;Matériau;Épaisseur_mm;Longueur_mm;Largeur_mm;X_mm;Y_depuis_haut_mm;Dimension_X_mm;Dimension_Y_mm\r\n");
        int sheet = 0, count = 0;
        var ids = new HashSet<string>();
        foreach (var s in sheets.EnumerateArray())
        {
            sheet++;
            int length = s.GetProperty("l").GetInt32(), width = s.GetProperty("w").GetInt32();
            if (length is < 10 or > 6500 || width is < 10 or > 4500) throw new InvalidDataException("Format incorrect.");
            var dxf = new StringBuilder("0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n");
            Rectangle(dxf, "PANNEAU", 0, 0, length, width);
            var positions = new List<(double X,double Y,double L,double W)>();
            foreach (var c in s.GetProperty("placed").EnumerateArray())
            {
                string id = c.GetProperty("label").GetString() ?? "";
                string name = c.GetProperty("name").GetString() ?? "";
                if (++count > 600 || !ids.Add(id) || id.Length is < 1 or > 30 || !char.IsAsciiLetter(id[0])
                    || id.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch != '-') ||
                    name.Length is < 1 or > 80 || !char.IsLetter(name[0]) || name.Any(ch => !char.IsLetterOrDigit(ch) && ch is not (' ' or '.')))
                    throw new InvalidDataException("Repère ou désignation incorrecte.");
                double x = c.GetProperty("x").GetDouble(), y = c.GetProperty("y").GetDouble();
                int l = c.GetProperty("l").GetInt32(), w = c.GetProperty("w").GetInt32();
                int t = c.GetProperty("t").GetInt32(), m = c.GetProperty("m").GetInt32();
                if (m < 0 || m >= finishes.Length || t is < 1 or > 100 || l < 1 || w < 1 ||
                    x < 0 || y < 0 || x+l > length+0.0001 || y+w > width+0.0001 ||
                    positions.Any(a => a.X < x+l-0.0001 && x < a.X+a.L-0.0001 && a.Y < y+w-0.0001 && y < a.Y+a.W-0.0001))
                    throw new InvalidDataException("Découpe incohérente ou en chevauchement.");
                positions.Add((x,y,l,w));
                Rectangle(dxf, "PIECE_"+id, x, width-y-w, l, w);
                csv.Append($"{sheet};{id};{name};{finishes[m]};{t};{Math.Max(l,w)};{Math.Min(l,w)};{F(x)};{F(y)};{l};{w}\r\n");
            }
            if (positions.Count == 0) throw new InvalidDataException("Plan vide.");
            Entry(zip, $"Panneau-{sheet:D3}.dxf", dxf.Append("0\nENDSEC\n0\nEOF\n").ToString().Replace("\n","\r\n"));
        }
        Entry(zip, "Debit.csv", csv.ToString(), true);
    }

    internal static void Write3mf(string path, PlanData plan)
    {
        XNamespace ns = "http://schemas.microsoft.com/3dmanufacturing/core/2015/02";
        var resources = new XElement(ns+"resources");
        var build = new XElement(ns+"build");
        var triangles = CadExporter.BuildTriangles(plan, new ExportOptions { IncludeHoles=false, ZUpOrientation=true });
        int id = 0;
        foreach (var group in triangles.GroupBy(t=>t.GroupName))
        {
            var vertices = new XElement(ns+"vertices");
            var faces = new XElement(ns+"triangles");
            var indices = new Dictionary<Vec3,int>();
            int Index(Vec3 v)
            {
                if (indices.TryGetValue(v, out int index)) return index;
                indices[v] = indices.Count;
                vertices.Add(new XElement(ns+"vertex",new XAttribute("x",F(v.X)),new XAttribute("y",F(v.Y)),new XAttribute("z",F(v.Z))));
                return indices[v];
            }
            foreach (var tri in group)
                faces.Add(new XElement(ns+"triangle",new XAttribute("v1",Index(tri.A)),new XAttribute("v2",Index(tri.B)),new XAttribute("v3",Index(tri.C))));
            resources.Add(new XElement(ns+"object",new XAttribute("id",++id),new XAttribute("type","model"),
                new XAttribute("name",group.Key),new XElement(ns+"mesh",vertices,faces)));
            build.Add(new XElement(ns+"item",new XAttribute("objectid",id)));
        }
        if (id == 0) throw new InvalidDataException("Assemblage vide.");
        using var zip = ZipFile.Open(path,ZipArchiveMode.Create);
        Entry(zip,"[Content_Types].xml","""<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="model" ContentType="application/vnd.ms-package.3dmanufacturing-3dmodel+xml"/></Types>""");
        Entry(zip,"_rels/.rels","""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Target="/3D/3dmodel.model" Id="rel0" Type="http://schemas.microsoft.com/3dmanufacturing/2013/01/3dmodel"/></Relationships>""");
        Entry(zip,"3D/3dmodel.model",new XElement(ns+"model",new XAttribute("unit","millimeter"),resources,build).ToString());
    }
}
