// Automatic update of the software, the robots and the judge. Nothing is installed that is not listed in a manifest signed with the
// publisher's key (the public half is built into the software); versions only go up; the one before is kept; offline nothing changes.
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PartiesRobots;

public sealed class Update
{
    /// <summary>The number of this build of the software: raised by one for every publication of it.</summary>
    public const int Build = 5;
    private const long ManifestLimit = 64 * 1024, PackageLimit = 1L << 30;
    private static readonly string System_ = OperatingSystem.IsWindows() ? "windows" : "linux";
    private static string Exe(string name) => OperatingSystem.IsWindows() ? name + ".exe" : name;

    private readonly string _folder, _address;
    private readonly string? _key;
    private int _busy;
    /// <summary>One line for the window; empty when there is nothing to say.</summary>
    public string Said { get; private set; } = "";

    public Update(Settings set)
    {
        (_folder, _address) = (Path.Combine(set.Folder, "maj"), set.UpdateAddress);
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("cle-publique.pem");
        var pem = stream is null ? "" : new StreamReader(stream).ReadToEnd();
        _key = pem.Contains("BEGIN PUBLIC KEY", StringComparison.Ordinal) ? pem : null;
        Said = _address.Length == 0 ? "Mise à jour : par un nouveau fichier d'installation." : _key is null ? "Mises à jour automatiques : pas encore activées." : "";
    }

    private static JsonObject State(string folder)
    {
        var file = Path.Combine(folder, "etat.json");
        try { if (File.Exists(file) && JsonNode.Parse(File.ReadAllText(file)) is JsonObject o) return o; }
        catch (JsonException) { }
        return new JsonObject();
    }

    private static int Number(JsonObject state, string name) => state[name]?.GetValue<int>() ?? 0;

    private static void SaveState(string folder, JsonObject state)
    {
        var file = Path.Combine(folder, "etat.json");
        File.WriteAllText(file + ".tmp", state.ToJsonString());
        File.Move(file + ".tmp", file, true);
    }

    /// <summary>The robots' version installed by an update; 0: those reglages.json names.</summary>
    public static int Robots(string programFolder) => Number(State(Path.Combine(programFolder, "maj")), "robots");

    public static string RobotsFolder(string programFolder, int number) => Path.Combine(programFolder, "maj", "robots", number.ToString());

    /// <summary>The tool and the environment that go with one version of the robots.</summary>
    public static (string Tool, Dictionary<string, string> Environment) RobotsOf(Settings set, int number)
    {
        if (number == 0) return (set.Resolve(set.Tool), new());
        var folder = RobotsFolder(set.Folder, number);
        var tool = Path.Combine(folder, "outil", Exe("Amberline.Tools"));
        if (!File.Exists(tool)) throw new InvalidOperationException($"la version {number} des robots n'est plus sur ce disque.");
        var environment = new Dictionary<string, string> { ["AMBERLINE_AUTHORED_SCRIPTS"] = Path.Combine(folder, "scripts") };
        var exehost = Path.Combine(folder, "exehost", Exe("exehost"));
        if (File.Exists(exehost)) environment["AMBERLINE_EXEHOST"] = exehost;
        return (tool, environment);
    }

    /// <summary>Looks once. Never throws: a failed update leaves everything as it was.</summary>
    public async Task Look(Func<IEnumerable<int>> robotsStillNeeded)
    {
        if (_key is null || _address.Length == 0 || Interlocked.Exchange(ref _busy, 1) != 0) return;
        try
        {
            var address = new Uri(_address.EndsWith('/') ? _address : _address + "/");
            if (address.Scheme != "https" && !address.IsLoopback) { Said = "Mise à jour : l'adresse doit commencer par https://."; return; }
            using var web = new HttpClient { Timeout = TimeSpan.FromMinutes(20) };
            var manifest = await Small(web, new Uri(address, "manifeste.json"));
            var signature = Convert.FromBase64String(System.Text.Encoding.ASCII.GetString(await Small(web, new Uri(address, "manifeste.json.sig"))).Trim());
            using var key = ECDsa.Create();
            key.ImportFromPem(_key);
            if (!key.VerifyData(manifest, signature, HashAlgorithmName.SHA256)) { Said = "Mise à jour refusée : la signature n'est pas la bonne. Rien n'a changé."; return; }

            Directory.CreateDirectory(_folder);
            var news = new List<string>();
            foreach (var part in JsonNode.Parse(manifest)!["composants"]!.AsArray())
            {
                var (name, system) = (part!["nom"]!.GetValue<string>(), part["systeme"]!.GetValue<string>());
                if (name is not ("juge" or "robots" or "logiciel") || system != "tous" && system != System_) continue;
                var number = part["numero"]!.GetValue<int>();
                var state = State(_folder);
                var have = name == "logiciel" ? Math.Max(Build, Number(state, name)) : Number(state, name);
                if (number <= have) continue;
                Said = $"Mise à jour : téléchargement ({name}, version {number})...";
                await Install(web, address, part.AsObject(), name, number);
                state = State(_folder);
                state[name] = number;
                SaveState(_folder, state);
                news.Add(name == "logiciel" ? $"logiciel version {number} (au prochain démarrage)" : name == "juge" ? $"juge version {number} (les robots ne s'en servent pas encore)" : $"{name} version {number}");
                // The new one and the one before are kept, and whatever a series still needs.
                var keep = new HashSet<int> { number, have };
                if (name == "robots") keep.UnionWith(robotsStillNeeded());
                Clean(Path.Combine(_folder, name), keep);
            }
            Said = news.Count > 0 ? "Mis à jour : " + string.Join(", ", news) + "." : "À jour.";
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { Said = "Mise à jour : pas de connexion ou rien de publié. Le logiciel continue normalement."; }
        catch (Exception e) { Said = "Mise à jour refusée : " + e.Message + " Rien n'a changé."; }
        finally { _busy = 0; }
    }

    private static async Task<byte[]> Small(HttpClient web, Uri address)
    {
        using var answer = await web.GetAsync(address, HttpCompletionOption.ResponseHeadersRead);
        answer.EnsureSuccessStatusCode();
        using var stream = await answer.Content.ReadAsStreamAsync();
        var bytes = new byte[ManifestLimit + 1];
        var length = await stream.ReadAtLeastAsync(bytes, bytes.Length, false);
        if (length > ManifestLimit) throw new InvalidDataException("le manifeste est trop gros.");
        return bytes[..length];
    }

    private async Task Install(HttpClient web, Uri address, JsonObject part, string name, int number)
    {
        var (file, size, hash) = (part["fichier"]!.GetValue<string>(), part["taille"]!.GetValue<long>(), part["sha256"]!.GetValue<string>());
        if (file != Path.GetFileName(file) || size <= 0 || size > PackageLimit) throw new InvalidDataException("le manifeste décrit un fichier impossible.");
        var download = Path.Combine(_folder, "telechargement.zip");
        try
        {
            using (var answer = await web.GetAsync(new Uri(address, file), HttpCompletionOption.ResponseHeadersRead))
            {
                answer.EnsureSuccessStatusCode();
                using var from = await answer.Content.ReadAsStreamAsync();
                using var to = File.Create(download);
                var buffer = new byte[1 << 16];
                long total = 0;
                int read;
                while ((read = await from.ReadAsync(buffer)) > 0)
                {
                    if ((total += read) > size) throw new InvalidDataException($"{file} est plus gros qu'annoncé.");
                    await to.WriteAsync(buffer.AsMemory(0, read));
                }
                if (total != size) throw new HttpRequestException($"{file} est incomplet.");
            }
            using (var stream = File.OpenRead(download))
                if (!Convert.ToHexString(await SHA256.HashDataAsync(stream)).Equals(hash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"l'empreinte de {file} n'est pas la bonne.");

            var target = Path.Combine(_folder, name, number.ToString());
            var unpacked = target + ".tmp";
            foreach (var old in new[] { unpacked, target }) if (Directory.Exists(old)) Directory.Delete(old, true);
            // Refuses entries that would leave the folder.
            ZipFile.ExtractToDirectory(download, unpacked);
            Check(name, unpacked);
            Directory.Move(unpacked, target);
        }
        finally { File.Delete(download); }
    }

    private static void Check(string name, string folder)
    {
        if (name == "juge")
        {
            var judge = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "juge.json")))!;
            if (judge["kind"]?.GetValue<string>() != "amberline match judge" || judge["version"]?.GetValue<int>() != 1 || judge["fair_in_a_match"]?.GetValue<bool>() != true)
                throw new InvalidDataException("ce juge n'a pas le format attendu.");
            return;
        }
        var program = name == "robots" ? Path.Combine(folder, "outil", Exe("Amberline.Tools")) : Path.Combine(folder, Exe("PartiesRobots"));
        if (!File.Exists(program)) throw new InvalidDataException($"le paquet « {name} » ne contient pas son programme.");
        if (!OperatingSystem.IsWindows())
            foreach (var file in new[] { program, Path.Combine(folder, "exehost", "exehost") })
                if (File.Exists(file)) File.SetUnixFileMode(file, File.GetUnixFileMode(file) | UnixFileMode.UserExecute);
    }

    private static void Clean(string folder, HashSet<int> keep)
    {
        if (!Directory.Exists(folder)) return;
        foreach (var version in Directory.EnumerateDirectories(folder))
            if (int.TryParse(Path.GetFileName(version), out var n) && !keep.Contains(n))
                try { Directory.Delete(version, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// Puts a downloaded version of the software in the running one's place, once the window is closed (a single-file program reads
    /// itself while it runs). The new one must start first; the one replaced stays beside it as ".ancien".
    /// </summary>
    public static void ApplySoftware(string programFolder, string? running)
    {
        try
        {
            var folder = Path.Combine(programFolder, "maj");
            var state = State(folder);
            var number = Number(state, "logiciel");
            if (number <= Build || running is null || Path.GetFileName(running) != Exe("PartiesRobots")) return;
            var fresh = Path.Combine(folder, "logiciel", number.ToString(), Exe("PartiesRobots"));
            if (!File.Exists(fresh)) return;
            using (var check = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(fresh, "--verifier") { UseShellExecute = false, CreateNoWindow = true })!)
                if (!check.WaitForExit(60000) || check.ExitCode != 0) { if (!check.HasExited) check.Kill(); return; }
            var copy = running + ".nouveau";
            File.Copy(fresh, copy, true);
            var old = Path.Combine(Path.GetDirectoryName(running)!, Exe("PartiesRobots.ancien"));
            File.Move(running, old, true);
            try { File.Move(copy, running); }
            catch { File.Move(old, running); throw; }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { }
    }
}
