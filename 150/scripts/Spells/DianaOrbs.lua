-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Pale Cascade: three orbs (DianaOrbsMissile, circle missiles round Diana like Ahri's Fox-Fire) and a shield (DianaShield). An orb that
-- touches an enemy bursts for DianaOrbs' Effect2 (20/34/48/62/76) + Coefficient (0.2) ability power, magic damage, to the enemies
-- near it. The shield absorbs Effect3 (55/80/105/130/155 at ranks 1-5) + Coefficient2 (0.45) ability power for Effect1 (4) seconds; it is
-- put back whole when the third orb bursts (the 150 tooltip: "This shield is refreshed if the third sphere detonates").
-- Riot's own 1.0.0.150 server (NA spectator replay 97b41d48, 29 casts): with the cast it added the DianaOrbs buff on Diana (4 s, shown)
-- and set the W cooldown to 0; the buff left when the third orb burst (or at 4 s) and the full cooldown was set then.
-- Not again while the DianaOrbs buff is on her: the cast sets the W cooldown to 0 (Riot 150), so a quick second press would add a second shield and
-- three more orbs. The buff leaves when the third orb bursts or at 4 s, and the full cooldown starts then (OnBuffDeactivate below).
CanCastBuildingBlocks = {
  { Function = BBSetReturnValue, Params = { SrcValue = true } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Nothing", BuffName = "DianaOrbs" }, SubBlocks = {
    { Function = BBSetReturnValue, Params = { SrcValue = false } },
  }},
}
SelfExecuteBuildingBlocks = {
  -- DianaOrbs carries the Instacast flag (SpellData Flags bit 2): the 1.0.0.150 client plays no clip for it, the server plays the data's
  -- AnimationName (Spell2), blended and unlocked (RiotZed 4.17 replays it from 4.14 captures, kit.authored.record-animation-replay).
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell2", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = true, Lock = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Level" } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "OrbDamage", Effect = 2 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "OrbRatio", Coefficient = 1 } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "OrbRatio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "OrbBonus" } },
  { Function = BBMath, Params = { Src1Var = "OrbDamage", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "OrbBonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "OrbDamage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Shield", Effect = 3 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "ShieldRatio", Coefficient = 2 } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "ShieldRatio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "ShieldBonus" } },
  { Function = BBMath, Params = { Src1Var = "Shield", Src1Value = 0, Src2Var = "ShieldBonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "NextBuffVars", DestVar = "ShieldAmount" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "OrbShield", SrcVar = "ShieldAmount", SrcVarTable = "NextBuffVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "OrbsBurst", SrcValue = 0 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 1 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "OrbShieldDuration", SrcVar = "Duration" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Refreshed", SrcValue = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaShield", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaOrbs", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 4, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, Src = 0, BroadcastEvent = false } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 0, PositionVar = "Point1" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 120, PositionVar = "Point2" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 240, PositionVar = "Point3" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", OverrideCastPosVar = "Point1", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 3, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", OverrideCastPosVar = "Point2", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 3, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", OverrideCastPosVar = "Point3", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 3, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false } },
}
-- The DianaOrbs buff: its end starts the W cooldown (full, with cooldown reduction).
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "FullCooldown", DataField = "Cooldown", DataFieldByLevel = true, SpellName = "DianaOrbs", LevelVar = "Level" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Multiplier", Src2Var = "FullCooldown", Src1Value = 0, Src2Value = 0, DestVar = "NewCooldown", MathOp = MO_MULTIPLY } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "NewCooldown", SlotNumber = 1, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true } },
  -- Orbs left when it runs out: the sound Fox-Fire's flames make then (Riot's 1.0.0.150/151 replays: 119 of 119 ends by time with an orb left,
  -- none of the 381 others; the 150 stub of this spell preloads it).
  { Function = BBGetBuffRemainingDuration, Params = { BuffName = "DianaOrbs", DestVar = "Remaining", TargetVar = "Owner" } },
  { Function = BBIf, Params = { Src1Var = "Remaining", Value2 = -0.001, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Ahri_foxfire_obd-sound.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "BUFFBONE_GLB_WEAPON_1", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
}
