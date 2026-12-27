using Amberline.Core;

namespace Amberline.Simulation.Combat;

/// <summary>One champion's part in a kill he assisted: when he last took part, and the damage he dealt to the victim in the assist window.</summary>
public readonly record struct AssistShare150(Entity Assistant, double LastAt, double Physical, double Magical, double True);

/// <summary>
/// 1.0.0.150: a transport that sends <c>OnDeathAssist</c> for each assistant of a champion's death (CombatPackets.DeathAssist). A transport
/// without it (the checks' own) gets nothing.
/// </summary>
public interface IAssistEventTransport150
{
    void SendDeathAssists(Entity victim, Entity killer, double goldGiven, IReadOnlyList<AssistShare150> assists);
}
