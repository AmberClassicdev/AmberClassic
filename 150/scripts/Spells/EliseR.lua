-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Spider Form: Elise becomes EliseSpider (its spells replace hers: EliseSpiderQCast, EliseSpiderW, EliseSpiderEInitial, EliseRSpider) and
-- summons the readied spiderlings (UncontrollablePet.lua, like Malzahar's voidlings). While in the form she gains Effect3 (10) movement
-- speed and Effect2 (10/15/20/25) armor and magic resistance, and her attacks deal Effect1 (10/20/30/40) + Coefficient (0.2) ability
-- power bonus magic damage: a second damage packet before the attack's own, as Riot's server sent it (1.0.0.150/151 replays of
-- 150/replays: magic then attack on 447 attacks). Both forms put R on its record's Cooldown (4 s).
-- The brood as Riot's 1.0.0.150 server sent it (same replays): EliseSpiderlingsReady stays on Elise in both forms (its count is the
-- brood; a spiderling killed takes one off, see EliseSpiderlingStats); each spiderling summoned adds a hidden EliseSpiderling stack on
-- Elise whose caster is that spiderling (Aura, 25000 s), and fades in under EliseSpiderlingFade; Human Form fades them out (see
-- EliseSpiderlingFadeOut). Skittering Frenzy's heal draws Elise_human_W_heal_buff.troy on her (C_BUFFBONE_GLB_CENTER_LOC) under a hidden
-- 1 s EliseHumanEHeal (Haste type on the wire).
SelfExecuteBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseR", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Left", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "ReadyH0" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Left", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "ReadyH1" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Left", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "ReadyH2" } },
  { Function = BBPushCharacterData, Params = { TargetVar = "Owner", IDVar = "SpiderID", IDVarTable = "InstanceVars", SkinName = "EliseSpider", OverrideSpells = true } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "ReadyS0", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Now", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, Src = 0, BroadcastEvent = false, SrcVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "ReadyS1", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Now", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, Src = 0, BroadcastEvent = false, SrcVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "ReadyS2", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Now", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false, SrcVar = "Left" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true, SpellName = "EliseRSpider", LevelVar = "RLevel" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "CooldownStat", Src2Value = 0, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Cooldown" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 0, BroadcastEvent = false, SrcVar = "Cooldown" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_transform.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "EliseSpiderlingsReady", DestVar = "Brood" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBIf, Params = { Src1Var = "Brood", Value2 = 1, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 180, PositionVar = "SpawnPos" } },
    { Function = BBSpawnMinion, Params = { PosVar = "SpawnPos", Invulnerable = false, MagicImmune = false, AiScript = "UncontrollablePet.lua", Placemarker = false, DestVar = "Spiderling", TeamVar = "TeamID", GoldRedirectTargetVar = "Owner", VisibilitySize = 0, IgnoreCollision = true, Name = "Spiderling", Skin = "EliseSpiderling", Team = TEAM_CASTER, Silenced = true, Rooted = false, Stunned = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Owner", BuffName = "EliseSpiderlingStats", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Spiderling", BuffName = "EliseSpiderling", IsHiddenOnClient = true, BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 5, NumberOfStacks = 1, StacksExclusive = false, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Spiderling", BuffName = "EliseSpiderlingFade", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 0.25, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spiderling_cas.troy", BindObjectVar = "Spiderling", TargetObjectVar = "Spiderling", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Brood", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 145, PositionVar = "SpawnPos" } },
    { Function = BBSpawnMinion, Params = { PosVar = "SpawnPos", Invulnerable = false, MagicImmune = false, AiScript = "UncontrollablePet.lua", Placemarker = false, DestVar = "Spiderling", TeamVar = "TeamID", GoldRedirectTargetVar = "Owner", VisibilitySize = 0, IgnoreCollision = true, Name = "Spiderling", Skin = "EliseSpiderling", Team = TEAM_CASTER, Silenced = true, Rooted = false, Stunned = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Owner", BuffName = "EliseSpiderlingStats", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Spiderling", BuffName = "EliseSpiderling", IsHiddenOnClient = true, BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 5, NumberOfStacks = 1, StacksExclusive = false, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Spiderling", BuffName = "EliseSpiderlingFade", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 0.25, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spiderling_cas.troy", BindObjectVar = "Spiderling", TargetObjectVar = "Spiderling", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Brood", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 215, PositionVar = "SpawnPos" } },
    { Function = BBSpawnMinion, Params = { PosVar = "SpawnPos", Invulnerable = false, MagicImmune = false, AiScript = "UncontrollablePet.lua", Placemarker = false, DestVar = "Spiderling", TeamVar = "TeamID", GoldRedirectTargetVar = "Owner", VisibilitySize = 0, IgnoreCollision = true, Name = "Spiderling", Skin = "EliseSpiderling", Team = TEAM_CASTER, Silenced = true, Rooted = false, Stunned = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Owner", BuffName = "EliseSpiderlingStats", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Spiderling", BuffName = "EliseSpiderling", IsHiddenOnClient = true, BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 5, NumberOfStacks = 1, StacksExclusive = false, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Spiderling", BuffName = "EliseSpiderlingFade", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 0.25, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spiderling_cas.troy", BindObjectVar = "Spiderling", TargetObjectVar = "Spiderling", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Brood", Value2 = 4, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 110, PositionVar = "SpawnPos" } },
    { Function = BBSpawnMinion, Params = { PosVar = "SpawnPos", Invulnerable = false, MagicImmune = false, AiScript = "UncontrollablePet.lua", Placemarker = false, DestVar = "Spiderling", TeamVar = "TeamID", GoldRedirectTargetVar = "Owner", VisibilitySize = 0, IgnoreCollision = true, Name = "Spiderling", Skin = "EliseSpiderling", Team = TEAM_CASTER, Silenced = true, Rooted = false, Stunned = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Owner", BuffName = "EliseSpiderlingStats", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Spiderling", BuffName = "EliseSpiderling", IsHiddenOnClient = true, BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 5, NumberOfStacks = 1, StacksExclusive = false, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Spiderling", BuffName = "EliseSpiderlingFade", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 0.25, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spiderling_cas.troy", BindObjectVar = "Spiderling", TargetObjectVar = "Spiderling", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Brood", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 250, PositionVar = "SpawnPos" } },
    { Function = BBSpawnMinion, Params = { PosVar = "SpawnPos", Invulnerable = false, MagicImmune = false, AiScript = "UncontrollablePet.lua", Placemarker = false, DestVar = "Spiderling", TeamVar = "TeamID", GoldRedirectTargetVar = "Owner", VisibilitySize = 0, IgnoreCollision = true, Name = "Spiderling", Skin = "EliseSpiderling", Team = TEAM_CASTER, Silenced = true, Rooted = false, Stunned = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Owner", BuffName = "EliseSpiderlingStats", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Spiderling", BuffName = "EliseSpiderling", IsHiddenOnClient = true, BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 5, NumberOfStacks = 1, StacksExclusive = false, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Spiderling", AttackerVar = "Spiderling", BuffName = "EliseSpiderlingFade", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 0.25, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spiderling_cas.troy", BindObjectVar = "Spiderling", TargetObjectVar = "Spiderling", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Left", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "ReadyS0" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Left", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "ReadyS1" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Left", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "ReadyS2" } },
  { Function = BBPopCharacterData, Params = { TargetVar = "Owner", IDVar = "SpiderID", IDVarTable = "InstanceVars" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "ReadyH0", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Now", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, Src = 0, BroadcastEvent = false, SrcVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "ReadyH1", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Now", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, Src = 0, BroadcastEvent = false, SrcVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "ReadyH2", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Now", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false, SrcVar = "Left" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true, SpellName = "EliseR", LevelVar = "RLevel" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "CooldownStat", Src2Value = 0, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Cooldown" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 0, BroadcastEvent = false, SrcVar = "Cooldown" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_transform.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  -- The brood goes in this frame (EliseSpiderlingFadeOut); a dead Elise's spiderlings die at once instead (EliseSpiderlingStats).
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 25000, Flags = "AffectFriends AffectMinions NotAffectSelf ", IteratorVar = "Pet" }, SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Pet", BuffName = "EliseSpiderlingStats", AttackerVar = "Owner" }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Pet", AttackerVar = "Owner", BuffName = "EliseSpiderlingFadeOut", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 100, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
    } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Defense", Effect = 2, SpellName = "EliseR", LevelVar = "RLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Speed", Effect = 3, SpellName = "EliseR", LevelVar = "RLevel" } },
  { Function = BBIncStat, Params = { Stat = IncFlatArmorMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Defense" } },
  { Function = BBIncStat, Params = { Stat = IncFlatSpellBlockMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Defense" } },
  { Function = BBIncStat, Params = { Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Speed" } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Bonus", Effect = 1, SpellName = "EliseR", LevelVar = "RLevel" } },
      { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1, SpellName = "EliseR" } },
      { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
      { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Extra" } },
      { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Var = "Extra", Src2Value = 0, MathOp = MO_ADD, DestVar = "Bonus" } },
      { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Bonus", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "EliseSpiderW" }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Heal", Effect = 1, SpellName = "EliseSpiderW", LevelVar = "WLevel" } },
      { Function = BBGetSpellCoefficient, Params = { DestVar = "HealRatio", Coefficient = 1, SpellName = "EliseSpiderW" } },
      { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "HealAP" } },
      { Function = BBMath, Params = { Src1Var = "HealAP", Src1Value = 0, Src2Var = "HealRatio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "HealBonus" } },
      { Function = BBMath, Params = { Src1Var = "Heal", Src1Value = 0, Src2Var = "HealBonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Heal" } },
      { Function = BBIncHealth, Params = { TargetVar = "Owner", HealerVar = "Owner", Delta = 0, DeltaVar = "Heal" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "HealFx", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_W_heal_buff.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "HealFx", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseHumanEHeal", IsHiddenOnClient = true, BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Haste, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
}
