-- Syndra, Unleashed Power (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Syndra fires the three spheres that orbit her, then every Dark Sphere within CastRadius of her (seven shots at most), at an enemy
-- champion: each is a SyndraRSpell missile (Data*ExtraSpell4, Syndra_R_Missile) that deals Effect1 + Coefficient * AP magic damage and
-- then drops beside the target as a Dark Sphere (SyndraRBounce, Data*ExtraSpell5): "All Dark Spheres remain on the ground for 6 seconds
-- after Unleashed Power is used" (LoL Wikia, Syndra, revision of 2012-09-30). The shots are fired one by one by SyndraRWillFire on her.
-- Reconstruction (RiotZed 4.17, MIT, read for the sequence): the clip Spell4_cast at the cast; her own three leave from 200 behind her
-- (120, 180 and 240 degrees from her aim), then the ground spheres from where they lie, one shot every 0.13 s.
-- Not done: the three orbiting spheres flying to those points first (SyndraRSpread1-3 are in no extra slot of the 1.0.0.150 character),
-- and rank 3's longer reach.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell4_cast", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Victim", DestVarTable = "NextBuffVars", SrcVar = "Target" } },
  { Function = BBSetVarInTable, Params = { DestVar = "RLevel", DestVarTable = "NextBuffVars", SrcVar = "RLevel" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Fired", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  -- Her three orbiting spheres are the first shots: the orbit is taken away and SyndraRTimer shows it again.
  -- Choice: after 2 s (when the spheres come back is not known).
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit2", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraRTimer", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraRWillFire",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
