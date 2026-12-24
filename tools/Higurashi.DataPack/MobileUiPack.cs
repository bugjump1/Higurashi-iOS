using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Higurashi.IOS.Compatibility;
using Higurashi.IOS.Data;

// Upgrade the exact released ZIP, never a possibly divergent PC installation.
// The overlay directory contains one episode's tips/ and (EP08 only) fragments/.
internal static class MobileUiPack
{
    private const string Prefix = "StreamingAssets/MobileUI/";
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true };

    public static void Run(int episode, string source, string overlay, string output)
    {
        var profile = HigurashiChapterProfiles.ForEpisode(episode);
        if (File.Exists(output) || Directory.Exists(output))
            throw new IOException("Output already exists. Choose a new path.");
        if (!Directory.Exists(overlay)) throw new DirectoryNotFoundException(overlay);
        var target = Path.GetFullPath(output);
        if (Path.GetExtension(target).ToLowerInvariant() != ".zip" ||
            Path.GetFullPath(source).Equals(target, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("A distinct output ZIP is required.");

        using var input = File.OpenRead(source);
        if (input.Length != profile.LegacyDataPackSize ||
            !Convert.ToHexString(SHA256.HashData(input)).Equals(profile.LegacyDataPackSha256,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Source must be the original release for this episode.");
        input.Position = 0;
        using var original = new ZipArchive(input, ZipArchiveMode.Read);
        var manifest = ReadManifest(original, profile);
        var files = manifest.files.ToList();
        var names = new HashSet<string>(files.Select(f => f.path), StringComparer.OrdinalIgnoreCase);
        var added = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(overlay, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(overlay, path).Replace('\\', '/');
            var validTip = Regex.IsMatch(rel, episode == 1
                ? @"^tips/tips[0-9]{3}_(normal|hover)\.png\z"
                : @"^tips/tips_[0-9]{3}_(normal|hover)\.png\z");
            var validFragment = episode == 8 && Regex.IsMatch(rel,
                @"^fragments/(k_([1-9]|[1-4][0-9]|5[0-2])(na)?_(normal|hover)|fragment_(complete|fail|recoverable))\.png\z");
            if ((!validTip && !validFragment && rel != "tips/titles.json") || !names.Add(Prefix + rel))
                throw new InvalidDataException("Unexpected/duplicate UI path: " + rel);
            using var stream = File.OpenRead(path);
            files.Add(new DataPackFileEntry { path = Prefix + rel, size = stream.Length,
                sha256 = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant() });
            added.Add(Prefix + rel, path);
        }
        ValidateOverlay(episode, original, added);
        manifest.files = files.OrderBy(f => f.path, StringComparer.Ordinal).ToArray();
        // Pin the release timestamp and use UTC for ZIP entries for repeatable packaging.
        var stamp = long.TryParse(Environment.GetEnvironmentVariable("SOURCE_DATE_EPOCH"), out var epoch)
            ? DateTimeOffset.FromUnixTimeSeconds(epoch) : DateTimeOffset.UtcNow;
        manifest.generatedUtc = stamp.ToString("O");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create, false, Encoding.UTF8))
            {
                foreach (var f in manifest.files)
                {
                    var name = "data/" + f.path;
                    var extra = added.TryGetValue(f.path, out var newPath);
                    var old = extra ? null : original.GetEntry(name);
                    var entry = zip.CreateEntry(name, extra || old.CompressedLength == old.Length
                        ? CompressionLevel.NoCompression : CompressionLevel.Optimal);
                    entry.LastWriteTime = stamp;
                    using var src = extra ? File.OpenRead(newPath) : old.Open();
                    using var dst = entry.Open();
                    src.CopyTo(dst);
                }
                var index = zip.CreateEntry("manifest.json", CompressionLevel.Optimal);
                index.LastWriteTime = stamp;
                using var outputJson = index.Open();
                JsonSerializer.Serialize(outputJson, manifest, Json);
            }
            Verify(temp, profile, manifest.files);
            File.Move(temp, target);
            Console.WriteLine($"EP{episode:00} added={added.Count} output={target}");
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private static void ValidateOverlay(int episode, ZipArchive source, Dictionary<string, string> added)
    {
        var catalog = source.GetEntry("data/tips.json") ??
                      source.GetEntry("data/StreamingAssets/Data/tips.txt");
        using var input = new StreamReader(catalog.Open(), Encoding.UTF8, true);
        using var doc = JsonDocument.Parse(input.ReadToEnd());
        var root = doc.RootElement;
        var tips = root.ValueKind == JsonValueKind.Array
            ? root.EnumerateArray().ToArray()
            : root.EnumerateObject().SelectMany(g => g.Value.EnumerateArray()).ToArray();
        var titleKey = Prefix + "tips/titles.json";
        if (!added.TryGetValue(titleKey, out var titlePath))
            throw new InvalidDataException("Missing titles.json.");
        using var localized = JsonDocument.Parse(File.ReadAllText(titlePath));
        var titles = localized.RootElement.GetProperty("Items").EnumerateArray()
            .ToDictionary(item => item.GetProperty("Id").GetInt32());
        if (titles.Count != tips.Length) throw new InvalidDataException("Incorrect title count.");
        var required = new HashSet<string>(StringComparer.Ordinal) { titleKey };
        void Pair(string name)
        {
            required.Add(Prefix + name + "_normal.png");
            required.Add(Prefix + name + "_hover.png");
        }
        foreach (var item in tips)
        {
            var id = item.GetProperty("Id").GetInt32();
            if (!titles.TryGetValue(id, out var title) || title.GetProperty("Episode").GetInt32() != episode ||
                string.IsNullOrWhiteSpace(title.GetProperty("Title").GetString()))
                throw new InvalidDataException($"Invalid TIPS title: {id}");
            Pair("tips/" + (episode == 1 ? "tips" : "tips_") + id.ToString("000"));
        }
        if (episode == 8)
        {
            for (var id = 1; id <= 52; id++) Pair($"fragments/k_{id}");
            foreach (var id in new[] { 1,4,6,8,9,11,12,14,18,19,20,22,23,26,28,29,30,31,
                         33,35,36,37,38,39,40,43,44,45,46,47,48,49,51 })
                Pair($"fragments/k_{id}na");
            foreach (var state in new[] { "complete", "fail", "recoverable" })
                required.Add(Prefix + $"fragments/fragment_{state}.png");
        }
        if (!required.SetEquals(added.Keys))
            throw new InvalidDataException("Missing or unexpected previews for this episode.");
    }

    private static DataPackManifest ReadManifest(ZipArchive zip, HigurashiChapterProfile profile)
    {
        using var reader = zip.GetEntry("manifest.json")?.Open()
            ?? throw new InvalidDataException("Missing manifest");
        var manifest = JsonSerializer.Deserialize<DataPackManifest>(reader, Json);
        if (manifest?.formatVersion != 1 || manifest.gameId != profile.GameId ||
            manifest.chapter != profile.ChapterSlug || manifest.files == null ||
            manifest.files.Length == 0 || zip.Entries.Count != manifest.files.Length + 1)
            throw new InvalidDataException("Incorrect manifest or archive entry count.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in manifest.files)
        {
            if (f == null || string.IsNullOrWhiteSpace(f.path) || f.path.Contains('\\') ||
                f.path.Contains(':') || f.path.Split('/').Any(s => s is "" or "." or "..") ||
                !names.Add(f.path) || f.size < 0 || zip.GetEntry("data/" + f.path)?.Length != f.size)
                throw new InvalidDataException("Invalid path or length: " + f?.path);
        }
        return manifest;
    }

    public static void Verify(string path, HigurashiChapterProfile profile, DataPackFileEntry[] expected = null)
    {
        using var file = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(file));
        if (expected == null && !profile.MatchesDataPack(file.Length, hash))
            throw new InvalidDataException("Unknown ZIP fingerprint.");
        file.Position = 0;
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        var files = ReadManifest(zip, profile).files;
        if (expected != null && files.Length != expected.Length)
            throw new InvalidDataException("Unexpected file count.");
        for (int i = 0; i < files.Length; i++)
        {
            var f = files[i];
            if (expected != null && (f.path != expected[i].path || f.size != expected[i].size ||
                f.sha256 != expected[i].sha256))
                throw new InvalidDataException("Changed manifest: " + f.path);
            using var stream = zip.GetEntry("data/" + f.path).Open();
            if (!Convert.ToHexString(SHA256.HashData(stream)).Equals(f.sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Hash mismatch: " + f.path);
        }
        Console.WriteLine($"Verified EP{profile.EpisodeCode} {files.Length} {file.Length} {hash}");
    }
}
