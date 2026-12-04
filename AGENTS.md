# AGENTS.md

## Stack
- Unity **6000.6.0f1**, URP 2D, **Input System 1.20.0**
- 2D fighting game prototype; product `Fighting Rivals`, Android package `com.fightingrivals.game` (landscape locked, ref 1920x1080)
- Repo root is Unity project (`Flighting Rivals/` folder name is a typo; keep it)

## Layout
- **All game content**: `Assets/_Project/` (Art/Audio/Data/Prefabs/Scenes/Scripts/Settings/UI). Do **not** mix with imported packages/templates.
- Scenes (4 in Build Settings): `MainMenu`, `SelectScene`, `MapScene`, `FightScene` (all in `Assets/_Project/Scenes/`). `Assets/Scenes/SampleScene.unity` is template-only (not in build).
- Flow: `MainMenu` → `JUGAR` → `SelectScene` (character select) → `MapScene` (campus map, 6 nodes) → `FightScene` (best of 3 rounds) → result → map/menu.
- Core scripts: `Assets/_Project/Scripts/Core/GameManager.cs` (scene load/restart), UI in `Scripts/UI/`.

## Commands / Editor tools
- **Build scenes**: `Fighting Rivals > Construir escenas del prototipo` (`GameSceneBuilder`; overwrites MainMenu/FightScene — only if no manual changes; creates prefabs/data assets only if missing)
- **Validate**: `Fighting Rivals > Validar escenas del prototipo` (`GameSceneValidator`; checks Build Settings, data, prefabs, refs, buttons)
- **Regenerate fighter prefabs**: `Fighting Rivals > Regenerar prefabs de luchadores (sobrescribe)` (deletes art assigned to prefabs)
- Build Settings must include the 4 scenes (the builders and validator enforce this).
- **Map / select scenes**: `Fighting Rivals > Construir escena del mapa` (`MapSceneBuilder`), `Construir escena de selección` (`SelectSceneBuilder`).
- **Characters**: `Fighting Rivals > Sprites en combate...` (`CharacterAnimationBuilder`): "Generar los 6 personajes" builds animators + `Data/Characters/*.asset` + attacks in `Data/Combat/Especiales/` (only creates missing attack assets). It also rewrites the `.controller` files of every character with new internal IDs and no real change → `git checkout` those before committing. "Probar pelea" opens FightScene with the chosen player/CPU (test toggles: CPU quieto, cámara lenta, súper lleno, CPU agresiva).
- **Stage backgrounds**: `StageBackgroundInstaller` (menu "Fondos"); hit effect: `HitEffectSetup`.
- **Simulation GIFs**: `python Docs/Simulaciones/generar_simulaciones.py <Art/Characters> <out> [names]` (GIFs are git-ignored; share via Drive).

## Current state (2026-12-03, branch `feature/sprites-en-combate`; delivery Friday 2026-12-04)
- Full loop: menu → character select → campus map → fight vs CPU (best of 3, KO/time-out) → result with stars → map/retry/menu. Pause (Esc), options (volume).
- **6 playable characters with PixelLab sprites**: Leo, Alex (= "Ajex" in fichas), Elias, Oscar, Panchito, Pedro. Each has light (J), heavy (K), block (L), **special (E)** and **super (S)**; HUD shows super meter and special cooldown bar (only if the special has cooldown).
- **Final boss El Sinodal** (= "Doctor Hugo"), CPU-only, map node 6 (Entrada noche): 1500 HP with **double health bar** (phase 2 at 750: +20 % speed, attacks more often, red/green lightning aura, "¡FASE 2!"), "¡JEFE FINAL!" intro, Puñetazo 60, Gabinetazo 140 with armor, Lluvia de Exámenes (3 sheets in a fan, 3 s cooldown), Sello de Reprobado (ground wave, CPU-only `extraSpecialAttack`), super Examen Extraordinario 250+100. `CharacterData` has `isBoss`, `maxHealth`, `lightAttack`, `extraSpecialAttack`, `phaseTwo*`.
- Oscar's Tentáculo: pulls + automatic Zarpazo follow-up (`AttackData.followUpOnHit`), 3 s cooldown. Armor hits flash red (`FighterAttack.ArmorAbsorbed`).
- 6 animated stage backgrounds (`Art/Fondos`), campus map with per-character progress and stars (`CampaignProgress`, PlayerPrefs; REINICIAR resets only the current character).
- `GameManager` uses `SceneManager`, resets `Time.timeScale = 1f` on load.
- Input: `Assets/_Project/Settings/FightingRivalsControls.inputactions` (maps `Fighter`, `Game`); UI uses `InputSystemUIInputModule` defaults. Touch controls (Phase 7) should use On-Screen Controls bound to the gamepad paths already in the asset.
- Scripts (one responsibility each): `Characters/` FighterController, FighterAttack, FighterVisual, FighterState, StretchEffect; `Combat/` Health, AttackHitbox, CombatResolver (only place damage is applied), Projectile, HitEffect, EffectWave, GhostImage, ScreenDarken, CameraShake, FloatingText; `Controls/` PlayerInputHandler; `AI/` CPUController; `Core/` GameManager, RoundManager, MatchSetup, CampaignProgress; `UI/` CombatHUD, HealthBarUI (creates super/special/double bars at runtime), PauseMenuController, ResultPanelController, MainMenuController, MainMenuPoster, CharacterSelectController, CampusMapController, UIPortrait, OptionsController; `Audio/` AudioManager, FighterAudio; `Arena/` ArenaBounds, StageBackgroundAnimator; `Data/` ScriptableObjects.

### Done 2026-12-04 (tested in Play, committed)
- End screens vs boss (`UI/GraduationScreen.cs`, from `ResultPanelController`): win → "¡FELICIDADES! TE HAS GRADUADO DE LA UTEZ" + account name, pixel cap/diploma drawn in code, confetti, sparkles; lose → "LO SENTIMOS, <nombre>… ¡TE REGRESAS A SÉPTIMO!" with `Resources/Resultado/Septimo.png`.
- `AudioManager` plays the click on every UI button (mouse/touch/Enter) and is created at runtime in SelectScene/MapScene (`EnsureExists`). Click/card-hover mp3 are local-only in `Musica_Local/Resources/SFX/Interfaz/` (fallback `10_clic_menu`).

### Previously in progress (now tested and committed)
- **Animated main menu poster** (`UI/MainMenuPoster.cs`, added at runtime by `MainMenuController`, does NOT edit `MainMenu.unity`): layers in `Assets/_Project/Resources/Menu/` (background without lightning, separate red/green lightning, boss eyes, group of the 6, per-character effect layers, title). Animates lightning, eyes, Pedro's flame, Alex's fire fist, Leo's notes, Elias's electricity, title pulse + shine, rain with floor ripples, embers, flying papers; buttons restyled (dark red, gold outline, orange on hover). Source art in `Docs/Poster/` (Gemini layers; not committed). **Needs a Play test in MainMenu before committing.**

- **Player accounts** (`Core/PlayerAccounts.cs`, `UI/AccountPanel.cs`, built at runtime by `MainMenuController.Play`, no scene edits): JUGAR → "ELIGE TU CUENTA" (create account by name on top, up to 6 saved accounts listed with total stars and level) → character select → map. `CampaignProgress` keys are now per account + character (`Mapa_<cuenta>_<personaje>_<nodo>`; without account the old key is used, e.g. "Probar pelea"). Old progress isn't migrated. **Needs a Play test.**

- **Audio** (no scene/prefab edits): music loaded by `AudioManager` from `Audio/Musica_Local/Resources/MusicaLocal/` (git-ignored, copyrighted, class demo only; Pelea1-5 per map node, Jefe, Derrota then Continuar, FinDelJuego vs boss). SFX synthesized with Python (no copyright) in `Audio/SFX/Resources/SFX/`, loaded by `SfxLibrary`: an attack plays the clip named like its asset (`Leo_Super`), hit uses `<asset>_Impacto` or common light/heavy by damage (>=90); Inspector clips take priority. **Needs a Play test.**

### Pending (priority order)
1. ~~Menu poster~~ done (`Docs/Poster/` and `Docs/Seleccion/` stay out of git, share via Drive).
2. Character select screen background (user designs it).
3. Add "E: especial · S: súper" to the fight controls hint (touches FightScene → warn the team).
4. If time: round counter in HUD, music (copyrighted songs only locally, see CLAUDE.md), Android touch controls (Phase 7).
5. PR `feature/sprites-en-combate` → `main` (user decides; explain step by step).

## Conventions
- Namespaces: `FightingRivals.Core`, `FightingRivals.UI`, `FightingRivals.EditorTools` etc.
- Prefer editing existing components; don't duplicate systems. Share fighter logic between player/CPU, only change input source.
- UI must not compute/apply damage directly — go through combat systems.
- Hitboxes: activate only during active window, prevent multi-hit per attack on same target.
- Block is dedicated button (front block only, no chip damage). Keyboard/touch must feed the same logical actions.
- Multiplatform: design for Windows now, Android later (landscape). Don't hardcode keyboard-only in fighter logic.

## Git y colaboración (trabajo en equipo — obligatorio)
- **Nunca** commit ni push directo a `main`/`master`. Revisar `git branch` antes de tocar nada; si estás en `main`/`master`, crear rama: `feature/nombre-corto` (mecánicas/contenido), `fix/nombre-corto` (bugs), `art/nombre-corto` (sprites, animaciones, UI, audio).
- Commits con **Conventional Commits en español e imperativo**: `feat:`, `fix:`, `art:`, `refactor:`, `chore:`. Pequeños y atómicos; no mezclar código con escenas en el mismo commit si no hace falta.
- **Preguntar siempre** al usuario antes de `git commit` o `git push`, mostrando qué se va a incluir.
- Escenas (`.unity`) y prefabs (`.prefab`) compartidos generan conflictos: **avisar antes de modificarlos** para coordinar con el equipo (esto incluye ejecutar `GameSceneBuilder`, que reescribe ambas escenas).
- Nunca borrar ni ignorar archivos `.meta`; al crear o mover un asset, incluir su `.meta` en el mismo commit.
- Verificar que `.gitignore` de Unity existe y funciona antes de `git add` (no deben entrar `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.slnx`).

## Gotchas
- Folder name typo is intentional historically — don't rename repo folder.
- Don't add online/store/RPG/features from later phases. Priority: 1v1 vs CPU, win/lose/restart.
- Use ScriptableObjects in `Assets/_Project/Data/` for configurable values (health/damage/time). Avoid scattered magic numbers.
- External assets need license recorded in `Docs/ASSET_SOURCES.md` (no ripped commercial assets).
- Read before editing: check existing implementations first (`GameSceneBuilder` is the reference for UI/scene patterns).

## Docs
- Full plan/phases/architecture: `Docs/PROJECT_MASTER.md` (source of truth for scope)
- Assets: `Docs/ASSET_SOURCES.md`
- Tests: `Docs/TEST_PLAN.md`
- README: quick start (open with Unity 6000.6.0f1)
