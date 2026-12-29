using System.Globalization;
using System.Text;
using System.Text.Json;
using Ikehack;

// One request per process. Only AppKit supplies paths.
try
{
    var (input, output) = (args[0], args[1]);
    if (input == "--test-export")
    {
        CadExporter.RunSelfTest(output);
        return 0;
    }
    if (input == "--open")
    {
        File.WriteAllText(output, WorkshopFiles.ReadProject(args[2]).GetRawText());
        return 0;
    }
    using var doc = JsonDocument.Parse(File.ReadAllBytes(input));
    var m = doc.RootElement;
    var action = m.GetProperty("action").GetString();
    if (action == "work_save")
    {
        File.WriteAllText(output, m.GetProperty("project").GetRawText());
        WorkshopFiles.ReadProject(output);
        return 0;
    }
    if (action == "work_dxf")
    {
        WorkshopFiles.WriteCutPack(output, m.GetProperty("sheets"), m.GetProperty("bores"));
        return 0;
    }
    var source = m.GetProperty("plan");
    var plan = CadExporter.ParsePlanJson(source.GetRawText());
    var options = new ExportOptions
    {
        Scale = m.TryGetProperty("scaleFactor", out var scale) ? scale.GetDouble() : 1,
        IncludeHoles = !m.TryGetProperty("includeHoles", out var holes) || holes.GetBoolean(),
        IncludeHardware = m.TryGetProperty("includeHardware", out var hardware) && hardware.GetBoolean(),
        ZUpOrientation = !m.TryGetProperty("zUp", out var zup) || zup.GetBoolean(),
        OnlyPartRef = m.TryGetProperty("onlyPartId", out var part) ? part.GetString() : null
    };
    if (SecurityGuards.CheckPlanLimits(plan, options.Scale) is string error)
        throw new InvalidDataException(error);

    switch (action)
    {
        case "export_stl": CadExporter.WriteBinaryStl(output, plan, options); break;
        case "export_step": CadExporter.WriteStepAp214(output, plan, options); break;
        case "export_obj": CadExporter.WriteObjAndMtl(output, plan, options); break;
        case "export_fusion_py": CadExporter.WriteFusion360PythonScript(output, plan, options); break;
        case "export_pack_zip": CadExporter.WritePartsZipPackage(output, plan, options); break;
        case "export_bom_csv": WriteBom(output, plan); break;
        case "work_fusion": WorkshopFiles.WriteFusion(output, source); break;
        case "export_3mf":
            if (plan.Items.Count > 600 || plan.Parts.Any(p => p.Shape != "box" || p.Pieces.Count != 0))
                throw new InvalidDataException("Le 3MF de l’atelier accepte uniquement les panneaux.");
            WorkshopFiles.Write3mf(output, plan);
            break;
        default: throw new InvalidDataException("Commande inconnue.");
    }
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static void WriteBom(string path, PlanData plan)
{
    static string Cell(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
    static string Mm(double value) => value.ToString("F1", CultureInfo.GetCultureInfo("fr-FR"));
    using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
    writer.WriteLine("Type;Repere;ID;Nom;Forme;Materiau;Quantite;Largeur_mm;Hauteur_mm;Profondeur_mm;Diametre_mm");
    foreach (var p in plan.Parts)
        writer.WriteLine($"PANNEAU;{Cell(p.Label)};{Cell(p.Id)};{Cell(p.Name)};{Cell(p.Shape)};{Cell(p.Material)};{p.Qty};{Mm(p.Size[0])};{Mm(p.Size[1])};{Mm(p.Size[2])};0");
    foreach (var h in plan.Hardware)
        writer.WriteLine($"QUINCAILLERIE;{Cell(h.Id)};{Cell(h.Kind)};{Cell(h.Name + " (" + h.Spec + ")")};fitting;steel;{h.Qty};{Mm(h.Len)};0;0;{Mm(h.Dia)}");
}
