# Changelog

## 0.6.51

- An Air slam now gives the camera a short shake, like the game's own heavy hits. New setting [Feel] ScreenShake (0 = off).
- The borrowed sounds now vary slightly in pitch, so the same sound many times in a row does not sound stamped.

## 0.6.50

- Earth and Air now make sound, borrowed from the game's own effects: a crack bursting, an enemy being lifted, a slam, and the Stoneskin shield breaking. Many at once play as one sound, never a wall of noise.
- New [Sound] settings: on/off, volume, and which game sound each effect uses.

## 0.6.49

- Stoneskin bar: the brown sprite copy reads only the sprite's own rectangle, not the whole atlas (round 66c: one 299 ms frame when the bar was built).
- Step 730 tops the shield up when bursts found too few enemies (round 66c: shield 0 after the wait), and says so in the marks.

## 0.6.48

- Stoneskin bar (round 66 captures): the copy came out dark red (the fill art is orange-red, so a tint can't make brown) and carried the game's yellow Frenzy markers. The fill sprites now get a brown copy (brightness times Earth brown), the Frenzy markers are hidden, and the bar is copied under an inactive holder with every non-UI script stripped (copying the live bar threw a bare NullReferenceException once).
- Step 730 gives a spell Earth even when every spell already has an element (round 66 had only Orb, already infused), and waits before the test hit so the first capture shows the full shield.

## 0.6.47

- New public show-only API for other mods, `SpellBrigadeElements.ElementsVisuals`: `ShowEarth(GameObject enemy, float radius)`, `ShowEarthAt(Vector3 position, float radius)` (radius 0 = configured) and `ShowAir(GameObject enemy, float strength)`. They play the crack + burst or the lift + whirlwind only: no Hitbox.Hit, damage, freeze, landing thud or Stoneskin. For Hourglass to show its cog hits' Earth/Air on joining players (whose PCs never see that host-made hit).

## 0.6.46

- Performance: player lookups (local wizard, teammates, co-op hello) read GameplayPlayerManager.Instance.Identities instead of a FindObjectsOfType scene search twice a second (it ran whenever no wizard was cached, e.g. in menus, and on every co-op check). The Stoneskin bar's HUD lookup retries every 5 s instead of 1 s; the Air tornado art search retries at most 6 times, 30 s apart (was 20, 10 s apart). The Stoneskin log reads health from the local identity.

## 0.6.45

- Performance (performance thread, PR #3): a recoloured spell copy stops its per-frame property-block check after 10 quiet frames when it has no Animator and no Dice; the Stoneskin bar text is only rewritten when the whole number changes.

## 0.6.44

- Co-op, step 1 (not yet tested with two players). The game runs every player's spells on every PC and only the host's copy really damages enemies (no hit RPC: Hitbox.Hit ends in RemoveHealthOnOwner on the enemy's owner, other PCs only predict). Until now cracks, bursts, lifts, thuds and Lightning Rod only handled the local player's hits, so a joining player's Earth and Air did no real damage. Now every PC handles every player's Earth and Air hits with that player's stats (PlayerAccess.Of); the host's bursts and thuds are the real ones, and each player sees the others' cracks and lifts.
- Stoneskin stays the caster's own: only bursts from this PC's wizard fill his shield.
- Co-op guard (CoopGuard, one Netcode named message "SpellBrigadeElements.Hello"): a client says hello to the host, the host answers whether every player in the run has the mod. Earth and Air are only offered in the shop while everyone has it (same protocol "E1"); alone nothing changes. Logged once per change.

## 0.6.43

- Stoneskin is a shield now: each Earth burst that hits something adds 40 shield HP (cap 200, Earth + Earth 320). Damage comes out of the shield before your health (prefix on PlayerHealthContainer.RemoveHealthOnOwner, runs on the wizard's own PC, so co-op players each guard only themselves). It holds 5 s after the last top-up, then crumbles over 1.5 s. The old armor stacks and their [Stoneskin] config keys are gone; new keys under [Stoneskin shield] and Visuals.StoneskinBar.
- The shield shows as a brown copy of the health bar to the right of it, with the shield HP as its number.
- Self-test step 730: builds a shield with an Earth spell, captures the bar, sends a test hit through RemoveHealthOnOwner and checks the shield took it.

## 0.6.42

- Same code as 0.6.41. Player-facing store texts: new README (Earth, Air, doubles, combos, shop rules, looks, co-op status), manifest description and a player changelog (thunderstore/CHANGELOG.md, now the one packed into the zip).

## 0.6.41

- The 720 "Live look:" lines list every colour and texture property of the Fist and Dice mesh materials (both still read yellow/gold in round 61).

## 0.6.40

- Earth Dice darker still (mesh colours at 45% instead of 60%): the frame edge still read gold in round 60.
- The 720 "Live look:" lines also cover the Fist (its Earth punches still looked pale yellow in round 60).

## 0.6.39

- Earth/Air Dice: the yellow danger ring under a rolling die is its own prefab; the die now spawns a recoloured copy of it (and of its explosion/charge effects when those are outside prefabs).
- Step 720 always gives Energy Zone Air (Dice stays Earth).

## 0.6.38

- Fix: Summon and Fist with Earth or Air lost hits to an ArgumentOutOfRangeException in the game's random-element roll (19x in round 57). The roll now keeps the spell's own new element.
- Energy Zone in Earth/Air: its floor colour comes from a property block the animator writes every frame (yellow). Recoloured spells now map unmapped property-block colours after the animators run (also covers the Dice face glow).
- Step 720: with Dice forced to Earth, the other spells alternate on their own (Air first), so the Energy Zone gets Air.

## 0.6.37

- Earth/Air Dice: the face glow (Dice.emissionColor, gold, applied at runtime) is mapped into the element palette too; Earth darkened like the body.
- The 720 "Live look:" lines also show property-block colours and animators, which override material colours.

## 0.6.36

- Self-test step 720 logs what the live Dice and Energy Zone objects render with ("Live look:" lines): round 56 showed the Earth Dice still gold and the Air Energy Zone rim yellow although the audit passed.

## 0.6.35

- Self-test step 698 waits (real time) until the infusion shop panel is up plus 1.5 s before its card capture, and logs whether the panel was up (round 55 captured no shop).

## 0.6.34

- Self-test step 720 always gives Dice Earth, so the Earth Dice shade shows up in its captures.

## 0.6.33

- Earth Dice are a darker brown (they read gold before): the dice mesh colours are shaded down to 60% on top of the Earth palette.

## 0.6.32

- The Earth and Air shop cards get their own colours again (panel lines, highlight, frame): Air was still Lightning blue. The recolour was switched off in 0.6.29 over NullReferenceExceptions that turned out to come from the Turret projectile pool (fixed in 0.6.31).

## 0.6.31

- Fix: a Turret infused Dark and then Air no longer spams NullReferenceExceptions. Its pooled projectiles came back with a dead trail or particle reference and the game's projectile reset threw on every shot; the reset now drops dead references first (logs the first few). The Turret diagnostics from 0.6.30 are removed.

## 0.6.30

- Diagnostics: logs (first few, with the game's stack) any error thrown inside a hit or inside a Turret's update/shot, to find the NullReferenceExceptions seen when Turret carries Air.

## 0.6.29

- Shop cards for Earth and Air are back to their 0.6.27 look (borrowed Fire/Lightning colours): recolouring them in 0.6.28 went with a stream of NullReferenceExceptions in the self-test. The HUD slot rings stay recoloured.

## 0.6.28

- The outer ring of an Earth or Air spell slot (in the HUD and on shop cards) is now brown or sage, instead of the borrowed Fire gold or Lightning blue.
- Earth and Air infusion cards in the shop use their own colour for the panel lines, highlight and spell frame (Air cards were Lightning blue).
- Self-test 698 only opens its shop when no other shop is open or queued (round 39: a late shop's auto-pick broke step 700). Removed the slot-part diagnostic log.

## 0.6.27

- Fixed the "Value type for 'Gradient' is incorrect" errors from Earth/Air Splinter (the mod set a gradient its effect doesn't have).

## 0.6.26

- Self-test: 698 waits for the shop panel before its capture; 720 infuses Earth/Air the game's way so the HUD frames show them; 700 logs which element each spell's damage carries (for the intermittent Air + Dark 0-hit check).

## 0.6.25

- Air damage numbers are sage green instead of Lightning blue.
- Self-test step 698 sets the spell on the game's infusion shop before opening it, so the shop actually shows cards (rounds 29-35 showed none), and limits it to Earth, Air and two game cards.
- One-time log of a spell slot's parts, to find what draws the slot's outer rim.

## 0.6.24

- The rim of an Air spell's HUD slot is now sage too (it kept Lightning's blue rim in 0.6.23).

## 0.6.23

- An Air spell's slot frame in the HUD is now sage green instead of Lightning's blue (it borrowed Lightning's frame). Earth's frame was already brown.

## 0.6.22

- Self-test step 720 now sets Earth and Air on the equipped spells itself (alternating) for its look captures, then restores their elements. Armed self-tests don't force elements, and step 700 leaves the spells as Dark pairs.

## 0.6.21

- Earth and Air now recolour every colour setting of a spell's materials, not only the commonly named ones. 18 spells (Arrow, Beam, Bell, Bomb Launcher, Book, Clap, Dice, Energy Zone, Fence, Fist, Meteor, Mine, Plant, Proximity, Rifle, Sawblade, Summon, Turret) use custom shaders whose colours the old list missed, so parts of them kept their plain look.
- Fixed the "Value type for 'Gradient' is incorrect" errors when an Earth or Air Bell explosion was created.

## 0.6.20

- Air spells get their own look: a pale sage-green recoloured copy of the plain spell, the same way Earth gets its brown one. Until now Air spells used the plain, uninfused look.
- New self-test step 720 audits every spell's Earth and Air prefab (plus the Fist and Bomb Launcher sub-prefabs): recoloured copy or not, and any material, particle system or VFX graph left in its old colours. It also captures the spells that carry Earth or Air.

## 0.6.19

- Self-test step 698 no longer closes the shop itself: StoreManager.ExitStoreRpc doesn't exist in this game build, and the MissingMethodException failed the step before it checked anything (round 28). The Test Kit closes the leftover shop. Opening the shop is guarded too, so a missing method marks the step inconclusive instead of failing it.

## 0.6.18

- Earth and Air shop cards now use the game's own wording, like the other elements: "Infuse this Spell with Earth.", "Infuse this Earth Spell with more Earth to make Earth + Earth." and "Infuse this Fire Spell with Earth to make Magma." The longer explanations stay in the tooltips and the escape menu.
- New self-test step 698 opens an infusion shop and checks the Earth/Air card texts.

## 0.6.17

- Self-test step 700: spells are ranked long range (Falling Star, Meteor, Beam, Plant, Turret, ...), mid range (Smg, Shotgun, Fist, Dice, Splinter), short range, then Orb, so each combo gets a long-range spell. Round 24 gave Earth + Dark Smg and Slash: 1 hit in 47 s.
- Each phase now ends after 3 hits or 26 s of game time (27 s real), so both fit in the Test Kit's 60 s step limit.

## 0.6.16

- Self-test step 700 gives each Dark combo a ranged spell first (short-range spells next, Orb last), and Air + Dark picks first. In round 23 Boomerang and Slash got Air + Dark while ranged Beam and Plant (Earth + Dark) cleared the horde, so Air + Dark saw 0 hits in 50 s.

## 0.6.15

- Self-test step 700 now counts damage hits on EnemyHealthContainer.RecordDamageDealtToEnemy, the hook the Test Kit damage log uses. Enemies override TakeDamage, so the base HealthContainer patch saw only a handful of hits (54 calls in 25 s in round 18).

## 0.6.14

- Self-test step 700: if a combo shows no hits after its 25 s window, it waits one more 25 s window. Each phase now logs game and real seconds, the time scale, and every element id counted, with TakeDamage calls, to explain the rare 0-hit rounds (round 16: Dice and Orb hit as 114 per the damage log, yet 0 were counted).

## 0.6.13

- Self-test step 700: each hit window is now 25 s of game time, with a 90 s real-time cap. In round 14 a level-up shop paused the game for most of the Earth + Dark window, so the combo spells got no chance to hit.

## 0.6.12

- Self-test step 700: the check now counts damage hits of the combo spells (HealthContainer.TakeDamage), not only runs of the element effect. The game runs the effect only on a share of hits, so Air + Dark sometimes showed 0 effect runs in 25 s while Shotgun hit as 114 about 80 times (round 13). The damage patch is installed only when step 700 runs, never in normal play. The report shows both numbers.

## 0.6.11

- Fix: damage popup pools for Earth/Air combos. The pools are keyed by the stand-in element (Earth + Dark uses Dark's), but the game's "active elements" set still listed Earth + Dark. Every pool update therefore disposed the Dark pools, destroying popups still in use, and rebuilt them, which caused NullReferenceExceptions in DamagePopupFactory.CreateEnemyDamagePopup and the object pool. The active set is now mapped to stand-ins, pools for a new element are created only when its stand-in has none, and a new element never disposes its stand-in's pools.

## 0.6.10

- Self-test step 710: the spell panel it finds is an inactive root object. It is now switched on for the test and back off afterwards, so SetElement no longer runs on an inactive object. The escape menu is closed through its normal Close path (ForceClose only as a fallback). Both changes aim at the "Store_Panel is inactive" coroutine error after this step.

## 0.6.9

- Self-test step 700 now tests Earth + Dark first, on its own (up to 25 s), and Air + Dark after it. Once Air + Dark juggled the horde, the short-range Earth + Dark spells often had nothing in reach and got 0 hits.
- Self-test step 710 picks the escape menu's active spell panel instead of possibly the inactive shop one, which is the likely source of the "Coroutine couldn't be started … Store_Panel is inactive" error. It also logs which panel it used.

## 0.6.8

- Self-test step 700: one spell per combo was still flaky (Fence once got 0 Earth + Dark hits). With four free spells, each combo now goes on two spells, so one slow spell can't fail the step.

## 0.6.7

- Self-test step 700 was flaky. Orb (always the Air + Dark spell) hit only 0 to 2 times in 20 s. The step now gives the combos to the faster-hitting spells, leaves Orb last, and waits up to 30 s. The log watcher also ignores the self-test's own check lines, so the "first error" field no longer quotes a PASS line.

## 0.6.6

- Test Kit self-test steps (only in an armed self-test session; nothing changes in normal play). At order 700, two free spells get Air + Dark and Earth + Dark through the game's own infusion. The step checks that both are set, that their hits go through, and that the log shows no NotImplementedException and no Elements errors. At order 710, the escape menu is opened, its spell panel is asked for all 15 Earth/Air element names, and the step checks that none is untranslated. Screenshots are taken.

## 0.6.5

- Fix: hits from Air + Dark (Drop Zone) and Earth + Dark (Dark Quake) threw "NotImplementedException: No corruptionFactor available for 114" in the game's damage code (dozens of errors in the log, so those hits most likely did no damage). HealthContainer.GetCorruptionFactorForElement now gets the pair's game element (Dark), like the other element lookups. GetCorruptionElementBehaviourForElement gets the same treatment.

## 0.6.4

- Fix: "NO TRANSLATION FOR ELEMENT_114" (and every other Earth/Air number). Any game text looked up by an Earth/Air element number that has no translation (names, descriptions, any menu) now gets the mod's name for it: the combo's name (Drop Zone, Fault Charge, ...) or Earth / Air / Earth + Earth / Air + Air, and the combo's card text for descriptions. Each such key is logged once ("Text: no game translation for ...").

## 0.6.3

- Removed 0.6.2's random-infusion reroll: the Earth that showed up on its own came from the test kit's config, and random rolls may give Earth/Air.

## 0.6.2

- Fix: Earth + Lightning (and Air + Lightning) hits now chain. The game's lightning ricochets keep using the hit's info over the next frames; the mod had already switched its element back to the pair by then, so the chain found no targets. The partner's effect now runs on a copy that stays Lightning.
- Fix: the escape menu's spell details showed "NO TRANSLATION FOR ELEMENT_106" and "fire + lightning" for Earth + Lightning. It now shows the pair's name (e.g. Fault Charge) and "Earth + Lightning" (likewise for every Earth/Air element).
- Fix: the game's random infusions no longer hand out Earth or Air on their own (they reroll), so a spell doesn't turn Earth without you picking it.

## 0.6.1

- Air pairs get their twists (config section [Air pairs]):
  - Thermal (Air + Fire): burning enemies fly twice as high and stay up a bit longer; their landing carries Fire, so it spreads burn.
  - Lightning Rod (Air + Lightning): hitting an enemy that's already in the air calls the game's own lightning double strike on it (60% of the hit, once per lift).
  - Acid Rain (Air + Acid): landings carry Acid and leave an acid puddle for 3 s (the Sinkhole mud, reused).
  - Hailstone (Air + Ice): chilled enemies stay frozen mid-air 0.4 s longer, land 50% harder and chill what they land on.
  - Drop Zone (Air + Dark): corrupted enemies land twice as hard, and landings never hit corrupted enemies (they fight for you).
- Card texts for the Air pairs.

## 0.6.0

- Combos: Earth and Air now combine with the game's five elements and with each other (config General.Combos, on).
  An Earth spell is offered Fire, Lightning, Acid, Ice, Dark and Air; a spell with a game element is offered Earth and Air.
  A pair runs Earth's (or Air's) effect and the game element's own effect, and shows the game element's spell, icons and numbers.
- Earth pairs: Magma (Earth + Fire, bursts cash in a burning enemy's remaining burn), Fault Charge (Earth + Lightning,
  hits also crack under up to 2 nearby enemies), Sinkhole (Earth + Acid, bursts leave acid mud for 3 s), Shatter
  (Earth + Ice, bursts x1.5 on chilled and x2 on frozen enemies, breaking the freeze), Dark Quake (Earth + Dark, bursts
  corrupt and skip enemies already on your side). Earth + Air runs Aftershock and Updraft together.
- Air pairs run Updraft plus the game element for now; their own twists follow.
- Test hotkeys: Ctrl+E / Ctrl+Q on a spell with a game element makes the pair.

## 0.5.2

- Balance: an Air landing thud hits at most 6 enemies and an Air + Air slam at most 8, nearest first (config Air.ThudMaxTargets / Air.SlamMaxTargets, 0 = no limit). In the test-kit run a single thud hit 20 enemies.

## 0.5.1

- Balance: an enemy can be lifted by Air at most once per landing plus 2 s (was 0.6 s), so the same enemy isn't thrown up over and over. New config key Air.LiftCooldown (the old Air.RelandImmunity is no longer read).
- For other mods: `SpellBrigadeElements.ElementScale.Set(strength, noLanding)` / `Reset()` scale Elements' on-hit effects for hits dealt in between. For Air, strength scales the lift's height, airtime and thud, a scaled hop never juggles, and noLanding drops the thud.
- For other mods: `SpellBrigadeElements.DamageSource.Current` names the Elements effect dealing damage right now ("Earth burst", "Air thud", "Air slam"; null otherwise), so a damage log can label those hits.
- Log clean-up: no more Unity errors or warnings from Elements at startup. VFX Graph outputs are no longer given material copies (Unity ignored them: 10 "not allowed to set the material of a VFXRenderer" warnings and 2 "doesn't have a color property '_Color'" errors on Clap), and the self-test and Earth crack textures no longer read or write `_MainTex` on Shader Graph materials that only have `_BaseMap` ("doesn't have a texture property '_MainTex'" error on EarthRock). Looks are unchanged: VFX colours were already restyled through the VisualEffect.

## 0.5.0

- Balance pass (2026-11-30). Earth was worth about 3x Lightning in a normal pack, because every burst hit the whole pack and rolled crit a second time.
  - Earth bursts deal 0.3x the hit (was 0.6) and hit at most 4 enemies, nearest first (new config Earth.BurstMaxTargets, 0 = no limit). Earth + Earth's second burst deals 0.6 of the first (was 0.75).
  - Earth bursts and Air landing hits (thud and slam) no longer roll crit again: the hit that made them already did.
  - Existing config files move to the new numbers once, only where the old default was still set (Debug.BalanceVersion records it).
  - At 5 enemies: Earth goes from about 3.2x to 1.2x the hit, Earth + Earth from 5.5x to 1.9x (Lightning 1.0x, Lightning + Lightning 2.45x).

## 0.4.9

- Balance: an enemy takes at most one Air landing hit (thud or Air + Air slam) per 0.5 s, however many landings overlap it (config Air.LandingHitCooldown, 0 = off). Before, many enemies landing in a crowd each thudded the whole crowd, so the damage grew with the crowd squared.

## 0.4.8

- Balance: an enemy takes at most one Earth burst per 0.45 s, however many cracks overlap it (config Earth.BurstHitCooldown, 0 = off). Before, one volley into a crowd cracked many enemies and every burst hit the whole crowd, so the bonus grew with the crowd squared. Earth + Earth's second burst (0.5 s later) still lands.

## 0.4.7

- Fix: the Earth spell look made Unity log "Value of name 'Gradient' was not found" (and CoreGradient, InnerGradient, ...) for every spell copy. It asked each VFX graph for every gradient name used anywhere in the game; now it only asks a graph for the gradients that graph has (table read from the game's assets).
- Fix: the startup self-test logged a NullReferenceException. Its test copy of the clap spell ran the spell's own scripts outside the game's spell system; the test copy now has those scripts removed, as it only checks colours.

## 0.4.6

- Fix: Earth snowballed. A burst could lead to new cracks: its own hit (or anything the game set off from it) could come back as an Earth hit, and an enemy could stack a fresh crack every 0.5 s while its first one was still waiting. One Earth hit then kept setting off bursts across the screen. Now:
  - nothing that happens during a burst can make a crack;
  - an enemy a burst hits gets no new crack for 1.5 s (config Earth.BurstShield);
  - an enemy with a crack still waiting gets no second one.

## 0.4.5

- Fix: on a spell that already has Earth or Air, the infusion shop came up empty. The card to copy was looked up after the vanilla cards had been removed, so Earth + Earth / Air + Air was never offered either. Picking from that shop then threw in the game's shop analytics (ArgumentOutOfRangeException in CreateSpellInfusionStoreEvent) and the pick failed.
- Safety net: if the game's shop analytics throws, the error is logged and skipped so the chosen card always goes through (patch 'store-analytics').
- Fix: Earth spell look failed on spells with trails (Fist_Default: MissingMethodException reading a Gradient). Trails and lines now get their start and end colours recoloured instead.

## 0.4.4

- Air's whirlwind is now a small copy of the game's own map tornado (the uninfused "Tornado_Default" visual from the fire level's tornado), sized to reach the lifted enemy; it grows in on the lift and shrinks after the landing. Only the visual is copied, never the networked tornado. If the game's tornado isn't loaded, the drawn whirlwind from 0.4.3 is used (config Visuals.AirGameTornado, Visuals.AirTornadoScale).

## 0.4.3

- Air: a small whirlwind spins under every lifted enemy, from the ground up to the enemy (sage at the bottom, cream at the top), wider for Air + Air. It fades in on the lift and out after the landing. Placeholder art drawn in code (config Visuals.AirWhirlwind).

## 0.4.2

- Earth-infused spells get their own look. The game picks a prefab per element; Earth now gets a recoloured copy of the plain spell: materials, particle colours, trails, lights and the VFX graphs' colour gradients are moved to a dusty brown, with the golden glow cut way down. Made once per spell, so no cost per cast. Networked prefabs are left alone (a copy would break multiplayer). Config Visuals.SpellLook turns it off.
- Built to be shared: Air can get its own spell look by adding a palette (ElementLook.PaletteFor).
- Shader property ids are now looked up through the native call directly (the game's interop can't pass strings), also for the Earth rock tint.
- Self-test also builds an Earth spell copy, spawns it out of sight and checks its colours came out brown.

## 0.4.1

- Test hotkeys: Ctrl+Q (Air) now works when every spell already has an element. A spell with Earth is switched to Air, and Ctrl+E switches an Air spell back to Earth. Before, a one-spell run with Earth on it couldn't get Air at all ("no spell can take Air").

## 0.4.0

- New element: Air (Wind in code, ElementType 103/104), phase 2 of the spec. Placeholder look: borrows Lightning's icons and damage numbers (config Placeholder.AirStandInElement), sage green UI colour.
- Updraft (Air): hits throw enemies into the air for 0.8 s. Airborne enemies hold a freeze stack (no moving, attacking or animating), their model rises along an arc, they take 20% more damage from players, and their landing thuds enemies underneath (35% of the lifting hit, radius 1.8). Freeze-immune enemies (bosses) are never lifted and take the +20% for 0.8 s instead. A landed enemy can't be lifted again for 0.6 s.
- Juggle (Air + Air): hitting an enemy that's already up throws it higher and keeps it up longer; the 3rd hit (counting the lift) slams it straight down for 150% of that hit in radius 3.2.
- Air is offered in the shop on spells with no element or with Air; on an Air spell only Air is offered (no pairs yet). Ctrl+Q infuses a spell with Air for testing.
- All numbers are in the config's [Air] section. Elites aren't told apart yet, so they lift full height.

## 0.3.6

- 2-4 boulders heave up inside the cracked area at each burst, then sink (config Visuals.Boulders).
- The crack now matches the real hit area: its edge sits at 0.9-0.98 of the burst radius (it reached up to 1.2x before).
- Default burst radius 2.5 -> 2.0 (the area was too big).
- Burst rock chunks only use the plain rock meshes (some others mapped onto orange parts of the texture).

## 0.3.5

- Actual root cause of the Earth effects never loading: in the game's generated interop, every AssetBundle call that takes a string (LoadFromFile, LoadFromMemory, LoadAsset) builds Unity 6's ManagedSpanWrapper through Il2CppSystem.ReadOnlySpan.GetPinnableReference, which doesn't exist, so they all throw MissingMethodException. The mod now builds the wrapper itself from a pinned string and calls Unity's native LoadFromFile/LoadAsset entry points directly (Game/BundleCalls.cs). A scan of the mod against the interop finds no other broken calls in use.

## 0.3.4

- Built against the test profile's current interop (the Default profile's copy predates the game update). This alone did NOT fix the effects: the self-test still failed.
- Debug.SelfTest (on): 10 s after start the mod loads the effects, spawns a crack and burst out of sight and logs PASSED or FAILED with what loaded.

## 0.3.3

- Fixed the Unity Earth effects never loading (since 0.3.0): AssetBundle.LoadFromMemory's temporary IL2CPP array was garbage collected before Unity read it. The bundle is now written to BepInEx/cache/SpellBrigadeElements and loaded from that file, so the forming crack and tip rocks from 0.3.2 actually show.
- Earth HUD icon and frames are brown instead of dark orange: the Fire sprites are swapped for the game's own neutral twins and tinted, since a tint can't desaturate the Fire art. Element icon copies use a darker, less saturated brown too.

## 0.3.2

- Earth cracks now form: the game's own crack is drawn outward from the centre with an uneven, hot ochre front, instead of popping in. Six variants, each with its own front, turn and mirror (built at runtime from the game's texture).
- Rocks punch up at the crack ends as the front reaches them, lean outward, hold through the burst and sink back. They use the game's plain rock pillars and rock material, warmed to brown. The Hydra boss's red crystal spike is no longer used; the burst leaves its own spikes out while crack rocks are on (config Visuals.CrackSpikes).
- The crack no longer vanishes at the burst; it fades out on its own.
- tools/vfx/options: the Blender scripts that rendered the crack and spike preview GIFs.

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
