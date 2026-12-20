# spellkb

Reads the 1.0.0.132 spell scripts and writes `SpellKnowledge.cs` (the bots' table of what each champion spell does).

1. `pip install lupa`
2. `python3 dump.py <game>/DATA/Spells json` — loads every `.luaobj` (4-byte size_t bytecode, converted by `conv.py`) and dumps its building-block tables as JSON.
3. `python3 extract.py json` — walks each champion spell (`champspells8.txt`: slots and ExtraSpell1-8 from the character inibins; `flags.txt`: spell flags) and writes `kb.json`.
4. `python3 gen_cs.py ../../src/Amberline/Simulation/Bots/Brains/SpellKnowledge.cs`

## 1.0.0.150: the written scripts (SpellKnowledge150.cs)

The spells written for 150 (`150/scripts/Spells`) read their numbers from the spell data at run time (`BBGetSpellEffect`,
`BBGetSpellCoefficient`), so the walk reads the 150 inibins too (`inibin.py`).

1. `python3 dump.py <150 scripts>/DATA/Spells json` (the shipped 132 scripts the 150 server still runs) and
   `python3 dump.py 150/scripts/Spells json150` (the written ones; `dump.py` reads Lua source as well as `.luaobj`).
2. `python3 champs150.py <150 game>/DATA 150/scripts/Spells > champspells150.txt` (slots and ExtraSpell1-8 of every hero with a written spell).
3. `python3 extract.py json champspells150.txt json150 <150 game>/DATA` writes `kb150.json` (written spells only, and the second forms
   other scripts set: SyndraWCast, Kha'Zix's evolved spells).
4. `python3 gen_cs150.py <150 game>/DATA ../../src/Amberline/Simulation/Bots/Brains/SpellKnowledge150.cs`. The few rows the walk cannot
   follow (a dash that hits on landing, Syndra's grab) are set by hand there, each with its reason. `SpellKnowledge.Of` reads this table first.
