# Practice panel of the game client's chat movie

`HudPracticePanel` (player tool) replaces two DoInitAction tags of the stock `DATA\Menu\HudChat.gfx` (the 1.0.0.150 client ships the same file as 1.0.0.132, byte for byte: SHA-256 E290C76A...). This folder keeps only
our own code; nothing of the client is stored here.

To build the tags again:

1. Decompile the stock movie with JPEXS: `-export script <out> HudChat.gfx`.
2. In `__Packages/Riot/Hud/Main.as`, add `Riot.Hud.Main.practiceInit();` after `_loc2_.addChild(hud);` in `main()`, and paste
   `PracticePanel.as` before the class's closing brace.
3. In `__Packages/Riot/Hud/Communication/CommandParser.as`, make `Riot.Hud.Main.practiceHeard(value);` the first line of `Add_Message`.
4. Put only those two files (same folders) in a new folder and run `-importScript HudChat.gfx <new movie> <that folder>`.
5. Compare the tags (only the DoInitAction tags of sprites 20480 and 20505 may change), then copy the new tag bodies, the stock SHA-256
   and the SHA-256 of the new uncompressed movie into `HudPracticePanel.cs`. The check `air.hud-practice-panel` runs the patch on the
   stock file (GAME_DATA_ROOT = the release folder).

## Champion list (1.0.0.150)

The list of the champion grid is changed in the built tag, not by a new JPEXS build: JPEXS 21 to 25 compile the same source to other
bytes than the tag that was tried in the game. Edit `practiceChampions` in `PracticePanel.as` (alphabetical), then

    python3 set_champions.py ../../src/Amberline.AirCompanion/HudPracticePanel.cs PracticePanel.as

prints the new base64 body of tag 138; put it in `HudPracticePanel.cs`, move the old `PatchedBody` to `EarlierBodies` and set the new
one (SHA-256 of the uncompressed movie the patch writes). `--check` proves the writer gives the current tag back for the current list.
19 December 2026: the 15 champions 1.0.0.150 adds to 1.0.0.132 (Darius to Zyra). Checked by decompiling the old and the new movie with
JPEXS 24.1.0: the only difference is the list. Not tried in the game.
