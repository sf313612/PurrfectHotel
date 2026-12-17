using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PurrfectHotel.Core
{
    // Small hand-written JSON for SaveData: Core cannot use JsonUtility (no UnityEngine).
    public static class SaveSerializer
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string ToJson(SaveData d)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"version\": ").Append(d.version.ToString(Inv)).Append(",\n");
            sb.Append("  \"day\": ").Append(d.day.ToString(Inv)).Append(",\n");
            sb.Append("  \"coins\": ").Append(d.coins.ToString(Inv)).Append(",\n");
            sb.Append("  \"completedDays\": [").Append(string.Join(",", Array.ConvertAll(d.completedDays, x => x.ToString(Inv)))).Append("],\n");
            sb.Append("  \"masterVolume\": ").Append(d.masterVolume.ToString("R", Inv)).Append("\n");
            sb.Append("}");
            return sb.ToString();
        }

        // Throws FormatException on bad input. Use TryParse for untrusted text.
        public static SaveData FromJson(string json)
        {
            var d = new SaveData();
            var p = new Reader(json);
            p.Expect('{');
            var seen = new HashSet<string>();
            while (true)
            {
                var key = p.ReadString();
                p.Expect(':');
                if (!seen.Add(key)) throw new FormatException("duplicate key");
                switch (key)
                {
                    case "version": d.version = int.Parse(p.ReadToken(), NumberStyles.AllowLeadingSign, Inv); break;
                    case "day": d.day = int.Parse(p.ReadToken(), NumberStyles.AllowLeadingSign, Inv); break;
                    case "coins": d.coins = int.Parse(p.ReadToken(), NumberStyles.AllowLeadingSign, Inv); break;
                    case "masterVolume": d.masterVolume = float.Parse(p.ReadToken(), NumberStyles.Float, Inv); break;
                    case "completedDays": d.completedDays = p.ReadIntArray(); break;
                    default: throw new FormatException("unknown key");
                }
                if (p.Peek() == ',') { p.Expect(','); continue; }
                p.Expect('}');
                break;
            }
            p.ExpectEnd();
            if (seen.Count != 5) throw new FormatException("missing key");
            return d;
        }

        public static bool TryParse(string json, out SaveData data)
        {
            data = null;
            try
            {
                if (string.IsNullOrWhiteSpace(json)) return false;
                var d = FromJson(json);
                if (!SaveValidator.IsValid(d)) return false;
                data = SaveValidator.Sanitize(d);
                return true;
            }
            catch (Exception)
            {
                data = null;
                return false;
            }
        }

        sealed class Reader
        {
            readonly string s;
            int i;
            public Reader(string text) { s = text; }

            void Skip() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            public char Peek() { Skip(); return i < s.Length ? s[i] : '\0'; }

            public void Expect(char c)
            {
                if (Peek() != c) throw new FormatException("expected " + c);
                i++;
            }

            public void ExpectEnd()
            {
                Skip();
                if (i != s.Length) throw new FormatException("trailing text");
            }

            public string ReadString()
            {
                Expect('"');
                var start = i;
                while (i < s.Length && s[i] != '"') i++;
                if (i >= s.Length) throw new FormatException("unterminated string");
                return s.Substring(start, i++ - start);
            }

            public string ReadToken()
            {
                Skip();
                var start = i;
                while (i < s.Length && ",]} \t\r\n".IndexOf(s[i]) < 0) i++;
                if (i == start) throw new FormatException("empty value");
                return s.Substring(start, i - start);
            }

            public int[] ReadIntArray()
            {
                var list = new List<int>();
                Expect('[');
                if (Peek() == ']') { i++; return list.ToArray(); }
                while (true)
                {
                    list.Add(int.Parse(ReadToken(), NumberStyles.AllowLeadingSign, Inv));
                    if (Peek() == ',') { i++; continue; }
                    Expect(']');
                    return list.ToArray();
                }
            }
        }
    }
}
