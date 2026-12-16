using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Ikehack
{
    public struct Vec3
    {
        public double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, double s) => new Vec3(a.X * s, a.Y * s, a.Z * s);
        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        public Vec3 Normalized()
        {
            double len = Length;
            return len > 1e-12 ? new Vec3(X / len, Y / len, Z / len) : new Vec3(0, 0, 1);
        }
        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(
            a.Y * b.Z - a.Z * b.Y,
            a.Z * b.X - a.X * b.Z,
            a.X * b.Y - a.Y * b.X);
        public static double Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    }

    public struct Tri3
    {
        public Vec3 A, B, C, Normal;
        public string GroupName;
        public string Material;
        public Tri3(Vec3 a, Vec3 b, Vec3 c, string groupName = "Body", string material = "board")
        {
            A = a; B = b; C = c;
            Normal = Vec3.Cross(b - a, c - a).Normalized();
            GroupName = groupName;
            Material = material;
        }
    }

    public class PlanData
    {
        public string Slug { get; set; } = "ikea-model";
        public string Name { get; set; } = "IKEA";
        public string Variant { get; set; } = "Furniture";
        public string Category { get; set; } = "Furniture";
        public double WidthCm { get; set; } = 77;
        public double HeightCm { get; set; } = 77;
        public double DepthCm { get; set; } = 39;
        public List<PartDef> Parts { get; set; } = new();
        public List<HwDef> Hardware { get; set; } = new();
        public List<PlacedItem> Items { get; set; } = new();
        public HashSet<int> WallSteps { get; set; } = new();
    }

    public class PartDef
    {
        public string Id { get; set; } = "";
        public string Label { get; set; } = "A";
        public string Name { get; set; } = "Panel";
        public double[] Size { get; set; } = new double[] { 100, 100, 18 };
        public string Shape { get; set; } = "box";
        public string Material { get; set; } = "board";
        public int Qty { get; set; } = 1;
        public bool Extra { get; set; } = false;
        public List<SubPiece> Pieces { get; set; } = new();
    }

    public class SubPiece
    {
        public double[] Size { get; set; } = new double[] { 50, 50, 18 };
        public double[] Pos { get; set; } = new double[] { 0, 0, 0 };
        public double[] Rot { get; set; } = new double[] { 0, 0, 0 };
        public string Shape { get; set; } = "box";
    }

    public class HwDef
    {
        public string Id { get; set; } = "";
        public string Kind { get; set; } = "dowel";
        public string Name { get; set; } = "Wooden dowel";
        public string Spec { get; set; } = "8 x 30 mm";
        public double Len { get; set; } = 30;
        public double Dia { get; set; } = 8;
        public int Qty { get; set; } = 1;
    }

    public class HoleDef
    {
        public double[] P { get; set; } = new double[] { 0, 0, 0 };
        public double[] N { get; set; } = new double[] { 0, 1, 0 };
        public double R { get; set; } = 4;
    }

    public class PlacedItem
    {
        public string Key { get; set; } = "";
        public string Kind { get; set; } = "part"; // "part" or "hw"
        public string Ref { get; set; } = "";
        public string Parent { get; set; } = "";
        public double[] Pos { get; set; } = new double[] { 0, 0, 0 };
        public double[] Rot { get; set; } = new double[] { 0, 0, 0 };
        public double[] Dir { get; set; } = new double[] { 0, 1, 0 };
        public int Step { get; set; } = 0;
        public List<HoleDef> Holes { get; set; } = new();
    }

    public class ExportOptions
    {
        public double Scale { get; set; } = 1.0; // 1.0 = 1:1 mm, 0.1 = 1:10 miniature
        public bool IncludeHoles { get; set; } = true;
        public bool IncludeHardware { get; set; } = false;
        public bool ZUpOrientation { get; set; } = true;
        public string? OnlyPartRef { get; set; } = null;
        public int MaxStep { get; set; } = int.MaxValue;
    }

    public static class CadExporter
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // Parse Bygga Plan JSON into strongly-typed PlanData
        public static PlanData ParsePlanJson(string json)
        {
            var plan = new PlanData();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("spec", out var spec))
            {
                if (spec.TryGetProperty("slug", out var slugEl) && slugEl.ValueKind == JsonValueKind.String)
                    plan.Slug = slugEl.GetString() ?? "ikea-model";
                if (spec.TryGetProperty("name", out var nameEl) && nameEl.ValueKind == JsonValueKind.String)
                    plan.Name = nameEl.GetString() ?? "IKEA";
                if (spec.TryGetProperty("variant", out var varEl) && varEl.ValueKind == JsonValueKind.String)
                    plan.Variant = varEl.GetString() ?? "";
                if (spec.TryGetProperty("category", out var catEl) && catEl.ValueKind == JsonValueKind.String)
                    plan.Category = catEl.GetString() ?? "";
                if (spec.TryGetProperty("size", out var sizeEl) && sizeEl.ValueKind == JsonValueKind.Object)
                {
                    if (sizeEl.TryGetProperty("w", out var wEl) && wEl.TryGetDouble(out double w)) plan.WidthCm = w;
                    if (sizeEl.TryGetProperty("h", out var hEl) && hEl.TryGetDouble(out double h)) plan.HeightCm = h;
                    if (sizeEl.TryGetProperty("d", out var dEl) && dEl.TryGetDouble(out double d)) plan.DepthCm = d;
                }
            }

            if (root.TryGetProperty("parts", out var partsEl) && partsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var p in partsEl.EnumerateArray())
                {
                    var pd = new PartDef
                    {
                        Id = p.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "",
                        Label = p.TryGetProperty("label", out var lblEl) ? lblEl.GetString() ?? "" : "",
                        Name = p.TryGetProperty("name", out var nmEl) ? nmEl.GetString() ?? "Part" : "Part",
                        Shape = p.TryGetProperty("shape", out var shEl) && shEl.ValueKind == JsonValueKind.String ? shEl.GetString() ?? "box" : "box",
                        Material = p.TryGetProperty("material", out var matEl) && matEl.ValueKind == JsonValueKind.String ? matEl.GetString() ?? "board" : "board",
                        Qty = p.TryGetProperty("qty", out var qEl) && qEl.TryGetInt32(out int q) ? q : 1,
                        Extra = p.TryGetProperty("extra", out var exEl) && exEl.ValueKind == JsonValueKind.True
                    };
                    if (p.TryGetProperty("size", out var szEl) && szEl.ValueKind == JsonValueKind.Array)
                    {
                        var arr = szEl.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 10.0).ToArray();
                        if (arr.Length >= 3) pd.Size = arr;
                    }
                    if (p.TryGetProperty("pieces", out var pcsEl) && pcsEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var pc in pcsEl.EnumerateArray())
                        {
                            var sp = new SubPiece
                            {
                                Shape = pc.TryGetProperty("shape", out var psh) && psh.ValueKind == JsonValueKind.String ? psh.GetString() ?? "box" : "box"
                            };
                            if (pc.TryGetProperty("size", out var psz) && psz.ValueKind == JsonValueKind.Array)
                            {
                                var a = psz.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 10.0).ToArray();
                                if (a.Length >= 3) sp.Size = a;
                            }
                            if (pc.TryGetProperty("pos", out var ppos) && ppos.ValueKind == JsonValueKind.Array)
                            {
                                var a = ppos.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 0.0).ToArray();
                                if (a.Length >= 3) sp.Pos = a;
                            }
                            if (pc.TryGetProperty("rot", out var prot) && prot.ValueKind == JsonValueKind.Array)
                            {
                                var a = prot.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 0.0).ToArray();
                                if (a.Length >= 3) sp.Rot = a;
                            }
                            pd.Pieces.Add(sp);
                        }
                    }
                    plan.Parts.Add(pd);
                }
            }

            if (root.TryGetProperty("hardware", out var hwEl) && hwEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var h in hwEl.EnumerateArray())
                {
                    plan.Hardware.Add(new HwDef
                    {
                        Id = h.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "",
                        Kind = h.TryGetProperty("kind", out var kEl) ? kEl.GetString() ?? "dowel" : "dowel",
                        Name = h.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? "Hardware" : "Hardware",
                        Spec = h.TryGetProperty("spec", out var sEl) ? sEl.GetString() ?? "" : "",
                        Len = h.TryGetProperty("len", out var lEl) && lEl.TryGetDouble(out double l) ? l : 30,
                        Dia = h.TryGetProperty("dia", out var dEl) && dEl.TryGetDouble(out double d) ? d : 8,
                        Qty = h.TryGetProperty("qty", out var qEl) && qEl.TryGetInt32(out int q) ? q : 1
                    });
                }
            }

            if (root.TryGetProperty("items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var it in itemsEl.EnumerateArray())
                {
                    var item = new PlacedItem
                    {
                        Key = it.TryGetProperty("key", out var kEl) ? kEl.GetString() ?? "" : "",
                        Kind = it.TryGetProperty("kind", out var kdEl) ? kdEl.GetString() ?? "part" : "part",
                        Ref = it.TryGetProperty("ref", out var rEl) ? rEl.GetString() ?? "" : ""
                    };
                    if (item.Kind == "part")
                    {
                        if (it.TryGetProperty("final", out var finEl) && finEl.ValueKind == JsonValueKind.Object)
                        {
                            if (finEl.TryGetProperty("pos", out var posEl) && posEl.ValueKind == JsonValueKind.Array)
                            {
                                var a = posEl.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 0.0).ToArray();
                                if (a.Length >= 3) item.Pos = a;
                            }
                            if (finEl.TryGetProperty("rot", out var rotEl) && rotEl.ValueKind == JsonValueKind.Array)
                            {
                                var a = rotEl.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 0.0).ToArray();
                                if (a.Length >= 3) item.Rot = a;
                            }
                        }
                        if (it.TryGetProperty("states", out var stEl) && stEl.ValueKind == JsonValueKind.Array)
                        {
                            var first = stEl.EnumerateArray().FirstOrDefault();
                            if (first.ValueKind == JsonValueKind.Object && first.TryGetProperty("step", out var stepN) && stepN.TryGetInt32(out int sn))
                                item.Step = sn;
                        }
                        if (it.TryGetProperty("holes", out var hlsEl) && hlsEl.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var hl in hlsEl.EnumerateArray())
                            {
                                var hd = new HoleDef
                                {
                                    R = hl.TryGetProperty("r", out var hrEl) && hrEl.TryGetDouble(out double hr) ? hr : 4.0
                                };
                                if (hl.TryGetProperty("p", out var hpEl) && hpEl.ValueKind == JsonValueKind.Array)
                                {
                                    var a = hpEl.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 0.0).ToArray();
                                    if (a.Length >= 3) hd.P = a;
                                }
                                if (hl.TryGetProperty("n", out var hnEl) && hnEl.ValueKind == JsonValueKind.Array)
                                {
                                    var a = hnEl.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 0.0).ToArray();
                                    if (a.Length >= 3) hd.N = a;
                                }
                                item.Holes.Add(hd);
                            }
                        }
                    }
                    else if (item.Kind == "hw")
                    {
                        if (it.TryGetProperty("parent", out var parEl) && parEl.ValueKind == JsonValueKind.String)
                            item.Parent = parEl.GetString() ?? "";
                        if (it.TryGetProperty("pos", out var posEl) && posEl.ValueKind == JsonValueKind.Array)
                        {
                            var a = posEl.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 0.0).ToArray();
                            if (a.Length >= 3) item.Pos = a;
                        }
                        if (it.TryGetProperty("dir", out var dirEl) && dirEl.ValueKind == JsonValueKind.Array)
                        {
                            var a = dirEl.EnumerateArray().Select(x => x.TryGetDouble(out double v) ? v : 0.0).ToArray();
                            if (a.Length >= 3) item.Dir = a;
                        }
                        if (it.TryGetProperty("step", out var stN) && stN.TryGetInt32(out int sn))
                            item.Step = sn;
                    }
                    plan.Items.Add(item);
                }
            }

            if (root.TryGetProperty("steps", out var stepsEl) && stepsEl.ValueKind == JsonValueKind.Array)
            {
                int sIdx = 0;
                foreach (var st in stepsEl.EnumerateArray())
                {
                    if (st.TryGetProperty("wall", out var wEl) && wEl.ValueKind == JsonValueKind.True)
                    {
                        plan.WallSteps.Add(sIdx);
                    }
                    sIdx++;
                }
            }

            return plan;
        }

        // Exact Bygga Euler rotation (module 35818): Rx(rot[0]) * Ry(rot[1]) * Rz(rot[2]) * pt
        public static Vec3 RotateBygga(Vec3 pt, double[] rot)
        {
            double rx = rot.Length > 0 ? rot[0] : 0;
            double ry = rot.Length > 1 ? rot[1] : 0;
            double rz = rot.Length > 2 ? rot[2] : 0;

            // 1. Rz(rz)
            double cz = Math.Cos(rz), sz = Math.Sin(rz);
            double x1 = pt.X * cz - pt.Y * sz;
            double y1 = pt.X * sz + pt.Y * cz;
            double z1 = pt.Z;

            // 2. Ry(ry)
            double cy = Math.Cos(ry), sy = Math.Sin(ry);
            double x2 = x1 * cy + z1 * sy;
            double y2 = y1;
            double z2 = -x1 * sy + z1 * cy;

            // 3. Rx(rx)
            double cx = Math.Cos(rx), sx = Math.Sin(rx);
            double x3 = x2;
            double y3 = y2 * cx - z2 * sx;
            double z3 = y2 * sx + z2 * cx;

            return new Vec3(x3, y3, z3);
        }

        // Exact Bygga Inverse Euler rotation (module 35818 q): Rz(-rz) * Ry(-ry) * Rx(-rx) * pt
        public static Vec3 InverseRotateBygga(Vec3 pt, double[] rot)
        {
            double rx = rot.Length > 0 ? -rot[0] : 0;
            double ry = rot.Length > 1 ? -rot[1] : 0;
            double rz = rot.Length > 2 ? -rot[2] : 0;

            // 1. Rx(-rx)
            double cx = Math.Cos(rx), sx = Math.Sin(rx);
            double x1 = pt.X;
            double y1 = pt.Y * cx - pt.Z * sx;
            double z1 = pt.Y * sx + pt.Z * cx;

            // 2. Ry(-ry)
            double cy = Math.Cos(ry), sy = Math.Sin(ry);
            double x2 = x1 * cy + z1 * sy;
            double y2 = y1;
            double z2 = -x1 * sy + z1 * cy;

            // 3. Rz(-rz)
            double cz = Math.Cos(rz), sz = Math.Sin(rz);
            double x3 = x2 * cz - y2 * sz;
            double y3 = x2 * sz + y2 * cz;
            double z3 = z2;

            return new Vec3(x3, y3, z3);
        }

        public static Vec3 TransformPoint(Vec3 localPt, double[] pos, double[] rot, ExportOptions opts)
        {
            Vec3 r = RotateBygga(localPt, rot);
            Vec3 world = new Vec3(r.X + pos[0], r.Y + pos[1], r.Z + pos[2]) * opts.Scale;
            if (opts.ZUpOrientation)
            {
                // Proper right-handed rotation (+90 deg around X): (X, Y_up, Z) -> (X, -Z, Y_up)
                return new Vec3(world.X, -world.Z, world.Y);
            }
            return world;
        }

        private static string SanitizeIdentifier(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "Part";
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (c == ' ' || c == '-' || c == '_' || c == '/') sb.Append('_');
            }
            string res = sb.ToString().Trim('_');
            while (res.Contains("__")) res = res.Replace("__", "_");
            return string.IsNullOrEmpty(res) ? "Part" : res;
        }

        // Check whether a point in Bygga world space lies inside any OTHER panel's bounding box (internal joint)
        private static bool IsPointCoveredByOtherPart(Vec3 worldPt, PlacedItem currentPartItem, PlanData plan, Dictionary<string, PartDef> partMap)
        {
            foreach (var other in plan.Items)
            {
                if (other.Kind != "part" || ReferenceEquals(other, currentPartItem) || other.Key == currentPartItem.Key)
                    continue;
                if (!partMap.TryGetValue(other.Ref, out var otherDef) || otherDef.Extra)
                    continue;

                Vec3 rel = new Vec3(worldPt.X - other.Pos[0], worldPt.Y - other.Pos[1], worldPt.Z - other.Pos[2]);
                Vec3 local = InverseRotateBygga(rel, other.Rot);
                double hx = otherDef.Size[0] * 0.5 + 0.8;
                double hy = otherDef.Size[1] * 0.5 + 0.8;
                double hz = otherDef.Size[2] * 0.5 + 0.8;
                if (Math.Abs(local.X) <= hx && Math.Abs(local.Y) <= hy && Math.Abs(local.Z) <= hz)
                    return true;
            }
            return false;
        }

        public static bool TryGetWorldHardwarePose(
            PlanData plan,
            PlacedItem hwItem,
            HwDef hw,
            Dictionary<string, PlacedItem> partItemsByKey,
            out Vec3 pStartWorld,
            out Vec3 pEndWorld)
        {
            pStartWorld = new Vec3(0, 0, 0);
            pEndWorld = new Vec3(0, 1, 0);

            // Like Bygga Stage in assembled mode: only include hardware attached to a parent part and not wall-anchoring steps
            if (string.IsNullOrEmpty(hwItem.Parent)) return false;
            if (plan.WallSteps.Contains(hwItem.Step)) return false;
            if (hw.Kind == "bracket" || hw.Kind == "strap" || hw.Kind == "plug") return false;
            if (!partItemsByKey.TryGetValue(hwItem.Parent, out var parentPart)) return false;

            Vec3 localPos = new Vec3(hwItem.Pos[0], hwItem.Pos[1], hwItem.Pos[2]);
            Vec3 localDir = new Vec3(hwItem.Dir[0], hwItem.Dir[1], hwItem.Dir[2]).Normalized();
            if (localDir.Length < 0.1) localDir = new Vec3(0, -1, 0);

            Vec3 surfWorld = RotateBygga(localPos, parentPart.Rot)
                             + new Vec3(parentPart.Pos[0], parentPart.Pos[1], parentPart.Pos[2]);
            Vec3 dirWorld = RotateBygga(localDir, parentPart.Rot).Normalized();

            double len = Math.Max(4.0, hw.Len);
            if (hw.Kind == "dowel")
            {
                // Dowel straddles the joint: 12 mm into parent, len-12 mm into mating part
                pStartWorld = surfWorld - dirWorld * (len - 12.0);
                pEndWorld = surfWorld + dirWorld * 12.0;
            }
            else
            {
                // Screw / bolt / cam / pin goes strictly INTO the panel along dirWorld (flush at surfWorld)
                pStartWorld = surfWorld;
                pEndWorld = surfWorld + dirWorld * len;
            }
            return true;
        }

        // Build triangulated mesh for the whole furniture or single part
        public static List<Tri3> BuildTriangles(PlanData plan, ExportOptions opts)
        {
            var tris = new List<Tri3>();
            var partMap = plan.Parts.ToDictionary(p => p.Id, p => p);
            var hwMap = plan.Hardware.ToDictionary(h => h.Id, h => h);
            var partItemsByKey = plan.Items
                .Where(i => i.Kind == "part" && !string.IsNullOrEmpty(i.Key))
                .GroupBy(i => i.Key)
                .ToDictionary(g => g.Key, g => g.First());

            if (!string.IsNullOrEmpty(opts.OnlyPartRef))
            {
                if (!partMap.TryGetValue(opts.OnlyPartRef, out var singlePart))
                    singlePart = plan.Parts.FirstOrDefault();
                if (singlePart != null)
                {
                    var sampleItem = plan.Items.FirstOrDefault(i => i.Kind == "part" && i.Ref == singlePart.Id);
                    var holes = (opts.IncludeHoles && sampleItem != null) ? sampleItem.Holes : new List<HoleDef>();
                    // Lay flat on XY plane (largest face horizontal, Z >= 0)
                    double sx = singlePart.Size[0], sy = singlePart.Size[1], sz = singlePart.Size[2];
                    double[] flatRot = new double[] { 0, 0, 0 };
                    if (sx <= sy && sx <= sz) flatRot = new double[] { 0, 0, Math.PI / 2 };
                    else if (sz <= sx && sz <= sy) flatRot = new double[] { Math.PI / 2, 0, 0 };

                    string gName = $"Part_{SanitizeIdentifier(singlePart.Label)}_{SanitizeIdentifier(singlePart.Name)}";
                    AppendPartGeometry(tris, singlePart, new double[] { 0, 0, 0 }, flatRot, holes, opts, gName);
                }
                ShiftBottomToZero(tris, opts.ZUpOrientation);
                return tris;
            }

            int instIdx = 1;
            foreach (var item in plan.Items)
            {
                if (item.Step > opts.MaxStep) continue;

                if (item.Kind == "part" && partMap.TryGetValue(item.Ref, out var part))
                {
                    if (part.Extra) continue;
                    string label = string.IsNullOrEmpty(part.Label) ? part.Id : part.Label;
                    string gName = $"Part_{SanitizeIdentifier(label)}_{SanitizeIdentifier(part.Name)}_{instIdx++}";

                    // Filter out internal holes that are covered by an adjacent touching panel in the assembled furniture
                    var exposedHoles = new List<HoleDef>();
                    if (opts.IncludeHoles && item.Holes != null)
                    {
                        foreach (var h in item.Holes)
                        {
                            Vec3 localP = new Vec3(h.P[0], h.P[1], h.P[2]);
                            Vec3 localN = new Vec3(h.N[0], h.N[1], h.N[2]).Normalized();
                            Vec3 worldHoleTest = RotateBygga(localP + localN * 1.5, item.Rot)
                                                 + new Vec3(item.Pos[0], item.Pos[1], item.Pos[2]);
                            if (!IsPointCoveredByOtherPart(worldHoleTest, item, plan, partMap))
                            {
                                exposedHoles.Add(h);
                            }
                        }
                    }

                    AppendPartGeometry(tris, part, item.Pos, item.Rot, exposedHoles, opts, gName);
                }
                else if (item.Kind == "hw" && opts.IncludeHardware && hwMap.TryGetValue(item.Ref, out var hw))
                {
                    if (TryGetWorldHardwarePose(plan, item, hw, partItemsByKey, out Vec3 pStart, out Vec3 pEnd))
                    {
                        string gName = $"HW_{SanitizeIdentifier(hw.Kind)}_{instIdx++}";
                        AppendHardwareGeometryWorld(tris, hw, pStart, pEnd, opts, gName);
                    }
                }
            }

            ShiftBottomToZero(tris, opts.ZUpOrientation);
            return tris;
        }

        private static void ShiftBottomToZero(List<Tri3> tris, bool zUp)
        {
            if (tris.Count == 0) return;
            double minUp = double.MaxValue;
            // Anchor bottom strictly to the structural furniture panels ("Part_")
            foreach (var t in tris)
            {
                if (t.GroupName != null && t.GroupName.StartsWith("HW_", StringComparison.Ordinal))
                    continue;
                if (zUp)
                    minUp = Math.Min(minUp, Math.Min(t.A.Z, Math.Min(t.B.Z, t.C.Z)));
                else
                    minUp = Math.Min(minUp, Math.Min(t.A.Y, Math.Min(t.B.Y, t.C.Y)));
            }
            if (minUp == double.MaxValue)
            {
                foreach (var t in tris)
                {
                    if (zUp)
                        minUp = Math.Min(minUp, Math.Min(t.A.Z, Math.Min(t.B.Z, t.C.Z)));
                    else
                        minUp = Math.Min(minUp, Math.Min(t.A.Y, Math.Min(t.B.Y, t.C.Y)));
                }
            }
            if (Math.Abs(minUp) > 1e-6 && minUp != double.MaxValue)
            {
                Vec3 offset = zUp ? new Vec3(0, 0, -minUp) : new Vec3(0, -minUp, 0);
                for (int i = 0; i < tris.Count; i++)
                {
                    var t = tris[i];
                    tris[i] = new Tri3(t.A + offset, t.B + offset, t.C + offset, t.GroupName, t.Material);
                }
            }
        }

        private static void AppendPartGeometry(List<Tri3> tris, PartDef part, double[] pos, double[] rot, List<HoleDef> holes, ExportOptions opts, string groupName)
        {
            if (part.Pieces != null && part.Pieces.Count > 0)
            {
                int subIdx = 1;
                foreach (var pc in part.Pieces)
                {
                    Vec3 subWorldPos = RotateBygga(new Vec3(pc.Pos[0], pc.Pos[1], pc.Pos[2]), rot) + new Vec3(pos[0], pos[1], pos[2]);
                    double[] combRot = CombineEulerApprox(rot, pc.Rot);
                    AppendPrimitiveMesh(tris, pc.Shape, pc.Size, new double[] { subWorldPos.X, subWorldPos.Y, subWorldPos.Z }, combRot, new List<HoleDef>(), opts, $"{groupName}_sub{subIdx++}", part.Material);
                }
            }
            else
            {
                AppendPrimitiveMesh(tris, part.Shape, part.Size, pos, rot, holes, opts, groupName, part.Material);
            }
        }

        private static double[] CombineEulerApprox(double[] r1, double[] r2)
        {
            return new double[]
            {
                (r1.Length > 0 ? r1[0] : 0) + (r2.Length > 0 ? r2[0] : 0),
                (r1.Length > 1 ? r1[1] : 0) + (r2.Length > 1 ? r2[1] : 0),
                (r1.Length > 2 ? r1[2] : 0) + (r2.Length > 2 ? r2[2] : 0)
            };
        }

        private struct FaceHole2D
        {
            public double U;
            public double V;
            public double R;
        }

        private static void AppendPrimitiveMesh(List<Tri3> tris, string shape, double[] size, double[] pos, double[] rot, List<HoleDef> holes, ExportOptions opts, string groupName, string material)
        {
            double sx = Math.Max(1.0, size[0]);
            double sy = Math.Max(1.0, size[1]);
            double sz = Math.Max(1.0, size[2]);

            if (shape == "cyl" || shape == "rod")
            {
                bool alongX = shape == "rod";
                double radius = alongX ? Math.Max(sy, sz) * 0.5 : (sx + sz) * 0.25;
                double length = alongX ? sx : sy;
                AppendCylinderLocal(tris, radius, length, alongX ? 0 : 1, pos, rot, opts, groupName, material, 28);
                return;
            }

            double hx = sx * 0.5, hy = sy * 0.5, hz = sz * 0.5;

            // Define the 6 right-handed faces of the box: (center, uAxis, vAxis, outNormal, halfU, halfV, maxDepth)
            // Note: uAxis x vAxis == outNormal on all 6 faces
            var faces = new (Vec3 center, Vec3 uAxis, Vec3 vAxis, Vec3 normal, double halfU, double halfV, double maxDepth)[]
            {
                (new Vec3(0, 0, -hz), new Vec3(0, 1, 0), new Vec3(1, 0, 0), new Vec3(0, 0, -1), hy, hx, sz * 0.75), // -Z
                (new Vec3(0, 0, +hz), new Vec3(1, 0, 0), new Vec3(0, 1, 0), new Vec3(0, 0, +1), hx, hy, sz * 0.75), // +Z
                (new Vec3(0, -hy, 0), new Vec3(1, 0, 0), new Vec3(0, 0, 1), new Vec3(0, -1, 0), hx, hz, sy * 0.75), // -Y
                (new Vec3(0, +hy, 0), new Vec3(0, 0, 1), new Vec3(1, 0, 0), new Vec3(0, +1, 0), hz, hx, sy * 0.75), // +Y
                (new Vec3(-hx, 0, 0), new Vec3(0, 0, 1), new Vec3(0, 1, 0), new Vec3(-1, 0, 0), hz, hy, sx * 0.75), // -X
                (new Vec3(+hx, 0, 0), new Vec3(0, 1, 0), new Vec3(0, 0, 1), new Vec3(+1, 0, 0), hy, hz, sx * 0.75)  // +X
            };

            foreach (var f in faces)
            {
                var fHoles = new List<FaceHole2D>();
                if (opts.IncludeHoles && holes != null && holes.Count > 0)
                {
                    foreach (var h in holes)
                    {
                        Vec3 hn = new Vec3(h.N[0], h.N[1], h.N[2]).Normalized();
                        if (Vec3.Dot(hn, f.normal) < 0.85) continue;

                        Vec3 hp = new Vec3(h.P[0], h.P[1], h.P[2]);
                        double planeDist = Math.Abs(Vec3.Dot(hp - f.center, f.normal));
                        if (planeDist > 2.5) continue;

                        double hu = Vec3.Dot(hp - f.center, f.uAxis);
                        double hv = Vec3.Dot(hp - f.center, f.vAxis);
                        double rad = Math.Max(1.2, h.R);

                        // Keep only holes strictly inside the face rectangle
                        if (Math.Abs(hu) + rad > f.halfU - 0.6 || Math.Abs(hv) + rad > f.halfV - 0.6)
                            continue;

                        // Avoid duplicate or overlapping holes on the same face
                        bool overlaps = false;
                        foreach (var ex in fHoles)
                        {
                            double du = hu - ex.U, dv = hv - ex.V;
                            if (Math.Sqrt(du * du + dv * dv) < rad + ex.R + 1.0)
                            {
                                overlaps = true;
                                break;
                            }
                        }
                        if (!overlaps)
                        {
                            fHoles.Add(new FaceHole2D { U = hu, V = hv, R = rad });
                        }
                    }
                }

                Vec3 MapUV(double u, double v, double wDepth = 0.0)
                {
                    Vec3 localPt = f.center + f.uAxis * u + f.vAxis * v - f.normal * wDepth;
                    return TransformPoint(localPt, pos, rot, opts);
                }

                if (fHoles.Count == 0)
                {
                    Vec3 p00 = MapUV(-f.halfU, -f.halfV);
                    Vec3 p10 = MapUV(+f.halfU, -f.halfV);
                    Vec3 p11 = MapUV(+f.halfU, +f.halfV);
                    Vec3 p01 = MapUV(-f.halfU, +f.halfV);
                    AddQuad(tris, p00, p10, p11, p01, groupName, material);
                    continue;
                }

                // Build a T-junction-free 2D tensor grid (uSplits x vSplits) separating all holes on this face
                var uCenters = new List<double>();
                foreach (var fh in fHoles.OrderBy(x => x.U))
                {
                    if (uCenters.Count == 0 || Math.Abs(fh.U - uCenters[uCenters.Count - 1]) > fh.R * 2.1)
                        uCenters.Add(fh.U);
                }
                var uSplits = new List<double> { -f.halfU };
                for (int i = 0; i < uCenters.Count - 1; i++)
                    uSplits.Add(0.5 * (uCenters[i] + uCenters[i + 1]));
                uSplits.Add(+f.halfU);

                var vCenters = new List<double>();
                foreach (var fh in fHoles.OrderBy(x => x.V))
                {
                    if (vCenters.Count == 0 || Math.Abs(fh.V - vCenters[vCenters.Count - 1]) > fh.R * 2.1)
                        vCenters.Add(fh.V);
                }
                var vSplits = new List<double> { -f.halfV };
                for (int j = 0; j < vCenters.Count - 1; j++)
                    vSplits.Add(0.5 * (vCenters[j] + vCenters[j + 1]));
                vSplits.Add(+f.halfV);

                const int segs = 16; // 4 segments per quadrant
                double depth = Math.Min(12.0, f.maxDepth);

                for (int iu = 0; iu < uSplits.Count - 1; iu++)
                {
                    double u0 = uSplits[iu], u1 = uSplits[iu + 1];
                    for (int iv = 0; iv < vSplits.Count - 1; iv++)
                    {
                        double v0 = vSplits[iv], v1 = vSplits[iv + 1];

                        // Check if a hole lies in this grid cell [u0, u1] x [v0, v1]
                        int holeIdx = -1;
                        for (int k = 0; k < fHoles.Count; k++)
                        {
                            var h = fHoles[k];
                            if (h.U > u0 && h.U < u1 && h.V > v0 && h.V < v1 &&
                                h.U - h.R >= u0 + 0.1 && h.U + h.R <= u1 - 0.1 &&
                                h.V - h.R >= v0 + 0.1 && h.V + h.R <= v1 - 0.1)
                            {
                                holeIdx = k;
                                break;
                            }
                        }

                        // 4 corners in CCW order starting at top-right:
                        // C0=(u1,v1), C1=(u0,v1), C2=(u0,v0), C3=(u1,v0)
                        Vec3[] corners = new Vec3[4]
                        {
                            MapUV(u1, v1),
                            MapUV(u0, v1),
                            MapUV(u0, v0),
                            MapUV(u1, v0)
                        };

                        if (holeIdx < 0)
                        {
                            AddQuad(tris, corners[2], corners[3], corners[0], corners[1], groupName, material);
                        }
                        else
                        {
                            var h = fHoles[holeIdx];
                            Vec3[] rimTop = new Vec3[segs];
                            Vec3[] rimBot = new Vec3[segs];
                            for (int s = 0; s < segs; s++)
                            {
                                double ang = 2.0 * Math.PI * s / segs;
                                double ru = h.U + Math.Cos(ang) * h.R;
                                double rv = h.V + Math.Sin(ang) * h.R;
                                rimTop[s] = MapUV(ru, rv, 0.0);   // 100% flush with face plane (0.0 mm protrusion)
                                rimBot[s] = MapUV(ru, rv, depth); // recessed inside panel
                            }

                            // Connect outer cell corners C0..C3 to the 16 hole rim vertices (4 per quadrant)
                            for (int q = 0; q < 4; q++)
                            {
                                Vec3 cq = corners[q];
                                Vec3 cqNext = corners[(q + 1) % 4];
                                for (int k = 0; k < 4; k++)
                                {
                                    int s0 = q * 4 + k;
                                    int s1 = (s0 + 1) % segs;
                                    tris.Add(new Tri3(cq, rimTop[s1], rimTop[s0], groupName, material));
                                }
                                int sBridge = ((q + 1) * 4) % segs;
                                tris.Add(new Tri3(cq, cqNext, rimTop[sBridge], groupName, material));
                            }

                            // Cylindrical bore wall & blind hole bottom cap
                            Vec3 botCenter = MapUV(h.U, h.V, depth);
                            for (int s = 0; s < segs; s++)
                            {
                                int s1 = (s + 1) % segs;
                                tris.Add(new Tri3(rimTop[s], rimTop[s1], rimBot[s1], groupName, material));
                                tris.Add(new Tri3(rimTop[s], rimBot[s1], rimBot[s], groupName, material));
                                tris.Add(new Tri3(botCenter, rimBot[s], rimBot[s1], groupName, material));
                            }
                        }
                    }
                }
            }
        }

        private static void AppendCylinderLocal(List<Tri3> tris, double radius, double length, int axis, double[] pos, double[] rot, ExportOptions opts, string groupName, string material, int segs)
        {
            double halfL = length * 0.5;
            for (int i = 0; i < segs; i++)
            {
                double a0 = 2.0 * Math.PI * i / segs;
                double a1 = 2.0 * Math.PI * (i + 1) / segs;
                double c0 = Math.Cos(a0) * radius, s0 = Math.Sin(a0) * radius;
                double c1 = Math.Cos(a1) * radius, s1 = Math.Sin(a1) * radius;

                Vec3 p0Bot, p1Bot, p0Top, p1Top, cBot, cTop;
                if (axis == 0) // X axis
                {
                    p0Bot = new Vec3(-halfL, c0, s0);
                    p1Bot = new Vec3(-halfL, c1, s1);
                    p0Top = new Vec3(+halfL, c0, s0);
                    p1Top = new Vec3(+halfL, c1, s1);
                    cBot = new Vec3(-halfL, 0, 0);
                    cTop = new Vec3(+halfL, 0, 0);
                }
                else // Y axis
                {
                    p0Bot = new Vec3(c0, -halfL, s0);
                    p1Bot = new Vec3(c1, -halfL, s1);
                    p0Top = new Vec3(c0, +halfL, s0);
                    p1Top = new Vec3(c1, +halfL, s1);
                    cBot = new Vec3(0, -halfL, 0);
                    cTop = new Vec3(0, +halfL, 0);
                }

                Vec3 w0B = TransformPoint(p0Bot, pos, rot, opts);
                Vec3 w1B = TransformPoint(p1Bot, pos, rot, opts);
                Vec3 w0T = TransformPoint(p0Top, pos, rot, opts);
                Vec3 w1T = TransformPoint(p1Top, pos, rot, opts);
                Vec3 wcB = TransformPoint(cBot, pos, rot, opts);
                Vec3 wcT = TransformPoint(cTop, pos, rot, opts);

                tris.Add(new Tri3(w0B, w0T, w1T, groupName, material));
                tris.Add(new Tri3(w0B, w1T, w1B, groupName, material));
                tris.Add(new Tri3(wcB, w0B, w1B, groupName, material));
                tris.Add(new Tri3(wcT, w1T, w0T, groupName, material));
            }
        }

        private static void AppendHardwareGeometryWorld(List<Tri3> tris, HwDef hw, Vec3 p0, Vec3 p1, ExportOptions opts, string groupName)
        {
            double rad = Math.Max(1.5, hw.Dia * 0.5);
            Vec3 dir = (p1 - p0).Normalized();
            if (dir.Length < 0.1) dir = new Vec3(0, 1, 0);

            Vec3 upRef = Math.Abs(dir.Y) < 0.9 ? new Vec3(0, 1, 0) : new Vec3(1, 0, 0);
            Vec3 u = Vec3.Cross(dir, upRef).Normalized();
            Vec3 w = Vec3.Cross(dir, u).Normalized();

            int segs = 12;
            double[] zeroPos = new double[] { 0, 0, 0 };
            double[] zeroRot = new double[] { 0, 0, 0 };

            Vec3 c0 = TransformPoint(p0, zeroPos, zeroRot, opts);
            Vec3 c1 = TransformPoint(p1, zeroPos, zeroRot, opts);

            for (int i = 0; i < segs; i++)
            {
                double a0 = 2.0 * Math.PI * i / segs;
                double a1 = 2.0 * Math.PI * (i + 1) / segs;
                Vec3 r0 = u * (Math.Cos(a0) * rad) + w * (Math.Sin(a0) * rad);
                Vec3 r1 = u * (Math.Cos(a1) * rad) + w * (Math.Sin(a1) * rad);

                Vec3 b0 = TransformPoint(p0 + r0, zeroPos, zeroRot, opts);
                Vec3 b1 = TransformPoint(p0 + r1, zeroPos, zeroRot, opts);
                Vec3 t0 = TransformPoint(p1 + r0, zeroPos, zeroRot, opts);
                Vec3 t1 = TransformPoint(p1 + r1, zeroPos, zeroRot, opts);

                tris.Add(new Tri3(b0, b1, t1, groupName, "metal"));
                tris.Add(new Tri3(b0, t1, t0, groupName, "metal"));
                tris.Add(new Tri3(c0, b1, b0, groupName, "metal"));
                tris.Add(new Tri3(c1, t0, t1, groupName, "metal"));
            }
        }

        private static void AddQuad(List<Tri3> tris, Vec3 a, Vec3 b, Vec3 c, Vec3 d, string groupName, string material)
        {
            tris.Add(new Tri3(a, b, c, groupName, material));
            tris.Add(new Tri3(a, c, d, groupName, material));
        }

        // 1. Write Binary STL (.stl)
        public static void WriteBinaryStl(string filePath, PlanData plan, ExportOptions opts)
        {
            var tris = BuildTriangles(plan, opts);
            using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var bw = new BinaryWriter(fs);

            string hdrText = $"Ikehack Binary STL | {plan.Name} {plan.Variant} | Scale={opts.Scale.ToString(Inv)} | Units=mm";
            byte[] hdr = new byte[80];
            byte[] strBytes = Encoding.ASCII.GetBytes(hdrText);
            Array.Copy(strBytes, hdr, Math.Min(strBytes.Length, 80));
            bw.Write(hdr);
            bw.Write((uint)tris.Count);

            foreach (var t in tris)
            {
                bw.Write((float)t.Normal.X);
                bw.Write((float)t.Normal.Y);
                bw.Write((float)t.Normal.Z);

                bw.Write((float)t.A.X);
                bw.Write((float)t.A.Y);
                bw.Write((float)t.A.Z);

                bw.Write((float)t.B.X);
                bw.Write((float)t.B.Y);
                bw.Write((float)t.B.Z);

                bw.Write((float)t.C.X);
                bw.Write((float)t.C.Y);
                bw.Write((float)t.C.Z);

                bw.Write((ushort)0);
            }
        }

        // 2. Write ISO-10303-21 STEP AP214 Multi-Body B-Rep Solid (.step) — Directly modifiable in Autodesk Fusion 360
        public static void WriteStepAp214(string filePath, PlanData plan, ExportOptions opts)
        {
            var sb = new StringBuilder(131072);
            string timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss", Inv);
            string prodName = SanitizeIdentifier($"{plan.Name}_{plan.Variant}");

            sb.AppendLine("ISO-10303-21;");
            sb.AppendLine("HEADER;");
            sb.AppendLine("FILE_DESCRIPTION(('Ikehack Multi-Body B-Rep CAD Solid Export - Modifiable in Autodesk Fusion 360'),'2;1');");
            sb.AppendLine($"FILE_NAME('{StepStr(Path.GetFileName(filePath))}','{timestamp}',('Ikehack'),('TechNapa'),'Ikehack STEP AP214 Solid Kernel','Ikehack 1.0','');");
            sb.AppendLine("FILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));");
            sb.AppendLine("ENDSEC;");
            sb.AppendLine("DATA;");

            int id = 1;
            int NextId() => id++;
            void Emit(int eid, string body) => sb.Append('#').Append(eid).Append('=').Append(body).AppendLine(";");

            int appProto = NextId();
            int appCtx = NextId();
            int prodCtx = NextId();
            int prodDefCtx = NextId();
            int prod = NextId();
            int prodDefForm = NextId();
            int prodDef = NextId();
            int prodDefShape = NextId();

            Emit(appCtx, "APPLICATION_CONTEXT('core data for automotive mechanical design processes')");
            Emit(appProto, $"APPLICATION_PROTOCOL_DEFINITION('international standard','automotive_design',2000,#{appCtx})");
            Emit(prodCtx, $"PRODUCT_CONTEXT('',#{appCtx},'mechanical')");
            Emit(prodDefCtx, $"PRODUCT_DEFINITION_CONTEXT('part definition',#{appCtx},'design')");
            Emit(prod, $"PRODUCT('{prodName}','{prodName}','',(#{prodCtx}))");
            Emit(prodDefForm, $"PRODUCT_DEFINITION_FORMATION('', '', #{prod})");
            Emit(prodDef, $"PRODUCT_DEFINITION('design','',#{prodDefForm},#{prodDefCtx})");
            Emit(prodDefShape, $"PRODUCT_DEFINITION_SHAPE('','',#{prodDef})");

            // Units (mm, radian, steradian) & 3D Geometric Context
            int lenUnit = NextId();
            int angUnit = NextId();
            int solAngUnit = NextId();
            int uncMeas = NextId();
            int geomCtx = NextId();

            Emit(lenUnit, "(LENGTH_UNIT()NAMED_UNIT(*)SI_UNIT(.MILLI.,.METRE.))");
            Emit(angUnit, "(NAMED_UNIT(*)PLANE_ANGLE_UNIT()SI_UNIT($,.RADIAN.))");
            Emit(solAngUnit, "(NAMED_UNIT(*)SOLID_ANGLE_UNIT()SI_UNIT($,.STERADIAN.))");
            Emit(uncMeas, $"UNCERTAINTY_MEASURE_WITH_UNIT(LENGTH_MEASURE(1.0E-05),#{lenUnit},'distance_accuracy_value','confusion accuracy')");
            Emit(geomCtx, $"(GEOMETRIC_REPRESENTATION_CONTEXT(3)GLOBAL_UNCERTAINTY_ASSIGNED_CONTEXT((#{uncMeas}))GLOBAL_UNIT_ASSIGNED_CONTEXT((#{lenUnit},#{angUnit},#{solAngUnit}))REPRESENTATION_CONTEXT('Context3D','3D Context with millimetre units'))");

            // World origin AXIS2_PLACEMENT_3D
            int originPt = NextId();
            int dirZ = NextId();
            int dirX = NextId();
            int worldAxis = NextId();
            Emit(originPt, "CARTESIAN_POINT('',(0.0,0.0,0.0))");
            Emit(dirZ, "DIRECTION('',(0.0,0.0,1.0))");
            Emit(dirX, "DIRECTION('',(1.0,0.0,0.0))");
            Emit(worldAxis, $"AXIS2_PLACEMENT_3D('',#{originPt},#{dirZ},#{dirX})");

            var partMap = plan.Parts.ToDictionary(p => p.Id, p => p);
            var hwMap = plan.Hardware.ToDictionary(h => h.Id, h => h);

            // Compute vertical offset so bottom sits on Z=0 (or Y=0)
            double minUp = double.MaxValue;
            foreach (var item in plan.Items)
            {
                if (item.Kind != "part" || !partMap.TryGetValue(item.Ref, out var p) || p.Extra) continue;
                double hx = p.Size[0] * 0.5, hy = p.Size[1] * 0.5, hz = p.Size[2] * 0.5;
                foreach (double sx in new[] { -hx, hx })
                    foreach (double sy in new[] { -hy, hy })
                        foreach (double sz in new[] { -hz, hz })
                        {
                            Vec3 pt = TransformPoint(new Vec3(sx, sy, sz), item.Pos, item.Rot, opts);
                            minUp = Math.Min(minUp, opts.ZUpOrientation ? pt.Z : pt.Y);
                        }
            }
            if (minUp == double.MaxValue) minUp = 0;
            Vec3 shift = opts.ZUpOrientation ? new Vec3(0, 0, -minUp) : new Vec3(0, -minUp, 0);

            var solidIds = new List<int>();

            // Helper to emit a exact B-Rep Solid Box (8 vertices, 12 edges, 6 planar ADVANCED_FACEs)
            int EmitSolidBox(string solidName, double[] size, double[] pos, double[] rot, Vec3 globalShift)
            {
                double hx = Math.Max(0.5, size[0] * 0.5);
                double hy = Math.Max(0.5, size[1] * 0.5);
                double hz = Math.Max(0.5, size[2] * 0.5);

                Vec3[] localCorners = new Vec3[8]
                {
                    new Vec3(-hx, -hy, -hz),
                    new Vec3(+hx, -hy, -hz),
                    new Vec3(+hx, +hy, -hz),
                    new Vec3(-hx, +hy, -hz),
                    new Vec3(-hx, -hy, +hz),
                    new Vec3(+hx, -hy, +hz),
                    new Vec3(+hx, +hy, +hz),
                    new Vec3(-hx, +hy, +hz)
                };

                Vec3[] wPts = new Vec3[8];
                int[] vtxIds = new int[8];
                for (int i = 0; i < 8; i++)
                {
                    wPts[i] = TransformPoint(localCorners[i], pos, rot, opts) + globalShift;
                    int cpId = NextId();
                    Emit(cpId, $"CARTESIAN_POINT('',({F(wPts[i].X)},{F(wPts[i].Y)},{F(wPts[i].Z)}))");
                    int vxId = NextId();
                    Emit(vxId, $"VERTEX_POINT('',#{cpId})");
                    vtxIds[i] = vxId;
                }

                // 12 directed edges:
                // e0:0->1, e1:1->2, e2:2->3, e3:3->0 (bottom -z)
                // e4:4->5, e5:5->6, e6:6->7, e7:7->4 (top +z)
                // e8:0->4, e9:1->5, e10:2->6, e11:3->7 (pillars)
                int[,] edgePairs = new int[12, 2]
                {
                    {0,1}, {1,2}, {2,3}, {3,0},
                    {4,5}, {5,6}, {6,7}, {7,4},
                    {0,4}, {1,5}, {2,6}, {3,7}
                };
                int[] edgeCurveIds = new int[12];
                for (int e = 0; e < 12; e++)
                {
                    int i0 = edgePairs[e, 0];
                    int i1 = edgePairs[e, 1];
                    Vec3 p0 = wPts[i0];
                    Vec3 d = (wPts[i1] - p0).Normalized();
                    int cpId = NextId();
                    int dirId = NextId();
                    int vecId = NextId();
                    int lineId = NextId();
                    int ecId = NextId();
                    Emit(cpId, $"CARTESIAN_POINT('',({F(p0.X)},{F(p0.Y)},{F(p0.Z)}))");
                    Emit(dirId, $"DIRECTION('',({F(d.X)},{F(d.Y)},{F(d.Z)}))");
                    Emit(vecId, $"VECTOR('',#{dirId},1.0)");
                    Emit(lineId, $"LINE('',#{cpId},#{vecId})");
                    Emit(ecId, $"EDGE_CURVE('',#{vtxIds[i0]},#{vtxIds[i1]},#{lineId},.T.)");
                    edgeCurveIds[e] = ecId;
                }

                // Helper to emit one ADVANCED_FACE from 4 oriented edges + corner + outward normal + refDir
                int EmitQuadFace((int edgeIdx, bool sense)[] loopEdges, Vec3 planeOrigin, Vec3 planeNormal, Vec3 planeRefDir)
                {
                    int[] oeIds = new int[4];
                    for (int k = 0; k < 4; k++)
                    {
                        int oe = NextId();
                        string sFlag = loopEdges[k].sense ? ".T." : ".F.";
                        Emit(oe, $"ORIENTED_EDGE('',*,*,#{edgeCurveIds[loopEdges[k].edgeIdx]},{sFlag})");
                        oeIds[k] = oe;
                    }
                    int elId = NextId();
                    int fobId = NextId();
                    int pOrigId = NextId();
                    int pNormId = NextId();
                    int pRefId = NextId();
                    int axId = NextId();
                    int plnId = NextId();
                    int afId = NextId();

                    Emit(elId, $"EDGE_LOOP('',(#{oeIds[0]},#{oeIds[1]},#{oeIds[2]},#{oeIds[3]}))");
                    Emit(fobId, $"FACE_OUTER_BOUND('',#{elId},.T.)");
                    Emit(pOrigId, $"CARTESIAN_POINT('',({F(planeOrigin.X)},{F(planeOrigin.Y)},{F(planeOrigin.Z)}))");
                    Emit(pNormId, $"DIRECTION('',({F(planeNormal.X)},{F(planeNormal.Y)},{F(planeNormal.Z)}))");
                    Emit(pRefId, $"DIRECTION('',({F(planeRefDir.X)},{F(planeRefDir.Y)},{F(planeRefDir.Z)}))");
                    Emit(axId, $"AXIS2_PLACEMENT_3D('',#{pOrigId},#{pNormId},#{pRefId})");
                    Emit(plnId, $"PLANE('',#{axId})");
                    Emit(afId, $"ADVANCED_FACE('',(#{fobId}),#{plnId},.T.)");
                    return afId;
                }

                Vec3 nBot = Vec3.Cross(wPts[3] - wPts[0], wPts[1] - wPts[0]).Normalized();
                Vec3 nTop = Vec3.Cross(wPts[5] - wPts[4], wPts[7] - wPts[4]).Normalized();
                Vec3 nFrt = Vec3.Cross(wPts[1] - wPts[0], wPts[4] - wPts[0]).Normalized();
                Vec3 nBck = Vec3.Cross(wPts[3] - wPts[2], wPts[6] - wPts[2]).Normalized();
                Vec3 nLft = Vec3.Cross(wPts[0] - wPts[3], wPts[7] - wPts[3]).Normalized();
                Vec3 nRgt = Vec3.Cross(wPts[2] - wPts[1], wPts[5] - wPts[1]).Normalized();

                int f0 = EmitQuadFace(new[] { (3, false), (2, false), (1, false), (0, false) }, wPts[0], nBot, (wPts[3] - wPts[0]).Normalized());
                int f1 = EmitQuadFace(new[] { (4, true), (5, true), (6, true), (7, true) }, wPts[4], nTop, (wPts[5] - wPts[4]).Normalized());
                int f2 = EmitQuadFace(new[] { (0, true), (9, true), (4, false), (8, false) }, wPts[0], nFrt, (wPts[1] - wPts[0]).Normalized());
                int f3 = EmitQuadFace(new[] { (2, true), (11, true), (6, false), (10, false) }, wPts[2], nBck, (wPts[3] - wPts[2]).Normalized());
                int f4 = EmitQuadFace(new[] { (3, true), (8, true), (7, false), (11, false) }, wPts[3], nLft, (wPts[0] - wPts[3]).Normalized());
                int f5 = EmitQuadFace(new[] { (1, true), (10, true), (5, false), (9, false) }, wPts[1], nRgt, (wPts[2] - wPts[1]).Normalized());

                int shellId = NextId();
                int brepId = NextId();
                Emit(shellId, $"CLOSED_SHELL('',(#{f0},#{f1},#{f2},#{f3},#{f4},#{f5}))");
                Emit(brepId, $"MANIFOLD_SOLID_BREP('{solidName}',#{shellId})");
                return brepId;
            }

            if (!string.IsNullOrEmpty(opts.OnlyPartRef) && partMap.TryGetValue(opts.OnlyPartRef, out var singlePart))
            {
                string sName = $"Part_{SanitizeIdentifier(singlePart.Label)}_{SanitizeIdentifier(singlePart.Name)}";
                solidIds.Add(EmitSolidBox(sName, singlePart.Size, new double[] { 0, 0, 0 }, new double[] { 0, 0, 0 }, new Vec3(0, 0, 0)));
            }
            else
            {
                var partItemsByKey = plan.Items
                    .Where(i => i.Kind == "part" && !string.IsNullOrEmpty(i.Key))
                    .GroupBy(i => i.Key)
                    .ToDictionary(g => g.Key, g => g.First());

                int bodyNum = 1;
                foreach (var item in plan.Items)
                {
                    if (item.Step > opts.MaxStep) continue;
                    if (item.Kind == "part" && partMap.TryGetValue(item.Ref, out var part) && !part.Extra)
                    {
                        string lbl = string.IsNullOrEmpty(part.Label) ? part.Id : part.Label;
                        string baseName = $"Part_{SanitizeIdentifier(lbl)}_{SanitizeIdentifier(part.Name)}_{bodyNum++}";
                        if (part.Pieces != null && part.Pieces.Count > 0)
                        {
                            int sIdx = 1;
                            foreach (var pc in part.Pieces)
                            {
                                Vec3 subWorldPos = RotateBygga(new Vec3(pc.Pos[0], pc.Pos[1], pc.Pos[2]), item.Rot) + new Vec3(item.Pos[0], item.Pos[1], item.Pos[2]);
                                double[] combRot = CombineEulerApprox(item.Rot, pc.Rot);
                                solidIds.Add(EmitSolidBox($"{baseName}_Sub{sIdx++}", pc.Size, new double[] { subWorldPos.X, subWorldPos.Y, subWorldPos.Z }, combRot, shift));
                            }
                        }
                        else
                        {
                            solidIds.Add(EmitSolidBox(baseName, part.Size, item.Pos, item.Rot, shift));
                        }
                    }
                    else if (item.Kind == "hw" && opts.IncludeHardware && hwMap.TryGetValue(item.Ref, out var hw))
                    {
                        if (TryGetWorldHardwarePose(plan, item, hw, partItemsByKey, out Vec3 pStart, out Vec3 pEnd))
                        {
                            string hwName = $"HW_{SanitizeIdentifier(hw.Kind)}_{bodyNum++}";
                            double d = Math.Max(2.0, hw.Dia);
                            Vec3 span = pEnd - pStart;
                            double l = Math.Max(4.0, span.Length);
                            Vec3 dir = span.Normalized();
                            double sx = Math.Abs(dir.X) > 0.7 ? l : d;
                            double sy = Math.Abs(dir.Y) > 0.7 ? l : d;
                            double sz = Math.Abs(dir.Z) > 0.7 ? l : d;
                            Vec3 mid = (pStart + pEnd) * 0.5;
                            solidIds.Add(EmitSolidBox(hwName, new double[] { sx, sy, sz }, new double[] { mid.X, mid.Y, mid.Z }, new double[] { 0, 0, 0 }, shift));
                        }
                    }
                }
            }

            if (solidIds.Count == 0)
            {
                throw new InvalidDataException("Aucun solide à exporter dans ce plan.");
            }

            string itemsList = string.Join(",", solidIds.Select(s => $"#{s}")) + $",#{worldAxis}";
            int advBrepId = NextId();
            int shapeDefRepId = NextId();
            Emit(advBrepId, $"ADVANCED_BREP_SHAPE_REPRESENTATION('{prodName}',({itemsList}),#{geomCtx})");
            Emit(shapeDefRepId, $"SHAPE_DEFINITION_REPRESENTATION(#{prodDefShape},#{advBrepId})");

            sb.AppendLine("ENDSEC;");
            sb.AppendLine("END-ISO-10303-21;");

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        // 3. Write Parametric Autodesk Fusion 360 API Python Script (.py)
        public static void WriteFusion360PythonScript(string filePath, PlanData plan, ExportOptions opts)
        {
            var sb = new StringBuilder(65536);
            string modelTitle = PyStr($"{plan.Name} — {plan.Variant}");
            var partMap = plan.Parts.ToDictionary(p => p.Id, p => p);

            // Compute Z-up shift so model sits on XY plane (Z=0) in Fusion 360
            double minUp = double.MaxValue;
            foreach (var item in plan.Items)
            {
                if (item.Kind != "part" || !partMap.TryGetValue(item.Ref, out var p) || p.Extra) continue;
                double hx = p.Size[0] * 0.5, hy = p.Size[1] * 0.5, hz = p.Size[2] * 0.5;
                foreach (double sx in new[] { -hx, hx })
                    foreach (double sy in new[] { -hy, hy })
                        foreach (double sz in new[] { -hz, hz })
                        {
                            Vec3 pt = TransformPoint(new Vec3(sx, sy, sz), item.Pos, item.Rot, opts);
                            minUp = Math.Min(minUp, opts.ZUpOrientation ? pt.Z : pt.Y);
                        }
            }
            if (minUp == double.MaxValue) minUp = 0;
            Vec3 shift = opts.ZUpOrientation ? new Vec3(0, 0, -minUp) : new Vec3(0, -minUp, 0);

            sb.AppendLine("# -*- coding: utf-8 -*-");
            sb.AppendLine("# =============================================================================");
            sb.AppendLine($"# Ikehack — Script Parametrique Autodesk Fusion 360 pour : {OneLine(plan.Name)} ({OneLine(plan.Variant)})");
            sb.AppendLine("# Execution dans Fusion 360 : Onglet UTILITAIRES -> Scripts et complements (Shift+S)");
            sb.AppendLine("# Ce script cree les Parametres Utilisateur (fx) et construit chaque panneau");
            sb.AppendLine("# sous forme de composant rectangulaire parametre, sans percages.");
            sb.AppendLine("# Note : L'API interne de Fusion 360 utilise le centimetre (cm) : 10 mm = 1.0 cm.");
            sb.AppendLine("# =============================================================================");
            sb.AppendLine("import adsk.core, adsk.fusion, traceback, math");
            sb.AppendLine();
            sb.AppendLine("def run(context):");
            sb.AppendLine("    ui = None");
            sb.AppendLine("    try:");
            sb.AppendLine("        app = adsk.core.Application.get()");
            sb.AppendLine("        ui = app.userInterface");
            sb.AppendLine("        doc = app.documents.add(adsk.core.DocumentTypes.FusionDesignDocumentType)");
            sb.AppendLine("        design = adsk.fusion.Design.cast(app.activeProduct)");
            sb.AppendLine("        design.designType = adsk.fusion.DesignTypes.ParametricDesignType");
            sb.AppendLine("        rootComp = design.rootComponent");
            sb.AppendLine($"        rootComp.name = '{SanitizeIdentifier(plan.Name + "_" + plan.Slug)}'");
            sb.AppendLine("        userParams = design.userParameters");
            sb.AppendLine();
            sb.AppendLine("        def ensure_param(name, val_mm, comment):");
            sb.AppendLine("            existing = userParams.itemByName(name)");
            sb.AppendLine("            if existing:");
            sb.AppendLine("                existing.expression = f'{val_mm} mm'");
            sb.AppendLine("                return existing");
            sb.AppendLine("            return userParams.add(name, adsk.core.ValueInput.createByString(f'{val_mm} mm'), 'mm', comment)");
            sb.AppendLine();
            sb.AppendLine($"        ensure_param('Total_Width', {F(plan.WidthCm * 10.0 * opts.Scale)}, 'Largeur hors-tout ({modelTitle})')");
            sb.AppendLine($"        ensure_param('Total_Height', {F(plan.HeightCm * 10.0 * opts.Scale)}, 'Hauteur hors-tout ({modelTitle})')");
            sb.AppendLine($"        ensure_param('Total_Depth', {F(plan.DepthCm * 10.0 * opts.Scale)}, 'Profondeur hors-tout ({modelTitle})')");

            foreach (var p in plan.Parts.Where(p => !p.Extra))
            {
                string pKey = SanitizeIdentifier(string.IsNullOrEmpty(p.Label) ? p.Id : p.Label);
                sb.AppendLine($"        ensure_param('Part_{pKey}_W', {F(p.Size[0] * opts.Scale)}, '{SanitizeIdentifier(p.Name)} - X (mm)')");
                sb.AppendLine($"        ensure_param('Part_{pKey}_H', {F(p.Size[1] * opts.Scale)}, '{SanitizeIdentifier(p.Name)} - Y (mm)')");
                sb.AppendLine($"        ensure_param('Part_{pKey}_D', {F(p.Size[2] * opts.Scale)}, '{SanitizeIdentifier(p.Name)} - Z (mm)')");
            }

            sb.AppendLine();
            sb.AppendLine("        def create_panel_body(comp, body_name, corners_mm, param):");
            sb.AppendLine("            # corners_mm: 8 points [v0..v7] in mm; v0..v3 = bottom face, v0->v4 = extrusion vector");
            sb.AppendLine("            p0 = adsk.core.Point3D.create(corners_mm[0][0]/10.0, corners_mm[0][1]/10.0, corners_mm[0][2]/10.0)");
            sb.AppendLine("            p1 = adsk.core.Point3D.create(corners_mm[1][0]/10.0, corners_mm[1][1]/10.0, corners_mm[1][2]/10.0)");
            sb.AppendLine("            p2 = adsk.core.Point3D.create(corners_mm[2][0]/10.0, corners_mm[2][1]/10.0, corners_mm[2][2]/10.0)");
            sb.AppendLine("            p3 = adsk.core.Point3D.create(corners_mm[3][0]/10.0, corners_mm[3][1]/10.0, corners_mm[3][2]/10.0)");
            sb.AppendLine("            p4 = adsk.core.Point3D.create(corners_mm[4][0]/10.0, corners_mm[4][1]/10.0, corners_mm[4][2]/10.0)");
            sb.AppendLine("            ux = p1.x - p0.x; uy = p1.y - p0.y; uz = p1.z - p0.z");
            sb.AppendLine("            vx = p3.x - p0.x; vy = p3.y - p0.y; vz = p3.z - p0.z");
            sb.AppendLine("            wx = p4.x - p0.x; wy = p4.y - p0.y; wz = p4.z - p0.z");
            sb.AppendLine("            len_u = math.sqrt(ux*ux + uy*uy + uz*uz)");
            sb.AppendLine("            len_v = math.sqrt(vx*vx + vy*vy + vz*vz)");
            sb.AppendLine("            len_w = math.sqrt(wx*wx + wy*wy + wz*wz)");
            sb.AppendLine("            if len_u < 1e-4 or len_v < 1e-4 or len_w < 1e-4: return");
            sb.AppendLine("            occ = rootComp.occurrences.addNewComponent(adsk.core.Matrix3D.create())");
            sb.AppendLine("            sub = occ.component");
            sb.AppendLine("            sub.name = body_name");
            sb.AppendLine("            sk = sub.sketches.add(sub.xYConstructionPlane)");
            sb.AppendLine("            lines = sk.sketchCurves.sketchLines");
            sb.AppendLine("            rect = lines.addTwoPointRectangle(sk.originPoint, adsk.core.Point3D.create(len_u, len_v, 0))");
            sb.AppendLine("            orient = adsk.fusion.DimensionOrientations");
            sb.AppendLine("            for i in range(2):");
            sb.AppendLine("                line = rect.item(i)");
            sb.AppendLine("                a, b = line.startSketchPoint, line.endSketchPoint");
            sb.AppendLine("                horizontal = abs(a.geometry.x-b.geometry.x) > abs(a.geometry.y-b.geometry.y)");
            sb.AppendLine("                axis = orient.HorizontalDimensionOrientation if horizontal else orient.VerticalDimensionOrientation");
            sb.AppendLine("                label = adsk.core.Point3D.create(b.geometry.x+1, b.geometry.y+1, 0)");
            sb.AppendLine("                dim = sk.sketchDimensions.addDistanceDimension(a, b, axis, label)");
            sb.AppendLine("                dim.parameter.expression = param + ('_W' if horizontal else '_H')");
            sb.AppendLine("            prof = sk.profiles.item(0)");
            sb.AppendLine("            extInput = sub.features.extrudeFeatures.createInput(prof, adsk.fusion.FeatureOperations.NewBodyFeatureOperation)");
            sb.AppendLine("            distance = adsk.core.ValueInput.createByString(param + '_D')");
            sb.AppendLine("            extent = adsk.fusion.DistanceExtentDefinition.create(distance)");
            sb.AppendLine("            extInput.setOneSideExtent(extent, adsk.fusion.ExtentDirections.PositiveExtentDirection)");
            sb.AppendLine("            ext = sub.features.extrudeFeatures.add(extInput)");
            sb.AppendLine("            ext.bodies.item(0).name = body_name");
            sb.AppendLine("            uVec = adsk.core.Vector3D.create(ux/len_u, uy/len_u, uz/len_u)");
            sb.AppendLine("            vVec = adsk.core.Vector3D.create(vx/len_v, vy/len_v, vz/len_v)");
            sb.AppendLine("            wVec = adsk.core.Vector3D.create(wx/len_w, wy/len_w, wz/len_w)");
            sb.AppendLine("            mat = adsk.core.Matrix3D.create()");
            sb.AppendLine("            mat.setWithCoordinateSystem(p0, uVec, vVec, wVec)");
            sb.AppendLine("            occ.transform2 = mat");
            sb.AppendLine();

            int idx = 1;
            foreach (var item in plan.Items)
            {
                if (item.Step > opts.MaxStep) continue;
                if (item.Kind == "part" && partMap.TryGetValue(item.Ref, out var part) && !part.Extra)
                {
                    string lbl = string.IsNullOrEmpty(part.Label) ? part.Id : part.Label;
                    string bName = $"Part_{SanitizeIdentifier(lbl)}_{SanitizeIdentifier(part.Name)}_{idx++}";
                    double hx = Math.Max(0.5, part.Size[0] * 0.5);
                    double hy = Math.Max(0.5, part.Size[1] * 0.5);
                    double hz = Math.Max(0.5, part.Size[2] * 0.5);
                    Vec3[] localCorners = new Vec3[8]
                    {
                        new Vec3(-hx, -hy, -hz),
                        new Vec3(+hx, -hy, -hz),
                        new Vec3(+hx, +hy, -hz),
                        new Vec3(-hx, +hy, -hz),
                        new Vec3(-hx, -hy, +hz),
                        new Vec3(+hx, -hy, +hz),
                        new Vec3(+hx, +hy, +hz),
                        new Vec3(-hx, +hy, +hz)
                    };
                    var coords = localCorners.Select(c =>
                    {
                        Vec3 w = TransformPoint(c, item.Pos, item.Rot, opts) + shift;
                        return $"[{F(w.X)},{F(w.Y)},{F(w.Z)}]";
                    });
                    sb.AppendLine($"        create_panel_body(rootComp, '{bName}', [{string.Join(",", coords)}], 'Part_{SanitizeIdentifier(lbl)}')");
                }
            }

            sb.AppendLine("        if design.snapshots.hasPendingSnapshot:");
            sb.AppendLine("            design.snapshots.add()");
            sb.AppendLine("        app.activeViewport.fit()");
            sb.AppendLine($"        if ui: ui.messageBox('Modele 3D {modelTitle} genere avec succes !\\nLes parametres Part_ pilotent les panneaux. Les cotes Total_ sont indicatives. Verifiez les positions apres modification.')");
            sb.AppendLine("    except:");
            sb.AppendLine("        if ui: ui.messageBox('Erreur lors de la generation Fusion 360:\\n{}'.format(traceback.format_exc()))");

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        // 4. Write Wavefront .OBJ + .MTL Multi-Object Mesh
        public static void WriteObjAndMtl(string objPath, PlanData plan, ExportOptions opts)
        {
            var tris = BuildTriangles(plan, opts);
            string mtlPath = Path.ChangeExtension(objPath, ".mtl");
            string mtlName = Path.GetFileName(mtlPath);

            var mtlSb = new StringBuilder();
            mtlSb.AppendLine("# Ikehack Materials");
            mtlSb.AppendLine("newmtl mat_board\nKd 0.95 0.96 0.97\nKs 0.1 0.1 0.1\n");
            mtlSb.AppendLine("newmtl mat_wood\nKd 0.88 0.78 0.62\nKs 0.1 0.1 0.1\n");
            mtlSb.AppendLine("newmtl mat_metal\nKd 0.75 0.78 0.82\nKs 0.4 0.4 0.4\n");
            mtlSb.AppendLine("newmtl mat_glass\nKd 0.82 0.91 0.96\nd 0.65\n");
            mtlSb.AppendLine("newmtl mat_soft\nKd 0.82 0.84 0.87\n");
            File.WriteAllText(mtlPath, mtlSb.ToString(), new UTF8Encoding(false));

            var sb = new StringBuilder(tris.Count * 120);
            sb.AppendLine($"# Ikehack Multi-Object OBJ Export: {OneLine(plan.Name)} {OneLine(plan.Variant)}");
            sb.AppendLine($"mtllib {mtlName}");

            int vIdx = 1;
            foreach (var grp in tris.GroupBy(t => t.GroupName))
            {
                sb.AppendLine($"o {grp.Key}");
                string mat = grp.First().Material switch
                {
                    "wood" => "mat_wood",
                    "metal" => "mat_metal",
                    "glass" => "mat_glass",
                    "soft" => "mat_soft",
                    _ => "mat_board"
                };
                sb.AppendLine($"usemtl {mat}");
                foreach (var t in grp)
                {
                    sb.AppendLine($"v {F(t.A.X)} {F(t.A.Y)} {F(t.A.Z)}");
                    sb.AppendLine($"v {F(t.B.X)} {F(t.B.Y)} {F(t.B.Z)}");
                    sb.AppendLine($"v {F(t.C.X)} {F(t.C.Y)} {F(t.C.Z)}");
                    sb.AppendLine($"f {vIdx} {vIdx + 1} {vIdx + 2}");
                    vIdx += 3;
                }
            }
            File.WriteAllText(objPath, sb.ToString(), new UTF8Encoding(false));
        }

        // 5. Write Complete Parts Pack (.ZIP) containing Assembled STL + Individual Flat-Laid Part STLs + STEP AP214 + Fusion 360 Script + BOM CSV
        public static void WritePartsZipPackage(string zipPath, PlanData plan, ExportOptions opts)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "Ikehack_Export_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string slugSafe = SanitizeIdentifier(plan.Slug);

                // 1) Full Assembled STL
                var fullOpts = new ExportOptions
                {
                    Scale = opts.Scale,
                    IncludeHoles = opts.IncludeHoles,
                    IncludeHardware = opts.IncludeHardware,
                    ZUpOrientation = opts.ZUpOrientation
                };
                WriteBinaryStl(Path.Combine(tempDir, $"{slugSafe}_Complet_Assemble.stl"), plan, fullOpts);

                // 2) Each individual part STL laid flat for 3D printing
                string partsFolder = Path.Combine(tempDir, "Pieces_STL_Individuelles");
                Directory.CreateDirectory(partsFolder);
                foreach (var part in plan.Parts.Where(p => !p.Extra))
                {
                    string lbl = string.IsNullOrEmpty(part.Label) ? part.Id : part.Label;
                    string pFile = $"Piece_{SanitizeIdentifier(lbl)}_{SanitizeIdentifier(part.Name)}_{Math.Round(part.Size[0])}x{Math.Round(part.Size[1])}x{Math.Round(part.Size[2])}mm_x{part.Qty}.stl";
                    var pOpts = new ExportOptions
                    {
                        Scale = opts.Scale,
                        IncludeHoles = opts.IncludeHoles,
                        IncludeHardware = false,
                        ZUpOrientation = true,
                        OnlyPartRef = part.Id
                    };
                    WriteBinaryStl(Path.Combine(partsFolder, pFile), plan, pOpts);
                }

                // 3) Modifiable Fusion 360 STEP AP214
                WriteStepAp214(Path.Combine(tempDir, $"{slugSafe}_Fusion360_Modifiable.step"), plan, fullOpts);

                // 4) Parametric Fusion 360 Python Script
                WriteFusion360PythonScript(Path.Combine(tempDir, $"{slugSafe}_Fusion360_Parametric.py"), plan, fullOpts);

                // 5) BOM CSV
                var csv = new StringBuilder();
                csv.AppendLine("Type;Repere;Designation;Quantite;Longueur_mm;Largeur_mm;Epaisseur_mm;Materiau");
                foreach (var p in plan.Parts.Where(p => !p.Extra))
                {
                    csv.AppendLine($"Panneau;{p.Label};{p.Name};{p.Qty};{F(p.Size[0])};{F(p.Size[1])};{F(p.Size[2])};{p.Material}");
                }
                foreach (var h in plan.Hardware)
                {
                    csv.AppendLine($"Quincaillerie;{h.Kind};{h.Name} ({h.Spec});{h.Qty};{F(h.Len)};{F(h.Dia)};{F(h.Dia)};metal");
                }
                File.WriteAllText(Path.Combine(tempDir, $"{slugSafe}_Nomenclature_BOM.csv"), csv.ToString(), new UTF8Encoding(true));

                if (File.Exists(zipPath)) File.Delete(zipPath);
                ZipFile.CreateFromDirectory(tempDir, zipPath, CompressionLevel.Optimal, false);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static string F(double v) => v.ToString("0.###", Inv);

        // Texte placé dans une chaîne Python entre apostrophes : échappe \ et ', sur une seule ligne.
        internal static string PyStr(string? s)
        {
            var sb = new StringBuilder();
            foreach (char c in OneLine(s))
            {
                if (c == '\\' || c == '\'') sb.Append('\\');
                sb.Append(c);
            }
            return sb.ToString();
        }

        // Texte sur une seule ligne (commentaires) : tout caractère de contrôle ou séparateur de ligne devient une espace.
        internal static string OneLine(string? s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                sb.Append(char.IsControl(c) || c == (char)0x2028 || c == (char)0x2029 ? ' ' : c);
            return sb.ToString();
        }

        // Chaîne STEP (ISO 10303-21) : l'apostrophe est doublée.
        internal static string StepStr(string? s) => OneLine(s).Replace("'", "''");

        public static void RunSelfTest(string outDir)
        {
            var samplePlan = new PlanData
            {
                Slug = "kallax-2x2",
                Name = "KALLAX",
                Variant = "Shelving unit, 2 x 2",
                Category = "Shelving unit",
                WidthCm = 77,
                HeightCm = 77,
                DepthCm = 39,
                Parts = new List<PartDef>
                {
                    new PartDef { Id = "p0", Label = "A", Name = "Side panel", Size = new double[] { 38, 770, 390 }, Qty = 2 },
                    new PartDef { Id = "p1", Label = "B", Name = "Top / bottom panel", Size = new double[] { 694, 38, 390 }, Qty = 2 },
                    new PartDef { Id = "p2", Label = "C", Name = "Horizontal shelf", Size = new double[] { 694, 16, 390 }, Qty = 1 },
                    new PartDef { Id = "p3", Label = "D", Name = "Vertical divider", Size = new double[] { 16, 339, 390 }, Qty = 2 }
                },
                Hardware = new List<HwDef>
                {
                    new HwDef { Id = "hw1", Kind = "dowel", Name = "Wooden dowel", Spec = "8 x 30 mm", Len = 30, Dia = 8, Qty = 16 }
                },
                Items = new List<PlacedItem>
                {
                    new PlacedItem { Key = "i0", Kind = "part", Ref = "p0", Pos = new double[] { -366, 385, 0 }, Rot = new double[] { 0, 0, 0 }, Holes = new List<HoleDef> { new HoleDef { P = new double[] { 19, 0, -120 }, N = new double[] { 1, 0, 0 }, R = 4 } } },
                    new PlacedItem { Key = "i1", Kind = "part", Ref = "p0", Pos = new double[] { +366, 385, 0 }, Rot = new double[] { 0, 0, 0 } },
                    new PlacedItem { Key = "i2", Kind = "part", Ref = "p1", Pos = new double[] { 0, 19, 0 }, Rot = new double[] { 0, 0, 0 } },
                    new PlacedItem { Key = "i3", Kind = "part", Ref = "p1", Pos = new double[] { 0, 751, 0 }, Rot = new double[] { 0, 0, 0 } },
                    new PlacedItem { Key = "i4", Kind = "part", Ref = "p2", Pos = new double[] { 0, 385, 0 }, Rot = new double[] { 0, 0, 0 } },
                    new PlacedItem { Key = "i5", Kind = "part", Ref = "p3", Pos = new double[] { 0, 207, 0 }, Rot = new double[] { 0, 0, 0 } },
                    new PlacedItem { Key = "i6", Kind = "part", Ref = "p3", Pos = new double[] { 0, 563, 0 }, Rot = new double[] { 0, 0, 0 } }
                }
            };

            var opts = new ExportOptions { Scale = 1.0, IncludeHoles = true, IncludeHardware = true, ZUpOrientation = true };
            WriteBinaryStl(Path.Combine(outDir, "kallax-2x2.stl"), samplePlan, opts);
            WriteStepAp214(Path.Combine(outDir, "kallax-2x2.step"), samplePlan, opts);
            WriteFusion360PythonScript(Path.Combine(outDir, "kallax-2x2_fusion360.py"), samplePlan, opts);
            WriteObjAndMtl(Path.Combine(outDir, "kallax-2x2.obj"), samplePlan, opts);
            WritePartsZipPackage(Path.Combine(outDir, "kallax-2x2_pack.zip"), samplePlan, opts);
        }
    }
}
