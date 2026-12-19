using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Amberline.Platform;
using RtmpSharp.IO;
using RtmpSharp.IO.AMF3;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line: every body the platform hands to AIR 1.70 (each RPC answer and each push, seen through <see cref="AirWireAudit"/>)
/// while the AIR checks run, compared with the classes the 1.70 client registers (150/tools/air/air170-classes.json, written by
/// 150/tools/air/dto.py from lib/*.dat and mod/*/*.dat). The body is first written and read back as AMF3, so what is compared is what
/// crosses the wire. For each typed object: the alias is registered by 1.70; each field is one the 1.70 class can set; each value can be
/// stored in the field's declared type (Flash throws TypeError #1034 for an object or a list of the wrong class, which drops the whole
/// message, and silently converts a String, Number or Boolean of the wrong kind).
/// </summary>
public static class Air170WireAuditChecks
{
    internal sealed record ClientClass(string Alias, string Class, bool Externalizable, Dictionary<string, string> Fields, string[] ReadOnly,
        string[] Supers, string[] Interfaces)
    {
        public string Short => Class.Split("::")[^1];
        public bool Is(string type) => type == Short || Supers.Contains(type) || Interfaces.Contains(type);
    }

    internal static readonly Lazy<Dictionary<string, ClientClass>> Classes = new(() =>
    {
        using var document = JsonDocument.Parse(File.ReadAllText(WorkspaceFiles.Find(Path.Combine("tools", "air", "air170-classes.json"))));
        static string[] Strings(JsonElement e, string name) =>
            e.TryGetProperty(name, out var list) ? list.EnumerateArray().Select(x => x.GetString()!).ToArray() : [];
        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => new ClientClass(p.Name,
            p.Value.GetProperty("class").GetString()!, p.Value.GetProperty("externalizable").GetBoolean(),
            p.Value.GetProperty("fields").EnumerateObject().ToDictionary(f => f.Name, f => f.Value.GetString()!),
            Strings(p.Value, "readOnly"), Strings(p.Value, "supers"), Strings(p.Value, "interfaces")));
    });

    // mx.collections.ArrayCollection and what it is: the declared types an ArrayCollection can be stored in.
    private static readonly HashSet<string> ArrayCollectionTypes =
        ["ArrayCollection", "ListCollectionView", "ICollectionView", "IList", "IEventDispatcher", "IExternalizable", "Proxy", "Object", "*"];

    /// <summary>The client's side of an IExternalizable body: kept as bytes, never checked field by field.</summary>
    internal sealed class Opaque : IExternalizable
    {
        public void ReadExternal(IDataInput input)
        {
            // 1.70's JSON bodies (ClientSystemStatesNotification, BroadcastNotification): a 32-bit length, then the UTF-8 text.
            input.ReadUtf(input.ReadInt32());
        }

        public void WriteExternal(IDataOutput output) => throw new NotSupportedException();
    }

    /// <summary>The body as AIR receives it: written as AMF3 and read back. Throws when the platform's writer cannot encode it.</summary>
    internal static object? Wire(object? value)
    {
        var context = new SerializationContext();
        context.Register(typeof(Opaque));
        foreach (var known in Classes.Value.Values.Where(c => c.Externalizable && !c.Alias.StartsWith("flex.", StringComparison.Ordinal)))
            context.RegisterAlias(typeof(Opaque), known.Alias, false);
        using var buffer = new MemoryStream();
        using (var writer = new AmfWriter(buffer, new SerializationContext())) writer.WriteAmf3Item(value);
        using var reader = new AmfReader(new MemoryStream(buffer.ToArray()), context);
        return reader.ReadAmf3Item();
    }

    /// <summary>One problem: where it was found (the class and field), and what.</summary>
    internal sealed record Finding(string Key, string Detail);

    internal static void Inspect(object? value, string path, List<Finding> findings, HashSet<string>? seenAliases = null)
    {
        switch (value)
        {
            case AsObject typed when typed.IsTyped:
                seenAliases?.Add(typed.TypeName);
                if (!Classes.Value.TryGetValue(typed.TypeName, out var known))
                {
                    findings.Add(new($"alias {typed.TypeName}", $"{path}: AIR 1.70 registers no alias {typed.TypeName}"));
                    return;
                }
                if (known.Externalizable) return;
                foreach (var (name, field) in typed)
                {
                    if (!known.Fields.TryGetValue(name, out var type))
                    {
                        findings.Add(new($"{typed.TypeName}.{name} unknown",
                            $"{path}.{name}: {known.Short} has no settable field {name}" + (known.ReadOnly.Contains(name) ? " (getter only)" : "")));
                        continue;
                    }
                    if (Mismatch(type, field) is { } problem)
                        findings.Add(new($"{typed.TypeName}.{name} type", $"{path}.{name}: declared {type}, sent {problem}"));
                    Inspect(field, $"{path}.{name}", findings, seenAliases);
                }
                break;
            case AsObject untyped:
                foreach (var (name, field) in untyped) Inspect(field, $"{path}.{name}", findings, seenAliases);
                break;
            case string:
                break;
            case IEnumerable items:
                var index = 0;
                foreach (var item in items) Inspect(item, $"{path}[{index++}]", findings, seenAliases);
                break;
        }
    }

    /// <summary>Why <paramref name="value"/>, as read back from AMF3, does not fit an AS3 field of type <paramref name="type"/>; null when it does.</summary>
    internal static string? Mismatch(string type, object? value)
    {
        if (type is "*" or "Object") return null;
        switch (value)
        {
            case null:
                return null;
            case string:
                return type == "String" ? null : "a String";
            case bool:
                return type == "Boolean" ? null : "a Boolean";
            case int or uint or long or double or float or short or byte:
                if (type is "Number") return null;
                if (type is "int" or "uint")
                {
                    var number = Convert.ToDouble(value);
                    return number == Math.Floor(number) ? null : $"a fraction ({number})";
                }
                return $"a number ({value})";
            case DateTime:
                return type == "Date" ? null : "a Date";
            case ByteArray or byte[]:
                return type == "ByteArray" ? null : "a ByteArray";
            case ArrayCollection:
                return ArrayCollectionTypes.Contains(type) ? null : "an ArrayCollection (TypeError)";
            case AsObject typed when typed.IsTyped:
                if (!Classes.Value.TryGetValue(typed.TypeName, out var known)) return null; // reported as an unknown alias
                return known.Is(type) ? null : $"a {known.Short} (TypeError)";
            case AsObject:
                return "an untyped Object (TypeError)";
            case Opaque:
                return null;
            case IEnumerable:
                return type == "Array" ? null : "an Array (TypeError)";
            default:
                return $"a {value.GetType().Name}";
        }
    }

    /// <summary>
    /// Runs every other check of this folder with the audit listening, and fails on any body that does not fit AIR 1.70. The checks' own
    /// results do not matter here (several still assert 1.52 details); only what the platform sent while they ran does. With
    /// AIR170_AUDIT_REPORT set, the findings and the aliases never seen are also written to that file.
    /// </summary>
    [Check("server.air170-wire-audit", Serial = true, TimeoutSeconds = 1800)]
    public static void AuditEverything()
    {
        var findings = new Dictionary<string, (Finding First, int Count, HashSet<string> Where)>();
        var seen = new HashSet<string>();
        var sent = 0;
        var gate = new object();
        string? current = null;
        AirWireAudit.Observer = (where, body) =>
        {
            var found = new List<Finding>();
            HashSet<string> aliases = [];
            try { Inspect(Wire(body), where, found, aliases); }
            catch (Exception exception) { found.Add(new($"encode {where}", $"{where}: AMF3 round trip failed: {exception.GetType().Name} {exception.Message}")); }
            lock (gate)
            {
                sent++;
                seen.UnionWith(aliases);
                foreach (var finding in found)
                {
                    if (!findings.TryGetValue(finding.Key, out var entry)) entry = (finding, 0, []);
                    entry.Where.Add(current + " / " + where);
                    findings[finding.Key] = (entry.First, entry.Count + 1, entry.Where);
                }
            }
        };
        var log = new StringBuilder();
        try
        {
            var filter = Environment.GetEnvironmentVariable("AIR170_AUDIT_FILTER");
            var checks = typeof(Air170WireAuditChecks).Assembly.GetTypes()
                .Where(t => t.Namespace == typeof(Air170WireAuditChecks).Namespace && t != typeof(Air170WireAuditChecks))
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Select(m => (Method: m, Attribute: m.GetCustomAttribute<CheckAttribute>()))
                .Where(x => x.Attribute is not null && (string.IsNullOrEmpty(filter) || x.Attribute.Name.Contains(filter, StringComparison.Ordinal)))
                .OrderBy(x => x.Attribute!.Name, StringComparer.Ordinal).ToArray();
            foreach (var (method, attribute) in checks)
            {
                current = attribute!.Name;
                var clock = Stopwatch.StartNew();
                var before = sent;
                string outcome;
                try
                {
                    var run = Task.Run(() => method.Invoke(null, null));
                    outcome = run.Wait(TimeSpan.FromSeconds(120)) ? "pass" : "timeout";
                }
                catch (Exception exception) { outcome = "fail " + (exception.InnerException?.InnerException ?? exception.InnerException ?? exception).GetType().Name; }
                log.AppendLine($"{attribute.Name}: {outcome}, {sent - before} bodies, {clock.Elapsed.TotalSeconds:0.0}s");
            }
        }
        finally { AirWireAudit.Observer = null; }

        var report = new StringBuilder();
        report.AppendLine($"{sent} bodies sent, {seen.Count} aliases seen, {findings.Count} distinct findings");
        foreach (var (key, entry) in findings.OrderBy(f => f.Key, StringComparer.Ordinal))
            report.AppendLine($"- {entry.First.Detail}  [x{entry.Count}; {string.Join("; ", entry.Where.Take(3))}]");
        report.AppendLine("Aliases of 1.70 never sent during the checks:");
        foreach (var alias in Classes.Value.Keys.Where(a => !seen.Contains(a)).Order(StringComparer.Ordinal)) report.AppendLine("  " + alias);
        report.AppendLine("Checks run:");
        report.Append(log);
        if (Environment.GetEnvironmentVariable("AIR170_AUDIT_REPORT") is { Length: > 0 } output) File.WriteAllText(output, report.ToString());
        TestAssert.True(findings.Count == 0, report.ToString());
    }
}
