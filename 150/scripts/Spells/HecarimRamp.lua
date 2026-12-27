-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Devastating Charge: for Effect5 (4) s Hecarim gains movement speed, 25% rising to 75%, and 150 attack range (the wiki's Hecarim page
-- of 22 October 2012: "75% movement speed, starting with initial 25% upon cast, over the course of 3 seconds, ending one second afterward
-- ... 150 extra range"). Riot's 151 traffic shows the rise in steps of 5 % at each pass of the holder (HecarimRampSpeed, no TickRate). His next attack deals Effect4
-- (40-180) to Effect3 (80-360) bonus physical damage by the distance travelled (full at 1000), plus 0.5 to 1.0 bonus attack damage
-- (the wiki's 50%-100%, unchanged until V11.11; the tooltip's @f1@/@f2@ are script-computed, the record's Coefficient 0.8 is not used), knocks the target back 300 and stuns it 0.3 s (RiotZed).
SelfExecuteBuildingBlocks = {
  -- His basic attack is ready again: Riot's servers (1.0.0.149, 151 and 152) followed the cast with an attack within 0.1 s, 8 of 8 times the
  -- next one was due 0.26 s to 0.71 s later, and began a swing in its windup again (12 of 13). His other spells: 7 of 518.
  { Function = BBCancelAutoAttack, Params = { TargetVar = "Owner", Reset = true } },
  -- He gallops with Spell3run from the cast to the end of the charge (Riot's 1.0.0.150 to 152 replays, 273 of 273; HecarimRampSpeed.lua gives it back).
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Spell3run", OwnerVar = "Owner" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Previous" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Previous", SrcVar = "Previous" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 5 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimRampSpeed", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Haste, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
