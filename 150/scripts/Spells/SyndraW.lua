-- Syndra, Force of Will (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- First cast: Syndra grabs a Dark Sphere or an enemy minion or neutral monster near the target point and holds it for up to 5 s; the slot
-- becomes SyndraWCast. Second cast: she throws it (SyndraWCast.lua). The cooldown (SyndraWCast's) starts at the throw or when the hold ends.
-- Dragon and Baron Nashor cannot be grabbed (LoL Wikia, Syndra, revision of 2012-09-30); they carry ResistantSkin / ResistantSkinDragon,
-- which the shipped scripts test for the same purpose (SejuaniArcticAssaultMinion). A grabbed sphere's duration is refreshed (same page).
-- Names as the 1.0.0.150 stubs have them: the buff on Syndra is SyndraWTooltip (BuffName SyndraW, icon SyndraW2), the buff on a held
-- minion is this script, SyndraW (its popup is "Suppressed"). The stub preloads the effects: Syndra_W_tar1, Syndra_W_tar2 and Syndra_W_Beam,
-- the WB names and the W5 / WB5 names for rank 5.
-- Riot's own servers (replay 1.0.0.1501 ac137bec, 64 grabs): Syndra_W_tar1 on Syndra, Syndra_W_tar1 and Syndra_W_tar2 on the held object
-- and Syndra_W_Beam from Syndra to it (W5 names at rank 5), the same for a sphere and a minion. A held
-- minion gets SyndraWBuff (5 s), a sphere no buff.
-- The Ancient Golem (3 grabs, replays 151 3f5d, 899c and 152 5191; no other monster): Syndra_WB_tar1 and Syndra_WB_tar2 on it instead of the W
-- names, and when she throws it Syndra gets 10 mana with ManaPotion_itm (SyndraWMana.lua). Not done, no source: what the 1.0.0.150 stubs
-- SyndraWDebuff (Burning) and SyndraWSpeed (invis_runes_01) gave for the other monsters; nobody grabbed a Lizard Elder in the replays.
-- Reconstruction (RiotZed 4.17, MIT, content/kits/authored/syndra.lua, read for the sequence, not for its names): a click within 140 of a
-- sphere or a minion picks it, else the sphere nearest to Syndra within CastRange; a grab with nothing to take costs nothing; the clip
-- Spell2_pull is played at the grab; two effects on the held object and a beam from Syndra's hand to it.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  -- 1.0.0.150: Riot's server turned the caster here (0x4D in the cast's frame, 70 of 70 of the 150/151 replays).
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 0 } },
  { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "TargetPos", Range = 140,
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Unit", MaximumUnitsToPick = 1, BuffNameFilter = "SyndraQSpell",
      InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "Unit" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 1 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Found", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "TargetPos", Range = 140,
        Flags = "AffectEnemies AffectNeutral AffectMinions ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Unit", CasterVar = "Unit", BuffName = "ResistantSkin" }, SubBlocks = {
        { Function = BBIfNotHasBuff, Params = { OwnerVar = "Unit", CasterVar = "Unit", BuffName = "ResistantSkinDragon" }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "Unit" } },
          { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 2 } },
        } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Found", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
    { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Range",
        Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Unit", MaximumUnitsToPick = 1, BuffNameFilter = "SyndraQSpell",
        InclusiveBuffFilter = true }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "Unit" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 1 } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Found", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Cost", DataField = "ManaCost", DataFieldByLevel = true, LevelVar = "Level" } },
    { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Cost", PARType = PAR_MANA } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SlotNumber = 1, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
        OwnerVar = "Owner", BroadcastEvent = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraHeld", DestVarTable = "CharVars", SrcVar = "Held" } },
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraHeldKind", DestVarTable = "CharVars", SrcVar = "Found" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell2_pull", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
    { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_hand", TargetBoneName = "Bird_head", EffectName = "Syndra_W5_tar1.troy", Flags = 0, EffectIDVar = "SyndraHeldFx4", EffectIDVarTable = "CharVars",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_hand", TargetBoneName = "Bird_head", EffectName = "Syndra_W_tar1.troy", Flags = 0, EffectIDVar = "SyndraHeldFx4", EffectIDVarTable = "CharVars",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraHeldGolem", DestVarTable = "CharVars", SrcValue = 0 } },
    { Function = BBIf, Params = { Src1Var = "Found", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Held", AttackerVar = "Held", BuffName = "SyndraWBuff", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBGetUnitSkinName, Params = { TargetVar = "Held", DestVar = "HeldName" } },
      { Function = BBIf, Params = { Src1Var = "HeldName", Value2 = "AncientGolem", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SyndraHeldGolem", DestVarTable = "CharVars", SrcValue = 1 } },
      } },
      { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "SyndraHeldGolem", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_WB5_tar1.troy", Flags = 0, EffectIDVar = "SyndraHeldFx1", EffectIDVarTable = "CharVars",
              TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_WB5_tar2.troy", Flags = 0, EffectIDVar = "SyndraHeldFx2", EffectIDVarTable = "CharVars",
              TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_W5_tar1.troy", Flags = 0, EffectIDVar = "SyndraHeldFx1", EffectIDVarTable = "CharVars",
              TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_W5_tar2.troy", Flags = 0, EffectIDVar = "SyndraHeldFx2", EffectIDVarTable = "CharVars",
              TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
        } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_hand", TargetBoneName = "spine", EffectName = "Syndra_W5_beam.troy", Flags = 0, EffectIDVar = "SyndraHeldFx3", EffectIDVarTable = "CharVars",
            TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "SyndraHeldGolem", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_WB_tar1.troy", Flags = 0, EffectIDVar = "SyndraHeldFx1", EffectIDVarTable = "CharVars",
              TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_WB_tar2.troy", Flags = 0, EffectIDVar = "SyndraHeldFx2", EffectIDVarTable = "CharVars",
              TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_W_tar1.troy", Flags = 0, EffectIDVar = "SyndraHeldFx1", EffectIDVarTable = "CharVars",
              TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_W_tar2.troy", Flags = 0, EffectIDVar = "SyndraHeldFx2", EffectIDVarTable = "CharVars",
              TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
        } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_hand", TargetBoneName = "spine", EffectName = "Syndra_W_Beam.troy", Flags = 0, EffectIDVar = "SyndraHeldFx3", EffectIDVarTable = "CharVars",
            TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      -- The grab gives the sphere its full time again, and only the grab: in Riot's replays (20 of the 23 grabbed spheres of 1.0.0.150 to 152 that
      -- lived to their end) it goes 6.0 to 6.25 s after the grab, held for 1 or for 4 s, thrown or not.
      { Function = BBGetSpellEffect, Params = { DestVar = "Life", SpellName = "SyndraQ", Effect = 2 } },
      { Function = BBSpellBuffRenew, Params = { TargetVar = "Held", BuffName = "SyndraQSpell", ResetDuration = 0, ResetDurationVar = "Life" } },
      { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_W5_tar1.troy", Flags = 0, EffectIDVar = "SyndraHeldFx1", EffectIDVarTable = "CharVars",
            TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_W5_tar2.troy", Flags = 0, EffectIDVar = "SyndraHeldFx2", EffectIDVarTable = "CharVars",
            TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_hand", TargetBoneName = "spine", EffectName = "Syndra_W5_beam.troy", Flags = 0, EffectIDVar = "SyndraHeldFx3", EffectIDVarTable = "CharVars",
            TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_W_tar1.troy", Flags = 0, EffectIDVar = "SyndraHeldFx1", EffectIDVarTable = "CharVars",
            TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", EffectName = "Syndra_W_tar2.troy", Flags = 0, EffectIDVar = "SyndraHeldFx2", EffectIDVarTable = "CharVars",
            TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_hand", TargetBoneName = "spine", EffectName = "Syndra_W_Beam.troy", Flags = 0, EffectIDVar = "SyndraHeldFx3", EffectIDVarTable = "CharVars",
            TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraWTooltip", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars",
        TickRate = 0.05, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
