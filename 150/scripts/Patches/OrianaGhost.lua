-- NOT RETAIL. OrianaGhost (1.0.0.132 script, the buff of the unit that carries Orianna's ball) with the 1.0.0.142 change to Command: Protect:
-- "Ball leash range increased by 100 when attached to an allied champion." (Orianna's patch history on the League of Legends wiki and the
-- 1.0.0.142 notes). BuffOnUpdateActions sends the ball back to Orianna past 1125 units; on a champion (the ally Command: Protect attached it
-- to) the limit is 1225, as Orianna's wiki page of 14 October 2012 says ("The Ball has a leash range of 1125, or 1225 if Command: Protect
-- attaches it to an allied champion"). The ball left on the ground (a minion) keeps 1125.
-- Its adds of OrianaGhost and OrianaGhostMinion were BUFF_Internal; Riot sent them as BUFF_Aura (type 1: 334 and 293 adds in the 1.0.0.151 replays
-- of 150/replays), and a BUFF_Internal buff never reaches the 150 client.
-- Bladecraft Orianna (skin 3, a skin of 1.0.0.133-150): the 150 stub preloads oriana_ghost_bind_assaisin, and Riot's server sent it in place of
-- Oriana_Ghost_bind when the ball bound to an ally (1.0.0.152 replay 3f09b55e, skin 3: 32 Oriana_Ghost_bind_assaisin, no Oriana_Ghost_bind;
-- skins 0 and 2 in 2027a60c and 399c5737: the base and doll binds, as the 132 script picks them).
Patches = {
  { Global = "BuffOnDeathBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "OrianaGhost", BuffType = "BUFF_Internal" },
    Set = { BuffType = BUFF_Aura } },
  { Global = "BuffOnDeathBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "OrianaGhostMinion", BuffType = "BUFF_Internal" },
    Set = { BuffType = BUFF_Aura } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "OrianaGhost", BuffType = "BUFF_Internal" },
    Set = { BuffType = BUFF_Aura } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "OrianaGhostMinion", BuffType = "BUFF_Internal" },
    Set = { BuffType = BUFF_Aura } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Distance", Value2 = 1125, CompareOp = "CO_GREATER_THAN" },
    Set = { Src2Var = "LeashRange" }, Remove = { "Value2" },
    Before = {
      { Function = BBSetVarInTable, Params = { DestVar = "LeashRange", SrcValue = 1125 } },
      { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "LeashRange", SrcValue = 1225 } },
        } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Oriana_Ghost_bind.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Caster", SkinIDVar = "OriannaSkin150" } },
      { Function = BBIf, Params = { Src1Var = "OriannaSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Oriana_Ghost_bind_assaisin.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}
