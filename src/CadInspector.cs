using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;

namespace CadAiAssistant
{
    public static class CadInspector
    {
        private class PolyRoomCandidate
        {
            public string Layer;
            public double Area;
            public double MinX, MinY, MaxX, MaxY;
            public List<Point2d> Vertices = new List<Point2d>();
            public string MatchedLabel = string.Empty;
        }

        private class TextLabelCandidate
        {
            public string Text;
            public string Layer;
            public double X;
            public double Y;
            public bool Matched;
        }

        public static DrawingContext GetCurrentContext()
        {
            var context = new DrawingContext();
            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return context;

            var db = doc.Database;
            var ed = doc.Editor;

            context.DrawingName = doc.Name;
            context.Units = db.Insunits.ToString();

            var polyCandidates = new List<PolyRoomCandidate>();
            var textCandidates = new List<TextLabelCandidate>();
            var gridX = new List<double>();
            var gridY = new List<double>();

            try
            {
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    // 1. Layers
                    var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                    foreach (ObjectId lId in lt)
                    {
                        var ltr = (LayerTableRecord)tr.GetObject(lId, OpenMode.ForRead);
                        context.Layers.Add(ltr.Name);
                    }

                    // 2. Scan ModelSpace + Resolved XREFs for Topology, Blocks & Attributes
                    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    var modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    ScanBlockSpace(tr, modelSpace, Matrix3d.Identity, context, polyCandidates, textCandidates, gridX, gridY, scanXrefs: true);

                    // 3. Match Closed Polylines to Room Text Labels (Point-in-Polygon)
                    BuildRoomAndGridSummaries(context, polyCandidates, textCandidates, gridX, gridY);

                    // 4. Extents
                    context.Extents = string.Format(
                        CultureInfo.InvariantCulture,
                        "Min: ({0:F2}, {1:F2}), Max: ({2:F2}, {3:F2})",
                        db.Extmin.X, db.Extmin.Y, db.Extmax.X, db.Extmax.Y);

                    // 5. Selection-Aware Geometry Extraction
                    var sel = ed.SelectImplied();
                    if (sel.Status == PromptStatus.OK && sel.Value != null)
                    {
                        ObjectId[] ids = sel.Value.GetObjectIds();
                        context.SelectedCount = ids.Length;
                        int limit = Math.Min(ids.Length, 40);

                        for (int i = 0; i < limit; i++)
                        {
                            var ent = tr.GetObject(ids[i], OpenMode.ForRead) as Entity;
                            if (ent == null) continue;

                            string summary = DescribeEntity(tr, ent, context.SelectedBlockCounts);
                            if (!string.IsNullOrEmpty(summary))
                            {
                                context.SelectedDetails.Add(summary);
                            }
                        }
                    }

                    tr.Commit();
                }

                // 6. Scan Office Blocks Folder if configured
                string blocksDir = ConfigManager.Current?.OfficeBlocksPath;
                if (!string.IsNullOrWhiteSpace(blocksDir) && Directory.Exists(blocksDir))
                {
                    var dwgFiles = Directory.GetFiles(blocksDir, "*.dwg", SearchOption.TopDirectoryOnly);
                    int maxBlocks = Math.Min(dwgFiles.Length, 50);
                    for (int i = 0; i < maxBlocks; i++)
                    {
                        context.AvailableOfficeBlocks.Add(Path.GetFileNameWithoutExtension(dwgFiles[i]));
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("CadInspector error: " + ex.Message);
            }

            return context;
        }

        private static void ScanBlockSpace(
            Transaction tr,
            BlockTableRecord btr,
            Matrix3d transform,
            DrawingContext context,
            List<PolyRoomCandidate> polyCandidates,
            List<TextLabelCandidate> textCandidates,
            List<double> gridX,
            List<double> gridY,
            bool scanXrefs)
        {
            var inv = CultureInfo.InvariantCulture;
            int entityBudget = 2500;
            int count = 0;

            foreach (ObjectId entId in btr)
            {
                if (++count > entityBudget) break;

                var ent = tr.GetObject(entId, OpenMode.ForRead) as Entity;
                if (ent == null) continue;
                context.HasGeometry = true;

                if (ent is BlockReference blkRef)
                {
                    var targetBtr = tr.GetObject(blkRef.BlockTableRecord, OpenMode.ForRead) as BlockTableRecord;
                    if (scanXrefs && targetBtr != null && targetBtr.IsFromExternalReference)
                    {
                        if (!context.XrefNames.Contains(targetBtr.Name))
                        {
                            context.XrefNames.Add(targetBtr.Name);
                        }
                        if (targetBtr.XrefStatus == XrefStatus.Resolved)
                        {
                            ScanBlockSpace(tr, targetBtr, blkRef.BlockTransform, context, polyCandidates, textCandidates, gridX, gridY, scanXrefs: false);
                        }
                        continue;
                    }

                    string blkName = ResolveBlockName(tr, blkRef);
                    if (!string.IsNullOrEmpty(blkName) && !blkName.StartsWith("*"))
                    {
                        IncrementCount(context.BlockCounts, blkName);

                        if (context.ElectricalComponents.Count < 35)
                        {
                            var attrs = ReadBlockAttributes(tr, blkRef);
                            if (attrs.Count > 0)
                            {
                                Point3d pos = blkRef.Position.TransformBy(transform);
                                string attrStr = FormatAttrPreview(attrs);
                                context.ElectricalComponents.Add(string.Format(inv, "{0} [Layer={1}] ({2:F2},{3:F2}) {{{4}}}",
                                    blkName, blkRef.Layer, pos.X, pos.Y, attrStr));
                            }
                        }
                    }
                }
                else if (ent is Polyline pl)
                {
                    if (pl.Closed && pl.Area > 1.0 && pl.NumberOfVertices >= 3 && pl.NumberOfVertices <= 32 && polyCandidates.Count < 60)
                    {
                        var cand = new PolyRoomCandidate { Layer = pl.Layer, Area = pl.Area };
                        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
                        for (int i = 0; i < pl.NumberOfVertices; i++)
                        {
                            Point3d p3 = pl.GetPoint3dAt(i).TransformBy(transform);
                            cand.Vertices.Add(new Point2d(p3.X, p3.Y));
                            if (p3.X < minX) minX = p3.X;
                            if (p3.Y < minY) minY = p3.Y;
                            if (p3.X > maxX) maxX = p3.X;
                            if (p3.Y > maxY) maxY = p3.Y;
                        }
                        cand.MinX = minX; cand.MinY = minY; cand.MaxX = maxX; cand.MaxY = maxY;
                        polyCandidates.Add(cand);
                    }
                }
                else if (ent is DBText dbText && textCandidates.Count < 100)
                {
                    string txt = (dbText.TextString ?? string.Empty).Trim();
                    if (!string.IsNullOrEmpty(txt) && txt.Length <= 40)
                    {
                        Point3d pos = dbText.Position.TransformBy(transform);
                        textCandidates.Add(new TextLabelCandidate { Text = txt, Layer = dbText.Layer, X = pos.X, Y = pos.Y });
                    }
                }
                else if (ent is MText mText && textCandidates.Count < 100)
                {
                    string txt = (mText.Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
                    if (!string.IsNullOrEmpty(txt) && txt.Length <= 40)
                    {
                        Point3d pos = mText.Location.TransformBy(transform);
                        textCandidates.Add(new TextLabelCandidate { Text = txt, Layer = mText.Layer, X = pos.X, Y = pos.Y });
                    }
                }
                else if (ent is Arc arc && context.DetectedDoors.Count < 25)
                {
                    string layUp = (arc.Layer ?? string.Empty).ToUpperInvariant();
                    if (layUp.Contains("DOOR") || layUp.Contains("A-DOOR"))
                    {
                        Point3d hinge = arc.Center.TransformBy(transform);
                        double midAng = (arc.StartAngle + arc.EndAngle) * 0.5;
                        Point3d midLocal = new Point3d(
                            arc.Center.X + arc.Radius * Math.Cos(midAng),
                            arc.Center.Y + arc.Radius * Math.Sin(midAng),
                            arc.Center.Z);
                        Point3d midWorld = midLocal.TransformBy(transform);

                        context.DetectedDoors.Add(string.Format(inv, "Door Hinge=({0:F2},{1:F2}) R={2:F2} SwingMid=({3:F2},{4:F2})",
                            hinge.X, hinge.Y, arc.Radius, midWorld.X, midWorld.Y));
                    }
                }
                else if (ent is Line line)
                {
                    string layUp = (line.Layer ?? string.Empty).ToUpperInvariant();
                    if (layUp.Contains("GRID") || layUp.Contains("AXIS"))
                    {
                        Point3d sp = line.StartPoint.TransformBy(transform);
                        Point3d ep = line.EndPoint.TransformBy(transform);
                        if (Math.Abs(sp.X - ep.X) < 0.05 && line.Length > 2.0) AddUniqueCoord(gridX, sp.X);
                        else if (Math.Abs(sp.Y - ep.Y) < 0.05 && line.Length > 2.0) AddUniqueCoord(gridY, sp.Y);
                    }
                }
            }
        }

        private static void AddUniqueCoord(List<double> list, double val)
        {
            foreach (double existing in list)
            {
                if (Math.Abs(existing - val) < 0.05) return;
            }
            if (list.Count < 30) list.Add(val);
        }

        private static void BuildRoomAndGridSummaries(
            DrawingContext context,
            List<PolyRoomCandidate> polys,
            List<TextLabelCandidate> texts,
            List<double> gridX,
            List<double> gridY)
        {
            var inv = CultureInfo.InvariantCulture;

            // Sort smallest polygons first so inner rooms claim labels before outer perimeter polygons
            polys.Sort((a, b) => a.Area.CompareTo(b.Area));

            foreach (var poly in polys)
            {
                if (context.DetectedRooms.Count >= 25) break;
                foreach (var lbl in texts)
                {
                    if (lbl.Matched) continue;
                    if (lbl.X >= poly.MinX && lbl.X <= poly.MaxX && lbl.Y >= poly.MinY && lbl.Y <= poly.MaxY &&
                        IsPointInPolygon(lbl.X, lbl.Y, poly.Vertices))
                    {
                        poly.MatchedLabel = lbl.Text;
                        lbl.Matched = true;
                        break;
                    }
                }

                if (!string.IsNullOrEmpty(poly.MatchedLabel))
                {
                    context.DetectedRooms.Add(string.Format(inv, "Room '{0}' | Area={1:F2} | Bounds=({2:F2},{3:F2})..({4:F2},{5:F2})",
                        poly.MatchedLabel, poly.Area, poly.MinX, poly.MinY, poly.MaxX, poly.MaxY));
                }
            }

            // Fallback: include unmatched room/text annotations when walls use individual lines instead of closed polylines
            foreach (var lbl in texts)
            {
                if (context.DetectedRooms.Count >= 30) break;
                if (lbl.Matched) continue;
                string layUp = (lbl.Layer ?? string.Empty).ToUpperInvariant();
                if (layUp.Contains("TEXT") || layUp.Contains("ANNO") || layUp.Contains("ROOM") || layUp.Contains("ARCH"))
                {
                    context.DetectedRooms.Add(string.Format(inv, "Room/Note '{0}' at ({1:F2},{2:F2})", lbl.Text, lbl.X, lbl.Y));
                }
            }

            if (gridX.Count > 0 || gridY.Count > 0)
            {
                gridX.Sort();
                gridY.Sort();
                if (gridX.Count > 0)
                {
                    var xs = gridX.ConvertAll(v => v.ToString("F2", inv));
                    context.StructuralGrids.Add("Vertical Axes X = [" + string.Join(", ", xs.ToArray()) + "]");
                }
                if (gridY.Count > 0)
                {
                    var ys = gridY.ConvertAll(v => v.ToString("F2", inv));
                    context.StructuralGrids.Add("Horizontal Axes Y = [" + string.Join(", ", ys.ToArray()) + "]");
                }
            }
        }

        public static bool IsPointInPolygon(double x, double y, List<Point2d> verts)
        {
            bool inside = false;
            int j = verts.Count - 1;
            for (int i = 0; i < verts.Count; i++)
            {
                if ((verts[i].Y > y) != (verts[j].Y > y) &&
                    x < (verts[j].X - verts[i].X) * (y - verts[i].Y) / (verts[j].Y - verts[i].Y + 1e-12) + verts[i].X)
                {
                    inside = !inside;
                }
                j = i;
            }
            return inside;
        }

        public static Dictionary<string, string> ReadBlockAttributes(Transaction tr, BlockReference blkRef)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (blkRef == null || blkRef.AttributeCollection == null) return dict;

            try
            {
                foreach (ObjectId attId in blkRef.AttributeCollection)
                {
                    var attRef = tr.GetObject(attId, OpenMode.ForRead) as AttributeReference;
                    if (attRef == null) continue;
                    string tag = (attRef.Tag ?? string.Empty).Trim();
                    string val = (attRef.TextString ?? string.Empty).Trim();
                    if (!string.IsNullOrEmpty(tag) && !string.IsNullOrEmpty(val))
                    {
                        dict[tag] = val;
                    }
                }
            }
            catch { }
            return dict;
        }

        private static string FormatAttrPreview(Dictionary<string, string> attrs)
        {
            var pairs = new List<string>();
            foreach (var kvp in attrs)
            {
                pairs.Add(kvp.Key + "=" + kvp.Value);
                if (pairs.Count >= 5) break;
            }
            return string.Join(", ", pairs.ToArray());
        }

        public static string ResolveBlockName(Transaction tr, BlockReference blkRef)
        {
            if (blkRef == null) return string.Empty;
            string blkName = blkRef.Name;
            if (blkRef.IsDynamicBlock && !blkRef.DynamicBlockTableRecord.IsNull)
            {
                var dynBtr = tr.GetObject(blkRef.DynamicBlockTableRecord, OpenMode.ForRead) as BlockTableRecord;
                if (dynBtr != null) blkName = dynBtr.Name;
            }
            return blkName ?? string.Empty;
        }

        private static void IncrementCount(Dictionary<string, int> dict, string key)
        {
            if (dict.ContainsKey(key)) dict[key]++;
            else dict[key] = 1;
        }

        private static string DescribeEntity(Transaction tr, Entity ent, Dictionary<string, int> selectedBlockCounts)
        {
            var inv = CultureInfo.InvariantCulture;

            if (ent is Line line)
            {
                return string.Format(inv, "Line [Layer={0}] ({1:F2},{2:F2})->({3:F2},{4:F2}) Len={5:F2}",
                    line.Layer, line.StartPoint.X, line.StartPoint.Y, line.EndPoint.X, line.EndPoint.Y, line.Length);
            }

            if (ent is Polyline pl)
            {
                var verts = new List<string>();
                int vLimit = Math.Min(pl.NumberOfVertices, 12);
                for (int v = 0; v < vLimit; v++)
                {
                    Point2d pt = pl.GetPoint2dAt(v);
                    verts.Add(string.Format(inv, "({0:F2},{1:F2})", pt.X, pt.Y));
                }
                if (pl.NumberOfVertices > vLimit) verts.Add("...");

                return string.Format(inv, "Polyline [Layer={0}, Closed={1}, Area={2:F2}, Len={3:F2}] Verts=[{4}]",
                    pl.Layer, pl.Closed, pl.Area, pl.Length, string.Join(" ", verts.ToArray()));
            }

            if (ent is Circle circle)
            {
                return string.Format(inv, "Circle [Layer={0}] Center=({1:F2},{2:F2}) R={3:F2}",
                    circle.Layer, circle.Center.X, circle.Center.Y, circle.Radius);
            }

            if (ent is Arc arc)
            {
                double startDeg = arc.StartAngle * 180.0 / Math.PI;
                double endDeg = arc.EndAngle * 180.0 / Math.PI;
                return string.Format(inv, "Arc [Layer={0}] Center=({1:F2},{2:F2}) R={3:F2} Deg=({4:F1}..{5:F1})",
                    arc.Layer, arc.Center.X, arc.Center.Y, arc.Radius, startDeg, endDeg);
            }

            if (ent is BlockReference blk)
            {
                string name = ResolveBlockName(tr, blk);
                if (!string.IsNullOrEmpty(name) && !name.StartsWith("*"))
                {
                    IncrementCount(selectedBlockCounts, name);
                }
                var attrs = ReadBlockAttributes(tr, blk);
                string attrInfo = attrs.Count > 0 ? " Attrs={" + FormatAttrPreview(attrs) + "}" : "";
                double rotDeg = blk.Rotation * 180.0 / Math.PI;
                return string.Format(inv, "Block '{0}' [Layer={1}] Pos=({2:F2},{3:F2}) Rot={4:F1}deg{5}",
                    name, blk.Layer, blk.Position.X, blk.Position.Y, rotDeg, attrInfo);
            }

            if (ent is DBText dbText)
            {
                return string.Format(inv, "Text '{0}' [Layer={1}] Pos=({2:F2},{3:F2})",
                    dbText.TextString, dbText.Layer, dbText.Position.X, dbText.Position.Y);
            }

            if (ent is MText mText)
            {
                string cleanTxt = (mText.Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
                if (cleanTxt.Length > 50) cleanTxt = cleanTxt.Substring(0, 50) + "...";
                return string.Format(inv, "MText '{0}' [Layer={1}] Pos=({2:F2},{3:F2})",
                    cleanTxt, mText.Layer, mText.Location.X, mText.Location.Y);
            }

            if (ent.Bounds.HasValue)
            {
                var b = ent.Bounds.Value;
                return string.Format(inv, "{0} [Layer={1}] Bounds=({2:F2},{3:F2})..({4:F2},{5:F2})",
                    ent.GetType().Name, ent.Layer, b.MinPoint.X, b.MinPoint.Y, b.MaxPoint.X, b.MaxPoint.Y);
            }

            return string.Format(inv, "{0} [Layer={1}]", ent.GetType().Name, ent.Layer);
        }

        public static string FormatContextSummary(DrawingContext ctx)
        {
            var sb = new StringBuilder();
            sb.AppendLine("CURRENT AUTOCAD CONTEXT:");
            sb.AppendLine("- Drawing File: " + (string.IsNullOrWhiteSpace(ctx.DrawingName) ? "Untitled" : Path.GetFileName(ctx.DrawingName)));
            sb.AppendLine("- Drawing Units (INSUNITS): " + (string.IsNullOrWhiteSpace(ctx.Units) ? "Undefined" : ctx.Units));
            sb.AppendLine("- Drawing Extents: " + (string.IsNullOrWhiteSpace(ctx.Extents) ? "Empty" : ctx.Extents));
            sb.AppendLine("- Existing Layers (" + ctx.Layers.Count + "): " + string.Join(", ", ctx.Layers.ToArray()));

            if (ctx.XrefNames.Count > 0)
            {
                sb.AppendLine("- Attached XREFs (scanned automatically): " + string.Join(", ", ctx.XrefNames.ToArray()));
            }

            if (ctx.DetectedRooms.Count > 0)
            {
                sb.AppendLine("- Detected Architectural Spaces/Rooms:");
                foreach (string r in ctx.DetectedRooms) sb.AppendLine("  * " + r);
            }

            if (ctx.DetectedDoors.Count > 0)
            {
                sb.AppendLine("- Detected Door Swings (place switches on STRIKE/LATCH side away from Hinge & SwingMid):");
                foreach (string d in ctx.DetectedDoors) sb.AppendLine("  * " + d);
            }

            if (ctx.StructuralGrids.Count > 0)
            {
                sb.AppendLine("- Detected Structural Grid Axes:");
                foreach (string g in ctx.StructuralGrids) sb.AppendLine("  * " + g);
            }

            if (ctx.ElectricalComponents.Count > 0)
            {
                sb.AppendLine("- Tagged CAD Components (with Block Attributes):");
                foreach (string ec in ctx.ElectricalComponents) sb.AppendLine("  * " + ec);
            }

            if (ctx.BlockCounts.Count > 0)
            {
                sb.AppendLine("- Existing Blocks in ModelSpace (for BOQ):");
                foreach (var kvp in ctx.BlockCounts)
                {
                    sb.AppendLine(string.Format("  * {0}: {1}", kvp.Key, kvp.Value));
                }
            }

            if (ctx.AvailableOfficeBlocks.Count > 0)
            {
                sb.AppendLine("- Available Office DWG Blocks (use '(ai:insert-block \"NAME\" pt 1.0 0.0 \"LAYER\")'): " +
                              string.Join(", ", ctx.AvailableOfficeBlocks.ToArray()));
            }

            if (ctx.SelectedCount > 0)
            {
                sb.AppendLine(string.Format("- IMPORTANT: User has SELECTED {0} entities right now. Operate inside/around their exact coordinates:", ctx.SelectedCount));
                foreach (string detail in ctx.SelectedDetails)
                {
                    sb.AppendLine("  * " + detail);
                }
                if (ctx.SelectedCount > ctx.SelectedDetails.Count)
                {
                    sb.AppendLine(string.Format("  * ... and {0} more selected entities.", ctx.SelectedCount - ctx.SelectedDetails.Count));
                }
            }

            return sb.ToString();
        }
    }
}
