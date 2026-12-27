-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Rappel in the air (see EliseSpiderEInitial for the sources). The buff ticks every 0.25 s, as Riot's 1.0.0.150 traffic shows (replays
-- 14aa14e8 and 97b41d48, see 150/replays): 1st tick, EliseSpiderEIndicator (0.5 s) on the enemies around her; 2nd tick, the peak's
-- sound (and, cast on the ground, she vanishes); from the 3rd tick on, the first tick after a target is known brings her down on it,
-- with EliseSpiderEIndicator again. Cast on an enemy she came down 0.80 to 1.04 s after the cast in those games; an EliseSpiderEDescent
-- cast before the 3rd tick waited for it.
OnBuffActivateBuildingBlocks = {
  -- Both summoner spells are sealed while she is in the air and given back as this buff ends, not at the end of the descent's 0.5 s: Riot's
  -- 1.0.0.150 servers cleared both bits of mCanCastBits2 for 25 Rappels of 25 (replays 14aa14e8 and 97b41d48).
  { Function = BBSealSpellSlot, Params = { State = true, SlotType = SpellSlots, SpellSlot = 0, TargetVar = "Owner", SpellbookType = SPELLBOOK_SUMMONER } },
  { Function = BBSealSpellSlot, Params = { State = true, SlotType = SpellSlots, SpellSlot = 1, TargetVar = "Owner", SpellbookType = SPELLBOOK_SUMMONER } },
  -- Idle1 is the hanging clip Ult_D while the buff lasts (Riot's servers, four games of 1.0.0.150 among ten: 146 of 148 buffs).
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "Ult_D", OwnerVar = "Owner" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Hidden", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Descending", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "HasPrey", SrcValue = 0 } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 2500, Flags = "AffectFriends AffectMinions NotAffectSelf ", IteratorVar = "Pet" }, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Pet", BuffName = "EliseSpiderlingStats", AttackerVar = "Owner" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Pet", AttackerVar = "Owner", BuffName = "EliseSpiderESpiderling", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 4, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.1 } },
    } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "ELevel" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "ELevel", SrcVar = "ELevel" } },
  { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, SpellName = "EliseSpiderEDescent" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Tick", SrcValue = 0 } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Ult_D", ScaleTime = 5, TargetVar = "Owner", Loop = true, Blend = false, Lock = false } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Ult_C", ScaleTime = 0.55, TargetVar = "Owner", Loop = false, Blend = false, Lock = true } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_dragline.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "Tail3", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Dragline", EffectIDVarTable = "InstanceVars", EffectID2Var = "Dragline2", EffectID2VarTable = "InstanceVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Ground" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Ground", SrcVar = "Ground" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_indicator.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, PosVar = "Ground", PosVarTable = "InstanceVars", EffectNameForOtherTeam = "Elise_spider_E_indicator_red.troy", FOWTeam = TEAM_OWNER, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars", EffectID2Var = "Indicator2", EffectID2VarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_enemy_spiderindicator.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, PosVar = "Ground", PosVarTable = "InstanceVars", FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "SpiderIndicator", EffectIDVarTable = "InstanceVars", EffectID2Var = "SpiderIndicator2", EffectID2VarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Descending", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
  { Function = BBMath, Params = { Src1Var = "Tick", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVar = "Tick", DestVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Tick", SrcVar = "Tick", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Tick", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 750, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Marked" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Marked", AttackerVar = "Owner", BuffName = "EliseSpiderEIndicator", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Tick", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_peak_sound.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, PosVar = "Ground", PosVarTable = "InstanceVars", FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Peak", EffectIDVarTable = "InstanceVars", EffectID2Var = "Peak2", EffectID2VarTable = "InstanceVars" } },
    { Function = BBIf, Params = { Src1Var = "RappelSet", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Hidden", SrcValue = 1 } },
      { Function = BBSetStatus, Params = { Status = SetNoRender, TargetVar = "Owner", SrcValue = true } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Tick", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
  { Function = BBIf, Params = { Src1Var = "RappelSet", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Descending", SrcValue = 1 } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 750, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Marked" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Marked", AttackerVar = "Owner", BuffName = "EliseSpiderEIndicator", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
    { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "RappelTarget", SrcVarTable = "CharVars" } },
    { Function = BBIf, Params = { Src1Var = "Prey", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Prey", DestVar = "Gap" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Reach", Effect = 0, DataField = "CastRange", SpellName = "EliseSpiderEDescent" } },
      { Function = BBIf, Params = { Src1Var = "Gap", Src2Var = "Reach", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "HasPrey", SrcValue = 1 } },
      } },
    } },
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSealSpellSlot, Params = { State = false, SlotType = SpellSlots, SpellSlot = 0, TargetVar = "Owner", SpellbookType = SPELLBOOK_SUMMONER } },
  { Function = BBSealSpellSlot, Params = { State = false, SlotType = SpellSlots, SpellSlot = 1, TargetVar = "Owner", SpellbookType = SPELLBOOK_SUMMONER } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OwnerVar = "Owner" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Dragline", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SpiderIndicator", EffectIDVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Tick", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Peak", EffectIDVarTable = "InstanceVars" } },
  } },
  { Function = BBSetStatus, Params = { Status = SetNoRender, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, SpellName = "EliseSpiderEInitial" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ELevel", SrcVar = "ELevel", SrcVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true, SpellName = "EliseSpiderEInitial", LevelVar = "ELevel" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "CooldownStat", Src2Value = 0, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Cooldown" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false, SrcVar = "Cooldown" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "RappelTarget", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelSet", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelClimb", SrcValue = 0 } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_DEAD }, SubBlocks = {
    { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Ground", SrcVar = "Ground", SrcVarTable = "InstanceVars" } },
    { Function = BBIf, Params = { Src1Var = "Descending", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_descent_sound.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, PosVar = "Ground", FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_enemy_spiderindicator.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, PosVar = "Ground", FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "DescentIndicator", EffectIDVarTable = "CharVars" } },
      { Function = BBIf, Params = { Src1Var = "HasPrey", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Prey", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
          { Function = BBGetUnitPosition, Params = { UnitVar = "Prey", PositionVar = "LandPos" } },
          { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "LandPos" } },
        } },
      } },
    } },
    { Function = BBPlayAnimation, Params = { AnimationName = "Ult_E", ScaleTime = 0.5, TargetVar = "Owner", Loop = false, Blend = false, Lock = true } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_land_sound.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "Spine", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_dragline_drop.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "Tail3", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBIf, Params = { Src1Var = "Descending", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "HasPrey", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Prey", BuffName = "EliseSpiderEDescentTrigger", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseSpiderEDescentTrigger", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
      { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseUnlockAnimation", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
    } },
  } },
}
