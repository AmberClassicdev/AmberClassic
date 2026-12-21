-- Lulu, Pix, Faerie Companion: one bolt (Data*ExtraSpell1: extra slot 0). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The three bolts deal the total of Pix's tooltip, 15 + 9 x (L - 1 - floor(L / 4)) (the owner chose to follow the tooltip; the wiki of 08/10/2012 had 15 + 9 per two levels), in thirds, with no ability power ratio. Sources (no 150 file
-- holds them; the 1.0.0.150 tooltip computes the total, @f1@, and shows no ratio): LoL Wikia, Lulu, rev 1140810 (2012-10-08): 5 to 29
-- per bolt at levels 1, 3 ... 17; the wiki's patch history, V3.01: "15 + 9 every 2 levels" changed to "9 + 12 every 2 levels" (the
-- figure RiotZed 4.17 has, with its later 15 % ratio).
-- Pix is the caster (LuluFaerieMultishot); the damage is Lulu's: Riot's 1.0.0.150/151 replays name Lulu as the source of each bolt's
-- damage packet (0x62). Lulu is Pix's owner (the gold redirect of its spawn).
BuffName = nil
TargetExecuteBuildingBlocks = {
  { Function = BBGetPetOwner, Params = { PetVar = "Attacker", DestVar = "Lulu" } },
  { Function = BBIf, Params = { Src1Var = "Lulu", Src2Var = "Nothing", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Lulu", SrcVar = "Attacker" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Lulu", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBGetLevel, Params = { TargetVar = "Lulu", DestVar = "HeroLevel" } },
    { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 1, DestVar = "Steps", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 4, DestVar = "Quarter", MathOp = MO_DIVIDE } },
    { Function = BBMath, Params = { Src1Var = "Quarter", Src1Value = 0, Src2Value = 0, DestVar = "Quarter", MathOp = MO_ROUNDDOWN } },
    { Function = BBMath, Params = { Src1Var = "Steps", Src2Var = "Quarter", Src1Value = 0, Src2Value = 0, DestVar = "Steps", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 9, DestVar = "Damage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 15, DestVar = "Damage", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 3, DestVar = "Damage", MathOp = MO_DIVIDE } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Lulu", CallForHelpAttackerVar = "Lulu", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "lulubasicattack_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN,
        SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Hit" } },
  } },
}
