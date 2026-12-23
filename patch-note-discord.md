## Amber Classic .132 v2.5
Two corrections on top of v2.4. Not tried in a real game yet: report anything odd in the bug forum.

**Viktor**
```diff
Yellow staff glow (Augment: Power) and blue staff glow (Augment: Gravity)
- visible to his own team only
+ visible to both teams
```
The red glow (Augment: Death) was already visible to both teams. The augments keep the same values.

**Bots**
```diff
Jungle bot that went home and left all its camps alive
- could stand still next to a camp, up to 20:00 in the worst case
+ goes to its lane to gain experience, then takes its camps again
```
