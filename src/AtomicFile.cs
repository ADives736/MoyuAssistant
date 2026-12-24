using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Text;

internal static class AtomicFile
{
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

    public static void WriteBytes(string path, byte[] data)
    {
        Write(path, stream => stream.Write(data, 0, data.Length));
    }

    public static void WriteLines(string path, IEnumerable<string> lines)
    {
        Write(path, stream =>
        {
            using (var writer = new StreamWriter(stream, Utf8, 1024, true))
                foreach (string line in lines)
                    writer.WriteLine(line);
        });
    }

    static void Write(string path, Action<FileStream> write)
    {
        path = Path.GetFullPath(path);
        string directory = Path.GetDirectoryName(path);
        Directory.CreateDirectory(directory);

        string candidate = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        string temporary = null;
        try
        {
            using (var stream = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporary = candidate;
                write(stream);
                stream.Flush(true);
            }

            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
            }
            else
            {
                try { File.Move(temporary, path); }
                catch (IOException)
                {
                    // Another writer may have created the destination while this write was in progress.
                    if (!File.Exists(path))
                        throw;
                    File.Replace(temporary, path, null);
                }
            }
            temporary = null;
        }
        finally
        {
            if (temporary != null)
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (SecurityException) { }
            }
        }
    }
}
