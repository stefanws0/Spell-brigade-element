# Elements

Two new elements for The Spell Brigade's spell infusions: **Earth** and **Air**. Both show up in the infusion shop next to the game's own five elements. You can double them, mix them with each other, or combine them with Fire, Lightning, Acid, Ice and Dark.

## Earth: Aftershock and Stoneskin

- **Aftershock:** an Earth hit cracks the ground under the enemy. A second later the crack bursts and damages the enemies around it, for 30% of the hit.
- **Stoneskin:** every burst that hits something adds 40 HP to a stone shield (up to 200). The shield takes damage before your health and shows as a brown bar next to your health bar. It holds for 5 seconds after the last burst, then crumbles.
- **Earth + Earth:** each crack bursts twice, and the shield holds up to 320.

## Air: Updraft

- **Updraft:** an Air hit throws the enemy into the air. While it's up it can't move or attack, and it takes 20% more damage. When it lands, it thuds into the enemies below it.
- Bosses aren't thrown, but they take the extra damage for the same time.
- **Air + Air (Juggle):** hitting an enemy that's already in the air keeps it up longer. The third hit slams it down hard on everything around it.

## Combos

| Combo | What it does |
| --- | --- |
| **Magma** (Earth + Fire) | A burst on a burning enemy deals the rest of its burn at once and puts the fire out. |
| **Fault Charge** (Earth + Lightning) | Each hit also cracks the ground under up to 2 enemies nearby. |
| **Sinkhole** (Earth + Acid) | Each burst leaves acid mud for 3 seconds. Enemies standing in it keep getting acid. |
| **Shatter** (Earth + Ice) | Bursts deal 50% more to chilled enemies and double to frozen ones, which breaks the freeze. |
| **Dark Quake** (Earth + Dark) | Bursts corrupt too, and never hit enemies that already fight for you. |
| **Eruption** (Earth + Air) | Hits crack the ground and throw enemies into the air. |
| **Thermal** (Air + Fire) | Burning enemies fly twice as high, and their landing spreads burn to the enemies below. |
| **Lightning Rod** (Air + Lightning) | Hitting an enemy that's already in the air strikes it again with a double strike. |
| **Acid Rain** (Air + Acid) | Lifted enemies land in a splash of acid that leaves a puddle for 3 seconds. |
| **Hailstone** (Air + Ice) | Chilled enemies freeze mid-air, then crash down 50% harder and chill everything they land on. |
| **Drop Zone** (Air + Dark) | Corrupted enemies are dropped on their old allies for double landing damage. |

Every combo also keeps both halves: Magma still burns, Fault Charge still chains, and so on.

## In the shop

- Earth and Air are offered on spells with no element, on spells with the same element (to make the double), on spells with one of the game's elements (to make a combo), and on each other (Eruption).
- An Earth or Air spell is offered more of the same, the game's five elements and the other new element.
- Doubles and combos are full, like the game's own.

## Looks

- Every spell gets its own Earth look (brown and stone) and Air look (sage green), recoloured from the game's art: projectiles, areas, trails and effects.
- Earth hits open real cracks with rocks and dust. Air lifts spin up a small whirlwind under the enemy.
- Earth and Air have their own damage number colours, spell frames, HUD rings, icons and shop cards.

## Co-op

Everyone needs the mod, at the same version. If someone in the run doesn't have it, Earth and Air aren't offered that run. Every player's Earth and Air count, and you see each other's cracks and lifts. **Co-op hasn't been tested with two players yet**, so let me know if something's off.

## Settings

Everything is tunable in `BepInEx/config/com.stefanws0.spellbrigadeelements.cfg`: damage, radius, timings, the Stoneskin shield, each combo, and the visuals. Set `Earth` or `Air` to false to turn an element off. Edit the file with the game closed, because the game rewrites it on exit.
