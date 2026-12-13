using System;
using System.Collections.Generic;
using System.Linq;

namespace CadAiAssistant
{
    public class CodeProfile
    {
        public string Id { get; set; }
        public string ShortBadge { get; set; }
        public string DisplayNameEn { get; set; }
        public string DisplayNameAr { get; set; }
        public string SummaryEn { get; set; }
        public string SummaryAr { get; set; }
        public double MinServiceDoorM { get; set; }
        public double MinRoomDoorM { get; set; }
        public double MinCorridorWidthM { get; set; }
        public double MinHabitableRoomWidthM { get; set; }
        public double MinHabitableRoomAreaM2 { get; set; }
        public string SystemPromptGuidance { get; set; }
    }

    public static class CodeProfileCatalog
    {
        public static readonly IList<CodeProfile> AllProfiles = new List<CodeProfile>
        {
            new CodeProfile
            {
                Id = "INTL",
                ShortBadge = "🌍 INTL",
                DisplayNameEn = "🌍 International (IEC / ACI 318 / AIA)",
                DisplayNameAr = "🌍 دولي عام (IEC / ACI 318 / AIA)",
                SummaryEn = "AIA CAD layers • Door >= 0.85m (WC >= 0.75m) • ACI 318 / Eurocode 2 • IEC 60364 / NEC.",
                SummaryAr = "طبقات AIA قياسية • باب >= 0.85م (حمام >= 0.75م) • ACI 318 / IEC 60364.",
                MinServiceDoorM = 0.75,
                MinRoomDoorM = 0.85,
                MinCorridorWidthM = 1.00,
                MinHabitableRoomWidthM = 2.20,
                MinHabitableRoomAreaM2 = 6.50,
                SystemPromptGuidance =
@"ACTIVE BUILDING CODE PROFILE: International Multi-Standard (AIA / IEC 60364 / ACI 318)
- Architectural: Double exterior walls 0.25m, partitions 0.12m; habitable doors >= 0.85m, service/WC >= 0.75m, corridors >= 1.00m.
- Structural (ACI 318 / Eurocode 2): Economical RC spans 3.5-6.5m, columns >= 250x250mm aligned on S-GRID, 135-deg seismic hooks.
- Electrical (IEC 60364 / IEC 60617): 230/400V 50Hz default, lighting 10A 3x1.5mm2, power 16A 3x2.5mm2, HVAC/heater 20-32A 3x4-6mm2, 30mA RCD protection."
            },
            new CodeProfile
            {
                Id = "EGYPT",
                ShortBadge = "🇪🇬 ECP",
                DisplayNameEn = "🇪🇬 Egypt (ECP 203 / Law 119 / Egyptian MEP)",
                DisplayNameAr = "🇪🇬 مصر (الكود المصري ECP 203 / قانون 119)",
                SummaryEn = "Law 119 (Room >= 2.50m / 7.5m2, Service shaft >= 2.5x2.5m) • ECP 203 (fcu) • 220/380V 50Hz.",
                SummaryAr = "قانون البناء 119 (غرفة >= 2.5م / 7.5م2، منور خدمة >= 2.5م) • ECP 203 (fcu) • كهرباء 220/380V 50Hz.",
                MinServiceDoorM = 0.75,
                MinRoomDoorM = 0.90,
                MinCorridorWidthM = 1.10,
                MinHabitableRoomWidthM = 2.50,
                MinHabitableRoomAreaM2 = 7.50,
                SystemPromptGuidance =
@"ACTIVE BUILDING CODE PROFILE: Egypt (ECP 203 + Unified Building Law No. 119 + Egyptian Electrical/Plumbing Codes)
- Architectural (Law 119 Regs): Metric meters. Exterior walls 0.25m (full brick), interior 0.12m (half brick). Habitable rooms min width >= 2.50m & min area >= 7.50 m2; kitchens >= 3.00 m2 (width >= 1.50m); bathrooms >= 1.50 m2 (width >= 0.80-1.20m).
- Ventilation / Lightwells (Manwar): Service court (kitchen/bath) min dimension >= 2.50m (area >= 7.50 m2 or H/4 rule); habitable court min dimension >= 3.00m (area >= 10.00 m2).
- Doors & Circulation: Main entrance >= 1.00m, room doors >= 0.90m, bathroom/kitchen doors >= 0.75-0.80m; corridors >= 1.10m; stair flight >= 1.10m (riser <= 0.17m, tread >= 0.27m); typical clear floor height >= 2.70m.
- Structural (ECP 203): Use cubic concrete strength 'fcu' (e.g. fcu=25-35 MPa), steel fy=360/420 MPa (B400DWR), min tied column dim >= 250mm (typical 250x400 to 300x600mm), slab >= 120-150mm, clear cover 25mm slabs/beams, 30mm columns, 50-70mm footings, 135-deg seismic stirrup hooks.
- Electrical (Egyptian Code / IEC 60364): 220/380V 50Hz 3-phase 4-wire, ELCB/RCD 30mA on sockets & wet rooms; lighting 10A MCB (2x1.5+1.5mm2), sockets 16A MCB (2x2.5+2.5mm2, 30cm AFF, waterproof IP44/55 in baths), AC/water heater 20-32A MCB (3x4-6mm2)."
            },
            new CodeProfile
            {
                Id = "SAUDI",
                ShortBadge = "🇸🇦 SBC",
                DisplayNameEn = "🇸🇦 Saudi Arabia (SBC 201 / 304 / 401 / 801)",
                DisplayNameAr = "🇸🇦 السعودية (كود البناء السعودي SBC)",
                SummaryEn = "SBC 201/1101 (Corridor >= 1.12m, Accessible 1.5m WC) • SBC 304 (fc') • SBC 401 SEC 230/400V 60Hz.",
                SummaryAr = "SBC 201 (ممرات >= 1.12م، معايير الوصول 1.5م) • إنشائي SBC 304 • كهرباء 230/400V 60Hz.",
                MinServiceDoorM = 0.80,
                MinRoomDoorM = 0.90,
                MinCorridorWidthM = 1.12,
                MinHabitableRoomWidthM = 2.40,
                MinHabitableRoomAreaM2 = 7.00,
                SystemPromptGuidance =
@"ACTIVE BUILDING CODE PROFILE: Kingdom of Saudi Arabia (Saudi Building Code SBC 201 / 301 / 304 / 401 / 601 / 801 / 1101)
- Architectural (SBC 201 / 1101 / 601-602 Thermal): Metric SI. Insulated exterior envelope walls (0.25-0.30m thermal block/cavity). Habitable room min width >= 2.40m (>= 7.0 m2); doors >= 0.90m (WC >= 0.80m); egress corridors >= 1.12m; universal access WC turning circle 1.50m & ramps <= 1:12 slope; respect male/female majlis privacy zoning when designing villas.
- Fire & Life Safety (SBC 801): Clearly mark fire-rated exit doors, smoke detectors in corridors/bedrooms, and emergency exit/lighting symbols in commercial/multi-family plans.
- Structural (SBC 301 / 304 Concrete): Cylindrical concrete strength fc' (MPa), fy=420 MPa, seismic SDC detailing, min column dimension >= 250-300mm, cover >= 40mm weather-exposed / 75mm against soil.
- Electrical (SBC 401 / SEC Standard): Modern SEC 230/400V 60Hz 3-phase (13A switched BS/SASO sockets or NEMA per project), mandatory 30mA GFCI/RCD on kitchens, baths, garages & outdoors; dedicated isolator circuits for split/package HVAC; AC/water heater 20-32A."
            },
            new CodeProfile
            {
                Id = "USA",
                ShortBadge = "🇺🇸 IBC",
                DisplayNameEn = "🇺🇸 USA (IBC 2021 / ACI 318 / NEC NFPA 70)",
                DisplayNameAr = "🇺🇸 أمريكا (الكود الأمريكي IBC / ACI 318 / NEC)",
                SummaryEn = "IBC/ADA (36\" door, 44\" egress, 60\" turn) • ACI 318 (fc') • NEC (120/208V 60Hz, GFCI/AFCI, 12ft outlets).",
                SummaryAr = "IBC/ADA (باب 91سم، دائرة 152سم) • خرسانة ACI 318 (fc') • كهرباء NEC (120/208V 60Hz).",
                MinServiceDoorM = 0.81,
                MinRoomDoorM = 0.91,
                MinCorridorWidthM = 1.12,
                MinHabitableRoomWidthM = 2.13,
                MinHabitableRoomAreaM2 = 6.50,
                SystemPromptGuidance =
@"ACTIVE BUILDING CODE PROFILE: United States (IBC 2021 / IRC / ADA / ACI 318 / NEC NFPA 70)
- Units & Architectural (IBC 1208 / ADA 2010): Honor active AutoCAD INSUNITS (Feet/Inches or Meters). Habitable room min width >= 7 ft (2.13m), min area >= 70 sq ft (6.50 m2) with primary room >= 120 sq ft (11.15 m2); egress doors >= 36"" (0.91m) [interior clear >= 32"" (0.81m)]; corridors >= 44"" (1.12m) commercial / >= 36"" (0.91m) residential; stairs max 7"" riser / min 11"" tread; show 60"" (1.52m) ADA turning circle in accessible baths.
- Structural (ACI 318 / ASCE 7): Cylinder strength fc' (psi or MPa), Grade 60 (fy=60 ksi / 420 MPa), min column >= 10-12"" (250-300mm), SDC special seismic hoops & boundary elements where applicable.
- Electrical (NEC / NFPA 70): 120/208V or 120/240V / 277/480V 60Hz. Branch circuits 15A (14 AWG) lighting, 20A (12 AWG) general/kitchen/bath small-appliance. Max wall receptacle spacing 12 ft (3.6m, NEC 210.52), kitchen counter spacing <= 4 ft. Mandatory GFCI within 6 ft of sinks/baths/garages/exterior & AFCI in living/bedrooms. Reserve 36"" deep x 30"" wide panel working clearance (NEC 110.26)."
            },
            new CodeProfile
            {
                Id = "UAE",
                ShortBadge = "🇦🇪 DBC",
                DisplayNameEn = "🇦🇪 UAE (Dubai Building Code / DM / DEWA)",
                DisplayNameAr = "🇦🇪 الإمارات (كود دبي DBC / البلدية / DEWA)",
                SummaryEn = "DBC (Corridor >= 1.20m, Universal Access) • UAE Fire Code • DEWA / BS 7671 230/400V 50Hz.",
                SummaryAr = "كود دبي DBC (ممر >= 1.20م، سهولة الوصول) • كود الحريق الإماراتي • كهرباء DEWA 50Hz.",
                MinServiceDoorM = 0.80,
                MinRoomDoorM = 0.90,
                MinCorridorWidthM = 1.20,
                MinHabitableRoomWidthM = 2.50,
                MinHabitableRoomAreaM2 = 9.00,
                SystemPromptGuidance =
@"ACTIVE BUILDING CODE PROFILE: UAE (Dubai Building Code DBC / Al Sa'fat / UAE Fire & Life Safety / DEWA)
- Architectural (DBC): Metric SI. Exterior insulated walls 0.25-0.30m (Al Sa'fat U-value compliance), interior 0.12-0.15m. Habitable room min width >= 2.50m (min bedroom area ~9.0-12.0 m2 per tier), main doors >= 0.90-1.00m, accessible WC >= 0.85-0.90m, internal corridors >= 1.20m, accessible ramps 1:12 & tactile lobby clearances.
- Fire & Life Safety: Rated fire doors at stair cores, fire-rated shaft enclosures, smoke/heat detectors and exit signage on life-safety layouts.
- Structural (DM / BS EN / ACI): Wind & seismic zone 2A detailing, high-durability sulfate/chloride protection (cover >= 50-75mm in substructure), min column >= 250-300mm.
- Electrical (DEWA / BS 7671): 230/400V 50Hz, 30mA ELCB/RCCB for sockets & wet areas (100mA/300mA time-delayed incomer where required), 4mm2 radial or 2.5mm2 ring power circuits, BS 13A switched sockets, weatherproof IP65 outdoor/facade fixtures."
            },
            new CodeProfile
            {
                Id = "EURO",
                ShortBadge = "🇪🇺 EC2",
                DisplayNameEn = "🇪🇺 Europe / UK (Eurocode 2 / BS 7671 / IEC)",
                DisplayNameAr = "🇪🇺 أوروبا وبريطانيا (Eurocode 2 / BS 7671 / IEC)",
                SummaryEn = "Metric SI • Eurocode 2 EN 1992 (fck, S500B/C) • BS 7671 / IEC 60364 (230/400V 50Hz, Type A RCD).",
                SummaryAr = "Eurocode 2 (EN 1992, fck) • كهرباء IEC 60364 / BS 7671 (230/400V 50Hz, RCD).",
                MinServiceDoorM = 0.80,
                MinRoomDoorM = 0.85,
                MinCorridorWidthM = 1.00,
                MinHabitableRoomWidthM = 2.20,
                MinHabitableRoomAreaM2 = 7.00,
                SystemPromptGuidance =
@"ACTIVE BUILDING CODE PROFILE: Europe & UK (Eurocode EN 1990-1998 / Approved Document Part M / IEC 60364 / BS 7671)
- Architectural: Metric SI (mm or m). Clear door leaf >= 0.85m (service >= 0.80m), corridors >= 1.00-1.20m, Part M level-threshold & accessible WC provisions.
- Structural (Eurocode 2 EN 1992-1-1): Cylinder characteristic strength 'fck' (e.g. C25/30, C30/37), B500B/C high-ductility rebar (fyk=500 MPa), durability exposure classes XC1-XS3 concrete cover, Eurocode 8 seismic ductility detailing.
- Electrical (IEC 60364 / BS 7671): 230/400V 50Hz TN-S/TN-C-S, harmonic core colors (Brown/Black/Grey/Blue/Green-Yellow), Type A 30mA RCD/RCBO protection, surge protection SPD Type 2 at MDB."
            }
        };

        public static string NormalizeId(string rawId)
        {
            if (string.IsNullOrWhiteSpace(rawId)) return "INTL";
            string k = rawId.Trim().ToUpperInvariant();
            if (k.Contains("EGYPT") || k.Contains("ECP") || k.Contains("مصر")) return "EGYPT";
            if (k.Contains("SAUDI") || k.Contains("SBC") || k.Contains("سعود")) return "SAUDI";
            if (k.Contains("USA") || k.Contains("IBC") || k.Contains("ACI") || k.Contains("NEC") || k.Contains("امريك") || k.Contains("أمريك")) return "USA";
            if (k.Contains("UAE") || k.Contains("DBC") || k.Contains("DEWA") || k.Contains("DUBAI") || k.Contains("امار") || k.Contains("إمار") || k.Contains("دبي")) return "UAE";
            if (k.Contains("EURO") || k.Contains("EC2") || k.Contains("BS 7671") || k.Contains("BS7671") || k.Contains("اوروب") || k.Contains("أوروب")) return "EURO";
            return "INTL";
        }

        public static CodeProfile GetProfile(string id)
        {
            string norm = NormalizeId(id);
            return AllProfiles.FirstOrDefault(p => string.Equals(p.Id, norm, StringComparison.OrdinalIgnoreCase))
                   ?? AllProfiles[0];
        }

        public static double ResolveUnitToMeters(string unitsName)
        {
            if (string.IsNullOrWhiteSpace(unitsName)) return 0.0;
            string u = unitsName.Trim().ToLowerInvariant();
            if (u.Contains("meter") && !u.Contains("milli") && !u.Contains("centi")) return 1.0;
            if (u.Contains("centi")) return 0.01;
            if (u.Contains("milli")) return 0.001;
            if (u.Contains("feet") || u == "foot" || u == "ft") return 0.3048;
            if (u.Contains("inch")) return 0.0254;
            return 0.0;
        }
    }
}
