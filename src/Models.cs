using System;
using System.Collections.Generic;

namespace CadAiAssistant
{
    public class PluginConfig
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Provider { get; set; } = "OpenRouter"; // "OpenRouter", "Gemini", "OpenAI"
        public string ModelName { get; set; } = "openrouter/free";
        public bool AutoExecute { get; set; } = true;
        public bool SmartZoom { get; set; } = true;
        public string Language { get; set; } = "en"; // "ar" or "en"
        public string OfficeBlocksPath { get; set; } = string.Empty;
        public string OfficeStandardNote { get; set; } = string.Empty;
        public string BuildingCodeProfile { get; set; } = "INTL"; // "INTL", "EGYPT", "SAUDI", "USA", "UAE", "EURO"
    }

    public class ChatMessage
    {
        public string Role { get; set; } = "User"; // "User" or "AI"
        public string Text { get; set; } = string.Empty;
        public string CodeSnippet { get; set; } = string.Empty;
        public string ImageLabel { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public bool HasCode => !string.IsNullOrWhiteSpace(CodeSnippet);
        public bool HasImage => !string.IsNullOrWhiteSpace(ImageLabel);
    }

    public class DrawingContext
    {
        public string DrawingName { get; set; } = string.Empty;
        public string Units { get; set; } = "Millimeters";
        public List<string> Layers { get; set; } = new List<string>();
        public Dictionary<string, int> BlockCounts { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> SelectedBlockCounts { get; set; } = new Dictionary<string, int>();
        public int SelectedCount { get; set; } = 0;
        public List<string> SelectedDetails { get; set; } = new List<string>();
        public List<string> AvailableOfficeBlocks { get; set; } = new List<string>();
        public List<string> DetectedRooms { get; set; } = new List<string>();
        public List<string> DetectedDoors { get; set; } = new List<string>();
        public List<string> StructuralGrids { get; set; } = new List<string>();
        public List<string> ElectricalComponents { get; set; } = new List<string>();
        public List<string> XrefNames { get; set; } = new List<string>();
        public string Extents { get; set; } = string.Empty;
        public bool HasGeometry { get; set; } = false;
    }

    public class DrawingAuditReport
    {
        public string DrawingName { get; set; } = string.Empty;
        public string Units { get; set; } = string.Empty;
        public int TotalEntities { get; set; }
        public int ZeroLayerCount { get; set; }
        public int ZeroLengthCount { get; set; }
        public int EmptyTextCount { get; set; }
        public int DuplicateBlockCount { get; set; }
        public int UnusedLayerCount { get; set; }
        public int DimensionCount { get; set; }
        public int TextCount { get; set; }
        public int BlockRefCount { get; set; }
        public bool HasUndefinedUnits { get; set; }
        public string CodeProfileId { get; set; } = "INTL";
        public string CodeProfileLabel { get; set; } = string.Empty;
        public bool CodeChecksEvaluated { get; set; }
        public List<string> CodeWarnings { get; set; } = new List<string>();
        public List<string> ClashWarnings { get; set; } = new List<string>();
        public bool HasFixableIssues => ZeroLengthCount > 0 || EmptyTextCount > 0 || DuplicateBlockCount > 0 || UnusedLayerCount > 0;
    }

    public class RoomDimensionSample
    {
        public string Label { get; set; } = string.Empty;
        public double WidthRaw { get; set; }
        public double DepthRaw { get; set; }
        public double AreaRaw { get; set; }
    }

    public class CadColumnBox
    {
        public double MinX { get; set; }
        public double MinY { get; set; }
        public double MaxX { get; set; }
        public double MaxY { get; set; }
        public double WidthRaw => Math.Max(0, MaxX - MinX);
        public double DepthRaw => Math.Max(0, MaxY - MinY);
        public double CenterX => (MinX + MaxX) * 0.5;
        public double CenterY => (MinY + MaxY) * 0.5;
    }

    public class CadDoorSwing
    {
        public double HingeX { get; set; }
        public double HingeY { get; set; }
        public double Radius { get; set; }
        public double StartAngleRad { get; set; }
        public double EndAngleRad { get; set; }
        public double MidX { get; set; }
        public double MidY { get; set; }
    }

    public class CadFixtureMarker
    {
        public string Kind { get; set; } = "Switch"; // "Switch" or "Troffer"
        public double X { get; set; }
        public double Y { get; set; }
    }

    public class CadRoomPolygon
    {
        public string Label { get; set; } = string.Empty;
        public double WidthRaw { get; set; }
        public double DepthRaw { get; set; }
        public double AreaRaw { get; set; }
        public double PerimeterRaw { get; set; }
        public List<double> PolyX { get; set; } = new List<double>();
        public List<double> PolyY { get; set; } = new List<double>();
    }

    public class FinishScheduleRow
    {
        public string RoomName { get; set; } = string.Empty;
        public double FloorAreaM2 { get; set; }
        public double PerimeterM { get; set; }
        public double WallPaintAreaM2 { get; set; }
        public double CeilingAreaM2 { get; set; }
    }

    public class ScheduleEntryRow
    {
        public string Tag { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; // "Door" or "Column"
        public string SizeSpec { get; set; } = string.Empty;
        public double X { get; set; }
        public double Y { get; set; }
    }

    public class MacroEntry
    {
        public string Name { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}
