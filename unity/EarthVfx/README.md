# Earth VFX (Unity)

Unity 6000.0.74f1 project (the game's exact Unity version, URP) that generates the Earth crack and burst
particle effects in code and builds them into `earthvfx.bundle`.

```
"C:\Program Files\Unity\Hub\Editor\6000.0.74f1\Editor\Unity.exe" -batchmode -quit -projectPath unity\EarthVfx -executeMethod EarthVfxBuilder.BuildFromCommandLine -logFile build.log
```

Or open the project and use the menu **Spell Brigade > Build Earth VFX** (and **Preview Earth VFX in scene**).
The bundle is copied to `src/SpellBrigadeElements/Assets/earthvfx.bundle`; the next mod build embeds it.
All tuning lives in `Assets/Editor/EarthVfxBuilder.cs`.
