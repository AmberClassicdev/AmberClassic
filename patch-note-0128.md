**Update, 22 Dec** · Amberline 150 build 0.1.28

Red is before (0.1.27), green is now. Most values were measured in recordings of games on Riot's servers, patches 1.0.0.146 to 1.0.0.152, the others come from the 1.0.0.150 client. This build was tested with simulated games, not with a real client. Please report what looks wrong.

**Items and rules**
```diff
- Mana Potion: 75 mana
+ Mana Potion: 100 mana over 15 s
- Health Potion: healed in steps
+ Health Potion: regeneration, 10 health per second
- Ignite cut natural health regeneration by 75%
+ By 50%
- ARAM and Dominion: natural health regeneration 20% lower than shown
+ The value shown
- Abyssal Scepter: debuff kept up to 1000 range
+ Abyssal Scepter: 600, the range of the aura
- Hextech Sweeper and Grez's Lantern: sight for 6 s
+ Sight for 10 s
- Guardian Angel: no cooldown shown on the item
+ 300 s shown after the revive
- Wriggle's Lantern: the ward was not placed
+ The ward is placed
- Passive gold: paid on every server step
+ Paid every 0.5 s, same total
- ARAM minions: first wave stats and gold all game
+ They grow during the game
- Lane turrets: range counted between centres
+ Between edges: about 65 further on a champion, 50 on a minion
- Line skillshots: hit when their edge touched the target
+ Hit when their tip reaches the target's centre
- Unit hit size: fixed
+ Follows the size of the model
- Slows of Diana E, Draven E, Kha'Zix passive, Twitch W, Volibear E: multiplied with speed bonuses
+ Added to them
- A stack gained just as its buff ended: back to 1 stack
+ The stack is added and the timer restarts
```
---
**New maps in custom games: Summoner's Rift in autumn and in winter**
These two are not in the original 1.0.0.150. They are an Amber Classic addition.
```diff
+ Autumn and Winter versions of Summoner's Rift, each with its own tile in the custom game map list
+ Same rules as Summoner's Rift on this patch: turrets, minions, jungle, items, experience and bots
```
The player app downloads both maps once, at its next start (150 MB). If the download is stopped, the other maps still work and the next start asks again. Servers download them at their next start too. Do not join a game on these two maps without them: it cannot load.
They were tested on the server with bot games. They have not been seen in a real client yet.
---
**Turrets, minions, monsters and areas**
```diff
- Lane turrets: one shot every 1.20 s
+ Every 1.30 s with all turrets of Summoner's Rift standing, then 1.30 to 1.69 s by how many are left on the map
- Attack time of minions: melee 0.80 s, cannon 1.00 s, super 1.44 s
+ 0.845 s, 1.04 s, 1.495 s
- Golems and Ancient Golem: 1.632 s. Wolves: 1.52 s. Giant Wolf and Young Lizard: 1.472 s
+ 1.69 s. 1.56 s. 1.495 s
- Wraiths: 1.568 s. Lizard Elder: 1.60 s
+ 1.625 s for both
- Super minion: 10 health per second
+ 10 + 0.15% of its maximum health
- Giant Wolf: 0.5 health per second
+ 0.5 + 0.15% of its maximum health
- Amumu E, Akali E, Taric W, Morgana R, Blitzcrank R, Nidalee cougar E: hit who is in the area when the cast ends
+ Also hit who was in it when the cast started
- Annie W, Cho'Gath W, Karma Q, Kassadin E, Mordekaiser E: hit who is in the cone when the cast starts
+ Also hit who enters it before the cast ends
- Cones: a melee or caster minion counted as 69 to 84 wide
+ 57.5
- Effects cut short: Xin Zhao Q and R, Vayne Q during R, Talon R, Garen R, Ziggs W
+ They play to their end
```
The cone changes rest on few recordings: 7 of 13 units that entered were hit. Turret timing is unchanged with fewer than 6 turrets standing, in Dominion, on the old Twisted Treeline and in the tutorial.
---
**Champions A to H**
```diff
- Alistar W: knockback 700
+ About 570 (700 minus the size of both champions)
- Amumu Q: 100% AP ratio
+ 70%
- Amumu R: 100% AP ratio
+ 80%
- Corki Q: area revealed for 6 s
+ 4 s
- Darius bleed: damage every 1.25 s
+ Every 1.3 s
- Diana passive: the attack count never lapsed
+ Lapses 3.25 to 4.3 s after the last hit
- Draven E: pushes 150 in 0.25 s, based on where he faces
+ 170 in 0.35 s, to the side of the throw
- Draven passive: several bleeds at once
+ One bleed, what is left goes into the next
- Evelynn E: second hit after 0.15 to 0.42 s
+ After 0.03 to 0.29 s
- Evelynn R: shield after 0.5 s
+ After 0.25 to 0.52 s
- Fiora Q: dash speed 2200
+ 1200 + move speed, faster on long dashes
- Garen passive: starts again after 10 s without damage
+ After 9 s
- Garen Q: cooldown starts when the swing starts
+ When the hit lands, about 0.42 s later
- Hecarim W: radius 575
+ 525
- Hecarim E: pushes 260
+ 300
- Hecarim R: stops 55 short of the click
+ Lands on the click (300 to 1000)
- Heimerdinger frost turret: slows stacked
+ The slow is renewed, no stacking
```
---
**Champions J to R**
```diff
+ Jayce hammer Q: the leap lasts 0.445 s and stops 50 before contact
- Jayce hammer E: push lasts 0.35 s
+ 0.40 s, same distance
- Jayce cannon W: a 4th fast shot was possible
+ 3 shots
- Katarina E: lands in front of the target
+ Lands behind the target
- Kayle R: monsters, minions, turrets and bots dropped the target
+ They keep it
- Lulu R: slow applied every 0.25 s
+ Every 0.5 s
- Lux E: second press cost 70 to 130 mana
+ 0 mana
- Malzahar Q: fires as soon as the portal time ends
+ Fires 0.62 s after the portal appears
- Maokai Q: knockback 100
+ 80, or up to 225 from Maokai if the target is closer
- Nautilus Q: range 950
+ 1075
- Nautilus E: three discs, radius 133, 267, 400
+ Three rings, 0 to 350, 200 to 450, 325 to 575
- Nautilus R: enemies near the target not moved
+ Knocked 125 away from it
- Nunu R: slow counted twice
+ Once
- Orianna R: throws about 364
+ About 324
- Pantheon W: lands against the target
+ Lands 40 before contact, slower leap
- Rammus Q: he stops where he hits
+ He moves 80 forward on impact
- Rengar Q: cooldown starts on cast
+ Starts on the hit, or when the buff ends
- Riven Q: third hit pushes 100
+ 175, every enemy hit
- Rumble Q: one jet every 0.5 s
+ One every 0.25 s, one burn per unit every 0.5 s at most
```
---
**Champions S to Z**
```diff
- Shen Q: heals over 2.9 s
+ 3 s
- Shyvana W: up to 5 extensions
+ 4
- Skarner R, standing still: target pulled once
+ Pulled about 6 times
- Syndra Q: radius 180
+ 210
- Syndra W: radius 210
+ 275
- Syndra W: a grabbed sphere's 6 s restarted when she let go
+ They restart at the grab
- Syndra W: throw takes 0.15 s + distance / 2000
+ Speed from 800 to 1600, faster on long throws
- Syndra E: rank 5 has 7 rays, range 550
+ 15 rays, range 600
- Syndra E: sphere pushed 1250, could drift off
+ 1190, stays on its line
- Tristana R: knockback 400 / 600 / 800
+ About 485 / 685 / 885
- Varus Q: held shot fails at 4 s
+ Fails after 4.6 s
- Varus E: radius 235, slow of 0.5 s
+ 300, slow of 1 s
- Vladimir W: 37.5% speed for 1 s, then nothing
+ 37.5%, halved every 0.25 s
- Ziggs Q: blast radius 155
+ 240
- Ziggs Q: bomb stops for an enemy within 155
+ 180
- Ziggs E: mine bursts at 75, hits one enemy
+ At 135, hits every enemy in range
- Ziggs E: a mine that fell in a wall stayed
+ Bursts at once
- Zyra Q: radius 220
+ 260
- Zyra W: seeds last 30 s, 2 charges when learned
+ 32 s, 1 charge when learned
```
---
**Fixes**
```diff
- Draven R: axes flying back kept their outbound model
+ They turn around
- ARAM: a lane minion knocked back or feared by a spell could stop in the middle of the lane
+ It walks on
- Dominion: a game with Draven could lose the fog of war
+ Fixed
- New Twisted Treeline: you could walk into the nexus
+ Blocked
- Ignite: no sound on an instant kill
+ Sound plays
- Xin Zhao: his mark stayed on dead targets
+ Removed on death
- Same champion, two skins in one game: everyone got one skin's effects
+ Each player keeps their own
- Pulsefire Ezreal: one model all game
+ New model with each rank of R
- 7 item tooltips showed 0
+ Real values, also Rengar, Syndra, Olaf, Shaco, Ashe, Sion, Gangplank, Warwick R
```
Effects, animations and timings of almost every champion were redone from the recordings.

**Response time**
```diff
- Order given during a cast: 100 ms wait after it
+ 5 ms
- Instant spells and ground clicks: answered on the next server step
+ Answered at once
```
**Player app**
```diff
+ Simplified and Traditional Chinese
+ Voice language can differ from text language
- Sound heard from a height of 600
+ 100, sounds near the camera are louder
+ The original stereo is back
```
The player app updates itself on the next start.
---
**Bots: they now play as a team**
```diff
- Each bot drew its own plan: they could disagree, join a fight one by one or leave a siege halfway
+ One plan per team, read again every second. Each bot gets a job in it: a lane, a structure, a defence, a monster
```
They get no extra gold or vision. The team only knows what its own champions see, what the scoreboard shows, and where enemies were last seen.

**Fights**
```diff
+ Before a fight, the team estimates who wins: health, damage, level, turrets, and who can arrive in time
+ The answer is the same for all: go in, wait for the others, hold, or leave
+ They strike the same enemy, the one who dies first
```
**Waves and structures**
```diff
+ Lanes are shared out, so waves no longer pile up while all five walk together
+ A bot alone only goes as deep as it can survive
+ They siege with a wave, not without one, unless the turret falls fast enough
+ Defence: as many as needed, nearest first. They meet behind the turret, then go in together
+ An outer turret that cannot be held is given up. The base never is
+ Dragon and Baron are called by the team, if they can kill it before the enemy comes to win the fight
```
---
**Bots, map by map**
```diff
Summoner's Rift
+ Lane phase until 14 minutes, or earlier if two outer turrets fall. Then they group, with one or two bots left on the side waves
Twisted Treeline, new and old
+ They pick one lane to break and stay on it, one bot holds the other
+ Each altar goes to the bot that gets there first and survives the capture
+ If the base is open and attacked, everyone comes home
+ With a player in the team, they leave the call for the big monster to you
ARAM
+ All five share one decision: go in, wait, poke from range, or fall back to the turret
+ After deaths, they wait for each other under the turret
+ Health relics go to the one who needs them most, players first
+ A bot almost dead with gold for an item may fight to the death to shop
Dominion
+ Every second they compare the ways to split over the five points and take the best one for the next minute
+ They break enemy captures and guard their own points
```
**Difficulty**
Easy bots misjudge fights more, hard bots less. Easy and normal bots may also let a team call pass.
---
**Bots: your pings and chat**
```diff
- A ping drew the two nearest free bots, whatever was there
+ A ping is judged first. Who comes depends on what is there
- "stop push" was read as "top" and sent them top
+ Whole words are read, in English and French
- An order lasted 45 s and was not judged first
+ It is judged first, checked every second and dropped when it turns bad
```
What you can ask:
- Ping a fight: enough bots come to win it. If it is lost, nobody comes.
- Ping an enemy champion: the bots fighting near him hit him first.
- Ping Dragon, Baron or the next turret of a lane: they go if it can be done.
- Fall back ping, or "back": they leave a fight they are not winning.
- "push top", "def mid", "dragon", "baron", "help", "gank bot", "stop".

If they refuse, one bot says why, for example "Too many of them there" or "Not enough of us for Dragon". They do not leave a fight, a defence, a point being captured or the end of the game for a request. Pinging four places in 12 seconds makes them ignore your pings for 10 seconds.

One bot speaks for the team, only if a player is in it: answers, alerts, the plan, and now and then a useful fact.
---
**Bots: results**
New bots against bots without the team plan, same level, on test builds close to this one. "Open" means no winner after 45 minutes.
```
Map                Level          Games Won Lost Open
Summoner's Rift    hard              16  15    1    0
Summoner's Rift    normal             8   7    0    1
Summoner's Rift    easy              16  12    0    4
New Treeline       hard              16  11    0    5
New Treeline       easy, normal      16  12    0    4
Old Treeline       hard              16  12    2    2
Dominion           hard              16  16    0    0
Dominion           easy, normal      16  16    0    0
ARAM               hard              16  13    3    0
```
The line-ups were fixed, not random, and each was played on both sides: 3 on Summoner's Rift, up to 4 on Twisted Treeline, up to 8 in ARAM and Dominion.

**Known limits**
- On Summoner's Rift, games between two teams of new bots can last more than 45 minutes.
- On Summoner's Rift, we have not seen hard bots play better than normal ones.
- Twisted Treeline games are slow to end.
- The new bots were tested with simulated players, not with real ones.
