-- Lulu, Help, Pix! (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Pix jumps to the target and stays with it for Effect1 seconds (CharVars PixTarget, PixAway, PixUntil; LuluRobotBuddyPassive walks it). An ally
-- champion gets a shield of Effect2 + Coefficient * AP for that time (LuluFaerieShield), and Pix fires its bolts when that ally attacks
-- (LuluFaerieAttackAid). An enemy takes Effect4 + Coefficient2 * AP magic damage and Pix follows it, which gives Lulu's team its sight.
-- Effect3 (50) and Effect5 (25) are not used: no source of the time says what they are.
-- What the client is shown: the Lulu_spell3 clip (Riot spelling, 1.0.0.150/151 replays) of the 150 animation file, blended, at the cast; lulu_faerie_blink.troy where Pix was,
-- aimed at Pix, and one more on Pix where it lands; lulu_e_tar.troy on an enemy (the effects the 150 files of LuluE and
-- LuluFaerieOverride preload; the binds are RiotZed's 4.17 notes, kit.lulu.traffic-417 and kit.lulu.e-animation-traffic).
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 1, LevelVar = "Level" } },
  -- An ally Pix leaves loses the bolts it carried.
  { Function = BBSetVarInTable, Params = { DestVar = "Previous", SrcVar = "PixTarget", SrcVarTable = "CharVars" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Previous", AttackerVar = "Owner", BuffName = "LuluFaerieAttackAid" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Pix", SrcVar = "Pix", SrcVarTable = "CharVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Lulu_spell3", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Pix", PositionVar = "PixWas" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_faerie_blink.troy", BindObjectVar = "Nothing", PosVar = "PixWas", TargetObjectVar = "Pix", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
      SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
      UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "BlinkOut" } },
  -- Riot (1.0.0.150/151 replays, 166 of 188 casts): two FaceDirection packets on Pix in the cast's frame, opposite directions.
  -- Reconstruction: toward the target before the jump, back toward where it was after it.
  { Function = BBFaceDirection, Params = { TargetVar = "Pix", LocationVar = "TargetPos" } },
  { Function = BBTeleportToPosition, Params = { OwnerVar = "Pix", CastPositionName = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Pix", LocationVar = "PixWas" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_faerie_blink.troy", BindObjectVar = "Pix", TargetObjectVar = "Pix", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
      SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
      UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "BlinkIn" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "Duration", Src1Value = 0, Src2Value = 0, DestVar = "PixUntil",
      DestVarTable = "CharVars", MathOp = MO_ADD } },
  { Function = BBSetVarInTable, Params = { DestVar = "PixTarget", DestVarTable = "CharVars", SrcVar = "Target" } },
  { Function = BBSetVarInTable, Params = { DestVar = "PixAway", DestVarTable = "CharVars", SrcValue = 1 } },
  { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_SAME_TEAM }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "Shield", Effect = 2, LevelVar = "Level" } },
      { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "Power" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", DataField = "Coefficient" } },
      { Function = BBMath, Params = { Src1Var = "Power", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Power", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Shield", Src2Var = "Power", Src1Value = 0, Src2Value = 0, DestVar = "ShieldAbsorb",
          DestVarTable = "NextBuffVars", MathOp = MO_ADD } },
      -- Riot's 1.0.0.150/151 replays: the shield lasts Effect1 (6 s) on an ally and 5 s on Lulu herself (13 of 13 self casts).
      { Function = BBSetVarInTable, Params = { DestVar = "ShieldDuration", SrcVar = "Duration" } },
      { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "ShieldDuration", SrcValue = 5 } },
      } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluFaerieShield",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
          Duration = 0, DurationVar = "ShieldDuration", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false,
          IsHiddenOnClient = false } },
    } },
    -- On Lulu herself Pix is simply home.
    { Function = BBIf, Params = { Src1Var = "PixTarget", Src1VarTable = "CharVars", Src2Var = "Owner", CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "PixAway", DestVarTable = "CharVars", SrcValue = 0 } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      -- Riot's 1.0.0.150/151 replays: LuluFaerieAttackAid is added for Help, Pix!'s cooldown as it stands at the cast, 10 s x (1 + the
      -- cooldown modifier) (9.1, 8.9, 7.9, 7.4, 6.87, 6.37; 9.0754 falling by 0.016 a level with scaling runes), and taken off when Pix leaves.
      { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownMod" } },
      { Function = BBMath, Params = { Src1Var = "CooldownMod", Src1Value = 0, Src2Value = 1, DestVar = "AidDuration", MathOp = MO_ADD } },
      { Function = BBMath, Params = { Src1Var = "AidDuration", Src1Value = 0, Src2Value = 10, DestVar = "AidDuration", MathOp = MO_MULTIPLY } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluFaerieAttackAid",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
          Duration = 0, DurationVar = "AidDuration", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false,
          IsHiddenOnClient = true } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_e_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
        SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Hit" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 4, LevelVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", DataField = "Coefficient2" } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluFaerieBurn", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration",
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    -- LuluEVision is the 150 file that draws the watching eye (global_Watched.troy on the head) and Lulu_E_tar_pix_vision.troy by itself;
    -- Riot's later server added both buffs on each enemy cast, as types 12 and 3 (RiotZed, kit.lulu.e-417).
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluEVision", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration",
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
