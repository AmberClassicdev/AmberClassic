-- NOT RETAIL. A slam of Vilemaw's Smash (BuffName TTSpiderbossSmash, AutoBuffActivateEffect PropelGeyser.troy at root, the stub's; 1.0.0.150, the
-- new Twisted Treeline), on one of the three TestCube placemarkers TT_SpiderbossSmashSequence spawns; the buff's attacker is Vilemaw. As the
-- Baron's PropelSpellCaster (1.0.0.132), the marker is hidden and untargetable; when the buff ends the ground breaks at the marker
-- (TT_Spider_Hit_Ground.troy, unbound, as Riot's server sent it), then the marker is removed (PropelSpellCaster's 9999 internal damage).
-- Riot (replay 1.0.0.151 0b45a6be, three Smashes): only the first slam of a Smash dealt damage, at once to Galio (349 from Vilemaw's centre,
-- 65 from the first point) and Ryze (569 from it, 157 from the first point), physical, not an attack (no attack bit on the 0x62), each hit adding
-- 15 stacks of Corrosion ("his short ranged AoE slam attacks will apply 15 stacks", LoL wiki, 19 October 2012). Its damage was 2.1 times a
-- Vile Sting's before armor (Galio's three slams and four stings fit one armor value at 0.5 per Corrosion stack).
-- It strikes the whole line from Vilemaw outward, not only around the points: in the other fight (replay 1.0.0.152 ee246c03, 13:40.8) the first
-- slam of a Smash_3 (points 415, 498 and 580 out, to the right) gave 15 stacks to Xin Zhao and to Lee Sin, both about 105 from Vilemaw's centre
-- and more than 300 from the first point, and 201.8 damage to Xin Zhao. The mobafire guide of January 2013 says so too: "a line that goes out".
-- So the first slam (Strikes) hits every enemy unit in a box along that line once (BBForEachUnitInTargetRectangle, which adds the unit's own
-- radius). Reconstruction: the box is 60 to each side and 633 long, which keeps the reach this script had round the points (125 between the
-- centres for a champion of radius 65, the Propel geyser's CastRadius); the replays bound its width only from below (53 off the line was hit).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetNoRender } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetSuppressCallForHelp } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetIgnoreCallForHelp } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCallForHelpSuppresser } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Vilemaw", SrcVar = "Attacker" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "SlamPos" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "TT_Spider_Hit_Ground.troy", BindObjectVar = "Nothing", PosVar = "SlamPos", TargetObjectVar = "Nothing",
        BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBIf, Params = { Src1Var = "Strikes", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Vilemaw", DestVar = "Attack" } },
      { Function = BBMath, Params = { Src1Var = "Attack", Src1Value = 0, Src2Value = 2.1, DestVar = "Damage", MathOp = MO_MULTIPLY } },
      { Function = BBSetVarInTable, Params = { DestVar = "LineMiddle", SrcVar = "LineMiddle", SrcVarTable = "InstanceVars" } },
      { Function = BBForEachUnitInTargetRectangle, Params = { AttackerVar = "Vilemaw", CenterVar = "LineMiddle", HalfWidth = 60, HalfLength = 316.5,
          Flags = "AffectEnemies AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
        { Function = BBApplyDamage, Params = { AttackerVar = "Vilemaw", CallForHelpAttackerVar = "Vilemaw", TargetVar = "Unit", Damage = 0, DamageVar = "Damage",
            DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1,
            IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Vilemaw", BuffName = "TT_SpiderbossAttackDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
            StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 60, NumberOfStacks = 15, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0,
            CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
    } },
  } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 9999, DamageType = TRUE_DAMAGE,
      SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 1, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false,
      IgnoreDamageCrit = false } },
}
