-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Rampage: Effect1 (50/85/120/155/190) + 0.6 bonus attack damage physical damage to the enemies within 350 of Hecarim;
-- minions and monsters take Effect5 (66)%. If at least one enemy is struck he gains a stack (HecarimRapidSlash2, up to Effect2 (2), 8 s)
-- and the base cooldown is Effect3 (1) s shorter for each stack he held. Reconstruction: the 350 radius (wiki); the 8 s is the wiki's Hecarim page of 4 December 2012 (the October text says "a short duration").
-- Hecarim_Q.troy sits on the root_b bone, and the second stack (not the first) lights the weapon with Hecarim_Q_buf.troy: see
-- HecarimRapidSlash2, the stack's own script.
-- The 0.6 bonus attack damage ratio is the wiki's (wiki.leagueoflegends.com/en-us/Hecarim/Patch_history: 60% until V8.16); the
-- tooltip's @f1@ is script-computed and the 150 record's Coefficient (0.4) is not used.
-- Rampage is an Instacast record (SpellData Flags bit 2): the 150 client draws no clip for such a cast, so the server plays the record's
-- AnimationName (Spell1_Upperbody) in the cast frame, as Riot's 4.17 server did with this spell (RiotZed, A.castAnimation). Lock false: a locked
-- play would keep Hecarim from attacking until an unlock (the Jayce trap of 0.1.17).
-- Standing still he plays the whole-body clip: Idle1 to Idle4 are replaced by Spell1_Fullbody in the cast's frame and given back 0.5 to 0.77 s later
-- (Riot's 1.0.0.150 to 152 replays, 1124 casts), the life of a 0.5 s buff, held here by this script's own hidden one. Spirit of Dread does the same with
-- Spell2_Fullbody for 1 s (HecarimWAnimation.lua). Casting one while the other's clip is up ends both at once: the later cast takes the earlier
-- buff off, whose end gives the four clips back (200 of 205 with W first, 88 of 89 with Q first).
SelfExecuteBuildingBlocks = {
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "Spell1_Fullbody", OwnerVar = "Owner" } },
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle2", OverrideAnim = "Spell1_Fullbody", OwnerVar = "Owner" } },
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle3", OverrideAnim = "Spell1_Fullbody", OwnerVar = "Owner" } },
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle4", OverrideAnim = "Spell1_Fullbody", OwnerVar = "Owner" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimWAnimation", ResetDuration = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimRapidSlash", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, IsHiddenOnClient = true, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  -- Blend false: Riot's 150/151 servers send this clip with the flags 0x80 (Spell1_Upperbody 901 of 901, Spell4b_Upperbody 50 of 50 in the replays).
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell1_Upperbody", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_Q.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root_b", TargetBoneName = "root_b", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Ratio", SrcValue = 0.6 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Damage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "MinionPercent", Effect = 5 } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "MinionPercent", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "MinionDamage" } },
  { Function = BBMath, Params = { Src1Var = "MinionDamage", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "MinionDamage" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = false } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 350, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "MinionDamage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_Q_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
  } },
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "HecarimRapidSlash2", DestVar = "Stacks" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true } },
  { Function = BBGetSpellEffect, Params = { DestVar = "PerStack", Effect = 3 } },
  { Function = BBMath, Params = { Src1Var = "PerStack", Src1Value = 0, Src2Var = "Stacks", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Reduction" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Reduction", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Cooldown" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "CooldownStat", Src2Value = 0, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Cooldown" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, Src = 0, BroadcastEvent = false, SrcVar = "Cooldown" } },
  { Function = BBIf, Params = { Src1Var = "Struck", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "MaxStacks", Effect = 2 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimRapidSlash2", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 6, MaxStack = 0, MaxStackVar = "MaxStacks", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle2", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle3", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle4", OwnerVar = "Owner" } },
}
