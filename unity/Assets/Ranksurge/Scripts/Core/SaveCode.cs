using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Ranksurge.Core
{
    /// <summary>
    /// Turns a save (as JSON) into a backup code the player can copy somewhere safe, and back again.
    /// "RS1-" + base64 of the gzipped JSON. Gzip's own checksum catches a code that was cut short or mistyped.
    /// "RS0-" + plain base64 is the fallback when compression isn't available.
    /// </summary>
    public static class SaveCode
    {
        const string Zipped = "RS1-", Plain = "RS0-";

        public static string Encode(string json)
        {
            if (string.IsNullOrEmpty(json)) throw new RulesException("Nothing to back up");
            var bytes = Encoding.UTF8.GetBytes(json);
            try
            {
                using var outStream = new MemoryStream();
                using (var gz = new GZipStream(outStream, CompressionLevel.Optimal, true)) gz.Write(bytes, 0, bytes.Length);
                return Zipped + Convert.ToBase64String(outStream.ToArray());
            }
            catch (Exception e) when (!(e is RulesException))
            {
                return Plain + Convert.ToBase64String(bytes);
            }
        }

        /// <summary>The save JSON inside a backup code. Throws RulesException when the text isn't a whole code.</summary>
        public static string Decode(string code)
        {
            code = Clean(code);
            bool zipped = code.StartsWith(Zipped, StringComparison.Ordinal);
            if (!zipped && !code.StartsWith(Plain, StringComparison.Ordinal)) throw new RulesException("That isn't a Ranksurge backup code");
            try
            {
                var bytes = Convert.FromBase64String(code.Substring(Zipped.Length));
                if (!zipped) return Encoding.UTF8.GetString(bytes);
                using var inStream = new MemoryStream(bytes);
                using var gz = new GZipStream(inStream, CompressionMode.Decompress);
                using var reader = new StreamReader(gz, Encoding.UTF8);
                var json = reader.ReadToEnd();
                if (string.IsNullOrEmpty(json)) throw new RulesException("That backup code is empty");
                return json;
            }
            catch (Exception e) when (!(e is RulesException))
            {
                throw new RulesException("That backup code is damaged or cut short");
            }
        }

        /// <summary>True when the text looks like a backup code (used to check the clipboard before reading it).</summary>
        public static bool LooksLikeCode(string text)
        {
            var c = Clean(text);
            return c.StartsWith(Zipped, StringComparison.Ordinal) || c.StartsWith(Plain, StringComparison.Ordinal);
        }

        /// <summary>Drops spaces and line breaks that notes apps and mail add when a long code is pasted.</summary>
        static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length);
            foreach (var ch in text) if (!char.IsWhiteSpace(ch)) sb.Append(ch);
            return sb.ToString();
        }
    }
}
