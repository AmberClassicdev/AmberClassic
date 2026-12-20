-- NOT RETAIL. Trinity Force (1.0.0.132 script: 25% chance, 35% slow for 2.5 seconds, the same for a ranged holder) with the 1.0.0.150 change.
-- Patch notes V1.0.0.150, Items, Trinity Force: "Slow for ranged attacks reduced to 25% from 35%." The 1.0.0.150 client text says the same
-- (game_item_tooltip_3078: "slow your target's Movement Speed by 35% for 2.5 seconds (25% slow for ranged attacks)") and the release's stub
-- of this script preloads internal_25slow beside internal_35slow. The ranged test is the one Frozen Mallet's 1.0.0.132 script makes
-- (CO_IS_RANGED on the holder). ItemSlow reads the new row (Spells/ItemSlow.lua).
-- The Sheen buff it adds learns the item's inventory slot (NextBuffVars.ItemSlot): Patches/Sheen.lua writes the slot's cooldown when it fires.
-- Patch notes V1.0.0.146: "The following items will now display their cooldown on the item itself, rather than with a buff: ..., Banshee's
-- Veil, Guardian Angel, Sheen, Lich Bane, Trinity Force, ...".
Patches = {
  { Global = "ItemOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Internal_35Slow" }, Blocks = {
      { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_RANGED }, SubBlocks = {
        { Function = "Matched", Set = { BuffName = "Internal_25Slow" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = "Matched" },
      } },
    } },
  { Global = "ItemOnSpellCastBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Sheen" }, Before = {
    { Function = BBSetVarInTable, Params = { DestVar = "ItemSlot", DestVarTable = "NextBuffVars", SrcVar = "Slot" } },
  } },
}
