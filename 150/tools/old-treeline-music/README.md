# Music of the old Twisted Treeline

Not retail. 1.0.0.150 gave the music cue of the Twisted Treeline to the new map, so the old one (`LEVELS/Map4`) plays the new map's music.
`OldTreelineMusic` in the player tool gives it its own back: the three tracks are added to the end of the music bank, `LoL_Audio.fev` gets one more cue
(45) with the old theme, and Map4's `aud_FMODMusicCueID` asks for that cue. Every other cue, and so every other map, stays as it is.

The 1.0.0.150 client still has the old theme (`LoL_Audio_Main_V29M.fev`) and a copy of the tracks (`SFX/GameMusicEvents_bank00.fsb`), but that copy is
in a newer encoding that the game's FMOD 4.32.7 cannot play: the game closes. `build.py` takes the tracks from the 1.0.0.132 client's music bank, which has the
right one.

This folder keeps only our own code; nothing of the client is stored here.

1. `python3 build.py <1.0.0.150 game folder> <1.0.0.132 GameMusicEvents_bank00.fsb> old-treeline-music-<n>.zip`
2. Put the zip on the file host as `150-v2/parts/old-treeline-music-<n>.zip` before the version that asks for it. The older file stays there.
3. Write the sizes and SHA-256 it prints into `OldTreelineMusic.cs`.
