-- Zyra, Stranglethorns: a plant inside the thicket shoots half as fast again (see ZyraBrambleZone.lua and ZyraThorn.lua). NOT RETAIL:
-- written for Amberline; the plants' buffs read this buff. Zyra_Plant_Enrage, on the plant's bone Vine_5, is not the buff's: Riot's server sends
-- it from the thicket, at every update of the carrier (ZyraBrambleZoneSplash.lua), and never removes it.
BuffName = nil
