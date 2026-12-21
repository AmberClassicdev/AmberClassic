-- NOT RETAIL. Void Assault's stealth (1.0.0.150): InstanceVars.MoveSpeed (set by KhazixR). Kha'Zix is stealthed and ghosted, faded to 0.1
-- (the RiotZed public source's 4.17 traffic: a fade to 0.1 at once, popped at the end). With Active Camouflage evolved he takes KhazixR
-- Effect4 percent less damage while it lasts (150 tooltip).
-- While it lasts khazix_r_self_cas.troy is on him (a texture change by its content; the KhazixR 150 file preloads it), and its end draws
-- khazix_r_invis_end.troy, the effect this buff's 150 file preloads (the RiotZed 4.17 notes have the same pair: one effect bound to him
-- for the stealth, one at its end).
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeed", RequiredVarTable = "InstanceVars"}},
  {Function = BBPushCharacterFade, Params = {TargetVar = "Owner", FadeAmount = 0.1, fadeTime = 0, IDVar = "ID", IDVarTable = "InstanceVars"}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetStealthed}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetGhosted}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", PosVar = "Owner", EffectName = "khazix_r_self_cas.troy", Flags = 0, EffectIDVar = "Skin", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Skin", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_r_invis_end.troy", FacesTarget = true, Flags = 0, EffectIDVar = "End", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetStealthed}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetGhosted}},
  {Function = BBPushCharacterFade, Params = {TargetVar = "Owner", FadeAmount = 1, fadeTime = 0.25, IDVar = "ID", IDVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetStealthed}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetGhosted}},
  {Function = BBIncStat, Params = {Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeed", DeltaVarTable = "InstanceVars",
    Delta = 0}},
}
BuffOnPreDamageBuildingBlocks = {
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 3, DestVar = "Camouflage"}},
  {Function = BBIf, Params = {Src1Var = "Camouflage", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Reduction", Effect = 4, SpellName = "KhazixR", LevelVar = "Level"}},
    {Function = BBMath, Params = {Src1Var = "Reduction", Src1Value = 0, Src2Value = 100, DestVar = "Reduction", MathOp = MO_DIVIDE}},
    {Function = BBMath, Params = {Src2Var = "Reduction", Src1Value = 1, Src2Value = 0, DestVar = "Kept", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "DamageAmount", Src2Var = "Kept", Src1Value = 0, Src2Value = 0, DestVar = "DamageAmount", MathOp = MO_MULTIPLY}},
  }},
}
