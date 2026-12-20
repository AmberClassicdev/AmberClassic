-- NOT RETAIL. ShenShadowDash (1.0.0.132 script) with the 1.0.0.134 changes (patch notes 1.0.0.134; Shen's patch history on the League of Legends
-- wiki; Shen's wiki page of 5 November 2012, rev. 1450532; the 150 tooltip game_spell_tooltip_ShenShadowDash):
--   "Taunt duration changed to 1.5 seconds at all ranks from 1 / 1.25 / 1.5 / 1.75 / 2": read from the player's 150 data (Effect1).
--   "Energy gain changed to 40 per champion hit from 50" and the tooltip "Restores @Effect2Amount@ Energy per champion affected": the dash's
--   collision branch gave 50, and the script refunded one champion per dash; it now refunds every champion (five at most), 40 each.
--   "New Effect: 50 / 85 / 120 / 155 / 190 (+50% AP) damage to enemy champions": Effect4 + Coefficient x AP, magic, to each taunted champion.
-- The damage reduction from taunted units is in the written ShenShadowDashCooldown.lua (the buff the dash puts on each taunted unit).
-- Riot's 1.0.0.151 traffic (replays, 184 casts; 151 changed nothing of Shen): each cast puts ShenShadowDashPassive on Shen (combat
-- enchancer, 4.00 s, the 150 buff with the Shadow Dash icon that the 150 stub preloads). Added as Riot sends it; it carries no code here
-- (Spells/ShenShadowDashPassive.lua), the reduction stays on the taunted units (ShenShadowDashCooldown.lua). Its 4 s is Riot's number.
-- Left as in 132: minions and monsters are still taunted (the 150 tooltip names champions, the wiki page says "taunting them"; neither says
-- that minions stopped being taunted).
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "tauntDuration", DestVarTable = "NextBuffVars" },
    Before = {
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "DashLevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "TauntDuration150", Effect = 1, SpellName = "ShenShadowDash", LevelVar = "DashLevel" } },
    },
    Block = { Function = BBSetVarInTable, Params = { DestVar = "tauntDuration", DestVarTable = "NextBuffVars", SrcVar = "TauntDuration150" } } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "EnergyRefunds", SrcValue = 1 }, Set = { SrcValue = 5 } },
  { Global = "BuffOnCollisionBuildingBlocks", Function = "BBIncPAR", Where = { Delta = 50 }, Set = { Delta = 40 } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBApplyTaunt", Where = { TargetVar = "Unit" }, Before = {
      { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "DashLevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
        { Function = BBGetSpellEffect, Params = { DestVar = "DashDamage", Effect = 4, SpellName = "ShenShadowDash", LevelVar = "DashLevel" } },
        { Function = BBGetSpellCoefficient, Params = { DestVar = "DashRatio", SpellName = "ShenShadowDash", Coefficient = 1 } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0, DamageVar = "DashDamage",
          DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "DashRatio",
          PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      } },
    } },
  { Global = "BuffOnMoveEndBuildingBlocks", Function = "BBApplyTaunt", Where = { TargetVar = "Unit" }, Before = {
      { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "DashLevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
        { Function = BBGetSpellEffect, Params = { DestVar = "DashDamage", Effect = 4, SpellName = "ShenShadowDash", LevelVar = "DashLevel" } },
        { Function = BBGetSpellCoefficient, Params = { DestVar = "DashRatio", SpellName = "ShenShadowDash", Coefficient = 1 } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0, DamageVar = "DashDamage",
          DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "DashRatio",
          PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      } },
    } },
  { Global = "BuffOnCollisionBuildingBlocks", Function = "BBApplyTaunt", Where = { TargetVar = "Target" }, Before = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "DashLevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
        { Function = BBGetSpellEffect, Params = { DestVar = "DashDamage", Effect = 4, SpellName = "ShenShadowDash", LevelVar = "DashLevel" } },
        { Function = BBGetSpellCoefficient, Params = { DestVar = "DashRatio", SpellName = "ShenShadowDash", Coefficient = 1 } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0, DamageVar = "DashDamage",
          DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "DashRatio",
          PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      } },
    } },
  -- Riot hides the dash's own buff on Shen (BuffAdd2 ShenShadowDash, combat enchancer, hidden byte 1: 150/151 replays, 200 of 200 adds).
  -- Its duration is 1.0 s in all 200 (1.5 in the 1.0.0.132 script). It comes before the ShenShadowDashPassive add below, so only the dash's
  -- buff matches.
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffType = "BUFF_CombatEnchancer" },
    Set = { IsHiddenOnClient = true, Duration = 1 } },
  { Global = "SelfExecuteBuildingBlocks", Append = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenShadowDashPassive", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
}
