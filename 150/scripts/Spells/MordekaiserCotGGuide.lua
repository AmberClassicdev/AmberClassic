-- NOT RETAIL. Mordekaiser's Children of the Grave recast, 1.0.0.150: "Mordekaiser can now recast Children of the Grave while the ghost is
-- active to control it" (patch notes V1.0.0.141, League of Legends wiki). The 150 client's file holds the globals below and the preloads of
-- PetCommandParticle and cursor_moveto.troy; the code is not in the client. MordekaiserCOTGPetBuff2 puts this spell in the R slot while the
-- ghost lives (150/scripts/Patches/MordekaiserCOTGPetBuff2.lua) and MordekaiserCOTGRevive keeps the ghost in CharVars.CotGGhost.
-- The guide follows the one retail guide the 1.0.0.132 scripts have, ViktorChaosStormGuide (same inibin values: area cast, CastRange 20000):
-- the enemy nearest the point within 150 is the target, else an invisible TestCube marker stands at the point (BBIssueOrder takes a unit,
-- not a point). The ghost gets the pet's hard orders of the Alt+click: ORDER_PETHARDATTACK on the enemy, ORDER_PETHARDMOVE to the marker.
-- Viktor's guide takes enemy champions only; this one takes any enemy unit the ghost can attack (this file's choice). The owner alone sees
-- cursor_moveto.troy at the point or cursor_moveto.troy on the enemy (the only particle the 150 file preloads) (particle names from the client's preloads; RiotZed's
-- server-public, MIT, describes the same pair from 4.17 traffic).
NotSingleTargetSpell = true
DoesntBreakShields = true
DoesntTriggerSpellCasts = true
IsDamagingSpell = false
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBSetVarInTable, Params = {DestVar = "Ghost", SrcVar = "CotGGhost", SrcVarTable = "CharVars"}},
  {Function = BBSetVarInTable, Params = {DestVar = "HasTarget", SrcValue = false}},
  {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "TargetPos", Range = 150,
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes AffectTurrets ", IteratorVar = "Unit", MaximumUnitsToPick = 1}, SubBlocks = {
    {Function = BBIssueOrder, Params = {WhomToOrderVar = "Ghost", TargetOfOrderVar = "Unit", Order = AI_PETHARDATTACK}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Unit", EffectName = "cursor_moveto.troy", Flags = 0,
      EffectIDVar = "Marker", TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBSetVarInTable, Params = {DestVar = "HasTarget", SrcValue = true}},
  }},
  {Function = BBIf, Params = {Src1Var = "HasTarget", Value2 = false, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
    {Function = BBSpawnMinion, Params = {Name = "GuideMarker", Skin = "TestCube", PosVar = "TargetPos", Team = TEAM_UNKNOWN, TeamVar = "TeamID",
      Stunned = false, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = false, IgnoreCollision = true, IsWard = false,
      Placemarker = false, VisibilitySize = 0, DestVar = "Marker", GoldRedirectTargetVar = "Nothing"}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Marker", AttackerVar = "Owner", BuffName = "ExpirationTimer", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1, TickRate = 0, CanMitigateDuration = false,
      IsHiddenOnClient = true}},
    {Function = BBIssueOrder, Params = {WhomToOrderVar = "Ghost", TargetOfOrderVar = "Marker", Order = AI_PETHARDMOVE}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "cursor_moveto.troy", Flags = 0,
      EffectIDVar = "Cursor", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "petcommandparticle"}},
  {Function = BBPreloadParticle, Params = {Name = "cursor_moveto.troy"}},
  {Function = BBPreloadCharacter, Params = {Name = "testcube"}},
  {Function = BBPreloadSpell, Params = {Name = "expirationtimer"}},
}
