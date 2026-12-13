using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;

namespace CadAiAssistant
{
    public static class OfficeTools
    {
        // ==========================================
        // 1. QA/QC DRAWING AUDITOR & AUTO-FIXER
        // ==========================================
        public static DrawingAuditReport RunQaQcAudit(out string errorMessage)
        {
            errorMessage = string.Empty;
            var report = new DrawingAuditReport();
            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active AutoCAD drawing found.";
                return report;
            }

            var db = doc.Database;
            report.DrawingName = string.IsNullOrWhiteSpace(doc.Name) ? "Untitled" : Path.GetFileName(doc.Name);
            report.Units = db.Insunits.ToString();
            report.HasUndefinedUnits = (db.Insunits == UnitsValue.Undefined);

            try
            {
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    var modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    var usedLayers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var seenBlockLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var doorWidthsRaw = new List<double>();
                    var doorSwings = new List<CadDoorSwing>();
                    var columnBoxes = new List<CadColumnBox>();
                    var fixtureMarkers = new List<CadFixtureMarker>();
                    var closedPolys = new List<Tuple<double, double, double, double, double, List<Point2d>>>(); // area, minX, minY, maxX, maxY, verts
                    var textPoints = new List<Tuple<string, double, double>>();

                    foreach (ObjectId id in modelSpace)
                    {
                        var ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        report.TotalEntities++;
                        usedLayers.Add(ent.Layer);
                        string layUp = (ent.Layer ?? string.Empty).ToUpperInvariant();

                        if (string.Equals(ent.Layer, "0", StringComparison.OrdinalIgnoreCase))
                        {
                            report.ZeroLayerCount++;
                        }

                        if (ent is Line line)
                        {
                            if (line.Length < 1e-6) report.ZeroLengthCount++;
                        }
                        else if (ent is Solid && layUp.Contains("COL") && ent.Bounds.HasValue)
                        {
                            var b = ent.Bounds.Value;
                            columnBoxes.Add(new CadColumnBox { MinX = b.MinPoint.X, MinY = b.MinPoint.Y, MaxX = b.MaxPoint.X, MaxY = b.MaxPoint.Y });
                        }
                        else if (ent is Polyline pl)
                        {
                            if (pl.Length < 1e-6 || pl.NumberOfVertices < 2) report.ZeroLengthCount++;
                            if (layUp.Contains("COL") && pl.Bounds.HasValue)
                            {
                                var b = pl.Bounds.Value;
                                columnBoxes.Add(new CadColumnBox { MinX = b.MinPoint.X, MinY = b.MinPoint.Y, MaxX = b.MaxPoint.X, MaxY = b.MaxPoint.Y });
                            }
                            else if (layUp.Contains("LITE") && pl.Closed && pl.Bounds.HasValue && fixtureMarkers.Count < 80)
                            {
                                var b = pl.Bounds.Value;
                                fixtureMarkers.Add(new CadFixtureMarker { Kind = "Troffer", X = (b.MinPoint.X + b.MaxPoint.X) * 0.5, Y = (b.MinPoint.Y + b.MaxPoint.Y) * 0.5 });
                            }
                            else if (pl.Closed && pl.Area > 0.5 && pl.NumberOfVertices >= 3 && pl.NumberOfVertices <= 32 && closedPolys.Count < 80)
                            {
                                var verts = new List<Point2d>();
                                double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
                                for (int v = 0; v < pl.NumberOfVertices; v++)
                                {
                                    Point2d pt = pl.GetPoint2dAt(v);
                                    verts.Add(pt);
                                    if (pt.X < minX) minX = pt.X;
                                    if (pt.Y < minY) minY = pt.Y;
                                    if (pt.X > maxX) maxX = pt.X;
                                    if (pt.Y > maxY) maxY = pt.Y;
                                }
                                closedPolys.Add(Tuple.Create(pl.Area, minX, minY, maxX, maxY, verts));
                            }
                        }
                        else if (ent is Circle liteCirc && layUp.Contains("LITE") && fixtureMarkers.Count < 80)
                        {
                            fixtureMarkers.Add(new CadFixtureMarker { Kind = "Switch", X = liteCirc.Center.X, Y = liteCirc.Center.Y });
                        }
                        else if (ent is Arc doorArc)
                        {
                            if (layUp.Contains("DOOR") && doorArc.Radius > 0)
                            {
                                doorWidthsRaw.Add(doorArc.Radius);
                                double midAng = (doorArc.StartAngle + doorArc.EndAngle) * 0.5;
                                doorSwings.Add(new CadDoorSwing
                                {
                                    HingeX = doorArc.Center.X,
                                    HingeY = doorArc.Center.Y,
                                    Radius = doorArc.Radius,
                                    StartAngleRad = doorArc.StartAngle,
                                    EndAngleRad = doorArc.EndAngle,
                                    MidX = doorArc.Center.X + doorArc.Radius * Math.Cos(midAng),
                                    MidY = doorArc.Center.Y + doorArc.Radius * Math.Sin(midAng)
                                });
                            }
                        }
                        else if (ent is DBText txt)
                        {
                            if (string.IsNullOrWhiteSpace(txt.TextString)) report.EmptyTextCount++;
                            else
                            {
                                report.TextCount++;
                                if (textPoints.Count < 150) textPoints.Add(Tuple.Create(txt.TextString.Trim(), txt.Position.X, txt.Position.Y));
                            }
                        }
                        else if (ent is MText mtxt)
                        {
                            if (string.IsNullOrWhiteSpace(mtxt.Text)) report.EmptyTextCount++;
                            else
                            {
                                report.TextCount++;
                                string clean = mtxt.Text.Replace("\r", " ").Replace("\n", " ").Trim();
                                if (textPoints.Count < 150) textPoints.Add(Tuple.Create(clean, mtxt.Location.X, mtxt.Location.Y));
                            }
                        }
                        else if (ent is Dimension)
                        {
                            report.DimensionCount++;
                        }
                        else if (ent is BlockReference blk)
                        {
                            string bName = CadInspector.ResolveBlockName(tr, blk);
                            if (!string.IsNullOrEmpty(bName) && !bName.StartsWith("*"))
                            {
                                report.BlockRefCount++;
                                if (layUp.Contains("LITE") && fixtureMarkers.Count < 80)
                                {
                                    string bUp = bName.ToUpperInvariant();
                                    string kind = bUp.Contains("SWITCH") ? "Switch" : "Troffer";
                                    fixtureMarkers.Add(new CadFixtureMarker { Kind = kind, X = blk.Position.X, Y = blk.Position.Y });
                                }
                                string locKey = string.Format(
                                    CultureInfo.InvariantCulture,
                                    "{0}|{1}|{2}|{3}",
                                    bName,
                                    Math.Round(blk.Position.X * 100.0),
                                    Math.Round(blk.Position.Y * 100.0),
                                    Math.Round(blk.Position.Z * 100.0));

                                if (!seenBlockLocations.Add(locKey))
                                {
                                    report.DuplicateBlockCount++;
                                }
                            }
                        }
                    }

                    // Match labeled rooms smallest-first for active Building Code dimensional & clash audit
                    closedPolys.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                    var matchedRooms = new List<RoomDimensionSample>();
                    var matchedRoomPolys = new List<CadRoomPolygon>();
                    var claimedText = new HashSet<int>();
                    foreach (var p in closedPolys)
                    {
                        for (int ti = 0; ti < textPoints.Count; ti++)
                        {
                            if (claimedText.Contains(ti)) continue;
                            var t = textPoints[ti];
                            if (t.Item2 >= p.Item2 && t.Item2 <= p.Item4 && t.Item3 >= p.Item3 && t.Item3 <= p.Item5 &&
                                CadInspector.IsPointInPolygon(t.Item2, t.Item3, p.Item6))
                            {
                                claimedText.Add(ti);
                                matchedRooms.Add(new RoomDimensionSample
                                {
                                    Label = t.Item1,
                                    WidthRaw = Math.Max(0, p.Item4 - p.Item2),
                                    DepthRaw = Math.Max(0, p.Item5 - p.Item3),
                                    AreaRaw = p.Item1
                                });
                                var rPoly = new CadRoomPolygon
                                {
                                    Label = t.Item1,
                                    WidthRaw = Math.Max(0, p.Item4 - p.Item2),
                                    DepthRaw = Math.Max(0, p.Item5 - p.Item3),
                                    AreaRaw = p.Item1
                                };
                                foreach (var pt in p.Item6) { rPoly.PolyX.Add(pt.X); rPoly.PolyY.Add(pt.Y); }
                                matchedRoomPolys.Add(rPoly);
                                break;
                            }
                        }
                    }

                    var profile = CodeProfileCatalog.GetProfile(ConfigManager.Current?.BuildingCodeProfile);
                    report.CodeProfileId = profile.Id;
                    report.CodeProfileLabel = profile.ShortBadge;
                    bool isEn = string.Equals(ConfigManager.Current?.Language, "en", StringComparison.OrdinalIgnoreCase);
                    report.CodeChecksEvaluated = (doorWidthsRaw.Count > 0 || matchedRooms.Count > 0) && !report.HasUndefinedUnits;
                    report.CodeWarnings = EvaluateCodeCompliance(profile, report.Units, doorWidthsRaw, matchedRooms, isEn);
                    report.ClashWarnings = ProEngineeringTools.DetectGeometricClashes(columnBoxes, doorSwings, fixtureMarkers, matchedRoomPolys, isEn);

                    var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                    foreach (ObjectId lId in lt)
                    {
                        var ltr = (LayerTableRecord)tr.GetObject(lId, OpenMode.ForRead);
                        if (!string.Equals(ltr.Name, "0", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(ltr.Name, "Defpoints", StringComparison.OrdinalIgnoreCase) &&
                            !usedLayers.Contains(ltr.Name))
                        {
                            report.UnusedLayerCount++;
                        }
                    }

                    tr.Commit();
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }

            return report;
        }

        public static List<string> EvaluateCodeCompliance(
            CodeProfile profile,
            string unitsName,
            IEnumerable<double> doorWidthsRaw,
            IEnumerable<RoomDimensionSample> roomsRaw,
            bool isEn)
        {
            var warnings = new List<string>();
            if (profile == null) profile = CodeProfileCatalog.GetProfile("INTL");

            double factor = CodeProfileCatalog.ResolveUnitToMeters(unitsName);
            if (factor <= 0) return warnings;

            if (doorWidthsRaw != null)
            {
                int undersizedDoors = 0;
                double smallestM = double.MaxValue;
                foreach (double rRaw in doorWidthsRaw)
                {
                    double wM = rRaw * factor;
                    if (wM < 0.25) continue; // skip non-door small schematic arcs
                    if (wM + 0.01 < profile.MinServiceDoorM)
                    {
                        undersizedDoors++;
                        if (wM < smallestM) smallestM = wM;
                    }
                }
                if (undersizedDoors > 0)
                {
                    warnings.Add(isEn
                        ? string.Format(CultureInfo.InvariantCulture, "{0} door swing(s) below {1:F2}m service min (smallest: {2:F2}m) under {3}",
                            undersizedDoors, profile.MinServiceDoorM, smallestM, profile.ShortBadge)
                        : string.Format(CultureInfo.InvariantCulture, "عدد {0} باب بعرض أقل من الحد الأدنى {1:F2}م (أصغر باب: {2:F2}م) حسب {3}",
                            undersizedDoors, profile.MinServiceDoorM, smallestM, profile.ShortBadge));
                }
            }

            if (roomsRaw != null)
            {
                foreach (var room in roomsRaw)
                {
                    if (room == null || !IsHabitableRoomLabel(room.Label)) continue;

                    double minDimM = Math.Min(room.WidthRaw, room.DepthRaw) * factor;
                    double areaM2 = room.AreaRaw * factor * factor;

                    if (minDimM > 0.2 && minDimM + 0.02 < profile.MinHabitableRoomWidthM)
                    {
                        warnings.Add(isEn
                            ? string.Format(CultureInfo.InvariantCulture, "Room '{0}' min width {1:F2}m < {2:F2}m ({3})",
                                room.Label, minDimM, profile.MinHabitableRoomWidthM, profile.ShortBadge)
                            : string.Format(CultureInfo.InvariantCulture, "الغرفة '{0}' عرضها {1:F2}م أقل من {2:F2}م ({3})",
                                room.Label, minDimM, profile.MinHabitableRoomWidthM, profile.ShortBadge));
                    }
                    else if (areaM2 > 0.5 && areaM2 + 0.05 < profile.MinHabitableRoomAreaM2)
                    {
                        warnings.Add(isEn
                            ? string.Format(CultureInfo.InvariantCulture, "Room '{0}' area {1:F2}m² < {2:F2}m² ({3})",
                                room.Label, areaM2, profile.MinHabitableRoomAreaM2, profile.ShortBadge)
                            : string.Format(CultureInfo.InvariantCulture, "الغرفة '{0}' مساحتها {1:F2}م² أقل من {2:F2}م² ({3})",
                                room.Label, areaM2, profile.MinHabitableRoomAreaM2, profile.ShortBadge));
                    }

                    if (warnings.Count >= 10) break;
                }
            }

            return warnings;
        }

        private static bool IsHabitableRoomLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label)) return false;
            string l = label.Trim().ToLowerInvariant()
                .Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا')
                .Replace('ة', 'ه').Replace('ى', 'ي');

            string[] excluded = new[]
            {
                "wc", "bath", "toilet", "restroom", "kitchen", "kit", "corridor", "hall", "lobby", "stair", "elevator",
                "shaft", "duct", "balcony", "terrace", "store", "storage", "closet", "utility", "laundry",
                "حمام", "تواليت", "دوره", "مطبخ", "منور", "ممر", "طرقه", "سلم", "مصعد", "اسانسير", "بلكون", "تراس", "مخزن", "غسيل"
            };
            foreach (string ex in excluded)
            {
                if (l.Contains(ex)) return false;
            }

            string[] habitable = new[]
            {
                "bedroom", "bed room", "master", "living", "salon", "reception", "dining", "office", "executive", "study", "guest", "suite", "room",
                "غرفه", "نوم", "معيشه", "صاله", "استقبال", "صالون", "سفره", "مكتب", "ضيوف", "ريسبشن"
            };
            foreach (string h in habitable)
            {
                if (l.Contains(h)) return true;
            }
            return false;
        }

        public static string FormatAuditReport(DrawingAuditReport r, bool isEn)
        {
            var sb = new StringBuilder();
            var profile = CodeProfileCatalog.GetProfile(string.IsNullOrWhiteSpace(r.CodeProfileId)
                ? ConfigManager.Current?.BuildingCodeProfile
                : r.CodeProfileId);

            if (isEn)
            {
                sb.AppendLine(string.Format("🔍 QA/QC Drawing Audit — {0}", r.DrawingName));
                sb.AppendLine(string.Format("• Total ModelSpace Entities: {0}", r.TotalEntities));
                sb.AppendLine(string.Format("• Drawing Units (INSUNITS): {0} {1}", r.Units, r.HasUndefinedUnits ? "⚠️ (Set explicit units!)" : "✓"));
                sb.AppendLine(string.Format("• Entities on Layer '0': {0} {1}", r.ZeroLayerCount, r.ZeroLayerCount > 0 ? "⚠️ (Assign to AIA layers)" : "✓"));
                sb.AppendLine(string.Format("• Zero-Length Geometry: {0} {1}", r.ZeroLengthCount, r.ZeroLengthCount > 0 ? "❌" : "✓"));
                sb.AppendLine(string.Format("• Empty Text Labels: {0} {1}", r.EmptyTextCount, r.EmptyTextCount > 0 ? "❌" : "✓"));
                sb.AppendLine(string.Format("• Duplicate Overlapping Blocks: {0} {1}", r.DuplicateBlockCount, r.DuplicateBlockCount > 0 ? "⚠️" : "✓"));
                sb.AppendLine(string.Format("• Unused Layers (Purgeable): {0}", r.UnusedLayerCount));
                sb.AppendLine(string.Format("• Annotations: {0} Dimensions | {1} Text Labels | {2} Blocks", r.DimensionCount, r.TextCount, r.BlockRefCount));
                sb.AppendLine(string.Format("• Active Code Profile: {0}", profile.DisplayNameEn));
                if (r.CodeWarnings != null && r.CodeWarnings.Count > 0)
                {
                    foreach (string w in r.CodeWarnings) sb.AppendLine("  ⚠️ " + w);
                }
                else if (r.CodeChecksEvaluated && !r.HasUndefinedUnits)
                {
                    sb.AppendLine(string.Format("  ✓ Detected doors & labeled habitable rooms passed basic checks under {0}.", profile.ShortBadge));
                }
                if (r.ClashWarnings != null && r.ClashWarnings.Count > 0)
                {
                    sb.AppendLine("• Clash & Placement Checks:");
                    foreach (string cw in r.ClashWarnings) sb.AppendLine("  ❌ " + cw);
                }
                else if (r.CodeChecksEvaluated)
                {
                    sb.AppendLine("• Clash & Placement Checks: ✓ No column/door/switch clashes detected.");
                }
            }
            else
            {
                sb.AppendLine(string.Format("🔍 تقرير فحص الجودة QA/QC — {0}", r.DrawingName));
                sb.AppendLine(string.Format("• إجمالي العناصر في الموديل: {0}", r.TotalEntities));
                sb.AppendLine(string.Format("• وحدات الرسم (INSUNITS): {0} {1}", r.Units, r.HasUndefinedUnits ? "⚠️ (يرجى تحديد وحدة واضحة)" : "✓"));
                sb.AppendLine(string.Format("• عناصر مرسومة على Layer '0': {0} {1}", r.ZeroLayerCount, r.ZeroLayerCount > 0 ? "⚠️ (يفضل نقلها لطبقاتها القياسية)" : "✓"));
                sb.AppendLine(string.Format("• خطوط/عناصر طولها صفر: {0} {1}", r.ZeroLengthCount, r.ZeroLengthCount > 0 ? "❌" : "✓"));
                sb.AppendLine(string.Format("• نصوص فارغة: {0} {1}", r.EmptyTextCount, r.EmptyTextCount > 0 ? "❌" : "✓"));
                sb.AppendLine(string.Format("• بلوكات مكررة فوق بعضها: {0} {1}", r.DuplicateBlockCount, r.DuplicateBlockCount > 0 ? "⚠️" : "✓"));
                sb.AppendLine(string.Format("• طبقات غير مستخدمة (قابلة للتنظيف Purge): {0}", r.UnusedLayerCount));
                sb.AppendLine(string.Format("• التوثيق: {0} أبعاد | {1} نصوص | {2} بلوكات", r.DimensionCount, r.TextCount, r.BlockRefCount));
                sb.AppendLine(string.Format("• كود البناء النشط: {0}", profile.DisplayNameAr));
                if (r.CodeWarnings != null && r.CodeWarnings.Count > 0)
                {
                    foreach (string w in r.CodeWarnings) sb.AppendLine("  ⚠️ " + w);
                }
                else if (r.CodeChecksEvaluated && !r.HasUndefinedUnits)
                {
                    sb.AppendLine(string.Format("  ✓ الأبواب والغرف المحددة مطابقة للفحص المبدئي حسب {0}.", profile.ShortBadge));
                }
                if (r.ClashWarnings != null && r.ClashWarnings.Count > 0)
                {
                    sb.AppendLine("• فحص التعارضات الهندسية:");
                    foreach (string cw in r.ClashWarnings) sb.AppendLine("  ❌ " + cw);
                }
                else if (r.CodeChecksEvaluated)
                {
                    sb.AppendLine("• فحص التعارضات الهندسية: ✓ لا توجد تعارضات أعمدة/أبواب/مفاتيح ظاهرة.");
                }
            }
            return sb.ToString().Trim();
        }

        public static bool AutoFixAuditIssues(bool isEn, out string summary)
        {
            summary = string.Empty;
            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                summary = isEn ? "No active drawing found." : "لا توجد رسمة مفتوحة.";
                return false;
            }

            int removedZero = 0;
            int removedEmptyTxt = 0;
            int removedDupBlocks = 0;

            try
            {
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    var bt = (BlockTable)tr.GetObject(doc.Database.BlockTableId, OpenMode.ForRead);
                    var modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    var seenBlockLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    var toErase = new List<ObjectId>();

                    foreach (ObjectId id in modelSpace)
                    {
                        var ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        if (ent is Line line && line.Length < 1e-6)
                        {
                            toErase.Add(id);
                            removedZero++;
                        }
                        else if (ent is Polyline pl && (pl.Length < 1e-6 || pl.NumberOfVertices < 2))
                        {
                            toErase.Add(id);
                            removedZero++;
                        }
                        else if (ent is DBText txt && string.IsNullOrWhiteSpace(txt.TextString))
                        {
                            toErase.Add(id);
                            removedEmptyTxt++;
                        }
                        else if (ent is MText mtxt && string.IsNullOrWhiteSpace(mtxt.Text))
                        {
                            toErase.Add(id);
                            removedEmptyTxt++;
                        }
                        else if (ent is BlockReference blk)
                        {
                            string bName = CadInspector.ResolveBlockName(tr, blk);
                            if (!string.IsNullOrEmpty(bName) && !bName.StartsWith("*"))
                            {
                                string locKey = string.Format(
                                    CultureInfo.InvariantCulture,
                                    "{0}|{1}|{2}|{3}",
                                    bName,
                                    Math.Round(blk.Position.X * 100.0),
                                    Math.Round(blk.Position.Y * 100.0),
                                    Math.Round(blk.Position.Z * 100.0));

                                if (!seenBlockLocations.Add(locKey))
                                {
                                    toErase.Add(id);
                                    removedDupBlocks++;
                                }
                            }
                        }
                    }

                    foreach (ObjectId eid in toErase)
                    {
                        var writable = tr.GetObject(eid, OpenMode.ForWrite) as Entity;
                        writable?.Erase(true);
                    }

                    tr.Commit();
                }

                doc.SendStringToExecute("_-PURGE _LA * _N _REGEN\n", true, false, false);

                summary = isEn
                    ? string.Format("✅ Auto-Fix complete: Removed {0} zero-length entities, {1} empty texts, {2} duplicate blocks, and purged unused layers.", removedZero, removedEmptyTxt, removedDupBlocks)
                    : string.Format("✅ تم الإصلاح التلقائي: إزالة {0} عناصر طولها صفر، و{1} نصوص فارغة، و{2} بلوكات مكررة، وتنظيف الطبقات غير المستخدمة.", removedZero, removedEmptyTxt, removedDupBlocks);
                return true;
            }
            catch (Exception ex)
            {
                summary = (isEn ? "Auto-Fix Error: " : "خطأ أثناء الإصلاح: ") + ex.Message;
                return false;
            }
        }

        // ==========================================
        // 2. ZERO-AI BOQ EXPORT (CSV/EXCEL & NATIVE TABLE)
        // ==========================================
        public static bool CollectBoqData(
            bool selectedOnly,
            out Dictionary<string, int> blockCounts,
            out Dictionary<string, double> layerLengths,
            out string units,
            out string drawingName,
            out string errorMessage)
        {
            Dictionary<string, List<string>> specs;
            return CollectBoqData(selectedOnly, out blockCounts, out layerLengths, out specs, out units, out drawingName, out errorMessage);
        }

        public static bool CollectBoqData(
            bool selectedOnly,
            out Dictionary<string, int> blockCounts,
            out Dictionary<string, double> layerLengths,
            out Dictionary<string, List<string>> blockSpecs,
            out string units,
            out string drawingName,
            out string errorMessage)
        {
            blockCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            layerLengths = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            blockSpecs = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            units = "Units";
            drawingName = "Untitled";
            errorMessage = string.Empty;

            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active AutoCAD drawing found.";
                return false;
            }

            drawingName = string.IsNullOrWhiteSpace(doc.Name) ? "Untitled" : Path.GetFileName(doc.Name);
            units = doc.Database.Insunits.ToString();

            try
            {
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    IEnumerable<ObjectId> targetIds = null;

                    if (selectedOnly)
                    {
                        var sel = doc.Editor.SelectImplied();
                        if (sel.Status == PromptStatus.OK && sel.Value != null && sel.Value.Count > 0)
                        {
                            targetIds = sel.Value.GetObjectIds();
                        }
                    }

                    if (targetIds == null)
                    {
                        var bt = (BlockTable)tr.GetObject(doc.Database.BlockTableId, OpenMode.ForRead);
                        var modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                        var list = new List<ObjectId>();
                        foreach (ObjectId id in modelSpace) list.Add(id);
                        targetIds = list;
                    }

                    foreach (ObjectId id in targetIds)
                    {
                        var ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        if (ent is BlockReference blk)
                        {
                            string bName = CadInspector.ResolveBlockName(tr, blk);
                            if (!string.IsNullOrEmpty(bName) && !bName.StartsWith("*"))
                            {
                                if (blockCounts.ContainsKey(bName)) blockCounts[bName]++;
                                else blockCounts[bName] = 1;

                                var attrs = CadInspector.ReadBlockAttributes(tr, blk);
                                if (attrs.Count > 0)
                                {
                                    if (!blockSpecs.ContainsKey(bName)) blockSpecs[bName] = new List<string>();
                                    var interesting = new List<string>();
                                    foreach (var kvp in attrs)
                                    {
                                        interesting.Add(kvp.Key + ":" + kvp.Value);
                                        if (interesting.Count >= 4) break;
                                    }
                                    string tagEntry = string.Join("|", interesting.ToArray());
                                    if (!blockSpecs[bName].Contains(tagEntry) && blockSpecs[bName].Count < 25)
                                    {
                                        blockSpecs[bName].Add(tagEntry);
                                    }
                                }
                            }
                        }
                        else if (ent is Line line && line.Length > 1e-6)
                        {
                            AddLength(layerLengths, line.Layer, line.Length);
                        }
                        else if (ent is Polyline pl && pl.Length > 1e-6)
                        {
                            AddLength(layerLengths, pl.Layer, pl.Length);
                        }
                        else if (ent is Arc arc && arc.Length > 1e-6)
                        {
                            AddLength(layerLengths, arc.Layer, arc.Length);
                        }
                    }

                    tr.Commit();
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        private static void AddLength(Dictionary<string, double> map, string layer, double len)
        {
            if (map.ContainsKey(layer)) map[layer] += len;
            else map[layer] = len;
        }

        public static bool ExportBoqToCsv(string filePath, bool selectedOnly, out int totalRows, out string errorMessage)
        {
            totalRows = 0;
            Dictionary<string, int> blocks;
            Dictionary<string, double> lengths;
            Dictionary<string, List<string>> specs;
            string units, dwgName;

            if (!CollectBoqData(selectedOnly, out blocks, out lengths, out specs, out units, out dwgName, out errorMessage))
                return false;

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Item No,Category,Description / Layer,Quantity / Total Length,Unit,Tags / Catalog Specs,Source Drawing");

                int idx = 1;
                foreach (var kvp in blocks)
                {
                    string specStr = specs.ContainsKey(kvp.Key) ? string.Join(" ; ", specs[kvp.Key].ToArray()) : "";
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0},Block Count,{1},{2},pcs,{3},{4}",
                        idx++, EscapeCsv(kvp.Key), kvp.Value, EscapeCsv(specStr), EscapeCsv(dwgName)));
                    totalRows++;
                }

                foreach (var kvp in lengths)
                {
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0},Linear Length,{1},{2:F2},{3},\"\",{4}",
                        idx++, EscapeCsv(kvp.Key), kvp.Value, EscapeCsv(units), EscapeCsv(dwgName)));
                    totalRows++;
                }

                // UTF-8 WITH BOM so Microsoft Excel renders Arabic & English text properly
                File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        private static string EscapeCsv(string val)
        {
            if (string.IsNullOrEmpty(val)) return "\"\"";
            return "\"" + val.Replace("\"", "\"\"") + "\"";
        }

        public static bool InsertNativeBoqTableInCad(bool selectedOnly, out int rowCount, out string errorMessage)
        {
            rowCount = 0;
            Dictionary<string, int> blocks;
            Dictionary<string, double> lengths;
            string units, dwgName;

            if (!CollectBoqData(selectedOnly, out blocks, out lengths, out units, out dwgName, out errorMessage))
                return false;

            var rows = new List<string[]>();
            int idx = 1;
            foreach (var kvp in blocks)
            {
                rows.Add(new[] { idx++.ToString(), kvp.Key, "Block", kvp.Value.ToString() + " pcs" });
            }
            foreach (var kvp in lengths)
            {
                rows.Add(new[] { idx++.ToString(), kvp.Key, "Linear Length", kvp.Value.ToString("F2", CultureInfo.InvariantCulture) });
            }

            if (rows.Count == 0)
            {
                errorMessage = "No blocks or linear geometry found to schedule.";
                return false;
            }

            rowCount = rows.Count;
            var doc = Application.DocumentManager.MdiActiveDocument;

            try
            {
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    var db = doc.Database;
                    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    var modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    double span = Math.Max(db.Extmax.X - db.Extmin.X, db.Extmax.Y - db.Extmin.Y);
                    if (span <= 0 || span > 1e12) span = 20.0;
                    double textH = span > 500 ? 150.0 : (span > 50 ? 2.0 : 0.25);

                    var table = new Table();
                    table.TableStyle = db.Tablestyle;
                    table.SetSize(rows.Count + 2, 4);
                    table.SetRowHeight(textH * 2.2);
                    table.Columns[0].Width = textH * 4.0;
                    table.Columns[1].Width = textH * 16.0;
                    table.Columns[2].Width = textH * 10.0;
                    table.Columns[3].Width = textH * 9.0;

                    double posX = (db.Extmax.X > -1e10 && db.Extmax.X < 1e10) ? db.Extmax.X + textH * 6.0 : 0.0;
                    double posY = (db.Extmax.Y > -1e10 && db.Extmax.Y < 1e10) ? db.Extmax.Y : 0.0;
                    table.Position = new Point3d(posX, posY, 0);

                    // Title row (0) & Column headers (1)
                    table.Cells[0, 0].TextHeight = textH * 1.25;
                    table.Cells[0, 0].TextString = "BILL OF QUANTITIES (BOQ) - " + dwgName;

                    string[] headers = new[] { "#", "Item / Layer", "Category", "Qty / Length" };
                    for (int c = 0; c < 4; c++)
                    {
                        table.Cells[1, c].TextHeight = textH;
                        table.Cells[1, c].TextString = headers[c];
                    }

                    for (int r = 0; r < rows.Count; r++)
                    {
                        for (int c = 0; c < 4; c++)
                        {
                            table.Cells[r + 2, c].TextHeight = textH * 0.9;
                            table.Cells[r + 2, c].TextString = rows[r][c];
                        }
                    }

                    table.GenerateLayout();
                    modelSpace.AppendEntity(table);
                    tr.AddNewlyCreatedDBObject(table, true);
                    tr.Commit();
                }

                doc.SendStringToExecute("_ZOOM _E _REGEN\n", true, false, false);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        // ==========================================
        // 3. CUSTOM OFFICE MACROS LIBRARY (.lsp)
        // ==========================================
        public static bool SaveMacro(string name, string lispCode, out string filePath, out string errorMessage)
        {
            filePath = string.Empty;
            errorMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(lispCode))
            {
                errorMessage = "Macro name and LISP code are required.";
                return false;
            }

            try
            {
                if (!Directory.Exists(ConfigManager.MacrosDir))
                {
                    Directory.CreateDirectory(ConfigManager.MacrosDir);
                }

                string safeName = Regex.Replace(name.Trim(), @"[^a-zA-Z0-9_\-\u0600-\u06FF ]", "_");
                if (string.IsNullOrWhiteSpace(safeName)) safeName = "Macro_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");

                filePath = Path.Combine(ConfigManager.MacrosDir, safeName + ".lsp");
                File.WriteAllText(filePath, lispCode, new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        public static List<MacroEntry> ListMacros()
        {
            var list = new List<MacroEntry>();
            try
            {
                if (!Directory.Exists(ConfigManager.MacrosDir)) return list;
                var files = Directory.GetFiles(ConfigManager.MacrosDir, "*.lsp");
                Array.Sort(files);
                foreach (string f in files)
                {
                    list.Add(new MacroEntry
                    {
                        Name = Path.GetFileNameWithoutExtension(f),
                        FilePath = f,
                        Code = File.ReadAllText(f, Encoding.UTF8)
                    });
                }
            }
            catch { }
            return list;
        }

        public static bool DeleteMacro(string filePath)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
                {
                    File.Delete(filePath);
                    return true;
                }
            }
            catch { }
            return false;
        }

        // ==========================================
        // 4. CIVIL SURVEY CSV / XYZ POINTS IMPORTER (ZERO-API)
        // ==========================================
        public static bool ImportSurveyCsvInCad(string filePath, double textHeight, out int importedCount, out string errorMessage)
        {
            importedCount = 0;
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                errorMessage = "Survey file not found.";
                return false;
            }

            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active AutoCAD drawing found.";
                return false;
            }

            var points = new List<Tuple<string, double, double, double, string>>();
            try
            {
                string[] lines = File.ReadAllLines(filePath);
                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#") || line.StartsWith("//")) continue;

                    string[] parts = line.Split(new[] { ',', ';', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 3) continue;

                    double p1, p2, p3, z = 0.0;
                    // Support both (P, E, N, Z, Desc) and (E, N, Z)
                    if (double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out p1) &&
                        double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out p2) &&
                        double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out p3))
                    {
                        if (parts.Length >= 4 && double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                        {
                            string ptId = parts[0];
                            string desc = parts.Length >= 5 ? string.Join(" ", parts, 4, parts.Length - 4) : string.Empty;
                            points.Add(Tuple.Create(ptId, p2, p3, z, desc));
                        }
                        else
                        {
                            points.Add(Tuple.Create((points.Count + 1).ToString(), p1, p2, p3, string.Empty));
                        }
                    }
                    else if (parts.Length >= 4 &&
                             double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out p1) &&
                             double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out p2) &&
                             double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    {
                        string ptId = parts[0];
                        string desc = parts.Length >= 5 ? string.Join(" ", parts, 4, parts.Length - 4) : string.Empty;
                        points.Add(Tuple.Create(ptId, p1, p2, z, desc));
                    }
                }
            }
            catch (Exception ex)
            {
                errorMessage = "CSV Read Error: " + ex.Message;
                return false;
            }

            if (points.Count == 0)
            {
                errorMessage = "No valid coordinates found in CSV (Expected: Point, Easting, Northing, Elevation, Desc).";
                return false;
            }

            try
            {
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    var db = doc.Database;
                    var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                    if (!lt.Has("C-TOPO-SURV"))
                    {
                        lt.UpgradeOpen();
                        var ltr = new LayerTableRecord
                        {
                            Name = "C-TOPO-SURV",
                            Color = Color.FromColorIndex(ColorMethod.ByAci, 3)
                        };
                        lt.Add(ltr);
                        tr.AddNewlyCreatedDBObject(ltr, true);
                    }

                    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    var modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    double txtH = textHeight > 0 ? textHeight : 0.40;
                    double rad = txtH * 0.35;

                    foreach (var p in points)
                    {
                        var pt3d = new Point3d(p.Item2, p.Item3, p.Item4);

                        var dbPt = new DBPoint(pt3d) { Layer = "C-TOPO-SURV" };
                        modelSpace.AppendEntity(dbPt);
                        tr.AddNewlyCreatedDBObject(dbPt, true);

                        var marker = new Circle(pt3d, Vector3d.ZAxis, rad) { Layer = "C-TOPO-SURV" };
                        modelSpace.AppendEntity(marker);
                        tr.AddNewlyCreatedDBObject(marker, true);

                        string lbl = string.Format(CultureInfo.InvariantCulture, "{0}: {1:F2}{2}",
                            p.Item1, p.Item4, string.IsNullOrEmpty(p.Item5) ? "" : " (" + p.Item5 + ")");
                        var dbTxt = new DBText
                        {
                            Position = new Point3d(p.Item2 + txtH * 0.8, p.Item3 + txtH * 0.4, p.Item4),
                            Height = txtH,
                            TextString = lbl,
                            Layer = "C-TOPO-SURV"
                        };
                        modelSpace.AppendEntity(dbTxt);
                        tr.AddNewlyCreatedDBObject(dbTxt, true);

                        importedCount++;
                    }

                    tr.Commit();
                }

                doc.SendStringToExecute("_ZOOM _E _REGEN\n", true, false, false);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}
