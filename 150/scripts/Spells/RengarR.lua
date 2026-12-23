-- Rengar, Thrill of the Hunt (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Rengar is stealthed for Effect2 seconds, moves Effect1 % faster, gains a Ferocity every 0.75 s, and sees the enemy champions within
-- Effect3 for that time (RengarRTrack). The stealth ends as his attack is launched or his leap begins, or when he uses
-- Battle Roar or Bola Strike; Savagery leaves it on (CharScriptRengar.lua).
-- Reconstruction (a guide of October 2012): the 0.75 s Ferocity and the end on an attack; Effect4 and Effect5 are not used.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 2, LevelVar = "Level" } },
  -- Bonetooth Necklace (Items/3166.lua): 3 s longer with 14 trophies.
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "RengarTrophyStacks", DestVar = "Trophies" } },
  { Function = BBIf, Params = { Src1Var = "Trophies", Value2 = 14, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Duration", Src1Value = 0, Src2Value = 3, DestVar = "Duration", MathOp = MO_ADD } },
  } },
  -- Named by the 1.0.0.150 stub: RengarR_cast at the cast, RengarRVanish as he disappears (OnBuffActivate below).
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarR_cast.troy", Flags = 0, EffectIDVar = "CastFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  -- Fade, as Riot's 1.0.0.150/151 server sent it (73 casts): at the cast a fade to 0.2 over 0.75 s (the stealth buff comes ~0.85 s later);
  -- without it the client has no model fade and Rengar stays opaque (the stealth status only hides him from the enemy's view).
  { Function = BBPushCharacterFade, Params = { TargetVar = "Owner", FadeAmount = 0.2, fadeTime = 0.75, IDVar = "CastFade", IDVarTable = "CharVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Speed", Effect = 1, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.01, DestVar = "Speed", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
  -- The stealth comes about a second after the cast (LoL Wikia, Rengar/Strategy, revision before 2012-11-13: "not immediately turn
  -- invisible but after about a second"). The 1.0.0.150 client names the buff that waits: RengarR_Internal (it preloads RengarR).
  -- 0.75 s, ended on his 0.26 s pass: at Riot the stealth buff comes 0.75 to 1.0 s after the cast (104 casts, median 0.89, replays 150 to
  -- 152), the time of the cast's fade. Choice: the Effect2 seconds count from the stealth.
  { Function = BBSetVarInTable, Params = { DestVar = "Duration", DestVarTable = "NextBuffVars", SrcVar = "Duration" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Reach", Effect = 3, LevelVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Reach", DestVarTable = "NextBuffVars", SrcVar = "Reach" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR_Internal", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.75,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Speed", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetStealthed } },
  { Function = BBSetVarInTable, Params = { DestVar = "HuntAbility", DestVarTable = "CharVars", SrcValue = 1 } },
  -- At the buff: 0.2 again over 0.1 s (Riot, 73 of 73).
  { Function = BBPushCharacterFade, Params = { TargetVar = "Owner", FadeAmount = 0.2, fadeTime = 0.1, IDVar = "StealthFade", IDVarTable = "CharVars" } },
  -- As he disappears, as Riot's server (1.0.0.151 replays, 68 stealths): RengarRVanish on the ground where he stands (target Rengar, bound to
  -- nothing), then RengarREffect (stealth swirls, preloaded by the 1.0.0.150 stub with its Hunter variant inside) on him while he is
  -- stealthed. Riot sent RengarREffect to both teams (a Chaos Rengar's reached the spectator stream, which is Order's); it was ours
  -- for his team only.
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Here", EffectName = "RengarRVanish.troy", Flags = 0, EffectIDVar = "VanishFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarREffect.troy", Flags = 0, EffectIDVar = "StealthFx",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
      FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  -- RengarRSkin (black and red veins, a heart, the RengarR heartbeat sound: Rengar's hunting screen; Hunter Rengar, skin 1, RengarRSkin_skn1)
  -- on Rengar, for him alone, while he is stealthed. Named by the 1.0.0.150 stubs RengarRTrackSkin and RengarRTrackSkin1 (copies of Destiny,
  -- so not sent as buffs). Source: Rengar's Champion Spotlight of 21 August 2012 (archive.org youtube-2N-0VSIob0M, 124-127 s): seen from
  -- Rengar, a red full-screen tint rises about 1 s after he starts to fade, with the red mark over the nearby enemy champion.
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RengarSkin" } },
  { Function = BBIf, Params = { Src1Var = "RengarSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarRSkin_skn1.troy", Flags = 0, EffectIDVar = "HuntFx",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
        FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarRSkin.troy", Flags = 0, EffectIDVar = "HuntFx",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
        FacesTarget = false } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetStealthed } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Speed", DeltaVarTable = "InstanceVars", Delta = 0 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  -- His stalking run, sent again on every pass (Riot, 82 of 82 stealths: first 0.26 s after the buff, then every 0.26 s); RengarRunSpeed.lua
  -- gives the clip of his speed back after the hunt.
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run2", OwnerVar = "Owner" } },
  -- The hunt, as Riot's server ran it (RiotZed kit.rengar.r-traffic, 4.17 replay: the 1.0.0.150 replays do not show the other team's
  -- units): while RengarR lasts, every 0.26 s each enemy champion within the warning radius gets a mark on its head that is replaced by
  -- the next one and lives 0.52 s (the pulse of the hunt) and Rengar sees it (RengarRTrack). The radius is the spell's Effect3;
  -- Riot's alert stopped at about 1245. The 4.17 alert sound (rengar_base_r_alert_sound) has no 150 file.
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.26, TrackTimeVar = "LastPulse", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = true }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Duration", DestVarTable = "NextBuffVars", SrcValue = 0.52 } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
        RangeVarTable = "InstanceVars", Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "RengarRTrack", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.52,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
    } },
  } },
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.75, TrackTimeVar = "LastPoint", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = false }, SubBlocks = {
    { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 1, PARType = PAR_OTHER } },
  } },
}
BuffOnLaunchAttackBuildingBlocks = {
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetStealthed } },
  -- Back to 1 over 0.5 s as the buff goes (Riot, every cast).
  { Function = BBPushCharacterFade, Params = { TargetVar = "Owner", FadeAmount = 1, fadeTime = 0.5, IDVar = "EndFade", IDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "StealthFx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "HuntFx", EffectIDVarTable = "InstanceVars" } },
}
