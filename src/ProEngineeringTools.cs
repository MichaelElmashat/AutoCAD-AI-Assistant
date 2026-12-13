using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;

namespace CadAiAssistant
{
    public class SheetViewportGeometry
    {
        public double SheetW { get; set; }
        public double SheetH { get; set; }
        public double Margin { get; set; }
        public double TitleBoxW { get; set; }
        public double TitleBoxH { get; set; }
        public double VpCenterX { get; set; }
        public double VpCenterY { get; set; }
        public double VpWidth { get; set; }
        public double VpHeight { get; set; }
        public double ModelCenterX { get; set; }
        public double ModelCenterY { get; set; }
        public double ModelViewHeight { get; set; }
        public int SuggestedScaleDenom { get; set; }
    }

    public static class ProEngineeringTools
    {
        // ==========================================
        // 1. GEOMETRIC CLASH & PLACEMENT DETECTOR
        // ==========================================
        public static List<string> DetectGeometricClashes(
            IEnumerable<CadColumnBox> columns,
            IEnumerable<CadDoorSwing> doors,
            IEnumerable<CadFixtureMarker> fixtures,
            IEnumerable<CadRoomPolygon> rooms,
            bool isEn)
        {
            var warnings = new List<string>();
            var colList = columns != null ? new List<CadColumnBox>(columns) : new List<CadColumnBox>();
            var doorList = doors != null ? new List<CadDoorSwing>(doors) : new List<CadDoorSwing>();
            var fixList = fixtures != null ? new List<CadFixtureMarker>(fixtures) : new List<CadFixtureMarker>();
            var roomList = rooms != null ? new List<CadRoomPolygon>(rooms) : new List<CadRoomPolygon>();
            var inv = CultureInfo.InvariantCulture;

            // A. Column inside Door Swing Sweep Clash
            foreach (var col in colList)
            {
                if (col == null) continue;
                double insetX = Math.Min(col.WidthRaw * 0.15, Math.Max(0.01, col.WidthRaw * 0.1));
                double insetY = Math.Min(col.DepthRaw * 0.15, Math.Max(0.01, col.DepthRaw * 0.1));

                double[,] probes = new double[,]
                {
                    { col.CenterX, col.CenterY },
                    { col.MinX + insetX, col.MinY + insetY },
                    { col.MaxX - insetX, col.MinY + insetY },
                    { col.MaxX - insetX, col.MaxY - insetY },
                    { col.MinX + insetX, col.MaxY - insetY }
                };

                foreach (var door in doorList)
                {
                    if (door == null || door.Radius <= 0) continue;
                    bool hit = false;
                    for (int i = 0; i < 5; i++)
                    {
                        if (IsPointInsideDoorSweep(probes[i, 0], probes[i, 1], door, 0.96, 0.04))
                        {
                            hit = true;
                            break;
                        }
                    }

                    if (hit)
                    {
                        warnings.Add(isEn
                            ? string.Format(inv, "CLASH: Column at ({0:F2}, {1:F2}) obstructs door swing at ({2:F2}, {3:F2})",
                                col.CenterX, col.CenterY, door.HingeX, door.HingeY)
                            : string.Format(inv, "تعارض: العمود عند ({0:F2}, {1:F2}) يتداخل مع مسار فتح الباب ({2:F2}, {3:F2})",
                                col.CenterX, col.CenterY, door.HingeX, door.HingeY));
                        break;
                    }
                }
                if (warnings.Count >= 12) return warnings;
            }

            // B. Electrical Switch behind Door Swing / Ceiling Troffer outside Rooms
            foreach (var fix in fixList)
            {
                if (fix == null) continue;
                if (string.Equals(fix.Kind, "Switch", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var door in doorList)
                    {
                        if (door == null || door.Radius <= 0) continue;
                        double distMid = Math.Sqrt(Math.Pow(fix.X - door.MidX, 2) + Math.Pow(fix.Y - door.MidY, 2));
                        if (IsPointInsideDoorSweep(fix.X, fix.Y, door, 1.10, 0.08) || distMid < door.Radius * 0.45)
                        {
                            warnings.Add(isEn
                                ? string.Format(inv, "CLASH: Switch at ({0:F2}, {1:F2}) is behind door swing ({2:F2}, {3:F2}) — move to strike side",
                                    fix.X, fix.Y, door.HingeX, door.HingeY)
                                : string.Format(inv, "تعارض: مفتاح الإنارة عند ({0:F2}, {1:F2}) يقع خلف ضلفة الباب ({2:F2}, {3:F2})",
                                    fix.X, fix.Y, door.HingeX, door.HingeY));
                            break;
                        }
                    }
                }
                else if (string.Equals(fix.Kind, "Troffer", StringComparison.OrdinalIgnoreCase) && roomList.Count >= 2)
                {
                    bool insideAny = false;
                    foreach (var rm in roomList)
                    {
                        if (rm != null && rm.PolyX.Count >= 3 && IsPointInPoly(fix.X, fix.Y, rm.PolyX, rm.PolyY))
                        {
                            insideAny = true;
                            break;
                        }
                    }
                    if (!insideAny)
                    {
                        warnings.Add(isEn
                            ? string.Format(inv, "PLACEMENT: Lighting troffer at ({0:F2}, {1:F2}) sits outside closed room boundaries",
                                fix.X, fix.Y)
                            : string.Format(inv, "توزيع: كشاف الإضاءة عند ({0:F2}, {1:F2}) يقع خارج حدود الغرف المغلقة",
                                fix.X, fix.Y));
                    }
                }
                if (warnings.Count >= 12) return warnings;
            }

            return warnings;
        }

        private static bool IsPointInsideDoorSweep(double px, double py, CadDoorSwing door, double radiusScale, double angleMarginRad)
        {
            double dx = px - door.HingeX;
            double dy = py - door.HingeY;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < door.Radius * 0.12 || dist > door.Radius * radiusScale) return false;

            double ang = Math.Atan2(dy, dx);
            return IsAngleInArc(ang, door.StartAngleRad, door.EndAngleRad, angleMarginRad);
        }

        private static bool IsAngleInArc(double angle, double start, double end, double tol)
        {
            double twoPi = Math.PI * 2.0;
            double a = ((angle % twoPi) + twoPi) % twoPi;
            double s = ((start % twoPi) + twoPi) % twoPi;
            double e = ((end % twoPi) + twoPi) % twoPi;
            double span = ((e - s) + twoPi) % twoPi;
            if (span < 1e-4) span = twoPi;
            double diff = ((a - s) + twoPi) % twoPi;
            return diff <= span + tol || (twoPi - diff) <= tol;
        }

        private static bool IsPointInPoly(double x, double y, List<double> xs, List<double> ys)
        {
            bool inside = false;
            int n = Math.Min(xs.Count, ys.Count);
            int j = n - 1;
            for (int i = 0; i < n; i++)
            {
                if ((ys[i] > y) != (ys[j] > y) &&
                    x < (xs[j] - xs[i]) * (y - ys[i]) / (ys[j] - ys[i] + 1e-12) + xs[i])
                {
                    inside = !inside;
                }
                j = i;
            }
            return inside;
        }

        // ==========================================
        // 2. ARCHITECTURAL AREA & FINISHES SCHEDULE
        // ==========================================
        public static List<FinishScheduleRow> ComputeFinishesSchedule(
            IEnumerable<CadRoomPolygon> rooms,
            string unitsName,
            double ceilingHeightM = 2.80)
        {
            var rows = new List<FinishScheduleRow>();
            if (rooms == null) return rows;

            double factor = CodeProfileCatalog.ResolveUnitToMeters(unitsName);
            if (factor <= 0) factor = 1.0; // safe fallback if Unitless drawing drawn 1u = 1m

            double h = ceilingHeightM > 0.5 ? ceilingHeightM : 2.80;

            foreach (var r in rooms)
            {
                if (r == null || string.IsNullOrWhiteSpace(r.Label)) continue;
                double areaM2 = Math.Round(r.AreaRaw * factor * factor, 2);
                double perimM = Math.Round(r.PerimeterRaw * factor, 2);
                if (areaM2 < 0.25) continue;

                rows.Add(new FinishScheduleRow
                {
                    RoomName = r.Label.Trim(),
                    FloorAreaM2 = areaM2,
                    PerimeterM = perimM,
                    WallPaintAreaM2 = Math.Round(perimM * h, 2),
                    CeilingAreaM2 = areaM2
                });
            }

            return rows;
        }

        private static bool CollectMatchedRoomsFromCad(
            out List<CadRoomPolygon> matchedRooms,
            out string units,
            out string drawingName,
            out string errorMessage)
        {
            matchedRooms = new List<CadRoomPolygon>();
            units = "Meters";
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

            var polys = new List<Tuple<double, double, double, double, double, double, List<Point2d>>>();
            var texts = new List<Tuple<string, double, double>>();

            try
            {
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    var bt = (BlockTable)tr.GetObject(doc.Database.BlockTableId, OpenMode.ForRead);
                    var modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in modelSpace)
                    {
                        var ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        string layUp = (ent.Layer ?? string.Empty).ToUpperInvariant();
                        if (ent is Polyline pl && pl.Closed && pl.Area > 0.5 && pl.NumberOfVertices >= 3 && pl.NumberOfVertices <= 48 &&
                            !layUp.Contains("COL") && !layUp.Contains("GRID") && !layUp.Contains("TEXT"))
                        {
                            var verts = new List<Point2d>();
                            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
                            for (int i = 0; i < pl.NumberOfVertices; i++)
                            {
                                var pt = pl.GetPoint2dAt(i);
                                verts.Add(pt);
                                if (pt.X < minX) minX = pt.X;
                                if (pt.Y < minY) minY = pt.Y;
                                if (pt.X > maxX) maxX = pt.X;
                                if (pt.Y > maxY) maxY = pt.Y;
                            }
                            polys.Add(Tuple.Create(pl.Area, pl.Length, minX, minY, maxX, maxY, verts));
                        }
                        else if (ent is DBText dt && !string.IsNullOrWhiteSpace(dt.TextString) && dt.TextString.Length <= 40)
                        {
                            texts.Add(Tuple.Create(dt.TextString.Trim(), dt.Position.X, dt.Position.Y));
                        }
                        else if (ent is MText mt && !string.IsNullOrWhiteSpace(mt.Text) && mt.Text.Length <= 40)
                        {
                            texts.Add(Tuple.Create(mt.Text.Replace("\r", " ").Replace("\n", " ").Trim(), mt.Location.X, mt.Location.Y));
                        }
                    }

                    polys.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                    var usedText = new HashSet<int>();
                    foreach (var p in polys)
                    {
                        for (int ti = 0; ti < texts.Count; ti++)
                        {
                            if (usedText.Contains(ti)) continue;
                            var t = texts[ti];
                            if (t.Item2 >= p.Item3 && t.Item2 <= p.Item5 && t.Item3 >= p.Item4 && t.Item3 <= p.Item6 &&
                                CadInspector.IsPointInPolygon(t.Item2, t.Item3, p.Item7))
                            {
                                usedText.Add(ti);
                                var rm = new CadRoomPolygon
                                {
                                    Label = t.Item1,
                                    WidthRaw = p.Item5 - p.Item3,
                                    DepthRaw = p.Item6 - p.Item4,
                                    AreaRaw = p.Item1,
                                    PerimeterRaw = p.Item2
                                };
                                foreach (var v in p.Item7)
                                {
                                    rm.PolyX.Add(v.X);
                                    rm.PolyY.Add(v.Y);
                                }
                                matchedRooms.Add(rm);
                                break;
                            }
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

        public static bool ExportFinishesCsv(string filePath, out int roomCount, out double totalAreaM2, out string errorMessage)
        {
            roomCount = 0;
            totalAreaM2 = 0.0;
            List<CadRoomPolygon> rooms;
            string units, dwgName;

            if (!CollectMatchedRoomsFromCad(out rooms, out units, out dwgName, out errorMessage))
                return false;

            var rows = ComputeFinishesSchedule(rooms, units, 2.80);
            if (rows.Count == 0)
            {
                errorMessage = "No closed room polylines with room labels found. Draw closed room boundaries (PLINE) with room names first.";
                return false;
            }

            try
            {
                var sb = new StringBuilder();
                var inv = CultureInfo.InvariantCulture;
                sb.AppendLine("Item,Room Name,Floor Area (m2),Skirting / Perimeter (m),Walls Paint (m2 @ 2.8m),Ceiling Paint (m2),Source Drawing");

                double sumFloor = 0, sumPerim = 0, sumWalls = 0;
                int idx = 1;
                foreach (var row in rows)
                {
                    sb.AppendLine(string.Format(inv, "{0},{1},{2:F2},{3:F2},{4:F2},{5:F2},{6}",
                        idx++, QuoteCsv(row.RoomName), row.FloorAreaM2, row.PerimeterM, row.WallPaintAreaM2, row.CeilingAreaM2, QuoteCsv(dwgName)));
                    sumFloor += row.FloorAreaM2;
                    sumPerim += row.PerimeterM;
                    sumWalls += row.WallPaintAreaM2;
                }
                sb.AppendLine(string.Format(inv, ",TOTAL,{0:F2},{1:F2},{2:F2},{3:F2},{4}",
                    sumFloor, sumPerim, sumWalls, sumFloor, QuoteCsv(dwgName)));

                File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
                roomCount = rows.Count;
                totalAreaM2 = Math.Round(sumFloor, 2);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        public static bool InsertFinishesTableInCad(out int roomCount, out string errorMessage)
        {
            roomCount = 0;
            List<CadRoomPolygon> rooms;
            string units, dwgName;

            if (!CollectMatchedRoomsFromCad(out rooms, out units, out dwgName, out errorMessage))
                return false;

            var rows = ComputeFinishesSchedule(rooms, units, 2.80);
            if (rows.Count == 0)
            {
                errorMessage = "No closed labeled rooms found to create finishes schedule.";
                return false;
            }

            var inv = CultureInfo.InvariantCulture;
            var tableRows = new List<string[]>();
            double sumArea = 0, sumPerim = 0, sumWalls = 0;
            foreach (var r in rows)
            {
                tableRows.Add(new[]
                {
                    r.RoomName,
                    r.FloorAreaM2.ToString("F2", inv),
                    r.PerimeterM.ToString("F2", inv),
                    r.WallPaintAreaM2.ToString("F2", inv),
                    r.CeilingAreaM2.ToString("F2", inv)
                });
                sumArea += r.FloorAreaM2;
                sumPerim += r.PerimeterM;
                sumWalls += r.WallPaintAreaM2;
            }
            tableRows.Add(new[]
            {
                "TOTAL (" + rows.Count + ")",
                sumArea.ToString("F2", inv),
                sumPerim.ToString("F2", inv),
                sumWalls.ToString("F2", inv),
                sumArea.ToString("F2", inv)
            });

            roomCount = rows.Count;
            return InsertNativeTable(
                "ROOM AREA & FINISHES SCHEDULE - " + dwgName,
                new[] { "Room", "Floor (m2)", "Skirting (m)", "Wall Paint (m2)", "Ceiling (m2)" },
                new[] { 16.0, 9.0, 9.5, 10.5, 9.5 },
                tableRows,
                0.0,
                out errorMessage);
        }

        // ==========================================
        // 3. AUTO-NUMBERING & DOOR/COLUMN SCHEDULE
        // ==========================================
        public static List<ScheduleEntryRow> BuildScheduleEntries(
            IEnumerable<CadDoorSwing> doors,
            IEnumerable<CadColumnBox> columns,
            string unitsName)
        {
            var result = new List<ScheduleEntryRow>();
            double factor = CodeProfileCatalog.ResolveUnitToMeters(unitsName);
            if (factor <= 0) factor = 1.0;
            var inv = CultureInfo.InvariantCulture;

            if (doors != null)
            {
                var sortedDoors = new List<CadDoorSwing>();
                foreach (var d in doors)
                {
                    if (d != null && d.Radius * factor >= 0.25) sortedDoors.Add(d);
                }
                sortedDoors.Sort((a, b) =>
                {
                    int yCmp = b.HingeY.CompareTo(a.HingeY);
                    return Math.Abs(a.HingeY - b.HingeY) < 0.5 ? a.HingeX.CompareTo(b.HingeX) : yCmp;
                });

                int dIdx = 1;
                foreach (var d in sortedDoors)
                {
                    double wCm = Math.Round(d.Radius * factor * 100.0);
                    result.Add(new ScheduleEntryRow
                    {
                        Tag = "D" + dIdx++,
                        Category = "Door",
                        SizeSpec = string.Format(inv, "{0:F0} cm ({1:F2}m)", wCm, d.Radius * factor),
                        X = d.MidX,
                        Y = d.MidY
                    });
                }
            }

            if (columns != null)
            {
                var sortedCols = new List<CadColumnBox>();
                foreach (var c in columns)
                {
                    if (c != null && c.WidthRaw * factor >= 0.10 && c.DepthRaw * factor >= 0.10) sortedCols.Add(c);
                }
                sortedCols.Sort((a, b) =>
                {
                    int yCmp = b.CenterY.CompareTo(a.CenterY);
                    return Math.Abs(a.CenterY - b.CenterY) < 0.5 ? a.CenterX.CompareTo(b.CenterX) : yCmp;
                });

                int cIdx = 1;
                foreach (var c in sortedCols)
                {
                    double wCm = Math.Round(c.WidthRaw * factor * 100.0);
                    double dCm = Math.Round(c.DepthRaw * factor * 100.0);
                    result.Add(new ScheduleEntryRow
                    {
                        Tag = "C" + cIdx++,
                        Category = "Column",
                        SizeSpec = string.Format(inv, "{0:F0} x {1:F0} cm", wCm, dCm),
                        X = c.CenterX,
                        Y = c.CenterY
                    });
                }
            }

            return result;
        }

        public static bool AutoNumberAndScheduleInCad(out int doorsTagged, out int colsTagged, out string errorMessage)
        {
            doorsTagged = 0;
            colsTagged = 0;
            errorMessage = string.Empty;

            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active AutoCAD drawing found.";
                return false;
            }

            var doors = new List<CadDoorSwing>();
            var cols = new List<CadColumnBox>();
            string dwgName = string.IsNullOrWhiteSpace(doc.Name) ? "Untitled" : Path.GetFileName(doc.Name);
            string units = doc.Database.Insunits.ToString();

            try
            {
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    var db = doc.Database;
                    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    var modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    foreach (ObjectId id in modelSpace)
                    {
                        var ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        string layUp = (ent.Layer ?? string.Empty).ToUpperInvariant();

                        if (ent is Arc arc && layUp.Contains("DOOR") && arc.Radius > 0)
                        {
                            double midAng = (arc.StartAngle + arc.EndAngle) * 0.5;
                            doors.Add(new CadDoorSwing
                            {
                                HingeX = arc.Center.X,
                                HingeY = arc.Center.Y,
                                Radius = arc.Radius,
                                StartAngleRad = arc.StartAngle,
                                EndAngleRad = arc.EndAngle,
                                MidX = arc.Center.X + arc.Radius * 0.55 * Math.Cos(midAng),
                                MidY = arc.Center.Y + arc.Radius * 0.55 * Math.Sin(midAng)
                            });
                        }
                        else if (layUp.Contains("COL") && !(ent is BlockReference) && ent.Bounds.HasValue)
                        {
                            if (ent is Polyline || ent is Solid)
                            {
                                var b = ent.Bounds.Value;
                                cols.Add(new CadColumnBox
                                {
                                    MinX = b.MinPoint.X,
                                    MinY = b.MinPoint.Y,
                                    MaxX = b.MaxPoint.X,
                                    MaxY = b.MaxPoint.Y
                                });
                            }
                        }
                    }

                    var entries = BuildScheduleEntries(doors, cols, units);
                    if (entries.Count == 0)
                    {
                        errorMessage = "No doors (A-DOOR arcs) or concrete columns (S-COLS) detected to number.";
                        return false;
                    }

                    EnsureLayer(tr, db, "A-DOOR-TAG", 3);
                    EnsureLayer(tr, db, "S-COL-TAG", 1);

                    double factor = CodeProfileCatalog.ResolveUnitToMeters(units);
                    if (factor <= 0) factor = 1.0;
                    double tagH = 0.20 / factor;

                    var tableRows = new List<string[]>();
                    foreach (var entry in entries)
                    {
                        string layer = entry.Category == "Door" ? "A-DOOR-TAG" : "S-COL-TAG";
                        if (entry.Category == "Door") doorsTagged++;
                        else colsTagged++;

                        var tagTxt = new DBText
                        {
                            Position = new Point3d(entry.X, entry.Y, 0),
                            Height = tagH,
                            TextString = entry.Tag,
                            Layer = layer,
                            HorizontalMode = TextHorizontalMode.TextCenter,
                            VerticalMode = TextVerticalMode.TextVerticalMid,
                            AlignmentPoint = new Point3d(entry.X, entry.Y, 0)
                        };
                        modelSpace.AppendEntity(tagTxt);
                        tr.AddNewlyCreatedDBObject(tagTxt, true);

                        tableRows.Add(new[] { entry.Tag, entry.Category, entry.SizeSpec });
                    }

                    tr.Commit();

                    string tblErr;
                    if (!InsertNativeTable(
                        "DOOR & COLUMN SCHEDULE - " + dwgName,
                        new[] { "Tag", "Element", "Dimensions" },
                        new[] { 7.0, 9.0, 14.0 },
                        tableRows,
                        0.0,
                        out tblErr))
                    {
                        errorMessage = "Tags placed, table note: " + tblErr;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        // ==========================================
        // 4. PAPER SPACE SHEET & TITLE BLOCK LAYOUT
        // ==========================================
        public static SheetViewportGeometry ComputeSheetViewportLayout(
            string paperSize,
            double modelMinX,
            double modelMinY,
            double modelMaxX,
            double modelMaxY)
        {
            bool isA1 = string.Equals(paperSize, "A1", StringComparison.OrdinalIgnoreCase);
            double sheetW = isA1 ? 841.0 : 420.0;
            double sheetH = isA1 ? 594.0 : 297.0;
            double margin = isA1 ? 15.0 : 10.0;
            double titleW = isA1 ? 180.0 : 120.0;
            double titleH = isA1 ? 45.0 : 34.0;

            double vpW = sheetW - margin * 2.0 - 16.0;
            double vpH = sheetH - margin * 2.0 - titleH - 14.0;
            double vpCenterX = sheetW * 0.5;
            double vpCenterY = margin + titleH + 8.0 + vpH * 0.5;

            double mW = Math.Max(1.0, modelMaxX - modelMinX);
            double mH = Math.Max(1.0, modelMaxY - modelMinY);
            double mCx = (modelMinX + modelMaxX) * 0.5;
            double mCy = (modelMinY + modelMaxY) * 0.5;

            double aspectVp = vpW / Math.Max(1.0, vpH);
            double fittedHeight = Math.Max(mH * 1.15, (mW * 1.15) / aspectVp);

            // Standard engineering scale estimate (1m = 1000mm on paper)
            double rawScale = (fittedHeight * 1000.0) / Math.Max(1.0, vpH);
            int[] stdScales = new[] { 20, 25, 50, 75, 100, 150, 200, 250, 500, 1000 };
            int chosenScale = 100;
            foreach (int sc in stdScales)
            {
                chosenScale = sc;
                if (sc >= rawScale) break;
            }

            return new SheetViewportGeometry
            {
                SheetW = sheetW,
                SheetH = sheetH,
                Margin = margin,
                TitleBoxW = titleW,
                TitleBoxH = titleH,
                VpCenterX = vpCenterX,
                VpCenterY = vpCenterY,
                VpWidth = vpW,
                VpHeight = vpH,
                ModelCenterX = mCx,
                ModelCenterY = mCy,
                ModelViewHeight = fittedHeight,
                SuggestedScaleDenom = chosenScale
            };
        }

        public static bool CreatePrintLayoutInCad(string paperSize, out string layoutName, out string errorMessage)
        {
            layoutName = string.Empty;
            errorMessage = string.Empty;

            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active AutoCAD drawing found.";
                return false;
            }

            string normalizedPaper = string.Equals(paperSize, "A1", StringComparison.OrdinalIgnoreCase) ? "A1" : "A3";
            string dwgName = string.IsNullOrWhiteSpace(doc.Name) ? "Untitled.dwg" : Path.GetFileName(doc.Name);
            var codeProfile = CodeProfileCatalog.GetProfile(ConfigManager.Current?.BuildingCodeProfile);

            try
            {
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    var db = doc.Database;
                    db.UpdateExt(true);

                    double minX = (db.Extmin.X > -1e10 && db.Extmin.X < 1e10) ? db.Extmin.X : 0.0;
                    double minY = (db.Extmin.Y > -1e10 && db.Extmin.Y < 1e10) ? db.Extmin.Y : 0.0;
                    double maxX = (db.Extmax.X > -1e10 && db.Extmax.X < 1e10 && db.Extmax.X > minX) ? db.Extmax.X : minX + 20.0;
                    double maxY = (db.Extmax.Y > -1e10 && db.Extmax.Y < 1e10 && db.Extmax.Y > minY) ? db.Extmax.Y : minY + 15.0;

                    var geom = ComputeSheetViewportLayout(normalizedPaper, minX, minY, maxX, maxY);

                    var lm = LayoutManager.Current;
                    string baseName = "AI-" + normalizedPaper;
                    layoutName = baseName;
                    int suffix = 2;
                    while (lm.LayoutExists(layoutName))
                    {
                        layoutName = baseName + "-" + suffix++;
                    }

                    ObjectId layoutId = lm.CreateLayout(layoutName);
                    var layout = (Layout)tr.GetObject(layoutId, OpenMode.ForWrite);

                    try
                    {
                        var psv = PlotSettingsValidator.Current;
                        psv.RefreshLists(layout);
                        psv.SetPlotConfigurationName(layout, "DWG To PDF.pc3", null);
                        psv.SetPlotPaperUnits(layout, PlotPaperUnit.Millimeters);
                        psv.SetClosestMediaName(layout, geom.SheetW, geom.SheetH, PlotPaperUnit.Millimeters, true);
                    }
                    catch { }

                    var psBtr = (BlockTableRecord)tr.GetObject(layout.BlockTableRecordId, OpenMode.ForWrite);

                    // Draw double border & Engineering Title Block on Paper Space
                    EnsureLayer(tr, db, "G-ANNO-TTLB", 7);
                    EnsureLayer(tr, db, "G-ANNO-VPRT", 8);

                    AddPaperRect(tr, psBtr, 0, 0, geom.SheetW, geom.SheetH, "G-ANNO-TTLB");
                    AddPaperRect(tr, psBtr, geom.Margin, geom.Margin, geom.SheetW - geom.Margin, geom.SheetH - geom.Margin, "G-ANNO-TTLB");

                    double tbRight = geom.SheetW - geom.Margin;
                    double tbBottom = geom.Margin;
                    double tbLeft = tbRight - geom.TitleBoxW;
                    double tbTop = tbBottom + geom.TitleBoxH;
                    AddPaperRect(tr, psBtr, tbLeft, tbBottom, tbRight, tbTop, "G-ANNO-TTLB");

                    double rowH = geom.TitleBoxH / 3.0;
                    AddPaperLine(tr, psBtr, tbLeft, tbBottom + rowH, tbRight, tbBottom + rowH, "G-ANNO-TTLB");
                    AddPaperLine(tr, psBtr, tbLeft, tbBottom + rowH * 2.0, tbRight, tbBottom + rowH * 2.0, "G-ANNO-TTLB");

                    double pad = 3.0;
                    double th = normalizedPaper == "A1" ? 4.2 : 3.2;
                    AddPaperText(tr, psBtr, tbLeft + pad, tbBottom + rowH * 2.35, th * 1.1, "PROJECT: " + dwgName, "G-ANNO-TTLB");
                    AddPaperText(tr, psBtr, tbLeft + pad, tbBottom + rowH * 1.35, th * 0.9, "CODE: " + codeProfile.ShortBadge + "  |  SCALE ~ 1:" + geom.SuggestedScaleDenom, "G-ANNO-TTLB");
                    AddPaperText(tr, psBtr, tbLeft + pad, tbBottom + rowH * 0.35, th * 0.85, "CAD AI STUDIO PRO — Eng. Michael Elmashat | " + DateTime.Now.ToString("yyyy-MM-dd"), "G-ANNO-TTLB");

                    var vp = new Viewport();
                    vp.SetDatabaseDefaults();
                    vp.CenterPoint = new Point3d(geom.VpCenterX, geom.VpCenterY, 0);
                    vp.Width = geom.VpWidth;
                    vp.Height = geom.VpHeight;
                    vp.Layer = "G-ANNO-VPRT";

                    psBtr.AppendEntity(vp);
                    tr.AddNewlyCreatedDBObject(vp, true);

                    vp.ViewTarget = Point3d.Origin;
                    vp.ViewDirection = Vector3d.ZAxis;
                    vp.ViewCenter = new Point2d(geom.ModelCenterX, geom.ModelCenterY);
                    vp.ViewHeight = geom.ModelViewHeight;
                    vp.On = true;

                    tr.Commit();
                    lm.CurrentLayout = layoutName;
                }

                doc.SendStringToExecute("_ZOOM _E _REGENALL\n", true, false, false);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        // ==========================================
        // SHARED CAD TABLE & DRAWING HELPERS
        // ==========================================
        private static bool InsertNativeTable(
            string title,
            string[] headers,
            double[] colWidthMultipliers,
            List<string[]> rows,
            double yOffsetFactor,
            out string errorMessage)
        {
            errorMessage = string.Empty;
            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active AutoCAD drawing found.";
                return false;
            }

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

                    int colsCount = headers.Length;
                    var table = new Table();
                    table.TableStyle = db.Tablestyle;
                    table.SetSize(rows.Count + 2, colsCount);
                    table.SetRowHeight(textH * 2.2);

                    for (int c = 0; c < colsCount; c++)
                    {
                        table.Columns[c].Width = textH * colWidthMultipliers[c];
                    }

                    double posX = (db.Extmax.X > -1e10 && db.Extmax.X < 1e10) ? db.Extmax.X + textH * 6.0 : 0.0;
                    double posY = (db.Extmax.Y > -1e10 && db.Extmax.Y < 1e10) ? db.Extmax.Y - yOffsetFactor * textH * 30.0 : 0.0;
                    table.Position = new Point3d(posX, posY, 0);

                    table.Cells[0, 0].TextHeight = textH * 1.25;
                    table.Cells[0, 0].TextString = title;

                    for (int c = 0; c < colsCount; c++)
                    {
                        table.Cells[1, c].TextHeight = textH;
                        table.Cells[1, c].TextString = headers[c];
                    }

                    for (int r = 0; r < rows.Count; r++)
                    {
                        for (int c = 0; c < colsCount && c < rows[r].Length; c++)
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

        private static void EnsureLayer(Transaction tr, Database db, string layerName, short colorIdx)
        {
            var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (!lt.Has(layerName))
            {
                lt.UpgradeOpen();
                var ltr = new LayerTableRecord
                {
                    Name = layerName,
                    Color = Color.FromColorIndex(ColorMethod.ByAci, colorIdx)
                };
                lt.Add(ltr);
                tr.AddNewlyCreatedDBObject(ltr, true);
            }
        }

        private static void AddPaperRect(Transaction tr, BlockTableRecord btr, double x1, double y1, double x2, double y2, string layer)
        {
            var pl = new Polyline { Closed = true, Layer = layer };
            pl.AddVertexAt(0, new Point2d(x1, y1), 0, 0, 0);
            pl.AddVertexAt(1, new Point2d(x2, y1), 0, 0, 0);
            pl.AddVertexAt(2, new Point2d(x2, y2), 0, 0, 0);
            pl.AddVertexAt(3, new Point2d(x1, y2), 0, 0, 0);
            btr.AppendEntity(pl);
            tr.AddNewlyCreatedDBObject(pl, true);
        }

        private static void AddPaperLine(Transaction tr, BlockTableRecord btr, double x1, double y1, double x2, double y2, string layer)
        {
            var ln = new Line(new Point3d(x1, y1, 0), new Point3d(x2, y2, 0)) { Layer = layer };
            btr.AppendEntity(ln);
            tr.AddNewlyCreatedDBObject(ln, true);
        }

        private static void AddPaperText(Transaction tr, BlockTableRecord btr, double x, double y, double h, string text, string layer)
        {
            var dt = new DBText
            {
                Position = new Point3d(x, y, 0),
                Height = h,
                TextString = text,
                Layer = layer
            };
            btr.AppendEntity(dt);
            tr.AddNewlyCreatedDBObject(dt, true);
        }

        private static string QuoteCsv(string val)
        {
            if (string.IsNullOrEmpty(val)) return "\"\"";
            return "\"" + val.Replace("\"", "\"\"") + "\"";
        }
    }
}
