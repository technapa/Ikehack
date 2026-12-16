using System.IO.Compression;
using System.Text.Json;
using Xunit;

namespace Ikehack.Tests;

public class DrillingTests
{
    private static JsonElement Plan(int depth) => JsonSerializer.SerializeToElement(new
    {
        parts = new[] { new { id="A", label="A", name="L'étagère\\x\n# détail", size=new[]{600,400,18} } },
        items = new[] { new { @ref="A", final=new {pos=new[]{0,0,0},rot=new[]{0,0,0}},
            holes=new[]{new {p=new[]{0,0,-9},n=new[]{0,0,-1},r=4,depth}} } }
    });

    [Fact]
    public void Fusion_sketch_and_cut_are_dimensioned_and_data_remains_inert()
    {
        string file=Path.Combine(TestHelpers.NewTempDir(),"Atelier.py");
        WorkshopFiles.WriteFusion(file,Plan(12));
        string code=File.ReadAllText(file);
        Assert.Contains("dim.parameter.expression = formula",code);
        Assert.Contains("diameter.parameter.expression",code);
        Assert.Contains("CutFeatureOperation",code);
        Assert.DoesNotContain("__IKEHACK_DATA__",code);
        var result=TestHelpers.RunPython("""
            import ast,sys,json
            node=ast.parse(open(sys.argv[1],encoding="utf-8").read())
            assignment=next(a for a in node.body if isinstance(a,ast.Assign))
            data=json.loads(ast.literal_eval(assignment.value.args[0]))
            assert data[0]['holes'][0]['depth']==12
            assert data[0]['name'].endswith('\n# détail')
            """,file);
        if(result is { } r)Assert.True(r.Exit==0,r.Output);
    }

    [Fact]
    public void Fusion_rejects_bores_deeper_than_the_panel()
    {
        string file=Path.Combine(TestHelpers.NewTempDir(),"Atelier.py");
        Assert.Throws<InvalidDataException>(()=>WorkshopFiles.WriteFusion(file,Plan(19)));
    }

    [Fact]
    public void Drill_files_retain_back_face_coordinates_and_depth()
    {
        var sheets=JsonSerializer.SerializeToElement(new[]{new{l=1200,w=600,
            placed=new[]{new{label="C1-01",name="Façade",x=5,y=5,l=600,w=400,t=18,m=0}}}});
        var holes=JsonSerializer.SerializeToElement(new[]{new{id="C1-01",face="Arrière",w=400,h=600,
            x=22,y=100,dia=35,depth=12,kind="Boîtier",link="C1-01-H1"}});
        string path=Path.Combine(TestHelpers.NewTempDir(),"test.zip");
        WorkshopFiles.WriteCutPack(path,sheets,holes);
        using var zip=ZipFile.OpenRead(path);
        using var csv=new StreamReader(zip.GetEntry("Percages.csv")!.Open());
        using var dxf=new StreamReader(zip.GetEntry("Percages/C1-01-Arrière.dxf")!.Open());
        Assert.Contains("Arrière;X/Y;22;100;35;12;Boîtier",csv.ReadToEnd());
        Assert.Contains("CIRCLE\n8\nPROF_12\n10\n22\n20\n100\n30\n0\n40\n17.5",dxf.ReadToEnd().ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Catalogue_panel_parameters_drive_dimensions_and_depth()
    {
        string path=Path.Combine(TestHelpers.NewTempDir(),"catalogue.py");
        CadExporter.WriteFusion360PythonScript(path,TestHelpers.SamplePlan(),TestHelpers.Options());
        string code=File.ReadAllText(path);
        Assert.Contains("dim.parameter.expression = param",code);
        Assert.Contains("createByString(param + '_D')",code);
        Assert.Contains("'Part_A')",code);
    }
}
