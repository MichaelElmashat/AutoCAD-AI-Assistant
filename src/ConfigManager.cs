using System;
using System.IO;

namespace CadAiAssistant
{
    public static class ConfigManager
    {
        public static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CadAiAssistant"
        );
        public static readonly string MacrosDir = Path.Combine(ConfigDir, "Macros");
        private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");

        public static PluginConfig Current { get; private set; } = new PluginConfig();

        static ConfigManager()
        {
            Load();
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var cfg = JsonCompat.Deserialize<PluginConfig>(json);
                    if (cfg != null)
                    {
                        Current = cfg;
                        bool changed = false;

                        if (string.IsNullOrWhiteSpace(Current.Provider))
                        {
                            Current.Provider = InferProviderFromKey(Current.ApiKey);
                            changed = true;
                        }

                        string normCode = CodeProfileCatalog.NormalizeId(Current.BuildingCodeProfile);
                        if (!string.Equals(Current.BuildingCodeProfile, normCode, StringComparison.Ordinal))
                        {
                            Current.BuildingCodeProfile = normCode;
                            changed = true;
                        }

                        if (Current.Provider == "OpenRouter" && (string.IsNullOrWhiteSpace(Current.ModelName) || !Current.ModelName.Contains("/")))
                        {
                            Current.ModelName = "openrouter/free";
                            changed = true;
                        }
                        else if (Current.Provider == "Gemini" && (string.IsNullOrWhiteSpace(Current.ModelName) || Current.ModelName.Contains("2.5") || Current.ModelName.Contains("3.8")))
                        {
                            Current.ModelName = "gemini-flash-lite-latest";
                            changed = true;
                        }

                        if (changed)
                        {
                            Save(Current.ApiKey, Current.ModelName, Current.AutoExecute, Current.Language, Current.Provider, Current.SmartZoom, Current.OfficeBlocksPath, Current.OfficeStandardNote, Current.BuildingCodeProfile);
                        }
                        return;
                    }
                }
            }
            catch { }

            Current = new PluginConfig();
        }

        public static string InferProviderFromKey(string apiKey)
        {
            string k = (apiKey ?? string.Empty).Trim();
            if (k.StartsWith("sk-or-", StringComparison.OrdinalIgnoreCase)) return "OpenRouter";
            if (k.StartsWith("AIza", StringComparison.OrdinalIgnoreCase) || k.StartsWith("AQ.", StringComparison.OrdinalIgnoreCase)) return "Gemini";
            if (k.StartsWith("sk-", StringComparison.OrdinalIgnoreCase)) return "OpenAI";
            return "OpenRouter";
        }

        public static void Save(
            string apiKey,
            string model = "openrouter/free",
            bool autoExecute = true,
            string language = "ar",
            string provider = null,
            bool? smartZoom = null,
            string officeBlocksPath = null,
            string officeStandardNote = null,
            string buildingCodeProfile = null)
        {
            try
            {
                if (!Directory.Exists(ConfigDir))
                {
                    Directory.CreateDirectory(ConfigDir);
                }

                string cleanKey = apiKey?.Trim() ?? string.Empty;
                string resolvedProvider = string.IsNullOrWhiteSpace(provider) ? InferProviderFromKey(cleanKey) : provider.Trim();

                Current.ApiKey = cleanKey;
                Current.Provider = resolvedProvider;
                if (string.IsNullOrWhiteSpace(model))
                {
                    Current.ModelName = resolvedProvider == "OpenRouter" ? "openrouter/free" : (resolvedProvider == "Gemini" ? "gemini-flash-lite-latest" : "gpt-4o-mini");
                }
                else
                {
                    Current.ModelName = model.Trim();
                }
                Current.AutoExecute = autoExecute;
                Current.Language = string.IsNullOrWhiteSpace(language) ? "ar" : language;
                if (smartZoom.HasValue) Current.SmartZoom = smartZoom.Value;
                if (officeBlocksPath != null) Current.OfficeBlocksPath = officeBlocksPath.Trim();
                if (officeStandardNote != null) Current.OfficeStandardNote = officeStandardNote.Trim();
                if (buildingCodeProfile != null) Current.BuildingCodeProfile = CodeProfileCatalog.NormalizeId(buildingCodeProfile);
                else Current.BuildingCodeProfile = CodeProfileCatalog.NormalizeId(Current.BuildingCodeProfile);

                string json = JsonCompat.Serialize(Current);
                File.WriteAllText(ConfigPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error saving config: " + ex.Message);
            }
        }

        public static void SaveLanguage(string language)
        {
            Save(Current.ApiKey, Current.ModelName, Current.AutoExecute, language, Current.Provider, Current.SmartZoom, Current.OfficeBlocksPath, Current.OfficeStandardNote, Current.BuildingCodeProfile);
        }

        public static void SaveBuildingCodeProfile(string buildingCodeProfile)
        {
            Save(Current.ApiKey, Current.ModelName, Current.AutoExecute, Current.Language, Current.Provider, Current.SmartZoom, Current.OfficeBlocksPath, Current.OfficeStandardNote, buildingCodeProfile);
        }

        public static void SaveToggles(bool autoExecute, bool smartZoom)
        {
            Save(Current.ApiKey, Current.ModelName, autoExecute, Current.Language, Current.Provider, smartZoom, Current.OfficeBlocksPath, Current.OfficeStandardNote, Current.BuildingCodeProfile);
        }

        public static bool HasValidKey()
        {
            return !string.IsNullOrWhiteSpace(Current?.ApiKey) && Current.ApiKey.Length > 10;
        }

        public static void Clear()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    File.Delete(ConfigPath);
                }
                Current = new PluginConfig();
            }
            catch { }
        }
    }
}
