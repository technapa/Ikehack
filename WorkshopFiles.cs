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

    internal static void WriteFusion(string path, JsonElement plan)
    {
        if (plan.GetProperty("items").GetArrayLength() is < 1 or > 600 ||
            plan.GetProperty("parts").GetArrayLength() is < 1 or > 600)
            throw new InvalidDataException("Nombre de panneaux incorrect.");
        var parts = plan.GetProperty("parts").EnumerateArray().ToDictionary(p => p.GetProperty("id").GetString()!);
        var panels = new List<object>();
        int count = 0;
        foreach (var item in plan.GetProperty("items").EnumerateArray())
        {
            var part = parts[item.GetProperty("ref").GetString()!];
            var size = Vector(part.GetProperty("size"));
            var final = item.GetProperty("final");
            var pos = Vector(final.GetProperty("pos"));
            if (size.Any(v=>v<=0 || v>20000) || Vector(final.GetProperty("rot")).Any(v=>v!=0))
                throw new InvalidDataException("Dimensions ou rotation non prises en charge.");
            var holes = new List<object>();
            foreach (var hole in item.GetProperty("holes").EnumerateArray())
            {
                var n = Vector(hole.GetProperty("n"));
                var p = Vector(hole.GetProperty("p"));
                double r = hole.GetProperty("r").GetDouble(), depth = hole.GetProperty("depth").GetDouble();
                int axis = Array.FindIndex(n,v=>Math.Abs(v)==1);
                if (++count>20000 || axis<0 || n.Count(v=>v!=0)!=1 || r is <=0 or >100 || depth<=0 || depth>size[axis]
                    || Math.Abs(p[axis]-n[axis]*size[axis]/2)>0.001
                    || Enumerable.Range(0,3).Any(k=>k!=axis && Math.Abs(p[k])+r>=size[k]/2))
                    throw new InvalidDataException("Perçage hors panneau.");
                holes.Add(new { n,p,r,depth });
            }
            string name=part.GetProperty("label").GetString()+" "+part.GetProperty("name").GetString();
            panels.Add(new { name,size,pos,holes });
        }
        using var stream=typeof(WorkshopFiles).Assembly.GetManifestResourceStream("Ikehack.WorkshopFusion.py")!;
        using var reader=new StreamReader(stream);
        File.WriteAllText(path,reader.ReadToEnd().Replace("__IKEHACK_DATA__",CadExporter.PyStr(JsonSerializer.Serialize(panels))));
    }

    private static double[] Vector(JsonElement value)
    {
        if (value.GetArrayLength()!=3) throw new InvalidDataException("Vecteur incomplet.");
        var v=value.EnumerateArray().Select(x=>x.GetDouble()).ToArray();
        if (v.Any(x=>!double.IsFinite(x)||Math.Abs(x)>100000)) throw new InvalidDataException("Coordonnée hors limites.");
        return v;
    }

    private static void Drilling(ZipArchive zip, JsonElement bores, HashSet<string> ids)
    {
        if (bores.GetArrayLength()>20000) throw new InvalidDataException("Trop de perçages.");
        var csv=new StringBuilder("Repère;Face;Axes;U_mm;V_mm;Diamètre_mm;Profondeur_mm;Opération;Liaison\r\n");
        var faces=new Dictionary<string,string> { ["Gauche"]="Z/Y",["Droite"]="Z/Y",["Haut"]="X/Z",
            ["Bas"]="X/Z",["Avant"]="X/Y",["Arrière"]="X/Y" };
        foreach(var group in bores.EnumerateArray().GroupBy(b=>(Id:b.GetProperty("id").GetString()!,Face:b.GetProperty("face").GetString()!)))
        {
            var (id,face)=group.Key;
            if(!ids.Contains(id)||!faces.TryGetValue(face,out var axes)) throw new InvalidDataException("Face de perçage inconnue.");
            var first=group.First();
            double w=first.GetProperty("w").GetDouble(), h=first.GetProperty("h").GetDouble();
            if(w is <=0 or >20000 || h is <=0 or >20000) throw new InvalidDataException("Face hors limites.");
            var dxf=new StringBuilder("0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n");
            Rectangle(dxf,"REFERENCE",0,0,w,h);
            foreach(var b in group)
            {
                double x=b.GetProperty("x").GetDouble(), y=b.GetProperty("y").GetDouble();
                double r=b.GetProperty("dia").GetDouble()/2, depth=b.GetProperty("depth").GetDouble();
                string kind=b.GetProperty("kind").GetString()!, link=b.GetProperty("link").GetString()!;
                if(r is <=0 or >100 || depth is <=0 or >100 || x<r || y<r || x+r>w || y+r>h ||
                    kind.Length is 0 or >50 || !char.IsLetter(kind[0]) || kind.Any(ch=>!char.IsLetter(ch)&&ch!=' ') ||
                    link.Length>40 || (link.Length>0 && !char.IsAsciiLetter(link[0])) || link.Any(ch=>!char.IsAsciiLetterOrDigit(ch)&&ch!='-'))
                    throw new InvalidDataException("Opération non valide.");
                dxf.Append($"0\nCIRCLE\n8\nPROF_{F(depth)}\n10\n{F(x)}\n20\n{F(y)}\n30\n0\n40\n{F(r)}\n");
                csv.Append($"{id};{face};{axes};{F(x)};{F(y)};{F(2*r)};{F(depth)};{kind};{link}\r\n");
            }
            Entry(zip,$"Percages/{id}-{face}.dxf",dxf.Append("0\nENDSEC\n0\nEOF\n").ToString().Replace("\n","\r\n"));
        }
        Entry(zip,"Percages.csv",csv.ToString(),true);
    }


    internal static void WriteCutPack(string path, JsonElement sheets, JsonElement bores=default)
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
        if (bores.ValueKind==JsonValueKind.Array) Drilling(zip,bores,ids);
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
