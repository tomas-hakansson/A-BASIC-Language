using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using A_BASIC_Language.IO;

namespace A_BASIC_Language.Language;

/// <summary>Open text files belong to the BASIC session, independently of variables.</summary>
internal sealed class TextFiles
{
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    private readonly Dictionary<string, Entry> _files = new(StringComparer.OrdinalIgnoreCase);

    private sealed class Entry : IDisposable
    {
        internal string Path = "";
        internal string Mode = "";
        internal StreamReader? Reader;
        internal StreamWriter? Writer;

        public void Dispose()
        {
            Reader?.Dispose();
            Writer?.Dispose();
        }
    }

    internal void Open(string name, string mode, string alias, FileInfo? program)
    {
        if (program == null)
            throw new InvalidOperationException("Save your BASIC program before using OPEN. The data folder is determined by the saved program's name and location.");

        if (!Paths.FilenameWithoutPathIsCorrect(name) || name is "." or ".." || name.EndsWith(".", StringComparison.Ordinal) || name.EndsWith(" ", StringComparison.Ordinal))
            throw new InvalidOperationException("OPEN requires a file name without a directory path, including the desired extension.");

        if (_files.ContainsKey(alias))
            throw new InvalidOperationException($"File alias {alias} is already open.");

        Guard(() =>
        {
            var path = Path.Combine(Paths.GetProgramDataPath(program).FullName, name);

            foreach (var existing in _files.Values)
            {
                if (string.Equals(existing.Path, path, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("The file is already open under another alias.");
                }
            }

            var entry = new Entry { Path = path, Mode = mode };

            switch (mode)
            {
                case "READ":
                    entry.Reader = new StreamReader(path, Utf8, true);
                    break;
                case "WRITE":
                case "APPEND":
                    entry.Writer = new StreamWriter(path, mode == "APPEND", Utf8) { AutoFlush = true };
                    break;
                case "RANDOM":
                    using (new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                    {
                    }
                    break;
                default:
                    throw new InvalidOperationException("Invalid OPEN mode.");
            }

            _files.Add(alias, entry);
            return 0;
        });
    }

    private Entry Get(string alias, params string[] modes)
    {
        if (!_files.TryGetValue(alias, out var entry))
            throw new InvalidOperationException($"File alias {alias} is not open.");

        if (Array.IndexOf(modes, entry.Mode) < 0)
            throw new InvalidOperationException($"Operation is not allowed for {alias} opened FOR {entry.Mode}.");

        return entry;
    }

    internal bool Eof(string alias) =>
        Guard(() => Get(alias, "READ").Reader!.EndOfStream);

    internal string ReadLine(string alias) =>
        Guard(() => Get(alias, "READ").Reader!.ReadLine() ?? throw new InvalidOperationException("End of file. Check EOF before READLINE."));

    internal void WriteLine(string alias, string text) =>
        Guard(() =>
        {
            ValidateLine(text);
            Get(alias, "WRITE", "APPEND").Writer!.WriteLine(text);
            return 0;
        });

    internal int Count(string alias) =>
        Guard(() => File.ReadAllLines(Get(alias, "RANDOM").Path, Utf8).Length);
    
    internal string ReadRecord(string alias, int number) =>
        Guard(() =>
        {
            var rows = File.ReadAllLines(Get(alias, "RANDOM").Path, Utf8);
            
            if (number < 1 || number > rows.Length)
                throw new InvalidOperationException("Record does not exist.");

            return rows[number - 1];
        });
    
    internal void WriteRecord(string alias, int number, string text) =>
        Guard(() =>
        {
            ValidateLine(text);
            var entry = Get(alias, "RANDOM");
            var rows = new List<string>(File.ReadAllLines(entry.Path, Utf8));

            if (number < 1 || number > rows.Count + 1)
                throw new InvalidOperationException("Record number must identify an existing record or the next record.");
            
            if (number == rows.Count + 1)
                rows.Add(text);
            else
                rows[number - 1] = text;
            
            // Replace only after the complete new content has been written successfully.
            var temporary = entry.Path + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                File.WriteAllLines(temporary, rows, Utf8);
                File.Replace(temporary, entry.Path, null);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }

            return 0;
        });

    internal void Close(string alias) => Guard(() =>
    {
        var entry = Get(alias, "READ", "WRITE", "APPEND", "RANDOM");

        try
        {
            entry.Dispose();
        }
        finally
        {
            _files.Remove(alias);
        }

        return 0;
    });

    internal void CloseAll()
    {
        try
        {
            foreach (var entry in _files.Values)
            {
                try
                {
                    entry.Dispose();
                }
                catch (IOException)
                {
                }
            }
        }
        finally
        {
            _files.Clear();
        }
    }

    private static void ValidateLine(string text)
    {
        if (text.IndexOfAny(['\r', '\n']) >= 0)
            throw new InvalidOperationException("A text line or record cannot contain line breaks.");
    }
    private static T Guard<T>(Func<T> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or DecoderFallbackException or EncoderFallbackException)
        {
            throw new InvalidOperationException("Text file operation failed: " + ex.Message, ex);
        }
    }
}
