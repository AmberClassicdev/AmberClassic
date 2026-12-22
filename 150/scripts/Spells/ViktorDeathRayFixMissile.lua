-- Viktor, Death Ray: the beam on its way (see ViktorDeathRay.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The damage is the 1.0.0.132 script's (70/115/160/205/250 + 0.7 ability power; 7.5 % of it each second for 4 s with Augment: Death), which no
-- patch note from 1.0.0.133 to 1.0.0.150 changed. ViktorEntropicBeam_hit on the unit, and ViktorDeathRayDOT (type 3, 4 s) as the beam reaches
-- it, are what Riot's 1.0.0.148 server sent; a unit standing where the line starts got them with the cast.
NotSingleTargetSpell = false
DoesntTriggerSpellCasts = true
IsDamagingSpell = true
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBSetVarInTable, Params = { DestVar = "BaseDamage", SrcValueByLevel = { 70, 115, 160, 205, 250 } } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Attacker", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Value = 0.7, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Var = "BaseDamage", Src2Value = 0, DestVar = "TotalDamage", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "TotalDamage", Src1Value = 0, Src2Value = 0.075, DestVar = "DamageForDot", MathOp = MO_MULTIPLY } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
      DamageVar = "TotalDamage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
      PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "ViktorEntropicBeam_hit.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Attacker", AttackerVar = "Attacker", BuffName = "ViktorAugmentE" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "DamageForDot", DestVarTable = "NextBuffVars", SrcVar = "DamageForDot" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "ViktorDeathRayDOT",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 4,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
