-- NOT RETAIL. AkaliShadowSwipe, Crescent Slash (E) (1.0.0.132 script) with the 1.0.0.142 change (patch notes 1.0.0.142, riftpatchnotes.com):
-- "Now activates Mark of the Assassin secondary damage". In the 132 scripts only Akali's basic attack sets the mark off (BuffOnBeingHit of the
-- AkaliMota buff). Here a slash that reaches a unit carrying her mark does what that hook does: the mark's magic damage (Effect1 of AkaliMota at
-- the rank of her Q, plus 0.4 of her ability power as in the shipped hook), her energy back (Effect2 of AkaliMota), the impact effect, and the
-- mark is used up. Order of the two damages (slash first, then the mark) and the stealthed-target case are not documented; this is a choice.
-- The energy cost change of the same patch (60/55/50/45/40) is already in the 1.0.0.150 spell data.
-- Damage: the script computes 0.6 of her total attack damage itself (tooltip "+@f1@"), and its three BBApplyDamage also carry PhysicalDamageRatio 1,
-- which added her whole bonus attack damage on top. Riot's replays (1.0.0.150 and 151, 207 hits on champions): 144 are exactly base + 0.6 total
-- attack damage + 0.3 ability power; the League of Legends wiki of 8 November 2012 says the same (+60% AD).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "DamageToDeal" }, Count = 3, Set = { PhysicalDamageRatio = 0 } },
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Target", AttackerVar = "Owner", BuffName = "AkaliMota" }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "MotaLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION,
        SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "MotaDamage", Effect = 1, SpellName = "AkaliMota", LevelVar = "MotaLevel" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "EnergyReturn", Effect = 2, SpellName = "AkaliMota", LevelVar = "MotaLevel" } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "AkaliMota", ResetDuration = 0 } },
      { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
        DamageVar = "MotaDamage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1,
        SpellDamageRatio = 0.4, PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, PARType = PAR_ENERGY, DeltaVar = "EnergyReturn" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "akali_mark_impact_tar.troy", Flags = 0,
        EffectIDVar = "MotaExplosion", TargetObjectVar = "Target", SpecificUnitOnlyVar = "Target", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        PersistsThroughReconnect = false, BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
  } },
}
