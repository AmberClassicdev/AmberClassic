-- Syndra, Scatter the Weak: SyndraEMissile3 (1100/s), a slower line of each ray (see SyndraE.lua). NOT RETAIL: written for Amberline
-- (150/scripts/README.md). The 1.0.0.150 client has its data and no code. Its record affects friendly minions only: it pushes the Dark Spheres
-- the first line was too early for (SyndraEMissile.lua has the measures).
-- The line also meets her Dark Spheres, which nothing can target (SyndraQSpell on them), but not the one Force of Will holds.
LineMissileMeetsBuff150 = "SyndraQSpell"
LineMissileSkipsBuff150 = "SyndraWHeld"
TargetExecuteBuildingBlocks = {
  -- A Dark Sphere of hers. Riot (6 replays, 1.0.0.1501 to 154, 168 pushes): the first line to reach it pushes it, once a cast, with SyndraEMissile
  -- and SyndraEDebuff on it until the push ends. It leaves the point the wave was cast from (not where Syndra stands by then), 836 further
  -- than it lay and at most 1190 from that point, at 2000/s, a wall before that.
  { Function = BBIfHasBuff, Params = { OwnerVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraQSpell" }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Attacker", BuffName = "SyndraEImmunity" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEImmunity",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEMissile",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEDebuff",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBSetVarInTable, Params = { DestVar = "PushFrom", SrcVar = "SyndraEOrigin", SrcVarTable = "CharVars" } },
      { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Lay", ObjectVar = "Target", PointVar = "PushFrom" } },
      { Function = BBMath, Params = { Src1Var = "Lay", Src1Value = 0, Src2Value = 836, DestVar = "PushReach", MathOp = MO_ADD } },
      { Function = BBMath, Params = { Src1Var = "PushReach", Src1Value = 0, Src2Value = 1190, DestVar = "PushReach", MathOp = MO_MIN } },
      { Function = BBMath, Params = { Src1Var = "PushReach", Src2Var = "Lay", Src1Value = 0, Src2Value = 0, DestVar = "PushTime", MathOp = MO_SUBTRACT } },
      { Function = BBMath, Params = { Src1Var = "PushTime", Src1Value = 0, Src2Value = 2000, DestVar = "PushTime", MathOp = MO_DIVIDE } },
      { Function = BBMath, Params = { Src1Var = "PushTime", Src1Value = 0, Src2Value = 0.1, DestVar = "PushTime", MathOp = MO_ADD } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "PushLevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
      { Function = BBSetVarInTable, Params = { DestVar = "PushFrom", DestVarTable = "NextBuffVars", SrcVar = "PushFrom" } },
      { Function = BBSetVarInTable, Params = { DestVar = "PushReach", DestVarTable = "NextBuffVars", SrcVar = "PushReach" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "PushLevel" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEMarker",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
          DurationVar = "PushTime", BuffVarsTable = "NextBuffVars", TickRate = 0.03, CanMitigateDuration = false, IsHiddenOnClient = true } },
    } },
  } },
}
