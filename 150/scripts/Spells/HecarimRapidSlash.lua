-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Rampage: Effect1 (50/85/120/155/190) + 0.6 bonus attack damage physical damage to the enemies within 350 of Hecarim;
-- minions and monsters take Effect5 (66)%. If at least one enemy is struck he gains a stack (HecarimRapidSlash2, up to Effect2 (2), 8 s)
-- and the base cooldown is Effect3 (1) s shorter for each stack he held. Reconstruction: the 350 radius (wiki); the 8 s is the wiki's Hecarim page of 4 December 2012 (the October text says "a short duration").
-- Hecarim_Q.troy sits on the root_b bone, and the second stack (not the first) lights the weapon with Hecarim_Q_buf.troy, which the 150
-- stub of HecarimRapidSlash2 preloads (RiotZed's 4.17 traffic notes, kit.hecarim.q-traffic).
-- The 0.6 bonus attack damage ratio is the wiki's (wiki.leagueoflegends.com/en-us/Hecarim/Patch_history: 60% until V8.16); the
-- tooltip's @f1@ is script-computed and the 150 record's Coefficient (0.4) is not used.
-- Rampage is an Instacast record (SpellData Flags bit 2): the 150 client draws no clip for such a cast, so the server plays the record's
-- AnimationName (Spell1_Upperbody) in the cast frame, as Riot's 4.17 server did with this spell (RiotZed, A.castAnimation). Lock false: a locked
-- play would keep Hecarim from attacking until an unlock (the Jayce trap of 0.1.17).
SelfExecuteBuildingBlocks = {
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
    { Function = BBIf, Params = { Src1Var = "Stacks", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_Q_buf.troy", BindObjectVar = "Owner", BoneName = "WEAPON", TargetBoneName = "WEAPON", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "RampageGlow", EffectIDVarTable = "CharVars" } },
      -- The 1.0.0.150 stub of HecarimRapidSlash2 also preloads hecarim_headless_q_weapon_buf.troy. Riot's server sent it with the base glow
      -- on every skin, bound to Hecarim, his weapon named as the target bone only (1.0.0.150/151 replays: 383 of 383 glows; the base glow
      -- names it as both bones). The 151 notes list no Hecarim change.
      { Function = BBSpellEffectCreate, Params = { EffectName = "hecarim_headless_q_weapon_buf.troy", BindObjectVar = "Owner", BoneName = "", TargetBoneName = "WEAPON",
          Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner",
          EffectIDVar = "RampageGlowHeadless", EffectIDVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RampageGlowShown", SrcValue = true } },
    } },
  } },
}
