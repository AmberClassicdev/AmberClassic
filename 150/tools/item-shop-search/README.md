# Search box of the 1.0.0.150 item shop

Not retail. Two halves, both put in place by the player tool:

- `ItemShopSearch` replaces one DoInitAction tag (index 402, sprite 20510, the class `Riot.ItemShop.Main`) of the stock `DATA\Menu\ItemShop.gfx`.
- `GameShopKeyboard` puts `shop-keyboard.asm` in the memory of the game just started. The executable on the disk does not change.

They speak through the shop's movie: it sends the command `Press_currentItem` (nothing in Riot's movie sends it, and Riot's handler does nothing)
with `1` (keyboard wanted), `0` (given back) or `?` (state asked); the game's side calls `amberSearchState` (`1` or `0`) and `amberSearchKey` (the
decimal code of a character). Without the game's side the movie never shows the box.

This folder keeps only our own code; nothing of the client is stored here.

## To build the movie's tag

1. Decompile the stock movie with JPEXS 24.0.1: `-export script <out> ItemShop.gfx`.
2. In `__Packages/Riot/ItemShop/Main.as`, add `Riot.ItemShop.Main.searchInit();` after `Riot.ItemShop.Main.itemShop.cmpBroker.gold = 0;` in
   `main()`, and paste `ItemShopSearch.as` before the class's closing brace.
3. Put only that file (same folders) in a new folder and run `-importScript ItemShop.gfx <new movie> <that folder>`.
4. Compare the tags: only tag 402 may change. Its body holds the client's own class, so it never goes into the repository: put it on the file host as
   `150-v2/parts/item-shop-search-<n>.bin` before the version that asks for it, and write its name, its SHA-256 and the SHA-256 of the new
   uncompressed movie into `ItemShopSearch.cs`. The older file stays on the host for the versions that ask for it.
   A player who has an earlier changed movie keeps it unless `Apply` learns to start again from `ItemShop.gfx.before-search`.

## To build the game's side

`nasm -f bin shop-keyboard.asm -o shop-keyboard.bin`, then its base64 goes into `GameShopKeyboard.Code`. The entries at the start of the file are
those of `GameShopKeyboard.Pointers`.
