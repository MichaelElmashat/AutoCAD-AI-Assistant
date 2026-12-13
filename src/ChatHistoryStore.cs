using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace CadAiAssistant
{
    public static class ChatHistoryStore
    {
        public static readonly string HistoryDir = Path.Combine(ConfigManager.ConfigDir, "History");
        private const int MaxStoredMessages = 30;

        public static string GetHistoryFilePath(string drawingName)
        {
            string raw = string.IsNullOrWhiteSpace(drawingName) ? "Untitled" : drawingName.Trim();
            string fileStem = Path.GetFileNameWithoutExtension(raw);
            if (string.IsNullOrWhiteSpace(fileStem)) fileStem = "Untitled";

            string safeStem = Regex.Replace(fileStem, @"[^a-zA-Z0-9_\-\u0600-\u06FF]", "_");
            if (safeStem.Length > 40) safeStem = safeStem.Substring(0, 40);

            string hashHex;
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw.ToLowerInvariant()));
                var sb = new StringBuilder(8);
                for (int i = 0; i < 4; i++) sb.Append(bytes[i].ToString("x2"));
                hashHex = sb.ToString();
            }

            return Path.Combine(HistoryDir, safeStem + "_" + hashHex + ".json");
        }

        public static List<ChatMessage> Load(string drawingName)
        {
            try
            {
                string path = GetHistoryFilePath(drawingName);
                if (!File.Exists(path)) return new List<ChatMessage>();

                string json = File.ReadAllText(path, Encoding.UTF8);
                var list = JsonCompat.Deserialize<List<ChatMessage>>(json);
                return list ?? new List<ChatMessage>();
            }
            catch
            {
                return new List<ChatMessage>();
            }
        }

        public static void Save(string drawingName, IList<ChatMessage> messages)
        {
            try
            {
                if (!Directory.Exists(HistoryDir))
                {
                    Directory.CreateDirectory(HistoryDir);
                }

                string path = GetHistoryFilePath(drawingName);
                var compact = new List<ChatMessage>();
                if (messages != null)
                {
                    int start = Math.Max(0, messages.Count - MaxStoredMessages);
                    for (int i = start; i < messages.Count; i++)
                    {
                        var m = messages[i];
                        if (m == null) continue;
                        compact.Add(new ChatMessage
                        {
                            Role = m.Role ?? "User",
                            Text = m.Text ?? string.Empty,
                            CodeSnippet = m.CodeSnippet ?? string.Empty,
                            ImageLabel = m.ImageLabel ?? string.Empty,
                            Timestamp = m.Timestamp
                        });
                    }
                }

                string json = JsonCompat.Serialize(compact);
                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ChatHistoryStore.Save error: " + ex.Message);
            }
        }

        public static void Clear(string drawingName)
        {
            try
            {
                string path = GetHistoryFilePath(drawingName);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch { }
        }
    }
}
