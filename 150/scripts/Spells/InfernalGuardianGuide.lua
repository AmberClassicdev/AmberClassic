-- NOT RETAIL. Annie's Summon: Tibbers recast, 1.0.0.150: "Reactivating the ability while Tibbers is active now allows you to control your pet,
-- similar to Alt+Right Clicking. You will also see a self-only targeting particle when using this ability, depicting what command your pet is
-- following" (patch notes V1.0.0.141, riftpatchnotes.com). The 150 client's file holds the globals below and the preloads of
-- PetCommandParticle and cursor_moveto.troy; the code is not in the client. InfernalGuardianBurning puts this spell in the R slot while Tibbers
-- lives and keeps him in CharVars.GuidedPet (150/scripts/Patches/InfernalGuardianBurning.lua). Same rule as HallucinateGuide.lua and
-- MordekaiserCotGGuide.lua (the rule of ViktorChaosStormGuide, 1.0.0.132): the enemy nearest the point within 150 is attacked
-- (ORDER_PETHARDATTACK), else Tibbers walks to an invisible TestCube marker at the point (ORDER_PETHARDMOVE). Taking any enemy unit, not only
-- champions, is this file's choice. The owner alone sees cursor_moveto.troy at the point or cursor_moveto.troy on the enemy (the only particle the 150 file preloads).
NotSingleTargetSpell = true
DoesntBreakShields = true
DoesntTriggerSpellCasts = true
IsDamagingSpell = false
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBSetVarInTable, Params = {DestVar = "Tibbers", SrcVar = "GuidedPet", SrcVarTable = "CharVars"}},
  {Function = BBSetVarInTable, Params = {DestVar = "HasTarget", SrcValue = false}},
  {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "TargetPos", Range = 150,
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes AffectTurrets ", IteratorVar = "Unit", MaximumUnitsToPick = 1}, SubBlocks = {
    {Function = BBIssueOrder, Params = {WhomToOrderVar = "Tibbers", TargetOfOrderVar = "Unit", Order = AI_PETHARDATTACK}},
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
    {Function = BBIssueOrder, Params = {WhomToOrderVar = "Tibbers", TargetOfOrderVar = "Marker", Order = AI_PETHARDMOVE}},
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
