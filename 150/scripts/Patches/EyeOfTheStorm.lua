-- NOT RETAIL. EyeOfTheStorm, Eye of the Storm (E) (1.0.0.132 script) with the 1.0.0.136 change (Janna's patch history on the League of
-- Legends wiki): "attack damage bonus is now lost if the shield breaks". In 132 the shield's buff removes itself when the damage exceeds
-- what is left of it, and the attack damage buff (JannaEoTSBuff, added beside it by the cast) runs to the end of its own duration. The
-- patch removes it with the shield, just before the shield's buff removes itself.
Patches = {
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBSpellBuffRemoveCurrent", Where = { TargetVar = "Owner" },
    Before = {
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "JannaEoTSBuff" } },
    } },
}
