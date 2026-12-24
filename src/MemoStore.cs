using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

sealed class MemoNote
{
    public Guid Id;
    public string Text;
    public DateTime Updated;
}

sealed class MemoStore
{
    const string Extension = ".memo";
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    readonly string directory;

    public MemoStore(string directory)
    {
        this.directory = Path.GetFullPath(directory);
    }

    public List<MemoNote> Load(out int unreadable)
    {
        Directory.CreateDirectory(directory);
        unreadable = 0;
        var notes = new List<MemoNote>();

        foreach (string path in Directory.GetFiles(directory, "*" + Extension))
        {
            Guid id;
            if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out id) || id == Guid.Empty)
            {
                unreadable++;
                continue;
            }

            try
            {
                byte[] encrypted = File.ReadAllBytes(path);
                byte[] plain = ProtectedData.Unprotect(encrypted, id.ToByteArray(), DataProtectionScope.CurrentUser);
                notes.Add(new MemoNote
                {
                    Id = id,
                    Text = Utf8.GetString(plain),
                    Updated = File.GetLastWriteTimeUtc(path)
                });
            }
            catch (IOException) { unreadable++; }
            catch (UnauthorizedAccessException) { unreadable++; }
            catch (CryptographicException) { unreadable++; }
            catch (DecoderFallbackException) { unreadable++; }
        }

        notes.Sort((first, second) => second.Updated.CompareTo(first.Updated));
        foreach (MemoNote note in notes)
            note.Updated = note.Updated.ToLocalTime();

        return notes;
    }

    public void Save(MemoNote note)
    {
        string path = NotePath(note);
        byte[] plain = Utf8.GetBytes(note.Text ?? string.Empty);
        byte[] encrypted = ProtectedData.Protect(plain, note.Id.ToByteArray(), DataProtectionScope.CurrentUser);
        AtomicFile.WriteBytes(path, encrypted);
        note.Updated = File.GetLastWriteTime(path);
    }

    public void Delete(MemoNote note)
    {
        File.Delete(NotePath(note));
    }

    string NotePath(MemoNote note)
    {
        if (note == null)
            throw new ArgumentNullException("note");
        if (note.Id == Guid.Empty)
            throw new ArgumentException("备忘录编号不能为空。", "note");

        return Path.Combine(directory, note.Id.ToString("N") + Extension);
    }
}
