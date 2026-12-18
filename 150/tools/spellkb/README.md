# spellkb

Reads the 1.0.0.132 spell scripts and writes `SpellKnowledge.cs` (the bots' table of what each champion spell does).

1. `pip install lupa`
2. `python3 dump.py <game>/DATA/Spells json` — loads every `.luaobj` (4-byte size_t bytecode, converted by `conv.py`) and dumps its building-block tables as JSON.
3. `python3 extract.py json` — walks each champion spell (`champspells8.txt`: slots and ExtraSpell1-8 from the character inibins; `flags.txt`: spell flags) and writes `kb.json`.
4. `python3 gen_cs.py ../../src/Amberline/Simulation/Bots/Brains/SpellKnowledge.cs`
