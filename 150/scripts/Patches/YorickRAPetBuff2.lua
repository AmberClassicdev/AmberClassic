-- NOT RETAIL. YorickRAPetBuff2 (1.0.0.132 script: the buff on Yorick's ghoul, Attacker = Yorick) for the 1.0.0.141 change "Reactivating the
-- spell while the ghoul is active now allows you to control your pet" (Omen of Death; patch notes V1.0.0.141, League of Legends wiki). The
-- 1.0.0.150 client's file preloads YorickReviveAllyGuide from this buff; its code is not in the client. While the ghoul lives, Yorick's R slot
-- holds YorickReviveAllyGuide and CharVars.GuidedPet names the ghoul; when the buff ends, the slot is YorickReviveAlly again with the R cooldown that
-- was left, less the time the ghoul lived (the steps of MordekaiserCOTGPetBuff2.lua). BBSetSpell leaves the guide without a cooldown.
-- Buffs as Riot's 150 server sent them at each revive (replay 14aa, 9 revives; the 151 replays agree): Yorick gets YorickReviveAllyGuide
-- (Aura, 25000 s); YorickRAPetBuff2 itself never reaches a client, so YorickRARevive adds it as Internal
-- (150/scripts/Patches/YorickRARevive.lua). The guide buff leaves Yorick with the ghoul.
-- YorickUnholySymbiosis on the ghoul is not a buff of this spell: Riot's clone carries the passive of the champion it copies, cast by
-- the clone itself. The 8 revives of Yorick himself show YorickUnholySymbiosis (CombatEnchancer, 25000 s, caster = the ghoul); the
-- revive of Sivir shows SivirPassive from the ghoul and no YorickUnholySymbiosis. So the add below is made only for a ghoul that copies
-- Yorick, with the ghoul as attacker. On the ghoul, Unholy Covenant counts none of its own summon buffs and changes no damage.
-- Not done: the passive of any other copied champion (SivirPassive and the like), which no script here gives a clone.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "YorickReviveAllyGuide",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000,
      BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBGetUnitSkinName, Params = { TargetVar = "Owner", DestVar = "CopiedName" } },
    { Function = BBIf, Params = { Src1Var = "CopiedName", Value2 = "Yorick", CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "YorickUnholySymbiosis",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
        Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
    { Function = BBSetVarInTable, Params = { DestVar = "GuidedPet", DestVarTable = "CharVars", SrcVar = "Owner" } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "GhostCooldown", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellCooldownTime } },
    { Function = BBSetVarInTable, Params = { DestVar = "GhostCooldown", DestVarTable = "InstanceVars", SrcVar = "GhostCooldown" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "GhostCast", SecondsVarTable = "InstanceVars" } },
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "YorickReviveAllyGuide",
      TargetVar = "Attacker" } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "YorickReviveAllyGuide" } },
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "YorickReviveAlly",
      TargetVar = "Attacker" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "GhostCast", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Elapsed", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "GhostCooldown", Src1VarTable = "InstanceVars", Src2Var = "Elapsed", Src1Value = 0, Src2Value = 0,
      DestVar = "Cooldown", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_MAX } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 3, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Attacker", BroadcastEvent = false } },
  } },
}
