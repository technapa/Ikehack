"""Inspect files emitted by the actual macOS app and test two rejection paths."""
import ast
import csv
import json
from pathlib import Path
import struct
import subprocess
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile

root, engine = Path(sys.argv[1]), sys.argv[2]
gui = root / "gui"
catalog = root / "catalog"
stl = (catalog / "kallax-2x2.stl").read_bytes()
assert len(stl) == 84 + 50 * struct.unpack_from("<I", stl, 80)[0] == 4284
assert "mtllib export_obj.mtl" in (gui / "export_obj.obj").read_text()
assert "newmtl mat_board" in (gui / "export_obj.mtl").read_text()
assert (gui / "export_step.step").read_text().count("MANIFOLD_SOLID_BREP(") == 7
assert "PANNEAU" in (gui / "export_bom_csv.csv").read_text()
ast.parse((gui / "export_fusion_py.py").read_text())
with ZipFile(gui / "export_pack_zip.zip") as pack:
    assert pack.testzip() is None and any(n.endswith(".step") for n in pack.namelist())
with ZipFile(gui / "export_3mf.3mf") as archive:
    model = ET.fromstring(archive.read("3D/3dmodel.model"))
    assert len(model.findall(".//{*}mesh")) == 34
with ZipFile(gui / "work_dxf.zip") as archive:
    rows = list(csv.reader(archive.read("Percages.csv").decode("utf-8-sig").splitlines(), delimiter=";"))
    circles = sum(archive.read(f).count(b"CIRCLE") for f in archive.namelist() if f.endswith(".dxf"))
    assert len(rows) - 1 == circles == 215
tree = ast.parse((gui / "work_fusion.py").read_text())
payload = next(node for node in tree.body if isinstance(node, ast.Assign)).value.args[0]
panels = json.loads(ast.literal_eval(payload))
assert len(panels) == 34 and sum(len(p["holes"]) for p in panels) == 215

def reject(message, opening=False):
    request = root / "invalid.json"
    target = root / "unexpected"
    request.write_text(json.dumps(message))
    args = ["--open", target, request] if opening else [request, target]
    result = subprocess.run([engine, *args], capture_output=True)
    assert result.returncode == 1 and not target.exists(), result
    return result.stderr.decode()

assert "Version" in reject({"version": 2}, opening=True)
assert "chelle" in reject({"action": "export_stl", "scaleFactor": 2,
                           "plan": {"parts": [], "items": [], "hardware": []}})
print("Exports relus, 34 pièces, 215 perçages et deux refus contrôlés.")
