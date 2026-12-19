-- NOT RETAIL. SummonerMana (Clarity, 1.0.0.132 script, which still runs on 1.0.0.150) with the fix of the 1.0.0.134 notes: "Heal and Clarity
-- summoner spells will now restore health/mana to the caster even if they are untargetable when the summoner spell is cast (Playful, Sanguine
-- Pool, Zhonya's Hourglass)." The 132 script restores the caster's mana inside its scan of the friendly heroes within 600, and a scan does not
-- pick an untargetable unit, the caster included. Reconstruction: the caster's own share (particle and full amount) is given before the scan,
-- and the scan leaves the caster out (NotAffectSelf); allies get the half share as before. Heal already reaches an untargetable caster here
-- (its own area carries AlwaysSelf), so its script is not changed for this note.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBForEachUnitInTargetArea", Where = { Range = 600 },
    Before = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Summoner_Mana.troy", Flags = 0, EffectIDVar = "CastParticle", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, PersistsThroughReconnect = false, BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
      { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, PARType = PAR_MANA, DeltaVar = "TotalMana" } },
    },
    Set = { Flags = "AffectFriends AffectHeroes NotAffectSelf " } },
}
