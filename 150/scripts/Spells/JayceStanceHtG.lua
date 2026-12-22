-- NOT RETAIL. Transform: Mercury Cannon, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce's four slots become
-- the cannon's (Shock Blast, Hyper Charge, Acceleration Gate, Transform: Mercury Hammer) with BBSetSpell, which keeps each slot's rank. The
-- cooldowns of the hammer's three spells are kept in CharVars (HammerReady0-2, the game time each is ready) and the cannon's are put back
-- from GunReady0-2: each form's cooldowns run while the other is out (tooltips do not say; the RiotZed public source does the same). The
-- transform's own cooldown is set from its data. Jayce gains JayceStanceGun (cannon range), his next cannon attack is charged
-- (JaycePassiveRangedAttack), and he gets 40 movement speed and no unit collision for 1.25 s (JaycePassiveHaste; the 150 passive text).
-- His attacks play the cannon's attack slots (BBSetAttackSlots150; CharScriptJayce.lua). His idle, run, attack and spell animations become the
-- cannon's (ranged_*, all in the 150 model's blend file), the list the RiotZed public source records from 4.16 traffic. Its unlock is left out: Riot's
-- 1.0.0.151 server sent none in 218 transforms.
SelfExecuteBuildingBlocks = {
  {Function = BBSetAttackSlots150, Params = {TargetVar = "Owner", Slot1 = 2, Slot2 = 3, CritSlot = 7, MissileSpellName = "JayceRangedAttack"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Idle1", OverrideAnim = "ranged_idle1", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run", OverrideAnim = "ranged_run", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run_fast", OverrideAnim = "ranged_run_fast", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Attack1", OverrideAnim = "ranged_attack1", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Attack2", OverrideAnim = "ranged_attack2", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Crit", OverrideAnim = "ranged_crit", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Spell1", OverrideAnim = "ranged_spell1", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Spell2", OverrideAnim = "ranged_spell2", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Spell3", OverrideAnim = "ranged_spell3", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Spell4", OverrideAnim = "ranged_spell4", OwnerVar = "Owner"}},
  {Function = BBGetGameTime, Params = {SecondsVar = "Now"}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Left", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
  {Function = BBMath, Params = {Src1Var = "Now", Src2Var = "Left", Src1Value = 0, Src2Value = 0, DestVar = "HammerReady0", DestVarTable = "CharVars", MathOp = MO_ADD}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Left", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
  {Function = BBMath, Params = {Src1Var = "Now", Src2Var = "Left", Src1Value = 0, Src2Value = 0, DestVar = "HammerReady1", DestVarTable = "CharVars", MathOp = MO_ADD}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Left", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
  {Function = BBMath, Params = {Src1Var = "Now", Src2Var = "Left", Src1Value = 0, Src2Value = 0, DestVar = "HammerReady2", DestVarTable = "CharVars", MathOp = MO_ADD}},
  {Function = BBSetSpell, Params = {SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "JayceShockBlast", TargetVar = "Owner"}},
  {Function = BBSetSpell, Params = {SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "JayceHyperCharge", TargetVar = "Owner"}},
  {Function = BBSetSpell, Params = {SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "JayceAccelerationGate", TargetVar = "Owner"}},
  {Function = BBSetSpell, Params = {SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "JayceStanceGtH", TargetVar = "Owner"}},
  {Function = BBMath, Params = {Src1Var = "GunReady0", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Left", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "Left", SlotNumber = 0, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
  }},
  {Function = BBMath, Params = {Src1Var = "GunReady1", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Left", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "Left", SlotNumber = 1, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
  }},
  {Function = BBMath, Params = {Src1Var = "GunReady2", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Left", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "Left", SlotNumber = 2, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
  }},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "RCooldown", DataField = "Cooldown", DataFieldByLevel = true, SpellName = "JayceStanceHtG", LevelVar = "RLevel"}},
  {Function = BBGetStat, Params = {Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat"}},
  {Function = BBMath, Params = {Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD}},
  {Function = BBMath, Params = {Src1Var = "Multiplier", Src2Var = "RCooldown", Src1Value = 0, Src2Value = 0, DestVar = "RCooldown", MathOp = MO_MULTIPLY}},
  {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "RCooldown", SlotNumber = 3, SlotType = SpellSlots,
    SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceStanceHammer", ResetDuration = 0}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceStanceGun", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 250000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaycePassiveMeleeAttack", ResetDuration = 0}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaycePassiveRangedAttack", ResetDuration = 0}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaycePassiveRangedAttack", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaycePassiveHaste", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Haste, MaxStack = 1, NumberOfStacks = 1, Duration = 1.25, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jayce_model_swap2.troy", Flags = 0, EffectIDVar = "Swap",
    TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
