-- NOT RETAIL. TimeBomb (1.0.0.132 script, Zilean's Q): the countdown over the bomb carrier.
-- The 1.0.0.132 script counts down with 3, 2 then 1 magic damage (BuffOnUpdateActions, TickRate 1, through TimeBombCountdown), and the
-- damage number is the countdown. Riot's later server sent no damage for it: the countdown is the text " 4", " 3", " 2", " 1" over the
-- carrier (NPC_MessageToClient, floating text type 21, FLOATTEXT_Countdown of the 1.0.0.150 client's GamePermanent.cfg), " 4" 0.00 to
-- 0.17 s after TimeBomb is added, then one a second (1.03 s apart), the blast at 4 s; no damage packet on the carrier between the add and
-- the blast (1.0.0.151 spectator replays 1cadb5b9 and 2027a60c of 150/replays, 14 bombs, every countdown " 4" first where the add was
-- seen). Zilean is in no 1.0.0.150 replay and the 1.0.0.151 notes change only the bomb's recall interrupt; the text is taken as 150, as
-- Fizz's Chum the Waters countdown is (FizzMarinerDoomBomb patch). Reconstruction: Riot's block is not known, so the tick is a BBSay with
-- Amberline's FloatTextType150, the tick deals no damage, and the count starts at 4 because Riot's first update of the buff runs at the add
-- (Fizz's " 3" also comes at the add).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "TickDamage" }, Set = { SrcValue = 4 } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "TimeBombCountdown" }, Blocks = {} },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "TickDamage" }, Blocks = {
      { Function = BBSay, Params = { OwnerVar = "Owner", ToSay = " ", SrcVar = "TickDamage", SrcVarTable = "InstanceVars", FloatTextType150 = 21 } },
    } },
}
