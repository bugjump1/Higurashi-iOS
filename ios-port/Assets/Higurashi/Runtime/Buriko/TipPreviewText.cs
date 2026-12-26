using System;
using System.IO;
using Higurashi.IOS.Buriko;
using UnityEngine;

namespace Higurashi.IOS.Runtime.Buriko
{
    // Only inspect indexed literal OutputLine operands. Never run a script, resolve
    // variables or mutate the live VM just to show an unlocked TIPS card.
    internal static class TipPreviewText
    {
        internal static string Read(DirectoryBurikoScriptRepository scripts, string name)
        {
            if (scripts == null || string.IsNullOrWhiteSpace(name)) return string.Empty;
            try
            {
                var script = scripts.Load(name);
                using (var stream = new MemoryStream(script.Data, false))
                using (var reader = new BinaryReader(stream))
                {
                    foreach (var offset in script.LineOffsets)
                    {
                        if (offset < 0 || offset > script.Data.Length - 4) continue;
                        stream.Position = offset;
                        if (reader.ReadInt16() != 2) continue;
                        var operation = BurikoOperationCatalog.Get(reader.ReadInt16());
                        if (operation.Code != 16) continue; // canonical OutputLine
                        if (!TryReadLiteral(reader, out _) || !TryReadLiteral(reader, out _) ||
                            !TryReadLiteral(reader, out _) || !TryReadLiteral(reader, out var text))
                            continue;
                        // The translated text, like UnityBurikoHost.SetDialogue, is in slot four.
                        var line = System.Text.RegularExpressions.Regex.Replace(text,
                            @"</?(?:i|b|size|color)(?:=[^>]*)?>", string.Empty)
                            .Replace("\\n", " ").Replace('\n', ' ').Trim();
                        if (line.Length != 0) return line;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException ||
                ex is ArgumentException || ex is FormatException || ex is UnauthorizedAccessException)
            {
                Debug.LogWarning("TIPS preview unavailable for " + name + ": " + ex.Message);
            }
            return string.Empty;
        }

        private static bool TryReadLiteral(BinaryReader reader, out string value)
        {
            value = string.Empty;
            var type = reader.ReadInt16();
            if (type == 1) return true; // null
            if (type != 3) return false;
            value = reader.ReadString();
            return true;
        }
    }
}
