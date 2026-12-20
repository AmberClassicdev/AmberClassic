-- NOT RETAIL. Transform: Mercury Cannon's charge, 1.0.0.150. As a buff: the first cannon hit after the transform lowers the target's armor and
-- magic resist by JayceStanceHtG Effect2 percent for Effect3 seconds at Jayce's Transform rank (JaycePassiveDebuff; 150 tooltip), then
-- the charge ends. While it waits, Jayce's attack is overridden with JaycePassiveRangedAttack (extra slot 3; Hyper Charge's shot, extra slot 4,
-- wins while it lasts), which the server sends as a cast so the client draws that spell's own shot: the RiotZed public source does the same
-- from 4.17 traffic. Ending the charge removes the override, or goes back to Hyper Charge's shot. As that source records from 4.16 traffic,
-- Jayce plays Ranged_Passive when the charge starts and ends, the hit shows jayce_charged_hit_ranged.troy (preloaded by this buff's 150 file)
-- and a structure takes neither.
-- Full Metal Jayce (skin 1) gets the _skn1 twin of an effect where the 150 files have one (the 150 file of the spell preloads both).
-- The start plays the clip looped, the end once (Riot's 1.0.0.151 server: PlayAnimation flags 0x81 at the start, 0x80 at the end; replays of
-- 151 games, Jayce has no change in 151).
OnBuffActivateBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "Ranged_Passive", TargetVar = "Owner", Loop = true, Blend = false, Lock = false}},
  {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "JayceHyperCharge"}, SubBlocks = {
    {Function = BBOverrideAutoAttack, Params = {SpellSlot = 3, SlotType = ExtraSlots, OwnerVar = "Owner", AutoAttackSpellLevel = 1, CancelAttack = false}},
  }},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "Ranged_Passive", TargetVar = "Owner", Blend = false, Lock = false}},
  {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "JayceHyperCharge"}, SubBlocks = {
    {Function = BBRemoveOverrideAutoAttack, Params = {OwnerVar = "Owner", CancelAttack = false}},
  }},
}
BuffOnHitUnitBuildingBlocks = {
  {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
  {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_AI}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET}, SubBlocks = {
      {Function = BBGetSlotSpellInfo, Params = {DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel}},
      {Function = BBGetSpellEffect, Params = {DestVar = "Shred", Effect = 2, SpellName = "JayceStanceHtG", LevelVar = "RLevel"}},
      {Function = BBMath, Params = {Src1Var = "Shred", Src1Value = 0, Src2Value = -100, DestVar = "Shred", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
      {Function = BBGetSpellEffect, Params = {DestVar = "ShredTime", Effect = 3, SpellName = "JayceStanceHtG", LevelVar = "RLevel"}},
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "JaycePassiveDebuff", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Shred, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "ShredTime",
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
      {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "jayce_charged_hit_ranged_skn1.troy", Flags = 0, EffectIDVar = "Hit",
          TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
      }},
      {Function = BBElse, Params = {}, SubBlocks = {
        {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "jayce_charged_hit_ranged.troy", Flags = 0, EffectIDVar = "Hit",
          TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
      }},
    }},
  }},
}
