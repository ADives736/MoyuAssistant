using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

internal sealed class AppPackage
{
    public string Id, Name, Version, DirectoryPath;
    public int Order;
    internal string ArchiveHash;
}

internal static class AppPackages
{
    const int ManifestLimit = 16 * 1024;
    const int ArchiveLimit = 32 * 1024 * 1024;
    const int ExpandedLimit = 64 * 1024 * 1024;
    const int EntryLimit = 256;
    const int DepthLimit = 8;
    const string Manifest = "manifest.json";
    const string Assembly = "app.dll";
    static readonly object Gate = new object();
    static readonly char[] InvalidNameChars = Path.GetInvalidFileNameChars();
    static readonly Regex IdPattern = new Regex(@"\A[a-z][a-z0-9.-]{0,47}\z", RegexOptions.CultureInvariant);
    static readonly Regex FolderPattern = new Regex(@"\Afolder[0-9]+\z", RegexOptions.CultureInvariant);
    static readonly Regex DevicePattern = new Regex(@"\A(?:CON|CONIN\$|CONOUT\$|PRN|AUX|NUL|COM[0-9¹²³]|LPT[0-9¹²³])\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

    public static AppPackage Read(string directory)
    {
        return Run("读取应用", delegate
        {
            directory = Path.GetFullPath(directory);
            CheckAncestors(directory);
            var manifest = Path.Combine(directory, Manifest);
            var assembly = Path.Combine(directory, Assembly);
            RequireRegularFile(manifest, Manifest);
            RequireRegularFile(assembly, Assembly);
            if (new FileInfo(assembly).Length == 0)
                throw new InvalidDataException("app.dll 是空文件。");

            int count = 0;
            long bytes = 0;
            CheckTree(directory, 0, ref count, ref bytes);
            using (var input = File.OpenRead(manifest))
            {
                AppPackage package = ReadManifest(input);
                package.DirectoryPath = directory;
                return package;
            }
        });
    }

    public static AppPackage Inspect(string archive)
    {
        return Run("检查应用包", delegate { return ReadArchive(archive, null, null); });
    }

    public static AppPackage Install(string archive, string root, AppPackage expected)
    {
        if (expected == null)
            throw new InvalidDataException("请先检查应用包。");
        CheckId(expected.Id);
        lock (Gate)
            return Run("安装应用", delegate { return InstallCore(archive, PrepareRoot(root), expected); });
    }

    public static void Remove(string root, string id)
    {
        CheckId(id);
        lock (Gate)
            Run<object>("卸载应用", delegate
            {
                root = Path.GetFullPath(root);
                CheckAncestors(root);
                string directory = Path.Combine(root, id);
                if (!OwnsDirectory(directory, id))
                    return null;

                string removed = TransactionPath(root, "remove");
                Directory.Move(directory, removed);
                TryDelete(removed);
                return null;
            });
    }

    static AppPackage InstallCore(string archive, string root, AppPackage expected)
    {
        string target = Path.Combine(root, expected.Id);
        bool replacing = OwnsDirectory(target, expected.Id);
        string stage = TransactionPath(root, "stage");
        string backup = TransactionPath(root, "backup");
        Directory.CreateDirectory(stage);
        try
        {
            AppPackage package = ReadArchive(archive, stage, expected);
            Read(stage);
            PluginMetadata.Validate(Path.Combine(stage, Assembly));
            if (replacing)
                Directory.Move(target, backup);
            try
            {
                Directory.Move(stage, target);
            }
            catch (Exception moveError)
            {
                if (replacing)
                {
                    try { Directory.Move(backup, target); }
                    catch (Exception restoreError)
                    {
                        throw new InvalidDataException("应用升级失败，旧版保存在 " + backup + "。",
                            new AggregateException(moveError, restoreError));
                    }
                }
                throw;
            }

            if (replacing)
                TryDelete(backup);
            package.DirectoryPath = target;
            return package;
        }
        finally
        {
            TryDelete(stage);
        }
    }

    static AppPackage ReadArchive(string archive, string destination, AppPackage expected)
    {
        string extension = Path.GetExtension(archive);
        if (!string.Equals(extension, ".moyu", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(extension, ".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("应用包应为 .moyu 或 .zip 文件。");

        using (var input = new FileStream(archive, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (input.Length == 0 || input.Length > ArchiveLimit)
                throw new InvalidDataException("应用包应小于或等于 32 MiB，且不能为空。");
            string hash = null;
            if (expected == null || expected.ArchiveHash != null)
            {
                using (var sha = SHA256.Create())
                    hash = Convert.ToBase64String(sha.ComputeHash(input));
                if (expected != null && hash != expected.ArchiveHash)
                    throw new InvalidDataException("应用包已变化，请重新选择并检查。");
                input.Position = 0;
            }

            using (var zip = new ZipArchive(input, ZipArchiveMode.Read))
            {
                List<string> directories;
                Dictionary<string, ZipArchiveEntry> files = ReadEntries(zip, out directories);
                AppPackage package;
                using (var manifest = files[Manifest].Open())
                    package = ReadManifest(manifest);
                package.ArchiveHash = hash;
                if (expected != null && (package.Id != expected.Id || package.Name != expected.Name || package.Version != expected.Version))
                    throw new InvalidDataException("应用包的标识、名称或版本已变化，请重新检查。");

                if (destination != null)
                    foreach (string directory in directories)
                        PrepareRoot(OutputPath(destination, directory));
                var buffer = new byte[81920];
                foreach (var file in files)
                {
                    using (var source = file.Value.Open())
                    using (var output = destination == null ? Stream.Null : OpenOutput(destination, file.Key))
                        CopyEntry(source, output, file.Value.Length, buffer);
                }
                return package;
            }
        }
    }

    static Dictionary<string, ZipArchiveEntry> ReadEntries(ZipArchive zip, out List<string> directories)
    {
        if (zip.Entries.Count > EntryLimit)
            throw new InvalidDataException("应用包条目不能超过 256 个。");

        var files = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var directoryPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        directories = new List<string>();
        long total = 0;
        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            string path = entry.FullName.Replace('\\', '/');
            bool directory = path.EndsWith("/", StringComparison.Ordinal);
            if (directory)
                path = path.Substring(0, path.Length - 1);
            string[] parts = path.Split('/');
            int fileType = (entry.ExternalAttributes >> 16) & 0xf000;
            if ((entry.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0
                || (fileType != 0 && fileType != (directory ? 0x4000 : 0x8000)))
                throw new InvalidDataException("应用包包含链接或其他不支持的条目。");
            if (parts.Length > DepthLimit || !listed.Add(path))
                throw new InvalidDataException("应用包包含重复路径或目录层级过深。");
            foreach (string part in parts)
                if (!IsSafeName(part))
                    throw new InvalidDataException("应用包包含无效的文件路径。");
            if (parts.Length == 1 && !directory)
            {
                if (path != Manifest && path != Assembly && path != "icon.png")
                    throw new InvalidDataException("应用包根目录只允许 manifest.json、app.dll、icon.png 和 assets 目录。");
            }
            else if (parts[0] != "assets")
                throw new InvalidDataException("附带的资源必须放在 assets 目录内。");

            string current = parts[0];
            int directoryCount = directory ? parts.Length : parts.Length - 1;
            for (int i = 0; i < directoryCount; i++)
            {
                if (i != 0)
                    current += "/" + parts[i];
                string spelling;
                if (files.ContainsKey(current)
                    || (directoryPaths.TryGetValue(current, out spelling) && spelling != current))
                    throw new InvalidDataException("应用包的文件或目录路径存在冲突。");
                directoryPaths[current] = current;
            }
            if (directory)
            {
                if (entry.Length != 0)
                    throw new InvalidDataException("应用包的目录条目含有文件内容。");
                directories.Add(path);
                continue;
            }

            if (directoryPaths.ContainsKey(path))
                throw new InvalidDataException("应用包的文件或目录路径存在冲突。");
            long length = entry.Length;
            if (length < 0 || length > ExpandedLimit - total || (path == Manifest && length > ManifestLimit))
                throw new InvalidDataException("应用包解压后不能超过 64 MiB，清单不能超过 16 KiB。");
            total += length;
            files.Add(path, entry);
        }
        if (!files.ContainsKey(Manifest) || !files.ContainsKey(Assembly) || files[Assembly].Length == 0)
            throw new InvalidDataException("应用包根目录需要 manifest.json 和非空的 app.dll。");
        return files;
    }

    static Stream OpenOutput(string directory, string relativePath)
    {
        string path = OutputPath(directory, relativePath);
        PrepareRoot(Path.GetDirectoryName(path));
        return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    static string OutputPath(string directory, string relativePath)
    {
        string prefix = directory + Path.DirectorySeparatorChar;
        string path = Path.GetFullPath(Path.Combine(directory, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("应用包含有越界路径。");
        return path;
    }

    static void CopyEntry(Stream source, Stream output, long length, byte[] buffer)
    {
        int count;
        while ((count = source.Read(buffer, 0, buffer.Length)) != 0)
        {
            if (count > length)
                throw new InvalidDataException("应用包内的文件大小与记录不符。");
            output.Write(buffer, 0, count);
            length -= count;
        }
        if (length != 0)
            throw new InvalidDataException("应用包内的文件内容不完整。");
    }

    static AppPackage ReadManifest(Stream input)
    {
        var data = new byte[ManifestLimit + 1];
        int length = 0, count;
        while (length < data.Length && (count = input.Read(data, length, data.Length - length)) != 0)
            length += count;
        if (length > ManifestLimit)
            throw new InvalidDataException("manifest.json 不能超过 16 KiB。");

        string json = Utf8.GetString(data, 0, length).TrimStart('\ufeff');
        var serializer = new JavaScriptSerializer { MaxJsonLength = ManifestLimit, RecursionLimit = 16 };
        var fields = serializer.DeserializeObject(json) as Dictionary<string, object>;
        object api, id, name, version, order;
        if (fields == null || !fields.TryGetValue("api", out api) || !(api is int) || (int)api != 1)
            throw new InvalidDataException("manifest.json 需要使用 api 版本 1。");
        var package = new AppPackage();
        package.Id = fields.TryGetValue("id", out id) ? id as string : null;
        CheckId(package.Id);
        package.Name = fields.TryGetValue("name", out name) ? name as string : null;
        if (!IsDisplayText(package.Name, 12))
            throw new InvalidDataException("应用名称需要 1 至 12 个字符，且不能包含控制字符或首尾空白。");
        package.Version = fields.TryGetValue("version", out version) ? version as string : null;
        if (!IsDisplayText(package.Version, 48))
            throw new InvalidDataException("应用版本需要 1 至 48 个字符，且不能包含控制字符或首尾空白。");
        if (fields.TryGetValue("order", out order))
        {
            if (!(order is int))
                throw new InvalidDataException("应用排序值 order 应为整数。");
            package.Order = (int)order;
        }
        return package;
    }

    static bool IsDisplayText(string value, int limit)
    {
        if (string.IsNullOrEmpty(value) || value != value.Trim())
            return false;
        int count = 0;
        for (int i = 0; i < value.Length; i++)
        {
            if (++count > limit || char.IsControl(value[i]) || char.IsLowSurrogate(value[i]))
                return false;
            if (char.IsHighSurrogate(value[i]) && (i == value.Length - 1 || !char.IsLowSurrogate(value[++i])))
                return false;
        }
        return true;
    }

    static void CheckId(string id)
    {
        if (id == null || !IdPattern.IsMatch(id) || !IsSafeName(id) || id == "games" || FolderPattern.IsMatch(id))
            throw new InvalidDataException("应用标识无效。请使用 1 至 48 个小写字母、数字、点或短横线，以小写字母开头，并避开系统保留名称。");
    }

    static bool IsSafeName(string name)
    {
        if (name.Length == 0 || name.Length > 100 || name.EndsWith(".", StringComparison.Ordinal)
            || name.EndsWith(" ", StringComparison.Ordinal) || name.IndexOfAny(InvalidNameChars) >= 0)
            return false;
        int dot = name.IndexOf('.');
        return !DevicePattern.IsMatch(dot < 0 ? name : name.Substring(0, dot).TrimEnd());
    }

    static string PrepareRoot(string root)
    {
        root = Path.GetFullPath(root);
        CheckAncestors(root);
        Directory.CreateDirectory(root);
        CheckAncestors(root);
        return root;
    }

    static void CheckAncestors(string path)
    {
        for (var directory = new DirectoryInfo(path); directory != null; directory = directory.Parent)
        {
            FileAttributes? attributes = SafeAttributes(directory.FullName);
            if (attributes.HasValue && (attributes.Value & FileAttributes.Directory) == 0)
                throw new InvalidDataException("所需的应用目录已被文件占用。");
        }
    }

    static FileAttributes? SafeAttributes(string path)
    {
        FileAttributes attributes;
        try { attributes = File.GetAttributes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
        if ((attributes & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("应用目录或条目不能使用符号链接或联接。");
        return attributes;
    }

    static void RequireRegularFile(string path, string name)
    {
        FileAttributes? attributes = SafeAttributes(path);
        if (!attributes.HasValue || (attributes.Value & FileAttributes.Directory) != 0)
            throw new InvalidDataException("应用目录缺少 " + name + " 文件。");
    }

    static void CheckTree(string directory, int depth, ref int count, ref long bytes)
    {
        foreach (string path in Directory.EnumerateFileSystemEntries(directory))
        {
            if (depth >= DepthLimit || ++count > EntryLimit * DepthLimit)
                throw new InvalidDataException("应用目录的条目过多或目录层级过深。");
            FileAttributes? attributes = SafeAttributes(path);
            if (!attributes.HasValue)
                throw new InvalidDataException("应用目录内容已变化。");
            if ((attributes.Value & FileAttributes.Directory) != 0)
                CheckTree(path, depth + 1, ref count, ref bytes);
            else
            {
                long length = new FileInfo(path).Length;
                if (length > ExpandedLimit - bytes)
                    throw new InvalidDataException("应用目录不能超过 64 MiB。");
                bytes += length;
            }
        }
    }

    static bool OwnsDirectory(string directory, string id)
    {
        if (!SafeAttributes(directory).HasValue)
            return false;
        if (Read(directory).Id != id)
            throw new InvalidDataException("应用目录与应用标识不符。");
        foreach (string path in Directory.GetFileSystemEntries(directory))
        {
            string name = Path.GetFileName(path);
            if (Directory.Exists(path) ? name != "assets" : name != Manifest && name != Assembly && name != "icon.png")
                throw new InvalidDataException("原应用目录有额外文件。请先将它们移出后再操作。");
        }
        return true;
    }

    static string TransactionPath(string root, string operation)
    {
        return Path.Combine(root, "." + operation + "-" + Guid.NewGuid().ToString("N"));
    }

    static void TryDelete(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    static T Run<T>(string action, Func<T> run)
    {
        try { return run(); }
        catch (InvalidDataException) { throw; }
        catch (ArgumentException error) { throw new InvalidDataException(action + "失败，文件路径或清单格式无效。", error); }
        catch (InvalidOperationException error) { throw new InvalidDataException(action + "失败，清单格式无效。", error); }
        catch (UnauthorizedAccessException error) { throw new InvalidDataException(action + "失败，无法访问文件或目录。", error); }
        catch (IOException error) { throw new InvalidDataException(action + "失败，请检查文件是否存在、路径长度或是否被占用。", error); }
        catch (NotSupportedException error) { throw new InvalidDataException(action + "失败，文件格式或路径不受支持。", error); }
    }
}
