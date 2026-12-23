namespace Amberline.Core;

public sealed partial class Entity
{
    /// <summary>
    /// The tower defense menu borrows this hero's four spell slots in the client: its buttons cost nothing and stay usable whatever the hero
    /// suffers. Only the stat block sent to the client reads it. Never set outside that mode.
    /// </summary>
    public bool SpellSlotsLent { get; set; }
}
