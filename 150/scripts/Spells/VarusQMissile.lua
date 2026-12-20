-- Varus, Piercing Arrow: the arrow (see VarusQ.lua). NOT RETAIL: written for Amberline.
-- It passes through every enemy on its line. The first takes CharVars.QDamage physical damage; each next one Effect3 % (of VarusQ) less,
-- never under 33 % (1.0.0.150 tooltip). A hit detonates Blight (VarusWDetonate). Hit effects named by the 1.0.0.150 stub: VarusQHit on
-- a champion, VarusQHitMinion on the rest.
-- Skin: where the 1.0.0.150 client has a "_amber" effect of the same name, Blight Crystal Varus (skin 1 of the character file) gets it.
BuffName = nil
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Loss", SpellName = "VarusQ", Effect = 3, LevelVar = "QLevel" } },
        { Function = BBMath, Params = { Src1Var = "QHits", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Loss", Src2Value = 0, DestVar = "Lost",
        MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Value = 100, Src2Var = "Lost", Src2Value = 0, DestVar = "Percent", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Percent", Src1Value = 0, Src2Value = 33, DestVar = "Percent", MathOp = MO_MAX } },
    { Function = BBMath, Params = { Src1Var = "Percent", Src1Value = 0, Src2Value = 0.01, DestVar = "Percent", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "QDamage", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Percent", Src2Value = 0, DestVar = "Damage",
        MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "QHits", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "QHits", DestVarTable = "CharVars",
        MathOp = MO_ADD } },
    { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "VarusSkin" } },
      { Function = BBIf, Params = { Src1Var = "VarusSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", BoneName = "spine", EffectName = "VarusQHit_amber.troy", Flags = 0, EffectIDVar = "Fx",
            TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", BoneName = "spine", EffectName = "VarusQHit.troy", Flags = 0, EffectIDVar = "Fx",
            TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "VarusSkin" } },
      { Function = BBIf, Params = { Src1Var = "VarusSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", BoneName = "spine", EffectName = "VarusQHitMinion_amber.troy", Flags = 0, EffectIDVar = "Fx",
            TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", BoneName = "spine", EffectName = "VarusQHitMinion.troy", Flags = 0, EffectIDVar = "Fx",
            TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "VarusWDetonate", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.1, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
