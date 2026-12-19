-- NOT RETAIL. KhazixWLong: Void Spike once Spike Racks is evolved. Same script as KhazixW.lua.
-- NOT RETAIL. Void Spike, 1.0.0.150 (Kha'Zix released in 1.0.0.148). The globals are the 150 file's. Kha'Zix fires KhazixWMissile
-- (ExtraSpell1) toward the clicked point, as far as the missile's cast range; the spike explodes on the first enemy it hits
-- (KhazixWMissile.lua). khazix_w_cas_l.troy and khazix_w_cas_r.troy, which the 150 file preloads, are drawn on his two spike bones
-- (L_Spikes, R_Spikes of the 150 skeleton; the bones are read from the names, no source gives them).
-- Evolved Spike Racks (KhazixWLong, the same script): three spikes in a cone, 22 degrees apart (the RiotZed public source's angle; no 150
-- source gives one): the middle one is KhazixWMissile, the side ones KhazixWMissileSides (ExtraSpell2). A ready Unseen Threat is spent to
-- slow and damage every enemy struck (150 tooltip), and the three spikes are then KhazixWMissileSidesEnhanced (ExtraSpell3), the spell
-- whose 150 file preloads Unseen Threat's hit effect and slow; that all three are, and not the side ones only, is this file's reading of
-- the tooltip. A unit is struck once per cast, and Kha'Zix healed once, however many blasts reach them.
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Reach", DataField = "CastRange", SpellName = "KhazixWMissile"}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "SpikePos"}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixWSelfHealing", ResetDuration = 0}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_w_cas_l.troy", Flags = 0, EffectIDVar = "CastLeft", BoneName = "L_Spikes", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_w_cas_r.troy", Flags = 0, EffectIDVar = "CastRight", BoneName = "R_Spikes", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 1, DestVar = "Racks"}},
  {Function = BBIf, Params = {Src1Var = "Racks", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 22, PositionVar = "LeftPos"}},
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = -22, PositionVar = "RightPos"}},
    {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
      {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage", ResetDuration = 0}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "SpikePos", EndPosVar = "SpikePos",
        OverrideCastPosition = false, SlotNumber = 2, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "LeftPos", EndPosVar = "LeftPos",
        OverrideCastPosition = false, SlotNumber = 2, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RightPos", EndPosVar = "RightPos",
        OverrideCastPosition = false, SlotNumber = 2, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "SpikePos", EndPosVar = "SpikePos",
        OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "LeftPos", EndPosVar = "LeftPos",
        OverrideCastPosition = false, SlotNumber = 1, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RightPos", EndPosVar = "RightPos",
        OverrideCastPosition = false, SlotNumber = 1, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false}},
    }},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "SpikePos", EndPosVar = "SpikePos",
      OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false}},
  }},
}
