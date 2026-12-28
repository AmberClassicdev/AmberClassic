# Practice panel of the game client's chat movie

`HudPracticePanel` (player tool) replaces two DoInitAction tags of the stock 1.0.0.132 `DATA\Menu\HudChat.gfx`. This folder keeps only
our own code; nothing of the client is stored here.

To build the tags again:

1. Decompile the stock movie with JPEXS: `-export script <out> HudChat.gfx`.
2. In `__Packages/Riot/Hud/Main.as`, add `Riot.Hud.Main.practiceInit();` after `_loc2_.addChild(hud);` in `main()`, and paste
   `PracticePanel.as` before the class's closing brace.
3. In `__Packages/Riot/Hud/Communication/CommandParser.as`, make `Riot.Hud.Main.practiceHeard(value);` the first line of `Add_Message`.
4. Put only those two files (same folders) in a new folder and run `-importScript HudChat.gfx <new movie> <that folder>`.
5. Compare the tags (only the DoInitAction tags of sprites 20480 and 20505 may change), then put the new tag bodies on the file host
   (`132-parts/hud-practice-<tag>.bin`, never in the repository) and write their SHA-256, the stock one and the one of the new uncompressed movie
   into `HudPracticePanel.cs`. The check `air.hud-practice-panel` runs the patch on the stock file (GAME_DATA_ROOT = the release folder).
