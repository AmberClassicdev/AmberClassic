-- NOT RETAIL. ItemSlow, the slow marker of Frozen Mallet, Phage and Trinity Force (1.0.0.132 script: a cascade over the Internal_<n>Slow rows
-- its holder carries, the strongest first: 50, 40, 35, 30, 20, 15). 1.0.0.150 adds a 25% row: Trinity Force slows by 25% from a ranged attack
-- (patch notes V1.0.0.150: "Slow for ranged attacks reduced to 25% from 35%"), and the release ships Spells/Internal_25Slow and has
-- Items/3078 preload it. This is the 132 cascade with that row in its place; each row's amount is the one its name carries.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "Internal_50Slow" }, SubBlocks = {
    { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.5 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "Internal_40Slow" }, SubBlocks = {
      { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.4 } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "Internal_35Slow" }, SubBlocks = {
        { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.35 } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "Internal_30Slow" }, SubBlocks = {
          { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.3 } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "Internal_25Slow" }, SubBlocks = {
            { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.25 } },
          } },
          { Function = BBElse, Params = {}, SubBlocks = {
            { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "Internal_20Slow" }, SubBlocks = {
              { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.2 } },
            } },
            { Function = BBElse, Params = {}, SubBlocks = {
              { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "Internal_15Slow" }, SubBlocks = {
                { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.15 } },
              } },
            } },
          } },
        } },
      } },
    } },
  } },
}
