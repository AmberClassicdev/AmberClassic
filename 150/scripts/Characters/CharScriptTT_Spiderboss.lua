-- NOT RETAIL. Vilemaw (1.0.0.150, the new Twisted Treeline, TT_Spiderboss): the 1.0.0.150 character script ships without code.
-- Sources: LoL wiki, page Vilemaw (revision of 8 November 2012): health "5011 + 280 per player level and 150 per minute", damage
-- "143 + 8 per minute", armor 35, magic resist 30 (the two the 1.0.0.150 record holds), first spawn 10:00 and respawn 5:00 (the map's
-- NeutralMinionSpawn: GroupDelaySpawnTime 515, GroupsRespawnTime 300); 1.0.0.151 then "reduced Vilemaw starting damage, increased his
-- starting health, and reduced his health scaling" (patch notes V1.0.0.151), so these are the 1.0.0.150 figures.
-- The growth is written with the two 1.0.0.132 buffs the Rift's monsters use for the same rule: HPByPlayerLevel (HPPerLevel x the
-- highest champion level, as CharScriptDragon adds it) and GlobalMonsterBuff (healthPerMinute and damagePerMinute from spawnTime, as
-- CharScriptAncientGolem adds it). The record's own base (2800 health, 130 damage) stays the base. The minutes count from 500 s: measured in the
-- 1.0.0.151 spectator replays, and it gives the wiki's 1.0.0.150 figures for a Vilemaw at 10:00 (130 + 8 x 1.67 = 143 damage; 2800 + 150 x 1.67 +
-- 280 x 7 = 5011 health, the highest champion at level 7).
CharOnActivateBuildingBlocks = {
  -- Immovable, as the Baron's 1.0.0.132 CharScriptWorm sets it: Riot's server replicated Vilemaw's action state as 0x0A (can cast, immovable; it
  -- neither attacks nor moves) in the three replays that have it (1.0.0.151 spectators 0b45a6be, 8c52f4f3, 6204835c). Leashed.luaobj 1.0.0.150 asks
  -- it (GetAmImmovable) to give up a target that left the attack range.
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetImmovable } },
  -- The rotation's state (TT_ActionTimer, TT_ActionTimer2): fighting (Aggro_Idle1), a pair of stings done since the last Smash series, slams left.
  { Function = BBSetVarInTable, Params = { DestVar = "Aggro", DestVarTable = "CharVars", SrcValue = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Stung", DestVarTable = "CharVars", SrcValue = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "SmashesLeft", DestVarTable = "CharVars", SrcValue = 0 } },
  -- The 1.0.0.150 stub preloads ResistantSkinDragon: Vilemaw carries the Dragon's resistant skin, added as 1.0.0.132's CharScriptDragon adds it
  -- (CharOnActivate, BUFF_Aura, 25000 s). It refuses the crowd control of enemies (stun, slow, suppression, ...) and keeps Force of Will
  -- (SyndraW.lua) from seizing Vilemaw (owner, 20 December 2026: "Syndra can grab the epic monsters").
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ResistantSkinDragon", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "spawnTime", DestVarTable = "NextBuffVars", SrcValue = 500 } },
  { Function = BBSetVarInTable, Params = { DestVar = "healthPerMinute", DestVarTable = "NextBuffVars", SrcValue = 150 } },
  { Function = BBSetVarInTable, Params = { DestVar = "damagePerMinute", DestVarTable = "NextBuffVars", SrcValue = 8 } },
  { Function = BBSetVarInTable, Params = { DestVar = "goldPerMinute", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "expPerMinute", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "upgradeTimer", DestVarTable = "NextBuffVars", SrcValue = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "GlobalMonsterBuff", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false } },
  -- Vilemaw dances along with champions (the stub preloads TTSpiderDanceManager).
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TTSpiderDanceManager", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossApplicator", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = true } },
}
-- Vilemaw fights with its four spells (Data*Spell1-4 of TT_Spiderboss.inibin: TT_SpiderbossVortex, TT_SpiderbossAttack3, TT_SpiderbossAttack2,
-- TT_SpiderbossAttack); the 1.0.0.150 client ships no TT_SpiderbossBasicAttack. As the Baron's 1.0.0.132 CharScriptWorm does with its own spell
-- slots, the script keeps it from attacking and moving, and its rotation (TT_ActionTimer, TT_ActionTimer2, the buffs this stub preloads) casts them.
UpdateSelfBuffStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "HPByPlayerLevel" } },
  { Function = BBElse, Params = { }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "HPPerLevel", DestVarTable = "NextBuffVars", SrcValue = 280 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HPByPlayerLevel", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
-- The rotation starts on the first damage Vilemaw takes (CharScriptWorm's CharOnPreDamage answers the same way) and its timers then run while Vilemaw
-- lives; they act only while Leashed.luaobj holds a target (TT_ActionTimer).
-- Reconstruction: the first timer is CharScriptWorm's 0.5 s ActionTimer poll (Spells/ActionTimer.luaobj, 1.0.0.132). The Vortex waits 20 s from
-- the first hit (TT_SpiderbossVortexCD): Riot's Vilemaw did not cast it in a 12 s fight (replay 1.0.0.151 0b45a6be), see TT_ActionTimer.
CharOnPreDamageBuildingBlocks = {
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "TT_ActionTimer" }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "TT_ActionTimer2" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossVortexCD", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 20, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_ActionTimer", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = true } },
    } },
  } },
}
