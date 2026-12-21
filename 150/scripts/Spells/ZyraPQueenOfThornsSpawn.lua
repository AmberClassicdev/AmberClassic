-- Zyra, Rise of the Thorns: the death seed (see ZyraPQueenOfThorns.lua). NOT RETAIL: written for Amberline.
-- In the 1.0.0.150 files her plant form is drawn by units of its own, not by Zyra's body: the stub ZyraPQueenOfThorns preloads this buff,
-- and this buff's stub preloads the character ZyraThornPlant and the buff ZyraVengefulPlant. So the form leaves a seed (the ZyraSeed
-- character) where she fell, on which this buff sits; the Vengeful Plant grows out of it (ZyraPQueenOfThorns spawns it).
-- What the seed shows follows Riot's 1.0.0.152 server (replay 73f62efa, two deaths of Zyra's; 152 uses the 150 protocol and no patch from
-- 150 to 152 touches Zyra), in the frame the seed is created: scale 2.5, its Death2 clip (Zyra_plant_ball_death3, the bud opening, 300
-- frames) played locked without blend, then Idle1 played as Idle2 and Death as Death2. Riot's seed died 8.05 and 8.08 s after it was made.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SeedSkin" } },
  { Function = BBIf, Params = { Src1Var = "SeedSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    -- Wildfire Zyra: the seed wears the Hellvine ball (Zyra_Hellvine_Plant_Ball.skl); it plays Riot's Death2 (Death mapped to it), which Riot
    -- 152 sent for it (replay aaa4bb8d). Playing the older Zyra_Plant_Ball_Death clip on this skeleton is the suspected cause of the missing bud
    -- seen in game with this skin (not verified).
    { Function = BBPlayAnimation, Params = { AnimationName = "Death2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = true } },
    { Function = BBOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Idle1", OverrideAnim = "Idle2" } },
    { Function = BBOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Death", OverrideAnim = "Death2" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    -- NOT RETAIL: Riot plays Death2 (Zyra_plant_ball_death3, 300 frames) and maps Death to it; the project owner asked for the bud clip
    -- Zyra_Plant_Ball_Death (the "Death" clip, 60 frames), so for the base skin Death is played as itself and not mapped.
    { Function = BBPlayAnimation, Params = { AnimationName = "Death", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = true } },
    { Function = BBOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Idle1", OverrideAnim = "Idle2" } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncScaleSkinCoef, Params = { OwnerVar = "Owner", Scale = 1.5 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.01,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
