-- Varus, Chain of Corruption: the tendril (see VarusR.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The champion it stops on is struck: marked VarusRImmune (struck once per cast), VarusRHitFlash, the damage, the root VarusRRoot,
-- which also spreads the corruption, and Blight detonates (VarusWDetonate). All names are those of the 1.0.0.150 stub.
BuffName = nil
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Target", SrcVar = "Target" } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
            OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "VarusR", Effect = 1, LevelVar = "RLevel" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "VarusR", DataField = "Coefficient" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "VarusRImmune", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars", TickRate = 0,
          CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "VarusRHitFlash.troy", Flags = 0, EffectIDVar = "Fx",
          TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
      { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
          DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
          SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "VarusRRoot", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Snare, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars", TickRate = 0,
          CanMitigateDuration = false, IsHiddenOnClient = false } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "VarusWDetonate", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.1, BuffVarsTable = "NextBuffVars", TickRate = 0,
          CanMitigateDuration = false, IsHiddenOnClient = true } },
    } },
  } },
}
