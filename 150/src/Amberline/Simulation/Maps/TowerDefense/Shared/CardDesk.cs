using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>
/// The one card panel each player's client has, shared by the modules: a player's questions wait in line, the first is on screen, and a click
/// goes back to the module that asked it.
/// </summary>
internal sealed class CardDesk(TowerDefenseEngine engine)
{
    private sealed record Question(object Owner, string Title, IReadOnlyList<PanelCard> Cards, Action<int> Picked, string? Button)
    {
        public bool Has(int slot) => slot < Cards.Count || Button is not null && slot == CardPanel.ButtonSlot;
    }

    private readonly Dictionary<uint, List<Question>> _waiting = [];

    /// <summary>Asks, after the questions already there. The same owner's earlier question gives its place to the new one.</summary>
    public void Ask(Entity champion, object owner, string title, IReadOnlyList<PanelCard> cards, Action<int> picked, string? button = null)
    {
        if (cards.Count is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(cards), "the panel draws one to three cards");
        if (!_waiting.TryGetValue(champion.NetId, out var line)) _waiting[champion.NetId] = line = [];
        var question = new Question(owner, title, cards, picked, button);
        var at = line.FindIndex(asked => ReferenceEquals(asked.Owner, owner));
        if (at < 0) line.Add(question);
        else line[at] = question;
        if (ReferenceEquals(line[0], question)) Show(champion, question);
    }

    public void Withdraw(Entity champion, object owner)
    {
        if (!_waiting.TryGetValue(champion.NetId, out var line)) return;
        var at = line.FindIndex(asked => ReferenceEquals(asked.Owner, owner));
        if (at < 0) return;
        line.RemoveAt(at);
        if (at == 0) Next(champion, line);
    }

    /// <summary>A line the client sent: true when it is a pick, which never shows in the chat.</summary>
    public bool Hear(Entity champion, string text)
    {
        if (CardPanel.Pick(text) is not { } slot) return false;
        if (!_waiting.TryGetValue(champion.NetId, out var line) || line.Count == 0 || !line[0].Has(slot)) return true;
        var question = line[0];
        line.RemoveAt(0);
        // The answer first: a module that asks again at once keeps its turn at the end of the line.
        question.Picked(slot);
        if (line.Count == 0 || !ReferenceEquals(line[0].Owner, question.Owner)) Next(champion, line);
        return true;
    }

    private void Next(Entity champion, List<Question> line)
    {
        if (line.Count > 0) Show(champion, line[0]);
        else engine.PanelLine?.Invoke(champion, CardPanel.Close());
    }

    private void Show(Entity champion, Question question)
    {
        foreach (var text in CardPanel.Open(question.Title, question.Cards, question.Button)) engine.PanelLine?.Invoke(champion, text);
    }
}
