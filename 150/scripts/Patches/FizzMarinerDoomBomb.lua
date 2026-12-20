-- NOT RETAIL. FizzMarinerDoomBomb (1.0.0.132 script): the shark's ground splash is named "Fizz_SharkSplash_Ground.troy " with a trailing space.
-- The 1.0.0.132 client hashed the name cut at the dot and drew it; the 1.0.0.150 client hashes the whole name, ".troy " included
-- (Patch150Wire.FxCreateGroup), so Riot's 150 server sent a hash the client cannot resolve (0x00120FE0, 11 times in the 1.0.0.151
-- replays of 150/replays, never the trimmed name) and nothing was drawn. Owner decision (20 December 2026): an effect Riot lost to a
-- naming mistake stays visible, so the name is trimmed (DATA/Particles/Fizz_SharkSplash_Ground.troybin ships in the 150 client).
-- The 3-2-1 countdown: the 1.0.0.132 script deals 3, 2 then 1 magic damage through TimeBombCountdown, and the damage number is the
-- countdown. Riot's later server sent no damage for it: each tick is the text " 3", " 2", " 1" over the target (NPC_MessageToClient,
-- floating text type 21, FLOATTEXT_Countdown of the 1.0.0.150 client's GamePermanent.cfg), 9 stuck fish out of 9 in the 1.0.0.151
-- spectator replay 5944afbf of 150/replays and no damage packet between the fish landing and the shark. Fizz is in no 1.0.0.150 replay
-- and no patch note names the change; it is taken as 150 because the 150 client has the Countdown text type. Reconstruction: the block
-- Riot's script uses is not known, so the tick is a BBSay with Amberline's FloatTextType150, and the tick deals no damage.
-- The orbiting fish: the 1.0.0.150 stub has AutoBuffActivateEffect and AutoBuffActivateAttachBoneName empty (132: the orbit on the head bone)
-- and preloads fizz_ultimatemissile_orbit.troy and fizz_ultimatemissile_orbit_lobster.troy, so the 150 script made the orbit itself.
-- Riot's server sent Fizz_UltimateMissile_Orbit.troy bound to the stuck unit and aimed at it, with no bone, right after the ring
-- (1.0.0.151 replay 5944afbf, skin 0: 3 stuck fish out of 3). The lobster is Fisherman Fizz's (skin 3, Fizz_fisherman.skn): no replay shows
-- that skin, so it is a reconstruction from the preload and the 150 particle file (Fizz_UltimateMissile_Orbit_Lobster.troybin).
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Fizz_SharkSplash_Ground.troy " },
    Set = { EffectName = "Fizz_SharkSplash_Ground.troy" } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "TimeBombCountdown" }, Blocks = {} },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "TickDamage" }, Blocks = {
      { Function = BBSay, Params = { OwnerVar = "Owner", ToSay = " ", SrcVar = "TickDamage", SrcVarTable = "InstanceVars", FloatTextType150 = 21 } },
    } },
  { Global = "AutoBuffActivateEffect", Value = "" },
  { Global = "AutoBuffActivateAttachBoneName", Value = "" },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "FizzSkin150" } },
    { Function = BBIf, Params = { Src1Var = "FizzSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetObjectVar = "Owner", EffectName = "Fizz_UltimateMissile_Orbit_Lobster.troy", BoneName = "",
          EffectIDVar = "Orbit150", EffectIDVarTable = "InstanceVars", Flags = 0, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetObjectVar = "Owner", EffectName = "Fizz_UltimateMissile_Orbit.troy", BoneName = "",
          EffectIDVar = "Orbit150", EffectIDVarTable = "InstanceVars", Flags = 0, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Orbit150", EffectIDVarTable = "InstanceVars" } },
  } },
}
