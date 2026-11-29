# Spell Brigade: Elements

A BepInEx 6 IL2CPP mod for The Spell Brigade that adds new spell elements. Phase 1 (this version) adds **Earth**
(Aftershock + Stoneskin). Wind, the pairs with the game's elements, unlock challenges, co-op and custom art follow
in later phases. Design: the project's "Earth and Wind elements: spec".

## Build

Needs the game with BepInEx 6 IL2CPP started once (so `BepInEx/interop` exists).

```
dotnet build src/SpellBrigadeElements -c Release                       # uses r2modman's Default profile if present
dotnet build src/SpellBrigadeElements -c Release -p:DeployToGame=true  # also copies the DLL into BepInEx/plugins
dotnet test tests/SpellBrigadeElements.Tests                           # pure logic, no game needed
```

See `GamePaths.props.user.example` for other install locations.

## How it hooks in

All patches go through `NativeCode.CanPatch` and are installed on the first frame; each one can fail on its own.

| Game method | What the mod does |
| --- | --- |
| `ElementEffectExecutor.Execute` | Earth hits make Aftershock cracks |
| `PlayerStats.GetInfusedElement` | None + Earth = Earth, Earth + Earth = Earth + Earth |
| `DamagePopupFactory`, `ElementIconsResource` | Earth borrows the stand-in element's popups and icon |
| `InfusionInventoryGenerator` | Offers Earth in the shop, hides vanilla elements on Earth spells |
| `SpellInfusionCard.Setup` | Earth's card text |

Earth's `ElementType` value is 101 (Earth + Earth 102), well past the game's last element (20).
