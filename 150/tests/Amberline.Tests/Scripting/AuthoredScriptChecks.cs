using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Scripting.BuildingBlocks.Runtime;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL: the scripts written for Amberline in 150/scripts (LuaTableSource, AuthoredScripts). The client 1.0.0.150 ships its spell
/// scripts without gameplay, and the new champions have no shipped script anywhere, so their kits are written by hand as building blocks.
/// </summary>
public static class AuthoredScriptChecks
{
    [Check("scripting.authored-source-reads-like-a-compiled-chunk")]
    public static void SourceHasTheCompiledShapes()
    {
        const string text = """
            -- a comment
            --[[ a long
            comment ]]
            NotSingleTargetSpell = true
            DoesntBreakShields = false
            local Amount = -12.5
            Names = { "a", 'b', [[c]] }
            Mixed = { 1, Key = 2, ["Other"] = "x" }
            Empty = {}
            OnBuffActivateBuildingBlocks = {
              { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } ;},
              { Function = BBIf, Params = { Src1Var = "X", Value2 = Amount, CompareOp = CO_EQUAL }, SubBlocks = {
                  { Function = BBApplyDamage, Params = { Damage = 0x10, Ratio = 1e-1 } },
              } },
            }
            """;
        var loaded = LuaTableSource.Load(text, "check");
        TestAssert.Equal(LuaLoadStatus.Success, loaded.Status, loaded.Error ?? "");
        var g = loaded.Globals;
        TestAssert.Equal(new[] { "NotSingleTargetSpell", "DoesntBreakShields", "Names", "Mixed", "Empty", "OnBuffActivateBuildingBlocks" },
            g.Keys.ToArray(), "global order (a local is not a global)");
        TestAssert.Equal(new LuaValue.Boolean(true), g["NotSingleTargetSpell"]);
        var names = (LuaValue.Array)g["Names"];
        TestAssert.Equal(new LuaValue[] { new LuaValue.String("a"), new LuaValue.String("b"), new LuaValue.String("c") }, names.Values.ToArray());
        var mixed = (LuaValue.Map)g["Mixed"];
        TestAssert.Equal(new LuaValue.Number(2), mixed.Values[new LuaValue.String("Key")]);
        TestAssert.Equal(new LuaValue.String("x"), mixed.Values[new LuaValue.String("Other")]);
        TestAssert.Equal(1, ((LuaValue.Array)mixed.Values[new LuaValue.String("[array]")]).Values.Count);
        TestAssert.Equal(0, ((LuaValue.Map)g["Empty"]).Values.Count);

        var script = BbScriptLoader.Build("check", "check.lua", g);
        TestAssert.Equal(0, script.Diagnostics.Count, string.Join("; ", script.Diagnostics.Select(d => d.Message)));
        var blocks = script.Script!.Walk().Select(pair => pair.Block.Function).ToArray();
        TestAssert.Equal(new[] { "BBSetStatus", "BBIf", "BBApplyDamage" }, blocks);
        var damage = script.Script.Walk().Single(pair => pair.Block.Function == "BBApplyDamage").Block;
        TestAssert.Equal(new BbValue.Number(16), damage.Params.Single(p => p.Key == "Damage").Value);
        // A local defined earlier stands for its value, as GETGLOBAL does in a compiled chunk.
        var compare = script.Script.Walk().Single(pair => pair.Block.Function == "BBIf").Block;
        TestAssert.Equal(new BbValue.Number(-12.5), compare.Params.Single(p => p.Key == "Value2").Value);

        foreach (var bad in new[] { "X = ", "X = { 1, 2", "X = function() end", "X = \"open", "= 1", "X = { [nil] = 1 }" })
        {
            var result = LuaTableSource.Load(bad, "bad");
            TestAssert.Equal(LuaLoadStatus.Error, result.Status, bad);
            TestAssert.True(result.Error!.Contains("line ", StringComparison.Ordinal), bad + ": " + result.Error);
        }
    }

    [Check("scripting.authored-scripts-stand-for-shipped-paths")]
    public static void WrittenFilesAnswerTheirDataPaths()
    {
        var root = GameDataPaths.AuthoredRoot;
        TestAssert.True(root is not null, "the 1.0.0.150 line finds its written scripts");
        var paths = GameDataPaths.Default;
        foreach (var folder in new[] { "Spells", "Items" })
        {
            var written = Path.Combine(root!, folder);
            foreach (var file in Directory.Exists(written) ? Directory.EnumerateFiles(written, "*.lua") : [])
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var served = paths.Data($"{folder}/{name}.luaobj");
                // The release's stub globals first (BuffName, SpellToggleSlot ...), then the written script, whose assignments win.
                TestAssert.True(File.ReadAllText(served).EndsWith(File.ReadAllText(file), StringComparison.Ordinal),
                    name + $": the merged {folder} folder holds the written script");
                TestAssert.True(BbScriptLoader.Load(paths, $"{folder}/{name}.luaobj").Script is not null, name + " loads");
            }
        }
        var characters = Path.Combine(root!, "Characters");
        if (Directory.Exists(characters))
            foreach (var file in Directory.EnumerateFiles(characters, "CharScript*.lua"))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var champion = name["CharScript".Length..];
                TestAssert.Equal(Path.GetFullPath(file), Path.GetFullPath(paths.Data($"Characters/{champion}/Scripts/{name}.luaobj")), name);
            }
        TestAssert.True(GameDataPaths.AuthoredCharacterScript("Characters/X/Scripts/CharScriptX.inibin") is null, "only scripts are redirected");
    }

    [Check("scripting.authored-scripts-load-and-name-known-functions")]
    public static void EveryWrittenScriptLoadsAndCallsKnownFunctions()
    {
        var root = GameDataPaths.AuthoredRoot;
        TestAssert.True(root is not null, "the 1.0.0.150 line finds its written scripts");
        var files = Directory.EnumerateFiles(root!, "*.lua", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        var problems = new List<string>();
        foreach (var file in files)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var loaded = LuaTableSource.Load(File.ReadAllText(file), file);
            if (loaded.Status != LuaLoadStatus.Success)
            {
                problems.Add(loaded.Error!);
                continue;
            }
            var built = BbScriptLoader.Build(name, file, loaded.Globals);
            problems.AddRange(built.Diagnostics.Select(d => $"{name}: {d.Message}"));
            if (built.Script is null) continue;
            foreach (var (hook, block) in built.Script.Walk())
            {
                if (!BbBaseLibrary.TryGet(block.Function, out _) && BbNativeCatalog.OwnerOf(block.Function) is null)
                    problems.Add($"{name} {hook}: no engine function {block.Function}");
                var references = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var field in block.Params) Collect(field.Value, references);
                foreach (var reference in references)
                    if (!BbConstants.TryGetValue(reference, out _) && !BbRuntime.IsHostFunction(reference))
                        problems.Add($"{name} {hook} {block.Function}: unknown name {reference}");
            }
        }
        TestAssert.Equal(Array.Empty<string>(), problems.ToArray(), string.Join(Environment.NewLine, problems));
    }

    private static void Collect(BbValue value, ISet<string> names)
    {
        switch (value)
        {
            case BbValue.Reference reference: names.Add(reference.Name); break;
            case BbValue.Table table:
                foreach (var item in table.Items) Collect(item, names);
                foreach (var field in table.Fields) Collect(field.Value, names);
                break;
        }
    }
}
