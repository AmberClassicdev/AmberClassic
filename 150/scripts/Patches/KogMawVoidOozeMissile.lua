-- NOT RETAIL. KogMawVoidOozeMissile (1.0.0.132 script, which still runs on 1.0.0.150) with the gameplay globals of the 1.0.0.150 release's own stub of
-- this script: DoesntBreakShields = true. The stub ships no code, but it does set these, and the 1.0.0.132 script does not.
-- Riot's server laid nine pools a cast, 125 to 1125 units from Kog'Maw, never the tenth its 1280 line has room for at 1250 (every cast of the two
-- 1.0.0.151 replays that hold him; no change to him in the 1.0.0.150 and 1.0.0.151 notes). Why it stopped there is not known.
Patches = {
  { Global = "DoesntBreakShields", Value = true, New = true },
  { Global = "MissileUpdateLimit150", Value = 9, New = true },
}
