using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;

internal sealed class IconPlacement
{
    public string Id, Parent;
    public int Slot;
}

internal static class IconLayoutStore
{
    const string LayoutHeader = "IconLayout\t1";
    const int DesktopCapacity = 512;
    const int FolderCapacity = 512;
    static readonly char[] RecordDelimiters = { '\t', '\r', '\n' };

    public static int[] Load(string path, string[] ids, int capacity)
    {
        var slots = new int[ids.Length];
        for (int i = 0; i < slots.Length; i++)
            slots[i] = -1;

        var occupied = new bool[capacity];
        foreach (string line in ReadLines(path))
        {
            int delimiter = line.IndexOf('\t');
            if (delimiter <= 0)
                continue;

            int index = Array.IndexOf(ids, line.Substring(0, delimiter));
            if (index < 0 || slots[index] >= 0)
                continue;

            int slot;
            if (int.TryParse(line.Substring(delimiter + 1), NumberStyles.None, CultureInfo.InvariantCulture, out slot)
                && slot < occupied.Length && !occupied[slot])
            {
                slots[index] = slot;
                occupied[slot] = true;
            }
        }

        int firstFreeSlot = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] >= 0)
                continue;

            while (firstFreeSlot < occupied.Length && occupied[firstFreeSlot])
                firstFreeSlot++;
            if (firstFreeSlot == occupied.Length)
                break;

            slots[i] = firstFreeSlot++;
        }

        return slots;
    }

    public static bool SaveLayout(string path, List<IconPlacement> records)
    {
        if (!ValidateLayout(records))
            return false;

        var lines = new List<string> { LayoutHeader };
        foreach (IconPlacement record in records)
            lines.Add(record.Id + "\t" + record.Parent + "\t" + record.Slot.ToString(CultureInfo.InvariantCulture));
        return WriteLines(path, lines);
    }

    public static List<IconPlacement> LoadLayout(string path, string[] appIds)
    {
        if (appIds == null)
            return null;
        var apps = new HashSet<string>(StringComparer.Ordinal);
        foreach (string appId in appIds)
        {
            if (!IsId(appId) || IsFolderId(appId) || !apps.Add(appId))
                return null;
        }

        string[] lines = ReadLines(path);
        if (lines.Length == 0 || lines[0] != LayoutHeader)
            return null;

        var records = new List<IconPlacement>();
        for (int i = 1; i < lines.Length; i++)
        {
            string[] fields = lines[i].Split('\t');
            int slot;
            if (fields.Length != 3 || !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out slot))
                return null;
            records.Add(new IconPlacement { Id = fields[0], Parent = fields[1], Slot = slot });
        }
        if (!ValidateLayout(records))
            return null;

        var usedFolders = new HashSet<string>(StringComparer.Ordinal);
        var foundApps = new HashSet<string>(StringComparer.Ordinal);
        foreach (IconPlacement record in records)
        {
            if (apps.Contains(record.Id))
            {
                foundApps.Add(record.Id);
                if (record.Parent.Length != 0)
                    usedFolders.Add(record.Parent);
            }
        }

        var layout = new List<IconPlacement>();
        var occupied = new bool[DesktopCapacity];
        foreach (IconPlacement record in records)
        {
            if (!foundApps.Contains(record.Id) && !usedFolders.Contains(record.Id))
                continue;
            layout.Add(record);
            if (record.Parent.Length == 0)
                occupied[record.Slot] = true;
        }

        int firstFreeSlot = 0;
        foreach (string appId in appIds)
        {
            if (foundApps.Contains(appId))
                continue;
            while (firstFreeSlot < occupied.Length && occupied[firstFreeSlot])
                firstFreeSlot++;
            if (firstFreeSlot == occupied.Length)
                return null;
            layout.Add(new IconPlacement { Id = appId, Parent = "", Slot = firstFreeSlot++ });
        }
        return layout;
    }

    static bool ValidateLayout(List<IconPlacement> records)
    {
        if (records == null)
            return false;

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var folders = new HashSet<string>(StringComparer.Ordinal);
        var occupied = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
        foreach (IconPlacement record in records)
        {
            if (record == null || !IsId(record.Id) || !ids.Add(record.Id) || record.Parent == null)
                return false;

            bool onDesktop = record.Parent.Length == 0;
            if (IsFolderId(record.Id))
            {
                if (!onDesktop)
                    return false;
                folders.Add(record.Id);
            }
            if (!onDesktop && !IsFolderId(record.Parent))
                return false;
            if (record.Slot < 0 || record.Slot >= (onDesktop ? DesktopCapacity : FolderCapacity))
                return false;

            HashSet<int> usedSlots;
            if (!occupied.TryGetValue(record.Parent, out usedSlots))
            {
                usedSlots = new HashSet<int>();
                occupied.Add(record.Parent, usedSlots);
            }
            if (!usedSlots.Add(record.Slot))
                return false;
        }

        occupied.Remove("");
        return folders.SetEquals(occupied.Keys);
    }

    static bool IsId(string id)
    {
        return !string.IsNullOrEmpty(id) && id.IndexOfAny(RecordDelimiters) < 0;
    }

    static bool IsFolderId(string id)
    {
        if (id == "games")
            return true;
        if (!id.StartsWith("folder", StringComparison.Ordinal))
            return false;

        int number;
        return int.TryParse(id.Substring(6), NumberStyles.None, CultureInfo.InvariantCulture, out number)
            && number >= 1 && number <= 512 && id == "folder" + number.ToString(CultureInfo.InvariantCulture);
    }

    static bool WriteLines(string path, List<string> records)
    {
        string temporary = null;
        try
        {
            path = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);

            string candidate = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
            using (var stream = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                temporary = candidate;
                foreach (string record in records)
                    writer.WriteLine(record);
                writer.Flush();
                stream.Flush(true);
            }

            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (SecurityException) { return false; }
        catch (ArgumentException) { return false; }
        catch (NotSupportedException) { return false; }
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

    static string[] ReadLines(string path)
    {
        try { return File.ReadAllLines(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (SecurityException) { }
        catch (ArgumentException) { }
        catch (NotSupportedException) { }
        return new string[0];
    }
}
