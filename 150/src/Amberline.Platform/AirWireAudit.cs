namespace Amberline.Platform;

/// <summary>
/// 1.0.0.150 line: one place that sees every body the platform hands to the AIR client: each RPC answer (PlatformServices.Route) and
/// each pushed message (PlatformGames.Push, AirRtmpHost.Push and Broadcast). The checks (server.air170-wire-audit) set
/// <see cref="Observer"/> and compare each body with the classes AIR 1.70 registers (150/tools/air/air170-classes.json). Null, the
/// default, costs nothing.
/// </summary>
public static class AirWireAudit
{
    /// <summary>Called with where the body goes ("rpc service.operation", "push", "broadcast") and the body.</summary>
    public static Action<string, object?>? Observer { get; set; }

    public static void Sent(string where, object? body) => Observer?.Invoke(where, body);
}
