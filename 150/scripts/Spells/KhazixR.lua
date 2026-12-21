-- NOT RETAIL. Void Assault, 1.0.0.150 (Kha'Zix released in 1.0.0.148). The globals are the 150 file's. Each cast stealths Kha'Zix for
-- KhazixR Effect1 seconds with Effect3 percent movement speed (KhazixRStealth) and grants Unseen Threat (KhazixPDamage). The first cast opens
-- a window of Effect2 seconds (this script's buff, KhazixR) for one more cast, free of mana (150 tooltip: "can be cast a second time within
-- Effect2 seconds"). Between the two casts the slot waits Effect1 + 2 s, the RiotZed public source's lockout from 4.17 traffic. When the
-- window ends (second cast or time out) the slot gets its full cooldown with cooldown reduction, as the 1.0.0.132 AhriTumble does for its
-- recasts. Evolved Active Camouflage: three casts in the window instead of two, and Effect4 percent less damage taken while stealthed
-- (150 tooltip; KhazixRStealth.lua). CharVars.KhazixRCasts counts the casts of the open window. The evolution points are in
-- CharScriptKhazix.lua.
-- Effects: khazix_r_invis_cas.troy at each cast, khazix_r_evo_invis_cas.troy once Active Camouflage is evolved (both preloaded by the 150
-- file), on the chest buff bone, where the RiotZed public source's 4.17 notes have the cast effect.
SelfExecuteBuildingBlocks = {
  {Function = BBGetSpellEffect, Params = {DestVar = "StealthTime", Effect = 1}},
  {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixR"}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "Window", Effect = 2}},
    -- The window's buff as Riot's server sent it (151 traffic, 77 adds): type 26 (BUFF_AmmoStack, for which the client shows the count
    -- minus one), count 2, or 3 with Active Camouflage evolved, so the icon reads the casts left. The next cast of a two-cast window is
    -- followed by the buff's removal in that traffic, as here.
    {Function = BBSetVarInTable, Params = {DestVar = "Charges", SrcValue = 2}},
    {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 3, DestVar = "Camouflage"}},
    {Function = BBIf, Params = {Src1Var = "Camouflage", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "Charges", SrcValue = 3}},
    }},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixR", BuffAddType = BUFF_STACKS_AND_RENEWS,
      StacksExclusive = true, BuffType = BUFF_AmmoStack, MaxStack = 3, NumberOfStacks = 0, NumberOfStacksVar = "Charges", Duration = 0, DurationVar = "Window",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    {Function = BBSetVarInTable, Params = {DestVar = "KhazixRCasts", DestVarTable = "CharVars", SrcValue = 1}},
    {Function = BBMath, Params = {Src1Var = "StealthTime", Src1Value = 0, Src2Value = 2, DestVar = "Lockout", MathOp = MO_ADD}},
    {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "Lockout", SlotNumber = 3, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Cost", DataField = "ManaCost", DataFieldByLevel = true}},
    {Function = BBMath, Params = {Src1Var = "Cost", Src1Value = 0, Src2Value = -1, DestVar = "Cost", MathOp = MO_MULTIPLY}},
    {Function = BBSetPARCostInc, Params = {SpellSlotOwnerVar = "Owner", SpellSlot = 3, SlotType = SpellSlots, Cost = 0, CostVar = "Cost",
      PARType = PAR_MANA}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "MaxCasts", SrcValue = 2}},
    {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 3, DestVar = "Camouflage"}},
    {Function = BBIf, Params = {Src1Var = "Camouflage", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "MaxCasts", SrcValue = 3}},
    }},
    {Function = BBMath, Params = {Src1Var = "KhazixRCasts", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "KhazixRCasts",
      DestVarTable = "CharVars", MathOp = MO_ADD}},
    {Function = BBIf, Params = {Src1Var = "KhazixRCasts", Src1VarTable = "CharVars", Src2Var = "MaxCasts", CompareOp = CO_GREATER_THAN_OR_EQUAL}, SubBlocks = {
      {Function = BBSpellBuffClear, Params = {TargetVar = "Owner", BuffName = "KhazixR"}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBMath, Params = {Src1Var = "StealthTime", Src1Value = 0, Src2Value = 2, DestVar = "Lockout", MathOp = MO_ADD}},
      {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "Lockout", SlotNumber = 3, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
    }},
  }},
  {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  }},
  {Function = BBGetSpellEffect, Params = {DestVar = "Haste", Effect = 3}},
  {Function = BBMath, Params = {Src1Var = "Haste", Src1Value = 0, Src2Value = 100, DestVar = "MoveSpeed", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 3, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "khazix_r_evo_invis_cas.troy", Flags = 0, EffectIDVar = "Cast", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "khazix_r_invis_cas.troy", Flags = 0, EffectIDVar = "Cast", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixRStealth", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Haste, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "StealthTime",
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSetPARCostInc, Params = {SpellSlotOwnerVar = "Owner", SpellSlot = 3, SlotType = SpellSlots, Cost = 0, PARType = PAR_MANA}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "FullCooldown", DataField = "Cooldown", DataFieldByLevel = true, SpellName = "KhazixR",
    LevelVar = "Level"}},
  {Function = BBGetStat, Params = {Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat"}},
  {Function = BBMath, Params = {Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD}},
  {Function = BBMath, Params = {Src1Var = "Multiplier", Src2Var = "FullCooldown", Src1Value = 0, Src2Value = 0, DestVar = "NewCooldown", MathOp = MO_MULTIPLY}},
  {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "NewCooldown", SlotNumber = 3, SlotType = SpellSlots,
    SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
}
