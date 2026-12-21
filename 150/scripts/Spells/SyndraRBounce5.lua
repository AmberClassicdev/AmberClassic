-- Syndra, Unleashed Power: a spent sphere landing beside the target (see SyndraRSpell.lua). NOT RETAIL: written for Amberline.
-- The same as SyndraRBounce, for a Dark Sphere at rank 5 (missile Syndra_R_Missile_bounce_5).
-- It lies there as a Dark Sphere (SyndraQSpell.lua is its buff) for Dark Sphere's Effect2 seconds; it deals no damage on landing.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "LandPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "QLevel", DestVarTable = "NextBuffVars", SrcVar = "QLevel" } },
  { Function = BBSetVarInTable, Params = { DestVar = "TeamID", DestVarTable = "NextBuffVars", SrcVar = "TeamID" } },
  { Function = BBSpawnMinion, Params = { Name = "Seed", Skin = "SyndraSphere", AiScript = "idle.lua", PosVar = "LandPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = false, Placemarker = false, VisibilitySize = 0, DestVar = "Sphere", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Life", SpellName = "SyndraQ", Effect = 2 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Sphere", AttackerVar = "Attacker", BuffName = "SyndraQSpell",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  -- Hidden mark: this volley does not fire the sphere again (SyndraRWillFire.lua).
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Sphere", AttackerVar = "Attacker", BuffName = "SyndraRBounce",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
