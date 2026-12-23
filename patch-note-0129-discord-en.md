**Update, 23 December 2026** · Amberline 150 build 0.1.29

This build goes live shortly, with a restart of the 1.0.0.150 server once the game being played now is over.

Red is 0.1.28, green is 0.1.29. Champion and rule changes come from recordings of games on Riot's servers and from the 1.0.0.150 client. Bot thresholds are our own choices. This build was tested with simulated games; only the Autumn and Winter repairs and the Kog'Maw fix were checked in the real client. Please report what looks wrong.

**Autumn and Winter Summoner's Rift, repaired**
```diff
- Autumn: the river was a black, grey and white pattern
+ The river shows as water
- Autumn: two cart wheels were flat blue
+ They have their texture
- Winter: nutcrackers, gifts, snowmen, hats, wreaths and garlands were missing
+ They are back
```
The player app downloads the repaired maps once, at its next start (150 MB). Known difference: the small shore waves of Autumn are not drawn.
---
**Orders during crowd control**
```diff
- A spell, move or attack ordered while stunned, silenced, feared, taunted, charmed, suppressed or rooted was lost
+ It is kept and goes out when the control ends: a spell after 0.03 s, a move or an attack after 0.07 s
```
If you click several times, the last click counts. Not kept, as before: summoner spells, items, a spell pressed during Zhonya's Hourglass, a spell blocked by a root alone, and Varus Q.

**Champions and monsters**
```diff
- Varus Q: he could attack while drawing the bow, and the arrow could then stay drawn after you let go of the key
+ No attack and no other champion spell while the bow is drawn
- Varus Q: a stun, silence or taunt left the bow drawn
+ It ends the draw and gives back half of the mana
- Varus E: damage and slow 0.03 to 0.27 s after the arrows land
+ When they land
- Varus R: first tendrils leave up to 0.25 s after the root
+ With the root
- Elise W (human): the spiderling went through walls
+ It walks around them, and speeds up from about 450 to 630
- Rengar Q: played an ordinary attack animation
+ Plays its own animation, also from a leap
- Rengar: one run animation
+ A fast run from 390 move speed, a stalking run during R
- Riven R, second cast: waves fly at 1100
+ 2200
- Vilemaw: once hit, attacked every visible champion within 1200 until its death
+ Gives up a target that left, and leaves passers-by alone
```
---
**Attacks, spells and animations**
```diff
- Twisted Fate, Lulu, Riven: one of their attack animations was never played
+ Drawn with the odds of the 1.0.0.150 client
- Critical strike missiles: Graves 3000, Lulu 1450, Zyra 1700
+ 3400, 1600, 2000
- Jayce cannon: critical strikes wind up for 20% of the attack time
+ 11%
- Blinks cast while walking (Fiddlesticks R, Ezreal E, Kassadin R): the model could slide through walls
+ It jumps to the landing point
- Ashe, Diana, Nautilus, Katarina, Lulu, Jayce, Kha'Zix, Syndra, Varus: same run at every speed
+ Their faster run when they move fast. Also Galio, Lee Sin, Gangplank, Brand and Dr. Mundo with one skin each
- Evelynn in stealth, Elise spider W and E, Fiora E: plain animations
+ Their own
- Hecarim: no own animation for Q and W standing still, nor for the run of E and R
+ They play
- Leona W: her attacks took another animation
+ They keep their own
- Missiles of Draven E and R, Ezreal E, Cho'Gath E, Syndra E and R: drawn from the wrong point
+ From the point Riot's servers give
- Kog'Maw kept the run of his passive after he came back, for enemies who had lost sight of him
+ It ends with the passive. The same goes for every champion's replaced animation
- Wukong W: the decoy walked to the nearest enemy and hit it after its burst
+ It stays still until it disappears
```
---
**Server**
```diff
- Lane minions jumped when the server was late: 1637 jumps of 100 units or more in our test on Summoner's Rift
+ 465 in the same test, and 27 instead of 1034 for jumps of 200 or more
- Lane minions that attack out of a walk: the server walked them on, then the game moved them 100 to 170 at once
+ They stop where they attack
- Lane minions could wait 3 to 5 s behind an ally standing on their path, or stop at the foot of a base turret on Twisted Treeline
+ They go round and walk on
- Dominion: a minion stunned, rooted, feared or pushed could leave its lane for the enemy base
+ It keeps its lane
+ About a quarter less work for each server step with ten champions, on our test machine
+ What the bots learn is saved in the background, no longer inside a game step
```
Champions can still jump after a server pause. We do not know yet why the server slowed down in the game of 22 December. The gain has not been measured on the live server.
---
**Bots: teams with roles on Summoner's Rift (Autumn and Winter too)**
```diff
- Champions drawn at random: about 1 team in 4 had three mages or more, 1 in 6 had no jungler
+ Top, jungle, mid, marksman and support are filled
+ A team of five drawn bots has one or two mages and at least one tank or fighter
+ Smite goes to the bot sent to the jungle, unless a player has it
+ Lanes follow the same roles
```
Champions chosen by a player, for themselves or for a bot, are never changed. If you take a role, the bot leaves it.

**Bots: the open base (Summoner's Rift and Twisted Treeline)**
```diff
- They stood at the door of the enemy base: 25 to 27% of their time waiting there in our tests
+ They go in together for the nexus turrets and the nexus, with a wave or without one when the turret falls fast enough: 13 to 14%
- Two teams of bots on Summoner's Rift: 41.3 minutes on average
+ 36.6 minutes (16 games each)
```
**Bots: jungle**
Average over 8 test games of 15 minutes, before and now:
```
Champion   Monsters     Level       Trips home
Elise      31.4  67.1   4.8  8.0    8.5  3.6
Wukong     61.6  70.8   7.2  8.1    6.2  5.4
Nautilus   25.5  56.8   4.5  7.4    9.8  5.0
Diana      30.8  69.6   5.1  7.9    9.2  4.1
```
```diff
+ Elise opens a camp in human form, finishes it as a spider, and keeps Cocoon for champions
+ Wukong starts at blue with Smite and keeps Decoy for champions
+ Nautilus learns W, E, Q, raises E first, and keeps Dredge Line for champions
+ Diana learns her shield first, raises Q first, and keeps Moonfall for champions
```
---
**Bots: brushes, on every map**
```diff
- A bot dropped the chase as soon as you stepped into a brush. On Twisted Treeline, Dominion and ARAM it did not know the brushes at all
+ It aims where you should be from your last seen position and heading. It does not read your real position
+ It walks in after you only if the team thinks the fight is worth it
+ It puts a Sight Ward in the brush first if it has one
+ It does not wait in front of the brush
```
**Bots: spells and chat**
```diff
- Dashes, leaps and Flash were aimed without looking at walls: 22 of 110 Spinning Slashes ended in one
+ They land on open ground: 0 of 111
- Tryndamere fled as soon as he pressed Undying Rage
+ He fights while he cannot die and keeps Spinning Slash for the way out
- Heimerdinger used UPGRADE!!! with an enemy within 900 of his turrets
+ Only on an enemy his turrets can shoot, in a fight, and he presses it once
- Fiddlesticks drained any target in reach
+ One that will stay in reach or die, when he is not outnumbered or under a turret
- Fiddlesticks used Crowstorm like any other ultimate
+ On two enemies or for a kill, on open ground
- Bots chased Singed through his poison
+ Only if they can catch and kill him before it costs them a fifth of their health
- "gg" in the middle of a game
+ Only as an answer to a "gg"
```
**Known limits**
- Against the previous bots, the changes to spells and brushes did not make the bots win clearly more or less.
- Twisted Treeline: most test games between bots still have no winner after 35 minutes.
- Bots still place fewer wards on Summoner's Rift than in 0.1.27.
