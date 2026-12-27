using Amberline.AirCompanion;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// NOT RETAIL: the file share on a Linux server (<see cref="LinuxShareFile"/>), where server.host-file-share cannot reach: a locked install and the
/// data folder. Synthetic folders only. Does nothing on Windows, whose rules the other share checks hold.
/// </summary>
public static class LinuxFileShareChecks
{
    [Check("server.host-file-share-linux")]
    public static void OnlyAnInstallNobodyElseCanChangeIsSharedAndNeverTheDataFolder()
    {
        if (!OperatingSystem.IsLinux()) return;
        var root = Directory.CreateTempSubdirectory("league-linux-share-").FullName;
        try
        {
            var game = HostFolderChecks.Game(Path.Combine(root, "game", "projects", "lol_game_client", "releases", "0.0.0.51"));
            var air = HostFolderChecks.Air(Path.Combine(root, "air"));
            var pins = HostFolderChecks.Pins(game, air);
            var data = Path.Combine(root, "data");
            Directory.CreateDirectory(data);
            var file = Path.Combine(game, "DATA", "file.bin");
            File.WriteAllBytes(file, [1, 2, 3]);
            var mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
            foreach (var each in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)) File.SetUnixFileMode(each, mode);
            HostFileShare.Shared Build(string folder, bool install = true) => HostFileShare.Build(game, air, folder, (pins.GameSha256, pins.AirSha256, pins.LauncherSha256),
                null, install ? [root] : [], Path.Combine(data, "file-share.json"));
            void Refused(string what, string reason, string? folder = null)
            {
                var shared = Build(folder ?? data);
                TestAssert.True(shared.Problem?.Contains(reason, StringComparison.Ordinal) == true && shared.Files.Count == 0, $"{what}: {shared.Problem ?? "shared"}");
            }

            var whole = Build(data);
            TestAssert.Equal<string?>(null, whole.Problem, "an install that is this account's alone");
            var path = HostFileShare.GameRoot + "/DATA/file.bin";
            TestAssert.Equal(file, whole.Files[path].Source, "a listed file");
            TestAssert.True(whole.Files[path].Id is { Length: > 0 } && whole.Files[path].Id != whole.Files[HostFileShare.AirRoot + "/LolClient.exe"].Id, "each file of the install has its own identity");
            TestAssert.False(whole.Open, "nobody else can change the files");

            // The accounts, the certificate and the settings are in the data folder: a shared folder that holds it is not shared. It was, with Windows' separator.
            Refused("a data folder inside the game folder", "holds Amberline's own data folder", Path.Combine(game, "data"));
            Refused("a game folder inside the data folder", "holds Amberline's own data folder", Path.Combine(root, "game"));
            TestAssert.False(FolderMove.Inside(root + "-other", root), "a folder whose name only starts the same is not inside");

            foreach (var other in new[] { UnixFileMode.GroupWrite, UnixFileMode.OtherWrite })
            {
                File.SetUnixFileMode(file, mode | other);
                Refused($"a file of the install with {other}", "other accounts on this server can change");
                var outside = Build(data, install: false);
                TestAssert.True(outside.Problem is null && outside.Open, "the same file of a folder that is not the install: shared, with the warning");
            }
            File.SetUnixFileMode(file, mode);

            File.WriteAllBytes(Path.Combine(root, "beside.bin"), [9]);
            var second = System.Diagnostics.Process.Start("ln", [file, Path.Combine(root, "second-name.bin")]);
            second.WaitForExit();
            TestAssert.Equal(0, second.ExitCode, "ln");
            Refused("a file of the install with a second name", "has a second name");
            File.Delete(Path.Combine(root, "second-name.bin"));

            var link = Path.Combine(game, "DATA", "link.bin");
            File.CreateSymbolicLink(link, Path.Combine(root, "beside.bin"));
            Refused("a symbolic link in the game folder", "is a link, which is never shared");
            File.Delete(link);

            // The game folder reached through a linked parent: every file leads elsewhere than its listed path.
            Directory.CreateSymbolicLink(Path.Combine(root, "linked"), Path.Combine(root, "game"));
            var through = HostFileShare.Build(Path.Combine(root, "linked", "projects", "lol_game_client", "releases", "0.0.0.51"), air, data,
                (pins.GameSha256, pins.AirSha256, pins.LauncherSha256), null, [], Path.Combine(data, "file-share.json"));
            TestAssert.True(through.Problem?.Contains("is reached through a link", StringComparison.Ordinal) == true, "a game folder reached through a link: " + through.Problem);
            Directory.Delete(Path.Combine(root, "linked"));

            TestAssert.Equal<string?>(null, Build(data).Problem, "shared again");
        }
        finally { Directory.Delete(root, true); }
    }
}
