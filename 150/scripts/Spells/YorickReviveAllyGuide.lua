-- NOT RETAIL. Yorick's Omen of Death recast, 1.0.0.150: "Reactivating the spell while the ghoul is active now allows you to control your pet,
-- similar to Alt+Right Clicking" (patch notes V1.0.0.141, League of Legends wiki). The 150 client's file holds the globals below and the
-- preloads of PetCommandParticle and cursor_moveto.troy; the code is not in the client. YorickRAPetBuff2 puts this spell in the R slot while the
-- ghoul lives and keeps it in CharVars.GuidedPet (150/scripts/Patches/YorickRAPetBuff2.lua). Same rule as MordekaiserCotGGuide.lua (the rule of
-- ViktorChaosStormGuide, 1.0.0.132): the enemy nearest the point within 150 is attacked (ORDER_PETHARDATTACK), else the ghoul walks to
-- an invisible TestCube marker at the point (ORDER_PETHARDMOVE). Riot's 150/151 traffic agrees (70 recasts of this spell, HallucinateGuide
-- and MordekaiserCotGGuide whose order shows): the pet attacked the listed unit nearest the cast point whenever one stood within 148 of
-- it, champion or not, and walked whenever the nearest stood 150 or farther. Riot's server sends no effect for the recast (cursor_moveto.troy
-- never appears in a replay): the marker the owner sees is the PetCommandParticle buff Pet.luaobj puts on the ghoul with the order.
NotSingleTargetSpell = true
DoesntBreakShields = true
DoesntTriggerSpellCasts = true
IsDamagingSpell = false
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBSetVarInTable, Params = {DestVar = "Ghost", SrcVar = "GuidedPet", SrcVarTable = "CharVars"}},
  {Function = BBSetVarInTable, Params = {DestVar = "HasTarget", SrcValue = false}},
  {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "TargetPos", Range = 150,
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes AffectTurrets ", IteratorVar = "Unit", MaximumUnitsToPick = 1}, SubBlocks = {
    {Function = BBIssueOrder, Params = {WhomToOrderVar = "Ghost", TargetOfOrderVar = "Unit", Order = AI_PETHARDATTACK}},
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
  }},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "petcommandparticle"}},
  {Function = BBPreloadParticle, Params = {Name = "cursor_moveto.troy"}},
  {Function = BBPreloadCharacter, Params = {Name = "testcube"}},
  {Function = BBPreloadSpell, Params = {Name = "expirationtimer"}},
}
