-- NOT RETAIL. Vilemaw's Vortex (TT_SpiderbossVortex, Data*Spell1 of TT_Spiderboss.inibin; 1.0.0.150, the new Twisted Treeline), cast by its
-- rotation (TT_ActionTimer). "Vilemaw has a powerful AoE conical pull attack" (LoL wiki, page Vilemaw, revision of 19 October 2012); "pulls all
-- units into him" (mobafire guide, January 2013). The record: a homing web (CastType 1, MissileEffect TT_spider_mis.troy, MissileSpeed 1300)
-- at one unit within CastRange 1500, the WebReel animation, ChannelDuration 1.4, the stub flags NotSingleTargetSpell and IsDamagingSpell and
-- preloads TT_SpiderbossVortexStun (whose stub preloads tt_spider_webreel_beam.troy); TT_SpiderbossVortexCaster preloads tt_spider_webreel.troy.
-- When the web lands, every enemy unit within CastRange in the cone in front of Vilemaw (which never turns: Riot's server sent no facing for it
-- in its one replayed fight, 1.0.0.151 0b45a6be; the rotation casts the Vortex only at a champion inside the cone) (CastConeAngle, the whole opening) is reeled in
-- (TT_SpiderbossVortexStun) for ChannelDuration. Reconstruction: the cone is the record's CastConeAngle (45, the field's default: the spell
-- targets a unit, TargettingType 1), the reel lasts the channel, and the spell deals no damage (the records hold no amount).
TargetExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", SpellName = "TT_SpiderbossVortex", DataField = "CastRange" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cone", SpellName = "TT_SpiderbossVortex", DataField = "CastConeAngle" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Reel", SpellName = "TT_SpiderbossVortex", DataField = "ChannelDuration" } },
  { Function = BBMath, Params = { Src1Var = "Cone", Src1Value = 0, Src2Value = 0.5, DestVar = "Half", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Cone", Src1Value = 0, Src2Value = -0.5, DestVar = "NegHalf", MathOp = MO_MULTIPLY } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "tt_spider_webreel.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0,
      FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
      FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Range",
      Flags = "AffectEnemies AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
    { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "Unit", OutputAngleVar = "Angle" } },
    { Function = BBIf, Params = { Src1Var = "Angle", Src2Var = "Half", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Angle", Src2Var = "NegHalf", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "TT_SpiderbossVortexStun", BuffAddType = BUFF_REPLACE_EXISTING,
              StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Reel", BuffVarsTable = "NextBuffVars",
              TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        } },
      } },
    } },
  } },
}
