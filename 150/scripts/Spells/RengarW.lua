-- Rengar, Battle Roar (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- 1.0.0.150 tooltip: "Deals Effect5 (+AP) magic damage to enemies in the area. Grants Effect3 Armor and Magic resist for 3 seconds if an
-- enemy is hit. Ferocity bonus: Heals Rengar for 15% of his max health." One Ferocity when it hits an enemy. The armor buff of the client
-- is RengarWArmorMR (icon and name RengarWBuff). Effects, all named by the 1.0.0.150 stub: RengarWRoar on him (RengarWRoarMax with five
-- Ferocity), RengarW_tar on each enemy hit (RengarWMax_tar), RengarWHeal on the heal.
-- Wiki of October 2012: the cooldown of 15/14/13/12/11 s, which the 150 data leaves at 0 (the tooltip shows a computed value).
-- Battle Roar is an Instacast record (SpellData Flags bit 2): the 150 client draws no clip for such a cast, so the server plays the record's
-- AnimationName (Spell2) in the cast frame, as Riot's 4.17 server did with this spell (RiotZed, A.castAnimation). Lock false: a locked
-- play would keep Rengar from attacking until an unlock (the Jayce trap of 0.1.17).
SelfExecuteBuildingBlocks = {
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 5, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", DataField = "Coefficient" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", DataField = "CastRadius" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Hit", SrcValue = 0 } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Max", SrcVar = "Empowered", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Max", DestVarTable = "NextBuffVars", SrcVar = "Max" } },
  { Function = BBIf, Params = { Src1Var = "Max", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", PosVar = "Owner", EffectName = "RengarWRoarMax.troy", Flags = 0, EffectIDVar = "RoarFx",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", PosVar = "Owner", EffectName = "RengarWRoar.troy", Flags = 0, EffectIDVar = "RoarFx",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSetVarInTable, Params = { DestVar = "Hit", SrcValue = 1 } },
    { Function = BBIf, Params = { Src1Var = "Max", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "RengarWMax_tar.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
          FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "RengarW_tar.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
          FollowsGroundTilt = false, FacesTarget = false } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Hit", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Resist", DestVarTable = "NextBuffVars", Effect = 3, LevelVar = "Level" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarWArmorMR", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetPAROrHealth, Params = { DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.15, DestVar = "Heal", MathOp = MO_MULTIPLY } },
    { Function = BBIncHealth, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Heal", HealerVar = "Owner" } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarWHeal.troy", Flags = 0, BindFlexToOwnerPAR = true, EffectIDVar = "HealFx",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Hit", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 1, PARType = PAR_OTHER } },
    } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Cooldown", SrcValue = 16 } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Level", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_SUBTRACT } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_MULTIPLY } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 1, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
  -- Empowered cast: each basic ability gets back what was left of its cooldown (CharScriptRengar.lua, RengarManager.lua), after the
  -- roar's own cooldown above.
  { Function = BBIf, Params = { Src1Var = "RestoreBasic", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "RestoreBasic", DestVarTable = "CharVars", SrcValue = 0 } },
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "BasicReady0", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 0, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    { Function = BBMath, Params = { Src1Var = "BasicReady1", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 1, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    { Function = BBMath, Params = { Src1Var = "BasicReady2", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 2, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
  } },
}
