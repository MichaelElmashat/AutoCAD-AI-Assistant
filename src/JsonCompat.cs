using System;
using System.Collections.Generic;
#if NET8_0_OR_GREATER
using System.Text.Json;
#else
using System.Web.Script.Serialization;
#endif

namespace CadAiAssistant
{
    /// <summary>
    /// Dual-target JSON serializer bridge supporting both .NET Framework 4.7/4.8 (AutoCAD 2020-2024)
    /// and .NET 8 (AutoCAD 2025+) with identical dictionary/IList runtime shapes.
    /// </summary>
    internal static class JsonCompat
    {
#if NET8_0_OR_GREATER
        private static readonly JsonSerializerOptions ReadOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
#else
        private static readonly JavaScriptSerializer LegacySerializer = new JavaScriptSerializer
        {
            MaxJsonLength = 16777216
        };
#endif

        public static string Serialize(object value)
        {
#if NET8_0_OR_GREATER
            return JsonSerializer.Serialize(value);
#else
            return LegacySerializer.Serialize(value);
#endif
        }

        public static T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return default(T);
#if NET8_0_OR_GREATER
            return JsonSerializer.Deserialize<T>(json, ReadOptions);
#else
            return LegacySerializer.Deserialize<T>(json);
#endif
        }

        public static Dictionary<string, object> DeserializeDict(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
#if NET8_0_OR_GREATER
            using (JsonDocument doc = JsonDocument.Parse(json))
            {
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
                return ConvertElement(doc.RootElement) as Dictionary<string, object>;
            }
#else
            return LegacySerializer.Deserialize<Dictionary<string, object>>(json);
#endif
        }

#if NET8_0_OR_GREATER
        private static object ConvertElement(JsonElement el)
        {
            switch (el.ValueKind)
            {
                case JsonValueKind.Object:
                    var dict = new Dictionary<string, object>();
                    foreach (JsonProperty prop in el.EnumerateObject())
                    {
                        dict[prop.Name] = ConvertElement(prop.Value);
                    }
                    return dict;

                case JsonValueKind.Array:
                    var list = new List<object>();
                    foreach (JsonElement item in el.EnumerateArray())
                    {
                        list.Add(ConvertElement(item));
                    }
                    return list;

                case JsonValueKind.String:
                    return el.GetString();

                case JsonValueKind.Number:
                    if (el.TryGetInt64(out long lVal)) return lVal;
                    return el.GetDouble();

                case JsonValueKind.True:
                    return true;

                case JsonValueKind.False:
                    return false;

                default:
                    return null;
            }
        }
#endif
    }
}
