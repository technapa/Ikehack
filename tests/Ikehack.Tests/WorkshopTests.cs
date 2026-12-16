using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace Ikehack.Tests;

public class WorkshopTests
{
    [Fact]
    public void Read_versioned_project_and_reject_unknown_versions()
    {
        var path = Path.Combine(TestHelpers.NewTempDir(), "projet.ikehack");
        File.WriteAllText(path, """{"version":1,"name":"Étagère"}""");
        Assert.Equal("Étagère",WorkshopFiles.ReadProject(path).GetProperty("name").GetString());
        File.WriteAllText(path, """{"version":2}""");
        Assert.Throws<InvalidDataException>(()=>WorkshopFiles.ReadProject(path));
        File.WriteAllText(path,new string(' ',WorkshopFiles.ProjectLimit+1));
        Assert.Throws<InvalidDataException>(()=>WorkshopFiles.ReadProject(path));
    }

    private const string Panel = """{"label":"C1-01","name":"Côté gauche","x":5,"y":10,"l":500,"w":300,"t":18,"m":0}""";
    private static JsonElement Sheets(string panels) =>
        JsonSerializer.Deserialize<JsonElement>("""[{"l":1000,"w":600,"placed":["""+panels+"]}]");

    [Fact]
    public void Cut_pack_matches_csv_and_flips_the_dxf_y_axis()
    {
        var path=Path.Combine(TestHelpers.NewTempDir(),"plans.zip");
        WorkshopFiles.WriteCutPack(path,Sheets(Panel));
        using var zip=ZipFile.OpenRead(path);
        using var csv=new StreamReader(zip.GetEntry("Debit.csv")!.Open());
        using var dxf=new StreamReader(zip.GetEntry("Panneau-001.dxf")!.Open());
        Assert.Contains("C1-01;Côté gauche;Mélaminé blanc;18;500;300;5;10;500;300",csv.ReadToEnd());
        Assert.Contains("PIECE_C1-01\n10\n5\n20\n290",dxf.ReadToEnd().ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Cut_pack_rejects_overlaps_and_invalid_coordinates()
    {
        foreach(string panels in new[]{Panel+","+Panel.Replace("01","02"),Panel.Replace("\"x\":5","\"x\":501")})
            Assert.Throws<InvalidDataException>(()=>WorkshopFiles.WriteCutPack(Path.Combine(TestHelpers.NewTempDir(),"plans.zip"),Sheets(panels)));
    }

    [Fact]
    public void Three_mf_preserves_millimetres_and_independent_closed_panels()
    {
        var path=Path.Combine(TestHelpers.NewTempDir(),"meuble.3mf");
        WorkshopFiles.Write3mf(path, TestHelpers.SamplePlan());
        using var zip=ZipFile.OpenRead(path);
        using var stream=zip.GetEntry("3D/3dmodel.model")!.Open();
        var model=XElement.Load(stream);
        XNamespace ns=model.Name.Namespace;
        Assert.Equal("millimeter",(string?)model.Attribute("unit"));
        Assert.Equal(3,model.Descendants(ns+"item").Count());
        foreach(var mesh in model.Descendants(ns+"mesh"))
        {
            Assert.Equal(8,mesh.Descendants(ns+"vertex").Count());
            var triangles=mesh.Descendants(ns+"triangle").ToList();
            Assert.Equal(12,triangles.Count);
            var edges=triangles.SelectMany(t=>Enumerable.Range(0,3).Select(i=>(
                (int)t.Attribute("v"+(i+1))!, (int)t.Attribute("v"+((i+1)%3+1))!))).ToList();
            foreach(var (a,b) in edges) Assert.Contains((b,a),edges);
        }
    }

    [Fact]
    public void Empty_step_does_not_invent_a_panel()
    {
        var path=Path.Combine(TestHelpers.NewTempDir(),"vide.step");
        Assert.Throws<InvalidDataException>(()=>CadExporter.WriteStepAp214(path,new PlanData(),TestHelpers.Options()));
        Assert.False(File.Exists(path));
    }
}
