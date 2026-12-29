-- NOT RETAIL. Thundering Blow, 1.0.0.150 (the version reworked in 1.0.0.150). The globals are the 150 file's. The target takes Effect4 percent
-- of its maximum health (+ Coefficient x bonus attack damage) as magic damage, at most Effect1 against monsters (150 tooltip), and is knocked
-- back: it ends 600 from Jayce after 0.40 s with gravity 10 (Riot's 151 traffic, below; the tooltip says "a short distance"), unable to act (JayceKnockedBuff, 0.5 s, as RiotZed).
TargetExecuteBuildingBlocks = {
  -- 1.0.0.150: Riot's server turned the caster here (0x4D in the cast's frame, 18 of 18 of the 150/151 replays).
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "Target" } },
  {Function = BBGetSpellEffect, Params = {DestVar = "Percent", Effect = 4}},
  {Function = BBGetPAROrHealth, Params = {DestVar = "MaxHealth", OwnerVar = "Target", Function = GetMaxHealth, PARType = PAR_MANA}},
  {Function = BBMath, Params = {Src1Var = "MaxHealth", Src2Var = "Percent", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Damage", Src1Value = 0, Src2Value = 100, DestVar = "Damage", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "ADDamage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "ADDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBGetTeamID, Params = {TargetVar = "Target", DestVar = "TargetTeam"}},
  {Function = BBIf, Params = {Src1Var = "TargetTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "MonsterCap", Effect = 1}},
    {Function = BBIf, Params = {Src1Var = "Damage", Src2Var = "MonsterCap", CompareOp = CO_GREATER_THAN}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "Damage", SrcVar = "MonsterCap"}},
    }},
  }},
  {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
    DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
    PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
  -- Riot's 1.0.0.151 server (Jayce unchanged since 150; replays of 151 games, spellcompare.py) sent at the hit, in one group: the target effect
  -- twice on the victim, on its "chest" and "top" bones, and jayce_thunderingblow_hit.troy bound to Jayce on "top", aimed at the victim.
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "jayce_thunderingblow_tar.troy", Flags = 0, EffectIDVar = "Hit", BoneName = "chest",
    TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "jayce_thunderingblow_tar.troy", Flags = 0, EffectIDVar = "HitTop", BoneName = "top",
    TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jayce_thunderingblow_hit.troy", Flags = 0, EffectIDVar = "Sparks", BoneName = "top",
    TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "JayceKnockedBuff", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  -- Riot's 1.0.0.151 server (46 hammer E knockbacks in 3 games of 151, Jayce unchanged since 150; WaypointGroupWithSpeed 0x61) ends the
  -- victim 600 from Jayce, centre to centre, in 0.40 s (speed = travel / 0.40; median of 80 champions in the replays
  -- of 1.0.0.147 to 151), gravity 10. BBMoveAway counts its Distance from the centre of AwayFrom. Before (owner, 20 December 2026: "pushes a bit too far"):
  -- the push was 600 minus the gap counted twice, a touching victim ended about 730 from Jayce's centre and a far one barely moved.
  {Function = BBGetUnitPosition, Params = {UnitVar = "Owner", PositionVar = "OwnerPos"}},
  {Function = BBDistanceBetweenObjectAndPoint, Params = {DestVar = "Centre", ObjectVar = "Target", PointVar = "OwnerPos"}},
  -- The Dragon is not pushed: Riot's three hammer Es on it (replays) sent no 0x61 and no stun, against five of six on the other camps.
  {Function = BBIfNotHasBuff, Params = {OwnerVar = "Target", CasterVar = "Target", BuffName = "ResistantSkinDragon"}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Centre", Value2 = 600, CompareOp = CO_LESS_THAN}, SubBlocks = {
      {Function = BBMath, Params = {Src2Var = "Centre", Src1Value = 600, Src2Value = 0, DestVar = "Travel", MathOp = MO_SUBTRACT}},
      {Function = BBMath, Params = {Src1Var = "Travel", Src1Value = 0, Src2Value = 0.4, DestVar = "PushSpeed", MathOp = MO_DIVIDE}},
      {Function = BBMoveAway, Params = {UnitVar = "Target", AwayFromVar = "Owner", Speed = 0, SpeedVar = "PushSpeed", Gravity = 10, Distance = 600,
        DistanceInner = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER,
        MovementOrdersFacing = KEEP_CURRENT_FACING, IdealDistance = 0}},
    }},
  }},
}
