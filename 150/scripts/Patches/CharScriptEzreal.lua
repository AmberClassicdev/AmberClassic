-- NOT RETAIL. CharScriptEzreal (1.0.0.132 script). Pulsefire Ezreal (skin 5) as Riot's server played him on the 1.0.0.150 protocol; the
-- particles are in the 150 client and the 150 stub of CharScriptEzreal preloads them. Read from the five LoLReplay replays of 1.0.0.151
-- with the skin (four spectator streams; same protocol, no Ezreal change in the 151 notes), next to each UpgradeSpellAns:
-- - the first rank of Mystic Shot, Essence Flux and Arcane Shift draws Ezreal_Pulsefire_MythicShot_Activate.troy (5),
--   _EssenceFlux_Activate (4) and _ArcaneShift_Activate (4) on the bone gun_base2; later ranks draw nothing;
-- - each rank N of Trueshot Barrage draws Ezreal_Pulsefire_TrueShot_Activate.troy on gun_base2, Ezreal_Pulsefire_Upgrayedd.troy,
--   Ezreal_Pulsefire_UpGraeddd_Model<N>.troy, Ezreal_Pulsefire_Model1_Flare.troy on gun_base2 and Ezreal_Pulsefire_Shldr_Flare<N>.troy on
--   BUFFBONE_ShoulderTube1 and BUFFBONE_ShoulderTube2, in that order (10 rank-ups: 4 of rank 1, 4 of rank 2, 2 of rank 3);
-- - each rank N of Trueshot Barrage also gives him the model Ezreal_cyber_<N> (ChangeCharacterData, flags 2, never popped: 25 of 25 in ten
--   replays of 1.0.0.151 to 154), and the 150 stub preloads it between TrueShot_Activate and Upgrayedd, the place it has here;
-- - Ezreal_cyberezreal_upgrade<N>.troy (his LevelUp voice line) closes each rank in the stub's order. It is for Ezreal's player alone like the
--   script's other voice lines, so no spectator replay can show it: read from the stub only;
-- - a unit that is not a champion and dies by Ezreal draws Ezreal_Pulsefire_Minion_Death.troy, bound to it with Ezreal as the target
--   (559; never on a champion).
-- The 132 script's own skin-5 sounds (Ezreal_cyberezreal_*, for Ezreal's player alone) are left as they are.
Patches = {
  { Global = "CharOnLevelUpSpellBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "PulsefireSkin" } },
    { Function = BBIf, Params = { Src1Var = "PulsefireSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "PulsefireRank", SpellbookType = SPELLBOOK_CHAMPION } },
        { Function = BBIf, Params = { Src1Var = "PulsefireRank", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_TrueShot_Activate.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
          { Function = BBPushCharacterData, Params = { TargetVar = "Owner", SkinName = "Ezreal_cyber_1", OverrideSpells = false, IDVar = "PulsefireModel", IDVarTable = "CharVars" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Upgrayedd.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_UpGraeddd_Model1.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Model1_Flare.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Shldr_Flare1.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "BUFFBONE_ShoulderTube1" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Shldr_Flare1.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "BUFFBONE_ShoulderTube2" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_cyberezreal_upgrade1.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
        } },
        { Function = BBElseIf, Params = { Src1Var = "PulsefireRank", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_TrueShot_Activate.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
          { Function = BBPushCharacterData, Params = { TargetVar = "Owner", SkinName = "Ezreal_cyber_2", OverrideSpells = false, IDVar = "PulsefireModel", IDVarTable = "CharVars" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Upgrayedd.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_UpGraeddd_Model2.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Model1_Flare.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Shldr_Flare2.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "BUFFBONE_ShoulderTube1" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Shldr_Flare2.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "BUFFBONE_ShoulderTube2" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_cyberezreal_upgrade2.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
        } },
        { Function = BBElseIf, Params = { Src1Var = "PulsefireRank", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_TrueShot_Activate.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
          { Function = BBPushCharacterData, Params = { TargetVar = "Owner", SkinName = "Ezreal_cyber_3", OverrideSpells = false, IDVar = "PulsefireModel", IDVarTable = "CharVars" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Upgrayedd.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_UpGraeddd_Model3.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Model1_Flare.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Shldr_Flare3.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "BUFFBONE_ShoulderTube1" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_Shldr_Flare3.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "BUFFBONE_ShoulderTube2" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_cyberezreal_upgrade3.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
        } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "Slot", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "PulsefireRank", SpellbookType = SPELLBOOK_CHAMPION } },
        { Function = BBIf, Params = { Src1Var = "PulsefireRank", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_MythicShot_Activate.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
        } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "Slot", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "PulsefireRank", SpellbookType = SPELLBOOK_CHAMPION } },
        { Function = BBIf, Params = { Src1Var = "PulsefireRank", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_EssenceFlux_Activate.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
        } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "Slot", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "PulsefireRank", SpellbookType = SPELLBOOK_CHAMPION } },
        { Function = BBIf, Params = { Src1Var = "PulsefireRank", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Ezreal_Pulsefire_ArcaneShift_Activate.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false, BoneName = "gun_base2" } },
        } },
      } },
    } },
  } },
  { Global = "CharOnKillUnitBuildingBlocks", Append = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_HERO }, SubBlocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "PulsefireSkin" } },
      { Function = BBIf, Params = { Src1Var = "PulsefireSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "Ezreal_Pulsefire_Minion_Death.troy", Flags = 0, EffectIDVar = "PulsefireFx", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false } },
      } },
    } },
  } },
}
