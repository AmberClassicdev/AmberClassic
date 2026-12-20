-- NOT RETAIL. Righteous Gust's haste: the 1.0.0.132 script draws galio_windTunnel_speed_buf.troy for the owner's team and, for the other team,
-- "galio_windTunnel_speed_buf_team_red.tro" (extension mistyped). Riot's server hashed that name as written: the 1.0.0.150 spectator replays
-- carry 0x0821C03F next to every plain effect, which is the client hash of "galio_windTunnel_speed_buf_team_red.tro" and of no particle in
-- troy.filelist, so the other team's client drew nothing. GameData.ParticleStem reads the stem and sent the real red particle instead. The
-- 1.0.0.150 stub preloads only galio_windtunnel_speed_buf.troy. Both red creates are taken out (a packet the client cannot resolve shows
-- nothing); the plain effect for the owner's team stays as shipped.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "galio_windTunnel_speed_buf_team_red.tro" },
    Blocks = {}, Count = 2 },
}
