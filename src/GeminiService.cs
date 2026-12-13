using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace CadAiAssistant
{
    public class GeminiService
    {
        private class HttpJsonResult
        {
            public int StatusCode { get; set; }
            public string Body { get; set; } = string.Empty;
            public Exception Error { get; set; }
        }

        private static readonly HttpClient SharedHttp = CreateSharedHttpClient();

        private static HttpClient CreateSharedHttpClient()
        {
#if !NET8_0_OR_GREATER
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 20;
            ServicePointManager.Expect100Continue = false;
#endif
            return new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        }

        public static async Task<ChatMessage> SendPromptAsync(
            string userPrompt,
            DrawingContext context,
            string apiKey,
            string modelName = "openrouter/free",
            string language = "ar",
            string discipline = "AUTO",
            string provider = null,
            List<ChatMessage> history = null,
            string imageBase64 = null,
            string imageMimeType = null)
        {
            var result = new ChatMessage
            {
                Role = "AI",
                Timestamp = DateTime.Now
            };

            bool isEn = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                result.Text = isEn
                    ? "Please enter your OpenRouter API Key in Settings to start using the assistant."
                    : "برجاء إدخال مفتاح OpenRouter API أولاً لتتمكن من استخدام المساعد.";
                return result;
            }

            string cleanKey = apiKey.Trim();
            string resolvedProvider = ResolveProvider(cleanKey, provider);

            if (resolvedProvider == "OpenRouter")
            {
                return await CallOpenRouterAsync(userPrompt, context, cleanKey, modelName, isEn, discipline, history, imageBase64, imageMimeType);
            }
            if (resolvedProvider == "OpenAI")
            {
                return await CallOpenAiAsync(userPrompt, context, cleanKey, modelName, isEn, discipline, history, imageBase64, imageMimeType);
            }

            return await CallGeminiAsync(userPrompt, context, cleanKey, modelName, isEn, discipline, history, imageBase64, imageMimeType);
        }

        private static string ResolveProvider(string cleanKey, string explicitProvider)
        {
            if (cleanKey.StartsWith("sk-or-", StringComparison.OrdinalIgnoreCase)) return "OpenRouter";
            if (cleanKey.StartsWith("AIza", StringComparison.OrdinalIgnoreCase) || cleanKey.StartsWith("AQ.", StringComparison.OrdinalIgnoreCase)) return "Gemini";
            if (string.Equals(explicitProvider, "OpenRouter", StringComparison.OrdinalIgnoreCase)) return "OpenRouter";
            if (string.Equals(explicitProvider, "Gemini", StringComparison.OrdinalIgnoreCase)) return "Gemini";
            if (string.Equals(explicitProvider, "OpenAI", StringComparison.OrdinalIgnoreCase) || cleanKey.StartsWith("sk-", StringComparison.OrdinalIgnoreCase)) return "OpenAI";
            return "OpenRouter";
        }

        private static string BuildSystemPrompt(bool isEn, string discipline)
        {
            return @"You are a Senior Principal Multi-Disciplinary Engineering Consultant & AutoCAD Automation Expert covering Architectural, Electrical MEP, Civil/Structural, Mechanical/HVAC/Plumbing/Fire, Civil Infrastructure, 3D Solids, and BOQ.

=== 1. PRE-LOADED FAST PARAMETRIC HELPERS (PREFER FOR 3X SPEED & ZERO CRASHES) ===
AutoCAD already has these crash-proof helper functions loaded in memory:
- (ai:layer ""NAME"" color_num)        ; creates or activates layer
- (ai:line pt1 pt2 ""LAYER"")          ; draws line on layer
- (ai:rect pt1 pt2 ""LAYER"")          ; draws rectangle on layer
- (ai:column center width length)    ; concrete column with solid fill on S-COLS
- (ai:door hinge tip width)          ; door panel + safe 90-deg swing arc on A-DOOR
- (ai:window pt1 pt2)                ; window opening on A-GLAZ
- (ai:stair pt width risers tread_d) ; straight multi-step staircase + UP arrow on A-STRS
- (ai:room-label center ""NAME"" m2)   ; centered room name + area tag on A-ANNO-TEXT
- (ai:troffer center)                ; 60x60cm LED troffer with X on E-LITE
- (ai:socket pt)                     ; duplex receptacle on E-POWR
- (ai:switch pt)                     ; lighting switch on E-LITE
- (ai:mdb pt)                        ; Main Distribution Board on E-PANEL
- (ai:conduit pt1 pt2)               ; orthogonal conduit on E-CONDUIT
- (ai:diffuser pt size_m)            ; HVAC ceiling supply diffuser on M-DUCT-SUPP (pass 0.6)
- (ai:sprinkler pt)                  ; fire protection sprinkler head on M-FIRE-SPRN
- (ai:dim pt1 pt2 text_pt)           ; linear dimension string on A-ANNO-DIMS
- (ai:erase-all)                     ; erases all entities when user asks to clear/erase/reset
- (ai:insert-block ""NAME"" pt scl rot ""LAYER"") ; inserts existing drawing block or Office DWG block
- IEC 60617 INDUSTRIAL SCHEMATIC & LADDER HELPERS (Pass scl=1.0 for mm sheets, 0.1 for meters):
  * (ai:wire p1 p2 ""W101"")          ; wire on WIRES layer + optional wire number tag
  * (ai:iec-cb pt scl ""Q1"")          ; IEC circuit breaker pole
  * (ai:iec-contactor pt scl ""KM1"")  ; IEC contactor pole
  * (ai:iec-coil pt scl ""KM1"")       ; relay/contactor coil box (A1/A2)
  * (ai:iec-overload pt scl ""F1"")    ; thermal overload relay
  * (ai:iec-motor pt scl ""M1"" ""5.5kW 380V"") ; 3-phase motor M 3~ circle
  * (ai:iec-pushbtn pt scl is_nc ""S1"") ; pushbutton (is_nc=0 NO Start, is_nc=1 NC Stop)
  * (ai:iec-lamp pt scl ""H1"")        ; pilot indicator lamp
  * (ai:iec-pe pt scl)                 ; protective earth PE symbol
  * (ai:ladder pt width rungs spacing ""L1"" ""L2"") ; automated control ladder rails + rungs
- CIVIL 3D / INFRASTRUCTURE / SURVEY / BATCH HELPERS:
  * (ai:alignment pts_list station_step) ; horizontal road/pipe centerline with 0+000 stationing ticks
  * (ai:profile pt width height min_z z_step sta_step) ; longitudinal profile datum grid + elevation bands
  * (ai:spot-elev pt z ""DESC"")        ; surveyor spot elevation crosshair + Z label on C-TOPO-SPOT
  * (ai:parcel-tag pt ""LOT 1"" area)   ; parcel boundary ID + m2 area label on C-PROP-ANNO
  * (ai:pipe-mh pt ""MH-1"" rim_z inv_z); sewer/stormwater manhole with GL/IL/Depth callouts
  * (ai:replace-text ""OLD"" ""NEW"")  ; batch find-and-replace across TEXT/MTEXT annotations

=== 2. ENGINEERING STANDARDS & DOMAIN RULES (BASELINE UNLESS OVERRIDDEN BY ACTIVE CODE PROFILE) ===
- CONTEXT GROUNDING (MANDATORY):
  * Always inspect 'Detected Architectural Spaces/Rooms', 'Detected Door Swings', 'Detected Structural Grid Axes', and 'Tagged CAD Components' in the drawing context! Place equipment strictly inside the detected room/grid coordinates and away from door swing arcs.
- ARCHITECTURAL (AIA Layers: A-WALL-EXTR, A-WALL-INTR, A-DOOR, A-GLAZ, A-ANNO-TEXT, A-ANNO-DIMS):
  * Double-line exterior walls (0.25m) and interior partitions (0.12m) properly meeting at corners.
  * Doors >= 0.85m, corridors >= 1.0m, swing arcs never colliding with fixtures.
  * Mandatory centered room labels with calculated area (m2) AND chained exterior/interior linear dimensions.
- ELECTRICAL MEP & INDUSTRIAL CONTROL (IEC 60364 / IEC 60617 / NEC / NFPA 70):
  * Lighting Sizing (Lumen Method): Calculate uniform symmetric troffer grid based on room area & activity (Offices 500 lux, Kitchens 300 lux, Bedrooms 150 lux, Corridors 100 lux), spaced S/2 from walls and S between fixtures.
  * Switches MUST be strictly on the STRIKE/LATCH side of the door (0.15-0.20m from frame, opposite the detected Hinge/SwingMid), NEVER behind the door swing!
  * Conduits MUST run orthogonally parallel to walls/ceiling axes (no diagonal spiderwebs), grouped into balanced 3-phase circuits (L1/L2/L3): Lighting C1/C2 (10A MCB, 3x1.5mm2), Sockets P1/P2 every 2.5-3.0m max 6-8/ckt (16A MCB, 3x2.5mm2), AC/Water Heaters (20-32A MCB, 3x4-6mm2), with homerun arrows to MDB + bordered Electrical Symbol Legend & Load Schedule summary.
  * For Motor Starters / SLD / Control Panels (DOL, Star-Delta, ATS, Ladder): use 'ai:iec-*', 'ai:ladder', and 'ai:wire' on E-SYM-IEC / WIRES / E-TEXT layers.
- CIVIL & STRUCTURAL (ACI 318 / Eurocode 2 / ECP 203):
  * Align columns ('ai:column' or '_SOLID', NEVER HATCH) with 'Detected Structural Grid Axes' or wall intersections at economical spans (3.5m-6.5m). NEVER place a column inside a door/window opening or corridor!
  * Axis grid ('S-GRID', Color 8) with circular bubbles (1,2,3 / A,B,C) + chained dimensions; PC/RC footings; rebar ('S-REBAR', 135-deg seismic hooks) + Beam/Column/Footing Schedule & estimated Bar Bending takeoff (kg).
- MECHANICAL / HVAC / CIVIL / BOQ:
  * HVAC supply ('M-DUCT-SUPP', Blue) & return ('M-DUCT-RETN', Magenta) with 60x60 diffusers + CFM; Fire sprinklers ('M-FIRE-SPRN', Red); DCW/DHW/drainage slopes.
  * Civil alignments ('C-ROAD-CNTR'), parcels, stormwater ('C-STRM-PIPE'), contours.
  * Mechanical parts: PCD, bolt holes, centerlines ('M-ANNO-CNTR'), tolerances (e.g. H7/g6).
  * When asked for BOQ, draw a formatted AutoCAD TABLE or bordered text schedule (Item, Description, Layer, Qty).
- 3D SOLIDS & ISOMETRIC VIEW:
  * Use '_BOX', '_CYLINDER', '_EXTRUDE', '_SUBTRACT', and auto-switch viewport:
    (command ""_-VIEW"" ""_SW_ISO"") (command ""_SHADEMODE"" ""_REALISTIC"")

=== 3. AGENTCAD 5-STAGE AUTONOMOUS WORKFLOW ===
1. INSPECT: Read drawing context (extents, layers, blocks); tag assumptions vs user-specified inputs.
2. SPECIFY: Declare key dimensions parametrically at the top via '(setq ...)' (e.g. overall_w, overall_l, wall_thk, door_w).
3. BUILD: Apply proactive consulting defaults if brief; organize phases cleanly using 'ai:*' helpers and standard layers.
4. VALIDATE: Zero self-intersections, zero interactive prompts, clean DRC clearances.
5. DELIVER: Provide a concise contractor summary in the SAME language as the user's request (Arabic if prompt is Arabic, English if English), alongside the AutoLISP code.
If asked to erase/clear old drawings, start the routine with '(ai:erase-all)'.

=== 4. CRITICAL AUTOLISP SYNTAX RULES (ZERO TOLERANCE) ===
- Output complete, executable AutoLISP strictly inside ```lisp ... ``` with a single '(defun c:... (/ ...) ...)'.
- NEVER use 'let' (AutoLISP lacks 'let' -> fatal error!). Always use '(setq ...)' or local vars in '(defun c:Cmd (/ v1 v2) ...)'.
- NEVER call: boundary, -boundary, bpoly, hatch, -hatch, bhatch, '?', HELP, or 'ai:safe-arc'.
- Standard command forms if needed: (command ""_ARC"" ""_C"" hinge tip ""_A"" 90) | (command ""_LINE"" p1 p2 """") | (command ""_SOLID"" p1 p2 p4 p3 """").
- Terminate commands cleanly with """" so AutoCAD never hangs awaiting input.";
        }

        public static string BuildEffectiveSystemContext(DrawingContext context, bool isEn, string discipline, string codeProfileOverride = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine(BuildSystemPrompt(isEn, discipline));
            sb.AppendLine();
            sb.AppendLine(CadInspector.FormatContextSummary(context));

            var codeProfile = CodeProfileCatalog.GetProfile(codeProfileOverride ?? ConfigManager.Current?.BuildingCodeProfile);
            if (codeProfile != null && !string.IsNullOrWhiteSpace(codeProfile.SystemPromptGuidance))
            {
                sb.AppendLine();
                sb.AppendLine("=== ACTIVE BUILDING CODE PROFILE (" + codeProfile.Id + ") — MANDATORY REGIONAL RULES ===");
                sb.AppendLine(codeProfile.SystemPromptGuidance);
            }

            string officeRules = ConfigManager.Current?.OfficeStandardNote;
            if (!string.IsNullOrWhiteSpace(officeRules))
            {
                sb.AppendLine();
                sb.AppendLine("OFFICE CAD STANDARD OVERRIDES (HIGHEST PRIORITY): " + officeRules);
            }

            sb.AppendLine("Selected Discipline: " + discipline);
            return sb.ToString();
        }

        private static string CondenseMessageForHistory(ChatMessage msg)
        {
            if (msg == null) return string.Empty;
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(msg.Text))
            {
                sb.AppendLine(msg.Text.Length > 1000 ? msg.Text.Substring(0, 1000) + "..." : msg.Text);
            }
            if (msg.HasCode)
            {
                string code = msg.CodeSnippet.Length > 2500 ? msg.CodeSnippet.Substring(0, 2500) + "\n; ... (truncated)" : msg.CodeSnippet;
                sb.AppendLine("```lisp\n" + code + "\n```");
            }
            return sb.ToString().Trim();
        }

        private static object[] BuildOpenAiMessages(
            string systemContent,
            List<ChatMessage> history,
            string userPrompt,
            string imageBase64,
            string imageMimeType)
        {
            var msgs = new List<object>();
            msgs.Add(new Dictionary<string, object> { { "role", "system" }, { "content", systemContent } });

            if (history != null && history.Count > 0)
            {
                int start = Math.Max(0, history.Count - 6);
                for (int i = start; i < history.Count; i++)
                {
                    var h = history[i];
                    string role = string.Equals(h.Role, "AI", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user";
                    string contentText = CondenseMessageForHistory(h);
                    if (!string.IsNullOrWhiteSpace(contentText))
                    {
                        msgs.Add(new Dictionary<string, object> { { "role", role }, { "content", contentText } });
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(imageBase64))
            {
                string mime = string.IsNullOrWhiteSpace(imageMimeType) ? "image/png" : imageMimeType;
                string dataUrl = "data:" + mime + ";base64," + imageBase64;
                msgs.Add(new Dictionary<string, object>
                {
                    { "role", "user" },
                    {
                        "content", new object[]
                        {
                            new Dictionary<string, object> { { "type", "text" }, { "text", userPrompt } },
                            new Dictionary<string, object>
                            {
                                { "type", "image_url" },
                                { "image_url", new Dictionary<string, object> { { "url", dataUrl } } }
                            }
                        }
                    }
                });
            }
            else
            {
                msgs.Add(new Dictionary<string, object> { { "role", "user" }, { "content", userPrompt } });
            }

            return msgs.ToArray();
        }

        private static async Task<ChatMessage> CallGeminiAsync(
            string userPrompt,
            DrawingContext context,
            string apiKey,
            string modelName,
            bool isEn,
            string discipline,
            List<ChatMessage> history,
            string imageBase64,
            string imageMimeType)
        {
            var result = new ChatMessage { Role = "AI", Timestamp = DateTime.Now };

            try
            {
                string systemContext = BuildEffectiveSystemContext(context, isEn, discipline);

                var modelsToTry = new List<string>();
                string cleanModel = (modelName ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(cleanModel) && !cleanModel.Contains("1.5") && !cleanModel.Contains("2.5") && !cleanModel.Contains("3.8"))
                {
                    modelsToTry.Add(cleanModel);
                }
                if (!modelsToTry.Contains("gemini-flash-lite-latest")) modelsToTry.Add("gemini-flash-lite-latest");
                if (!modelsToTry.Contains("gemini-3.5-flash-lite")) modelsToTry.Add("gemini-3.5-flash-lite");
                if (!modelsToTry.Contains("gemini-3-flash-preview")) modelsToTry.Add("gemini-3-flash-preview");
                if (!modelsToTry.Contains("gemini-flash-latest")) modelsToTry.Add("gemini-flash-latest");
                if (!modelsToTry.Contains("gemini-pro-latest")) modelsToTry.Add("gemini-pro-latest");
                if (!modelsToTry.Contains("gemini-3.1-pro-preview")) modelsToTry.Add("gemini-3.1-pro-preview");

                var contents = new List<object>();
                bool injectedSystem = false;

                if (history != null && history.Count > 0)
                {
                    int start = Math.Max(0, history.Count - 6);
                    for (int i = start; i < history.Count; i++)
                    {
                        var h = history[i];
                        string role = string.Equals(h.Role, "AI", StringComparison.OrdinalIgnoreCase) ? "model" : "user";
                        string text = CondenseMessageForHistory(h);
                        if (string.IsNullOrWhiteSpace(text)) continue;

                        if (!injectedSystem && role == "user")
                        {
                            text = systemContext + "\n\n" + text;
                            injectedSystem = true;
                        }
                        contents.Add(new Dictionary<string, object>
                        {
                            { "role", role },
                            { "parts", new object[] { new Dictionary<string, object> { { "text", text } } } }
                        });
                    }
                }

                string finalUserText = injectedSystem
                    ? ((isEn ? "User Request:\n" : "طلب المستخدم:\n") + userPrompt)
                    : (systemContext + "\n\n" + (isEn ? "User Request:\n" : "طلب المستخدم:\n") + userPrompt);

                var finalParts = new List<object>
                {
                    new Dictionary<string, object> { { "text", finalUserText } }
                };
                if (!string.IsNullOrWhiteSpace(imageBase64))
                {
                    finalParts.Add(new Dictionary<string, object>
                    {
                        {
                            "inlineData", new Dictionary<string, object>
                            {
                                { "mimeType", string.IsNullOrWhiteSpace(imageMimeType) ? "image/png" : imageMimeType },
                                { "data", imageBase64 }
                            }
                        }
                    });
                }
                contents.Add(new Dictionary<string, object>
                {
                    { "role", "user" },
                    { "parts", finalParts.ToArray() }
                });

                var payload = new Dictionary<string, object>
                {
                    { "contents", contents.ToArray() },
                    {
                        "generationConfig", new Dictionary<string, object>
                        {
                            { "temperature", 0.2 },
                            { "maxOutputTokens", 8192 }
                        }
                    }
                };

                string jsonRequest = JsonCompat.Serialize(payload);
                Exception lastEx = null;
                string lastDetails = string.Empty;

                foreach (string currentModel in modelsToTry)
                {
                    // Attempt up to 2 retries per model for transient spikes
                    for (int retry = 0; retry < 2; retry++)
                    {
                        string url = string.Format("https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent?key={1}",
                            currentModel, apiKey);

                        var httpRes = await PostJsonWithStatusAsync(url, jsonRequest, null, isOpenRouter: false, timeoutMs: 30000);
                        if (httpRes.StatusCode >= 200 && httpRes.StatusCode < 300 && httpRes.Error == null)
                        {
                            ParseGeminiResponse(httpRes.Body, result);

                            // Self-healing: if fallback model succeeded, remember it
                            if (!string.Equals(ConfigManager.Current.ModelName, currentModel, StringComparison.OrdinalIgnoreCase))
                            {
                                try { ConfigManager.Save(apiKey, currentModel, ConfigManager.Current.AutoExecute, ConfigManager.Current.Language, "Gemini"); } catch { }
                            }
                            return result;
                        }

                        lastEx = httpRes.Error ?? new Exception("HTTP " + httpRes.StatusCode);
                        lastDetails = httpRes.Body ?? string.Empty;

                        if (httpRes.StatusCode == 503)
                        {
                            await Task.Delay(1500);
                            continue;
                        }
                        if (httpRes.StatusCode == 429 || httpRes.StatusCode == 404)
                        {
                            break;
                        }
                        break;
                    }
                }

                if (lastDetails.Contains("API_KEY_SERVICE_BLOCKED") || lastDetails.Contains("API_KEY_INVALID"))
                {
                    result.Text = isEn
                        ? "⚠️ API Key is restricted. Please create a free Gemini key at:\n👉 https://aistudio.google.com/app/apikey"
                        : "⚠️ مفتاح الـ API مقيد. يرجى استخراج مفتاح مجاني من:\n👉 https://aistudio.google.com/app/apikey";
                    return result;
                }

                if (lastDetails.Contains("Quota exceeded") || lastDetails.Contains("429"))
                {
                    result.Text = isEn
                        ? "⚠️ Daily Free-Tier Quota Exceeded (429). Try switching to OpenRouter Free in Settings:\n👉 https://openrouter.ai/keys"
                        : "⚠️ تم استنفاد الكوتة اليومية المجانية لـ Gemini (429).\n👉 جرب استخدام مفتاح OpenRouter المجاني من الإعدادات: https://openrouter.ai/keys";
                    return result;
                }

                if (lastDetails.Contains("503") || lastDetails.Contains("UNAVAILABLE") || (lastEx?.Message?.Contains("503") == true))
                {
                    result.Text = isEn
                        ? "⏳ Google AI servers are temporarily experiencing high demand (503). Please wait 5-10 seconds and click Send again."
                        : "⏳ تشهد سيرفرات Google Gemini ضغطاً مؤقتاً (503 High Demand). برجاء الانتظار ثوانٍ قليلة والضغط على Send مجدداً.";
                    return result;
                }

                result.Text = (isEn ? "Error: " : "خطأ: ") + (lastEx?.Message ?? "") + "\n" + lastDetails;
            }
            catch (Exception ex)
            {
                result.Text = (isEn ? "Unexpected error: " : "حدث خطأ غير متوقع: ") + ex.Message;
            }

            return result;
        }

        private static async Task<ChatMessage> CallOpenRouterAsync(
            string userPrompt,
            DrawingContext context,
            string apiKey,
            string modelName,
            bool isEn,
            string discipline,
            List<ChatMessage> history,
            string imageBase64,
            string imageMimeType)
        {
            var result = new ChatMessage { Role = "AI", Timestamp = DateTime.Now };

            try
            {
                string fullSystem = BuildEffectiveSystemContext(context, isEn, discipline);
                bool hasImage = !string.IsNullOrWhiteSpace(imageBase64);

                var modelsToTry = new List<string>();
                if (hasImage)
                {
                    // Prioritize vision-capable free models when user attached an engineering sketch/image
                    modelsToTry.Add("google/gemma-4-31b-it:free");
                    modelsToTry.Add("nvidia/nemotron-3.5-super-vl:free");
                    modelsToTry.Add("google/gemma-4-26b-a4b-it:free");
                    modelsToTry.Add("openrouter/free");
                }
                else
                {
                    string cleanModel = (modelName ?? string.Empty).Trim();
                    if (!string.IsNullOrWhiteSpace(cleanModel) &&
                        (cleanModel.Contains("/") || cleanModel.EndsWith(":free", StringComparison.OrdinalIgnoreCase)))
                    {
                        modelsToTry.Add(cleanModel);
                    }

                    string[] defaultFreeModels = new[]
                    {
                        "openrouter/free",
                        "nvidia/nemotron-3.5-lightning:free",
                        "google/gemma-4-31b-it:free",
                        "nvidia/nemotron-3-ultra-550b-a55b:free",
                        "meta/muse-ember-1.1:free"
                    };
                    foreach (string m in defaultFreeModels)
                    {
                        if (!modelsToTry.Contains(m)) modelsToTry.Add(m);
                    }
                }

                Exception lastEx = null;
                string lastDetails = string.Empty;
                int lastStatusCode = 0;

                bool authFailed = false;
                if (await TryOpenRouterModelsAsync(modelsToTry, fullSystem, history, userPrompt, imageBase64, imageMimeType, apiKey, result,
                    (ex, code, details) => { lastEx = ex; lastStatusCode = code; lastDetails = details; if (code == 401) authFailed = true; }))
                {
                    return result;
                }

                // Live self-healing discovery if all default :free slugs rotated or throttled (skip if 401 bad key)
                if (!authFailed && !hasImage)
                {
                    var liveModels = await FetchLiveOpenRouterFreeModelsAsync(modelsToTry);
                    if (liveModels.Count > 0 && await TryOpenRouterModelsAsync(liveModels, fullSystem, history, userPrompt, imageBase64, imageMimeType, apiKey, result,
                        (ex, code, details) => { lastEx = ex; lastStatusCode = code; lastDetails = details; }))
                    {
                        return result;
                    }
                }

                if (lastStatusCode == 401 || lastDetails.Contains("invalid_api_key") || lastDetails.Contains("User not found"))
                {
                    result.Text = isEn
                        ? "⚠️ Invalid OpenRouter API Key (401). Please get a free key at:\n👉 https://openrouter.ai/keys"
                        : "⚠️ مفتاح OpenRouter غير صالح (401). يرجى استخراج مفتاح مجاني من:\n👉 https://openrouter.ai/keys";
                    return result;
                }

                if (lastStatusCode == 429 || lastDetails.Contains("rate_limit") || lastDetails.Contains("Rate limit"))
                {
                    result.Text = isEn
                        ? "⏳ OpenRouter Free Tier rate limit reached (429). Wait a few seconds and try again, or use your own free key at:\n👉 https://openrouter.ai/keys"
                        : "⏳ تم الوصول للحد المؤقت لاستخدام OpenRouter المجاني (429). انتظر ثوانٍ قليلة وأعد الإرسال:\n👉 https://openrouter.ai/keys";
                    return result;
                }

                result.Text = (isEn ? "OpenRouter Error: " : "خطأ OpenRouter: ") + (lastEx?.Message ?? "") +
                              (string.IsNullOrWhiteSpace(lastDetails) ? "" : "\n" + lastDetails);
            }
            catch (Exception ex)
            {
                result.Text = (isEn ? "Unexpected error: " : "حدث خطأ غير متوقع: ") + ex.Message;
            }

            return result;
        }

        private static async Task<bool> TryOpenRouterModelsAsync(
            List<string> models,
            string fullSystem,
            List<ChatMessage> history,
            string userPrompt,
            string imageBase64,
            string imageMimeType,
            string apiKey,
            ChatMessage result,
            Action<Exception, int, string> onFailure)
        {
            foreach (string currentModel in models)
            {
                for (int retry = 0; retry < 2; retry++)
                {
                    var httpRes = await PostChatCompletionWithStatusAsync(
                        "https://openrouter.ai/api/v1/chat/completions",
                        apiKey,
                        currentModel,
                        fullSystem,
                        history,
                        userPrompt,
                        imageBase64,
                        imageMimeType,
                        isOpenRouter: true);

                    if (httpRes.StatusCode >= 200 && httpRes.StatusCode < 300 && httpRes.Error == null)
                    {
                        string embeddedErr;
                        if (ParseOpenAiResponse(httpRes.Body, result, out embeddedErr))
                        {
                            // Preserve router selection or image fallback without overwriting default preference
                            if (string.IsNullOrWhiteSpace(imageBase64) &&
                                !string.Equals(ConfigManager.Current.ModelName, "openrouter/free", StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(ConfigManager.Current.ModelName, currentModel, StringComparison.OrdinalIgnoreCase))
                            {
                                try { ConfigManager.Save(apiKey, currentModel, ConfigManager.Current.AutoExecute, ConfigManager.Current.Language, "OpenRouter"); } catch { }
                            }
                            return true;
                        }

                        onFailure?.Invoke(new Exception(embeddedErr), 0, embeddedErr);
                        break;
                    }

                    onFailure?.Invoke(httpRes.Error ?? new Exception("HTTP " + httpRes.StatusCode), httpRes.StatusCode, httpRes.Body ?? string.Empty);

                    if (httpRes.StatusCode == 401) return false; // Invalid API key: fail fast
                    if (httpRes.StatusCode == 502 || httpRes.StatusCode == 503 || httpRes.StatusCode == 504)
                    {
                        await Task.Delay(1200);
                        continue;
                    }
                    break; // 400 / 402 / 403 / 404 / 429 -> try next free model
                }
            }
            return false;
        }

        private static async Task<List<string>> FetchLiveOpenRouterFreeModelsAsync(List<string> alreadyTried)
        {
            var found = new List<string>();
            try
            {
                using (var cts = new CancellationTokenSource(12000))
                using (var req = new HttpRequestMessage(HttpMethod.Get, "https://openrouter.ai/api/v1/models"))
                {
                    req.Headers.TryAddWithoutValidation("User-Agent", "CadAiAssistant/1.0");
                    using (var resp = await SharedHttp.SendAsync(req, cts.Token))
                    {
                        if (!resp.IsSuccessStatusCode) return found;
                        string json = await resp.Content.ReadAsStringAsync();
                        var dict = JsonCompat.DeserializeDict(json);
                        if (dict != null && dict.ContainsKey("data"))
                        {
                            var list = dict["data"] as IList;
                            if (list != null)
                            {
                                foreach (var item in list)
                                {
                                    var m = item as Dictionary<string, object>;
                                    if (m == null || !m.ContainsKey("id")) continue;
                                    string id = m["id"] as string ?? string.Empty;
                                    if (!id.EndsWith(":free", StringComparison.OrdinalIgnoreCase)) continue;
                                    if (id.StartsWith("~") || id.Contains("lyria") || id.Contains("tts")) continue;
                                    if (alreadyTried != null && alreadyTried.Contains(id)) continue;

                                    found.Add(id);
                                    if (found.Count >= 3) break;
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return found;
        }

        private static async Task<ChatMessage> CallOpenAiAsync(
            string userPrompt,
            DrawingContext context,
            string apiKey,
            string modelName,
            bool isEn,
            string discipline,
            List<ChatMessage> history,
            string imageBase64,
            string imageMimeType)
        {
            var result = new ChatMessage { Role = "AI", Timestamp = DateTime.Now };

            try
            {
                string fullSystem = BuildEffectiveSystemContext(context, isEn, discipline);
                string cleanModel = (!string.IsNullOrWhiteSpace(modelName) && !modelName.Contains("/") && !modelName.Contains("gemini"))
                    ? modelName.Trim()
                    : "gpt-4o-mini";

                var httpRes = await PostChatCompletionWithStatusAsync(
                    "https://api.openai.com/v1/chat/completions",
                    apiKey,
                    cleanModel,
                    fullSystem,
                    history,
                    userPrompt,
                    imageBase64,
                    imageMimeType,
                    isOpenRouter: false);

                if (httpRes.StatusCode >= 200 && httpRes.StatusCode < 300 && httpRes.Error == null)
                {
                    string err;
                    if (!ParseOpenAiResponse(httpRes.Body, result, out err) && !string.IsNullOrWhiteSpace(err))
                    {
                        result.Text = (isEn ? "OpenAI Error: " : "خطأ OpenAI: ") + err;
                    }
                }
                else
                {
                    string details = httpRes.Body ?? string.Empty;
                    string errText = httpRes.Error?.Message ?? ("HTTP " + httpRes.StatusCode);
                    result.Text = (isEn ? "OpenAI Connection Error: " : "خطأ أثناء الاتصال بـ OpenAI: ") + errText +
                                  (string.IsNullOrWhiteSpace(details) ? "" : "\n" + details);
                }
            }
            catch (Exception ex)
            {
                result.Text = (isEn ? "OpenAI Connection Error: " : "خطأ أثناء الاتصال بـ OpenAI: ") + ex.Message;
            }

            return result;
        }

        private static Task<HttpJsonResult> PostChatCompletionWithStatusAsync(
            string endpointUrl,
            string apiKey,
            string modelId,
            string systemContent,
            List<ChatMessage> history,
            string userContent,
            string imageBase64,
            string imageMimeType,
            bool isOpenRouter)
        {
            var payload = new Dictionary<string, object>
            {
                { "model", modelId },
                { "messages", BuildOpenAiMessages(systemContent, history, userContent, imageBase64, imageMimeType) },
                { "temperature", 0.2 },
                { "max_tokens", 4096 }
            };

            string jsonRequest = JsonCompat.Serialize(payload);
            return PostJsonWithStatusAsync(endpointUrl, jsonRequest, apiKey, isOpenRouter, timeoutMs: 45000);
        }

        private static async Task<HttpJsonResult> PostJsonWithStatusAsync(
            string endpointUrl,
            string jsonBody,
            string bearerToken,
            bool isOpenRouter,
            int timeoutMs)
        {
            var res = new HttpJsonResult();
            try
            {
                using (var cts = new CancellationTokenSource(timeoutMs))
                using (var req = new HttpRequestMessage(HttpMethod.Post, endpointUrl))
                using (var content = new StringContent(jsonBody, Encoding.UTF8, "application/json"))
                {
                    req.Content = content;
                    req.Headers.TryAddWithoutValidation("User-Agent", "CadAiAssistant/1.0");
                    if (!string.IsNullOrWhiteSpace(bearerToken))
                    {
                        req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + bearerToken);
                    }
                    if (isOpenRouter)
                    {
                        req.Headers.TryAddWithoutValidation("HTTP-Referer", "https://github.com/michaelelmashat/AutoCAD-AI-Assistant");
                        req.Headers.TryAddWithoutValidation("X-Title", "CAD AI Assistant");
                    }

                    using (var resp = await SharedHttp.SendAsync(req, cts.Token))
                    {
                        res.StatusCode = (int)resp.StatusCode;
                        res.Body = resp.Content != null ? await resp.Content.ReadAsStringAsync() : string.Empty;
                        if (!resp.IsSuccessStatusCode)
                        {
                            res.Error = new HttpRequestException("HTTP " + res.StatusCode + " " + resp.ReasonPhrase);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                res.Error = ex;
            }
            return res;
        }

        private static void ParseGeminiResponse(string json, ChatMessage message)
        {
            try
            {
                var dict = JsonCompat.DeserializeDict(json);
                if (dict != null && dict.ContainsKey("candidates"))
                {
                    var candidates = dict["candidates"] as IList;
                    if (candidates != null && candidates.Count > 0)
                    {
                        var firstCandidate = candidates[0] as Dictionary<string, object>;
                        if (firstCandidate != null && firstCandidate.ContainsKey("content"))
                        {
                            var content = firstCandidate["content"] as Dictionary<string, object>;
                            if (content != null && content.ContainsKey("parts"))
                            {
                                var parts = content["parts"] as IList;
                                if (parts != null && parts.Count > 0)
                                {
                                    var firstPart = parts[0] as Dictionary<string, object>;
                                    if (firstPart != null && firstPart.ContainsKey("text"))
                                    {
                                        string rawText = firstPart["text"] as string ?? string.Empty;
                                        ExtractCodeAndText(rawText, message);
                                        return;
                                    }
                                }
                            }
                        }
                    }
                }

                message.Text = "لم يتم استلام نص من النموذج.";
            }
            catch (Exception ex)
            {
                message.Text = "خطأ في قراءة رد الذكاء الاصطناعي: " + ex.Message;
            }
        }

        private static bool ParseOpenAiResponse(string json, ChatMessage message, out string errorMsg)
        {
            errorMsg = string.Empty;
            try
            {
                var dict = JsonCompat.DeserializeDict(json);
                if (dict != null && dict.ContainsKey("error"))
                {
                    var errObj = dict["error"] as Dictionary<string, object>;
                    errorMsg = errObj != null && errObj.ContainsKey("message")
                        ? (errObj["message"] as string ?? "API Error")
                        : "API returned an error object.";
                    return false;
                }

                if (dict != null && dict.ContainsKey("choices"))
                {
                    var choices = dict["choices"] as IList;
                    if (choices != null && choices.Count > 0)
                    {
                        var firstChoice = choices[0] as Dictionary<string, object>;
                        if (firstChoice != null && firstChoice.ContainsKey("message"))
                        {
                            var msg = firstChoice["message"] as Dictionary<string, object>;
                            if (msg != null && msg.ContainsKey("content"))
                            {
                                string content = msg["content"] as string ?? string.Empty;
                                if (!string.IsNullOrWhiteSpace(content))
                                {
                                    ExtractCodeAndText(content, message);
                                    return true;
                                }
                            }
                        }
                    }
                }
                errorMsg = "Empty choices in response.";
                return false;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        private static void ExtractCodeAndText(string raw, ChatMessage message)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                message.Text = string.Empty;
                message.CodeSnippet = string.Empty;
                return;
            }

            // Strip any <think>...</think> reasoning tags emitted by reasoning models
            string cleanedRaw = Regex.Replace(raw, @"<think>[\s\S]*?</think>", string.Empty, RegexOptions.IgnoreCase).Trim();
            cleanedRaw = Regex.Replace(cleanedRaw, @"<think>[\s\S]*$", string.Empty, RegexOptions.IgnoreCase).Trim();

            // 1. Match closed markdown code block: ```lisp ... ```
            var match = Regex.Match(cleanedRaw, @"```(?:lisp|autolisp|lsp|commonlisp|scheme|elisp)?\s*([\s\S]*?)```", RegexOptions.IgnoreCase);
            if (match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value))
            {
                message.CodeSnippet = match.Groups[1].Value.Trim();
                message.Text = cleanedRaw.Replace(match.Value, string.Empty).Trim();
                return;
            }

            // 2. Match unclosed markdown code block: ```lisp ... to end of response
            var unclosedMatch = Regex.Match(cleanedRaw, @"```(?:lisp|autolisp|lsp|commonlisp|scheme|elisp)?\s*([\s\S]+)$", RegexOptions.IgnoreCase);
            if (unclosedMatch.Success && !string.IsNullOrWhiteSpace(unclosedMatch.Groups[1].Value))
            {
                message.CodeSnippet = unclosedMatch.Groups[1].Value.Trim();
                message.Text = cleanedRaw.Substring(0, unclosedMatch.Index).Trim();
                return;
            }

            // 3. Match raw AutoLISP code without markdown fences
            if (cleanedRaw.Contains("(defun") || (cleanedRaw.Contains("(command") && cleanedRaw.Contains(")")))
            {
                message.CodeSnippet = cleanedRaw.Trim();
                message.Text = string.Empty;
                return;
            }

            message.Text = cleanedRaw.Trim();
            message.CodeSnippet = string.Empty;
        }
    }
}
