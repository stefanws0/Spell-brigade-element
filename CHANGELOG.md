# Changelog

## 0.3.1

- Fixed the Unity effects never showing (the bundle loaded but its prefabs were collected; the Blender fallback showed instead).
- Earth effects now wear the game's own art, looked up at runtime: its crack and crater decals, shockwave and smoke flipbooks, and the Hydra boss's rock spikes and rocks. Each crack gets a random turn, mirror and size; spikes and rocks pick random shapes.
- Earth spell icons and frames are tinted brown on the game's own Fire art (no more generated copies, which looked foggy in the HUD).
- Debug: brown sprite copies are dumped as PNGs to BepInEx/SpellBrigadeElements-debug.

## 0.3.0

- Earth crack and burst are now real Unity particle effects (built with the game's Unity 6000.0.74f1 from unity/EarthVfx): glowing cracks with rising embers and hopping pebbles, then a flash, sand shockwave, rock spikes punching up, tumbling rock chunks, dust clouds and embers.
- The Blender animations stay as a fallback (config Visuals.UnityEffects = false).

## 0.2.2

- Earth spell frames only recolour the Fire-specific art; shared overlays (orb, glow, level badge) keep their normal look, which made the HUD and upgrade-card icons look washed out.
- Ctrl+Shift+F (test hotkeys) lists the game's loaded particle effects, to pick stone effects Earth can reuse.

## 0.2.1

- Fixed Earth-infused spells (Clap and others) not spawning at all: the game picks each spell's prefab per element and had none for Earth. Earth spells now use the plain prefab and still deal Earth damage.
- Covered the other per-element lookups (lightning lines, hit effects, damage popups, sounds, tooltips) the same way.
- Brown Earth icons keep their light and dark detail now instead of turning washed-out beige.

## 0.2.0

- New animated Earth art rendered in Blender: the ground splits open and the cracks glow amber before the burst; the burst punches up rock spikes and throws shards with a sand shockwave.
- Live sand puffs and pebbles fly out of every burst (config Visuals.LiveDust).
- Earth spell icons, spell frames and element icons are now brown versions instead of borrowing Fire's look.
- Config Visuals.AnimatedArt switches back to the simple decals.

## 0.1.1

- Fixed the repeated "NotImplementedException" errors when Stoneskin stacks change or the stats panel opens with an Earth spell (spell icons and frames now use the stand-in look).
- Fixed upgrade cards showing an empty `<color=>` for Earth spells; Earth text now uses an ochre colour.

## 0.1.0 (test build)

- Earth element: Aftershock cracks and bursts, Stoneskin armor stacks, Earth + Earth bursts twice.
- Earth in the infusion shop (always unlocked for now), Ctrl+E test hotkey.
- Placeholder art: code-drawn crack and burst ring; damage numbers and the shop card borrow Fire's look.
