using System;
using System.Collections.Generic;

namespace Assets.Scripts.System.Fileparsers
{
    public class NptObjective
    {
        public string Text { get; set; }
        public bool Hidden { get; set; }
        public bool Succeeded { get; set; }
        public bool Failed { get; set; }
    }

    public class NptDocument
    {
        public List<NptObjective> Objectives { get; private set; }
        public List<string> Failures { get; private set; }

        public NptDocument()
        {
            Objectives = new List<NptObjective>();
            Failures = new List<string>();
        }
    }

    public static class NptParser
    {
        private const int MaxObjectives = 6;
        private const int MaxFailures = 16;
        private const int MaxLineLength = 256;

        public static NptDocument Read(string filename)
        {
            NptDocument document = new NptDocument();
            if (string.IsNullOrEmpty(filename))
            {
                return document;
            }

            FastBinaryReader reader = VirtualFilesystem.Instance.GetFileStream(filename);
            if (reader == null)
            {
                return document;
            }

            using (reader)
            {
                int remaining = (int)(reader.Length - reader.Position);
                if (remaining <= 0)
                {
                    return document;
                }

                byte[] data = reader.ReadBytes(remaining);
                Parse(data, document);
            }

            return document;
        }

        private static void Parse(byte[] data, NptDocument document)
        {
            int offset = 0;
            int budget = MaxObjectives;
            bool readingFailures = false;

            while (TryReadLine(data, ref offset, out string line))
            {
                if (budget-- == 0)
                {
                    break;
                }

                string text = line;
                bool hidden = false;
                if (!readingFailures)
                {
                    if (StartsWithIgnoreCase(line, "(hidden)"))
                    {
                        hidden = true;
                        text = line.Substring(8).TrimStart();
                    }
                    else if (StartsWithIgnoreCase(line, "(failure)"))
                    {
                        readingFailures = true;
                        budget = MaxFailures;
                        continue;
                    }
                }

                if (readingFailures)
                {
                    if (document.Failures.Count < MaxFailures)
                    {
                        document.Failures.Add(text);
                    }
                }
                else if (document.Objectives.Count < MaxObjectives)
                {
                    document.Objectives.Add(new NptObjective
                    {
                        Text = text,
                        Hidden = hidden
                    });
                }
            }
        }

        // One CR or LF at the start is skipped, the line runs to the next CR or LF,
        // then trailing whitespace and blank lines are skipped.
        private static bool TryReadLine(byte[] data, ref int offset, out string line)
        {
            line = null;
            if (offset >= data.Length)
            {
                return false;
            }

            if (data[offset] == (byte)'\n' || data[offset] == (byte)'\r')
            {
                offset++;
            }

            int start = offset;
            int length = 0;
            while (offset < data.Length && length < MaxLineLength - 1 && data[offset] != (byte)'\n' && data[offset] != (byte)'\r')
            {
                offset++;
                length++;
            }

            char[] chars = new char[length];
            for (int i = 0; i < length; i++)
            {
                chars[i] = (char)(data[start + i] & 0x7F);
            }

            line = new string(chars);

            while (offset < data.Length && IsWhiteSpace(data[offset]))
            {
                offset++;
            }

            return true;
        }

        private static bool StartsWithIgnoreCase(string text, string prefix)
        {
            return text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsWhiteSpace(byte value)
        {
            return value == (byte)' ' || value == (byte)'\t' || value == (byte)'\r' || value == (byte)'\n' || value == 0x0B || value == 0x0C;
        }
    }
}
