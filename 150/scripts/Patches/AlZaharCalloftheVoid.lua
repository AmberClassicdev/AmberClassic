-- NOT RETAIL. AlZaharCalloftheVoid, Call of the Void (Q) (1.0.0.132 script) with the 1.0.0.150 timing of the portals. The 132 script keeps each
-- portal 0.4 s, fires its projectile when the portal's buff ends and removes the portal's effect there. The 150 data of the projectile
-- (AlZaharCalloftheVoidMissile) gained OverrideCastTime, which the 132 data lacks, and Riot's servers announced each projectile as a cast of
-- its portal when the portal appears (0xB2 0.26 s after Malzahar's cast, with that cast time): it leaves 0.62 s after the portal (112 missiles
-- of the 150 to 152 replays), and the portal's effect goes 1.89 s after it appeared (1.81 to 2.01, 757 portals). So the portal fires at its cast
-- time, on the buff's own clock, and stays that long more than the 1.15 s the 132 script gives its effect (0.4 s of the portal and 0.75 s of
-- AlZaharCallR, to which it hands the effect).
-- The portals' effect stands free on the portal and faces the point the portal fires at, as Riot's servers sent it (no bound unit and a direction from
-- one portal to the other, 765 of 765 in 1.0.0.151 and 152); the 132 script binds it to the portal's invisible unit, without a direction.
-- Not reproduced: the projectiles announced as the portals' own casts (ours are Malzahar's, sent when they leave).
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { TargetVar = "Other1" },
    Before = {
      { Function = BBGetSpellEffect, Params = { DestVar = "PortalCast", DataField = "OverrideCastTime", SpellName = "AlZaharCalloftheVoidMissile" } },
      { Function = BBMath, Params = { Src1Var = "PortalCast", Src1Value = 0, Src2Value = 1.15, DestVar = "PortalTime", MathOp = MO_ADD } },
      { Function = BBSetVarInTable, Params = { DestVar = "PortalCast", DestVarTable = "NextBuffVars", SrcVar = "PortalCast" } },
    },
    Set = { Duration = 0, DurationVar = "PortalTime", TickRate = 0.03 } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { TargetVar = "Other2" },
    Set = { Duration = 0, DurationVar = "PortalTime", TickRate = 0.03 } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "voidportal_green.troy" },
    Before = {
      { Function = BBSetVarInTable, Params = { DestVar = "PortalAim", SrcVar = "TargetPos", SrcVarTable = "InstanceVars" } },
    },
    Set = { BindObjectVar = "Nothing", PosVar = "Owner", TargetObjectVar = "Nothing", OrientTowardsVar = "PortalAim" } },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Start", SecondsVarTable = "InstanceVars" } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellCast", Where = { CasterVar = "Attacker" }, Blocks = {} },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Append = {
    { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
      { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "Start", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
          DestVar = "Age", MathOp = MO_SUBTRACT } },
      { Function = BBIf, Params = { Src1Var = "Age", Src2Var = "PortalCast", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Fired", DestVarTable = "InstanceVars", SrcValue = true } },
        { Function = BBSetVarInTable, Params = { DestVar = "TargetPos", SrcVar = "TargetPos", SrcVarTable = "InstanceVars" } },
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
            OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
        { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
            OverrideCastPosition = true, OverrideCastPosVar = "Owner", SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0,
            OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
            ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
      } },
    } },
  } },
}
