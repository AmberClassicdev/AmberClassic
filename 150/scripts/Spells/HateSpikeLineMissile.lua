-- NOT RETAIL. Hate Spike's spike, 1.0.0.150 (kit remade in 1.0.0.143). The globals are the 150 file's; the 1.0.0.132 script of the same name
-- belonged to the old kit. Each enemy the line passes through takes EvelynnQ Effect1 (+ EvelynnQ Coefficient x ability power) (+ 40% of
-- bonus attack damage) magic damage: the 1.0.0.143 notes as LoL Wikia keeps them (V1.0.0.143, "+0.4 per bonus attack damage") and LoL
-- Wikia, Evelynn, rev 1458247 (2012-11-11): "(+ 40% Bonus AD)"; the 150 data has no field for it (the tooltip computes it, @f1@). A
-- champion hit adds a Dark Frenzy stack.
-- Dark Frenzy's passive (EvelynnWPassive.lua): a champion hit adds a stack once W is learned.
-- The spikes. The 150 record's MissileEffect is a sound only (fizz_seastoneactive_hit_sound.troy) and this file
-- preloads evelynn_q_mis.troy (Evelynn_QSpike.sco spikes over red and dark ground pools that last 1.5 s), so the script drew the spikes.
-- Riot's 1.0.0.151 servers (12 replays, 893 Hate Spikes) sent six evelynn_q_mis.troy per cast, at a point and bound to nothing, about
-- 0.05 s apart over the 0.3 s the spike flies (650 at 2000): one every 100 units or so. Here one is raised under the spike every 100 units,
-- through the engine's update runs for scripts written for Amberline (MissileUpdateDistanceInterval150, as JayceShockBlastMis).
MissileUpdateDistanceInterval150 = 100
SpellOnMissileUpdateBuildingBlocks = {
  {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
  -- Evelynn_Q_mis stands on the ground in Riot's 1.0.0.151 replays (4 024 of 4 175 at 0, the rest within 2); MissilePosition is at the missile's flight
  -- height, where BBSpellEffectCreate raises an unbound effect, so the effect takes the ground under it.
  { Function = BBGetGroundHeight, Params = { QueryPosVar = "MissilePosition", GroundPosVar = "EffectGround" } },
  {Function = BBSpellEffectCreate, Params = {EffectName = "evelynn_q_mis.troy", BindObjectVar = "Nothing", PosVar = "EffectGround",
    TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN,
    FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false,
    SpecificUnitOnlyVar = "Nothing"}},
}
local Frenzy = {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBIf, Params = {Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "FrenzyTime", Effect = 2, SpellName = "EvelynnW", LevelVar = "WLevel"}},
    {Function = BBGetSpellEffect, Params = {DestVar = "FrenzyMax", Effect = 5, SpellName = "EvelynnW", LevelVar = "WLevel"}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnWPassive", BuffAddType = BUFF_STACKS_AND_RENEWS,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 0, MaxStackVar = "FrenzyMax", NumberOfStacks = 1, Duration = 0,
      DurationVar = "FrenzyTime", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  }},
}}
TargetExecuteBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1, SpellName = "EvelynnQ", LevelVar = "Level"}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 1, SpellName = "EvelynnQ"}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.4, DestVar = "ADDamage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "ADDamage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
    DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
    SpellDamageRatioVar = "APRatio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
  Frenzy,
}
