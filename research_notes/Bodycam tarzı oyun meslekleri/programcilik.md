# Gameplay Programming for a Realistic Tactical / Bodycam-Style FPS in Unity 6 HDRP (macOS / Apple Silicon)

> Research notes, compiled 2026-12-02. Every item under "Cited Findings" has an inline source with its date where one is known. "Inferences" are the researcher's own engineering judgement, built from the cited findings plus standard practice. They are **not** sourced facts, and any numbers in them are starting values to tune. Budget limits: about 20 tool calls. Several primary sources could not be fetched (the Valve networking wiki returned 403, the KinematicCharacterController GitHub page returned 404). Those topics are listed under Gaps.

---

## 1. How do professional FPS games structure the player controller and camera, and how do you render first-person arms and weapons in Unity HDRP without clipping?

### Takeaway
Unity 6 HDRP (17.x) has no built-in camera stacking and no per-custom-pass FOV override. In 2025 Unity staff confirmed the realistic options:
1. A Custom Pass that re-renders a "FirstPerson" layer from a cloned camera with its own FOV, via `CustomPassUtils.RenderFromCamera`. It needs workarounds for shadows and SSS.
2. A single camera with a vertex-stage Shader Graph that re-projects the viewmodel with its own FOV.
3. Shrinking the viewmodel, as in the old Unity FPS Sample (scale 0.3).

All three have shadow and self-shadow trade-offs. A real second HDRP camera works but is expensive.

### Cited Findings
- **Staff (Feb 5, 2025): HDRP's default custom passes cannot override camera FOV.** The "override camera" option in videos came from an older URP version. Staff pointed users to the community repo alelievr/HDRP-Custom-Passes. — [Unity Discussions, "Override camera FOV for arms/gun in first person mode HDRP" (Feb 4–18, 2025, HDRP 17.0.3 / Unity 6)](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- **A custom pass with a cloned camera works, with caveats.** A user's `FirstPersonPass` copied the main camera, set a custom FOV and a FirstPerson culling mask, and called `CustomPassUtils.RenderFromCamera`. Subsurface-scattering materials rendered black, and objects on that layer cast no shadows. Staff said custom passes render at a single point in the pipeline, so this is a system limitation. — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- **Staff patch (Feb 12, 2025).** Staff supplied an HDRP patch adding an injection point and SSS-buffer access. They said shadow support for custom-pass objects would take longer, because the shadow call has no layer filtering. — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- **The workaround the poster adopted.** They moved arm and gun renderers to a FirstPerson layer (excluded from the main camera's culling mask), added **Shadows-Only duplicate renderers on the Default layer**, and used a non-SSS arm material. The poster described this as cheaper than two cameras. — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- **The Shader Graph vertex-projection alternative.** Staff suggested custom vertex code that counteracts the camera projection and applies a custom FOV. It does **not** prevent wall clipping by itself. A user's version kept FOV, worked with FSR and underwater, and cast shadows on terrain, but self-shadowing was wrong. Another user shared a `Lit_FOV.shadergraph` that integrates with HDRP/Lit. — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- **Shadow quality on the viewmodel.** Arm and gun shadows flickered or stair-stepped even with the first cascade at 2 units. Staff said HDRP has no per-object shadow system and suggested contact shadows plus PCSS filter tuning on the directional light. — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- **Shader stripping in builds.** Normal maps on custom-pass-drawn HDRP/Lit surfaces were missing in builds but not in the Editor. Staff advised enabling "Strict shader variant matching" and setting Lit Shader Mode to "Both". The poster's fix was a transparent material referencing the Lit graph, which forced the needed variants to be included. — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- **The Unity FPS Sample approach.** It used a per-renderer FOV setting rather than a dual camera, and **scaled first-person arms and weapon down to 0.3 on all axes** so they sit inside the player capsule and don't clip. Users said the FOV option was hard to find in newer HDRP versions. — [Unity Discussions, "HDRP camera help" (2019)](https://discussions.unity.com/t/hdrp-camera-help/765489)
- **Custom-pass "render on top".** This approach gives no clipping, a custom FOV and motion vectors, but breaks self-shadow projection. Decals can also show through a custom-pass weapon, and "Render With Normal Buffer" fixes draw order but stops transparents rendering at that injection point. — [Unity Discussions, AO + custom pass](https://discussions.unity.com/t/hdrp-render-object-in-front-of-everything-with-custom-passes-when-ambient-occlusion-is-on/847894); [Custom Pass and Decals](https://discussions.unity.com/t/custom-pass-and-decals/858108); [Custom Pass draw order](https://discussions.unity.com/t/hdrp-custom-pass-potential-draw-order-issue/840435)
- **Material support varies by injection point.** HDRP does not support all materials at every injection point in a DrawRenderers custom pass. — [Unity HDRP 17 manual, Create a Custom Pass GameObject](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/custom-pass-create-gameobject.html)

### Inferences
- **Recommended path for a bodycam game: Shader Graph vertex re-projection on one camera.** A bodycam view is meant to look like one wide lens (chest-mounted, roughly 90–110° horizontal plus fisheye/barrel distortion post-process). This genre often uses *the same FOV* for world and hands, so the main need is anti-clipping, not a different FOV. Re-projection keeps DLSS/FSR, motion vectors, TAA and SSR working. Add a "pull-back" (retract the weapon when a SphereCast from the camera hits a wall within the weapon length) to stop wall clipping, because re-projection alone does not.
- **Fall back to the 2025 thread's layer, custom pass and shadow-duplicate recipe** if hands need a *different* FOV from the world. Budget time for SSS (skin) issues and shader-variant stripping on Metal builds.
- **Avoid a second HDRP camera on Apple Silicon.** HDRP runs the full pipeline per camera (forum statements above call it "not very performant"). This matters on M-series GPUs.
- **Common controller/camera hierarchy** (standard industry practice, not taken from a single source):
  - `Player (CharacterController or kinematic capsule)`
  - `→ YawPivot`
  - `→ BodycamMount (chest, about 1.35–1.45 m)` / `HeadPivot (eye, about 1.6–1.7 m)`
  - `→ Lean/Crouch offset`
  - `→ ProceduralOffset (bob, recoil, shake)`
  - `→ Camera`
  - `→ ViewmodelRoot (sway/inertia springs) → Weapon`

  Keep simulation (capsule, aim ray) separate from presentation (camera wobble). Shots should come from a stable aim point (eye or weapon muzzle), not from the wobbling bodycam lens.
- **Free-aim / deadzone aiming (Arma, Insurgency style).** The mouse first moves the weapon inside an elliptical deadzone (for example ±3–6° yaw, ±2–4° pitch). Once the weapon hits the edge, the camera yaw/pitch follows. Fire along the weapon's muzzle forward vector, not the screen center. This fits bodycam games well because the lens sits on the chest, not at the eye.
- **Lean.** Rotate a pivot at pelvis or chest height by about 10–20° roll, plus about 0.3–0.5 m lateral offset, smoothed with a critically damped spring (see §2). Run a collision check (capsule cast to the leaned position) so players can't lean through walls.
- **Crouch.** Shrink the capsule height (for example 1.8 → 1.2 m) with a ceiling check before standing up. Smooth the camera height with a spring.
- **Head/body bob.** Drive it from footstep phase (distance travelled / stride length) rather than time, so bob syncs with footstep audio and stops cleanly. For a bodycam, simulate a chest mount: more vertical bounce and some roll, less pitch.

### Gaps
- No primary GDC source was fetched on Halo, Doom or Call of Duty viewmodel cameras or "two-FOV" rendering. That claim relies on general industry knowledge, so it isn't cited here.
- No sourced numeric values were found for bodycam FOV, lens height or head-bob amplitude. The numbers above are unsourced starting points.
- Unity's KinematicCharacterController (Philippe St-Amand) could not be verified. Its GitHub URL returned 404, so its current status and licence are unknown. Unity's own **Character Controller package for ECS** and the built-in `CharacterController` component were not researched.

---

## 2. How is "weapon weight / inertia" implemented (springs, critically damped springs, sway, procedural recoil)?

### Takeaway
The standard technique is a **critically damped spring parameterised by half-life**, which is frame-rate independent and stable. Use it for:
- positional and rotational viewmodel offsets (sway, inertia, ADS transition, lean, crouch)
- procedural recoil: add an impulse to the spring's velocity, and the spring returns the weapon to rest

Daniel Holden's "Spring-It-On" article (2021) is the canonical reference, with ready code.

### Cited Findings
- **Naive lerp is unstable.** `x = lerp(x, goal, factor)` is frame-rate dependent and becomes unstable when `damping*dt > 1`. The exact damper is `x = lerp(x, g, 1 - 2^(-dt/halflife))`. — [Daniel Holden, "Spring-It-On: The Game Developer's Spring-Roll-Call" (Mar 4, 2021)](https://theorangeduck.com/page/spring-roll-call)
- **Critically damped spring, half-life form.** Setup: `d = 4·ln2/halflife`, `y = d/2`, `c = g + d·q/s` (q = goal velocity), `j0 = x−c`, `j1 = v + j0·y`. Update: `x(dt) = e^(−y·dt)(j0 + j1·dt) + c` and `v(dt) = e^(−y·dt)(v − j1·y·dt)`. Critical damping is when stiffness `s = d²/4`. A fast approximation is `fast_negexp(x) = 1/(1 + x + 0.48x² + 0.235x³)`. — [Holden 2021](https://theorangeduck.com/page/spring-roll-call)
- **Frequency and damping ratio form.** Stiffness from frequency is `s = (2πf)²`, and the damping ratio is `r = d/(2√s)`. `r = 1` is critical, `r < 1` is under-damped (bouncy), `r > 1` is over-damped. Variants include the double spring (S-curve), timed spring, velocity spring and **quaternion spring** (angular velocity), plus `decay_spring_damper_exact` for inertialization. — [Holden 2021](https://theorangeduck.com/page/spring-roll-call)
- **Spring defaults from a Roblox module (not Unity).** One spring module uses damping 0.8 and speed 15. Mixing springs with random noise makes recoil less uniform. — [Roblox DevForum, spring recoil thread](https://devforum.roblox.com/t/how-would-i-be-able-to-write-a-gun-recoil-system-using-a-spring-module/3224138) (the formula is module-specific, so these values don't transfer directly)
- **Recoil recovery shaped with curves.** A Unity forum answer suggests starting simple and using an `AnimationCurve` to shape recoil. — [Unity Discussions, recoil recovery](https://discussions.unity.com/t/where-to-look-to-try-and-implement-fps-weapon-recoil-recovery/1702238)

### Inferences
**Recommended layered viewmodel stack** (each layer is a spring whose result is added to `ViewmodelRoot` local position and rotation):

1. **Look sway / inertia.**
   - Target is −mouseDelta × weightFactor, clamped to about ±4–6°.
   - Use an under-damped rotational spring (r ≈ 0.6–0.8, f ≈ 4–8 Hz) for a "heavy" rifle, and stiffer (f ≈ 10–14 Hz) for a pistol.
   - Scale by weapon mass from a ScriptableObject.
2. **Move sway / strafe tilt.** Local velocity → small position offset (about 1–3 cm) and roll (about 2–4°).
3. **Bob.** Footstep-phase-driven Lissajous curve: vertical at 2× step frequency, lateral at 1×. Amplitude about 1–2 cm hip-fire and about 0.2–0.5 cm when aiming down sights.
4. **Procedural recoil.**
   - Per shot, add an impulse to positional velocity (kick back about 2–6 cm on −Z) and rotational velocity (muzzle climb). A critically damped spring with half-life about 0.05–0.12 s gives the "snap" and return.
   - Apply *camera* recoil separately. Use a persistent pitch/yaw offset that the player must pull down (realism) or that recovers at a configurable rate (arcade).
5. **ADS.** Lerp a spring target from the hip pose to the sight-aligned pose (sight point on the camera axis) over about 0.2–0.35 s. Scale weapon move speed and sway by a 0.2–0.4 multiplier while aiming.
6. **Weapon collision retract.** Covered in §1.

**Recoil patterns vs procedural recoil.**
- *Fixed spray patterns* (CS/Valorant style) are learnable and skill-based. They don't feel realistic.
- *Procedural recoil* (spring impulse plus per-shot random yaw within a cone, with a vertical bias) suits Tarkov- and Ground Branch-style realism.
- A practical hybrid: a per-weapon `AnimationCurve` (or `Vector2[]`) for the mean climb, plus seeded random deviation. Seeding keeps multiplayer replay and server validation deterministic.

**Spread.**
- Keep *aim spread* (cone from movement, stance, sustained fire) separate from *recoil*. In realism shooters, spread at rest is near zero (about 0.1–0.3 MOA visually irrelevant). Inaccuracy comes from sway and recoil instead, so bullets go where the barrel points.
- Use a deterministic RNG seeded by tick and shot index so the server reproduces client spread.

**Engineering notes.** Run springs in `LateUpdate` with `Time.deltaTime`, and rotational springs in quaternion or small-angle Euler space. Keep presentation springs out of network state; they are client-only cosmetics.

### Gaps
- No talk or tutorial with concrete Unity spring values was fetched. Searches returned asset-store pages and unverifiable video titles. All numbers above are unsourced starting points to tune by playtest.
- No primary source was found on how Ready or Not, Bodycam (Reissad Studio), Unrecord or Zero Hour implement weapon inertia.

---

## 3. Ballistics: bullet drop, penetration, ricochet. How do Tarkov and Ground Branch do it?

### Takeaway
Realistic shooters simulate **projectiles with travel time, drop and velocity-dependent penetration and damage**. They resolve armour as a penetration value against armour class and durability, with randomness. Neither Battlestate (Tarkov) nor BlackFoot (Ground Branch) publish exact formulas. Indoors at bodycam ranges (under 50 m), hitscan with a material penetration pass is visually indistinguishable from full ballistics.

### Cited Findings
- **Ground Branch dev blog (John, Oct 15, 2012):**
  - Projectiles come from a **per-player pool**.
  - Flight and drop use Unreal's basic physics; PhysX was judged no better.
  - Projectiles are **server-side only by default and invisible**, with visible tracers optional.
  - **Penetration depends on caliber, distance travelled and material struck** (sheet metal, girders, flesh, vegetation).
  - Ricochet was planned but not implemented, and wind had no effect at the time.
  - Impact debris hints at attack direction and caliber.

  — [Ground Branch, "Projectile system" (2012)](https://groundbranch.com/2012/10/projectile-system) (old source, so the current implementation may differ)
- **Tarkov (player guides; BSG has published no formula):**
  - Each round has a penetration value checked against armour class.
  - Example: about 40 penetration "should ideally pass straight through class 4", while 35 takes several shots.
  - Since real-time ballistics were added, **penetration and damage decrease with distance travelled**.
  - Lower-durability armour loses protection faster.

  — [GGRecon, "Escape From Tarkov Penetration Explained"](https://ggrecon.com/guides/escape-from-tarkov-penetration)
- **Tarkov check order (player-reported).** The penetration check (penetration vs armour class and *current durability*) runs first, with randomness. A non-penetrating round damages armour durability, and a "blunt" portion goes through set by the armour damage ratio. The exact formula is not public. — [CyberPost](https://cyberpost.co/how-much-damage-do-bullets-do-to-armor-tarkov/) (low-quality source); [SegmentNext ammo chart](https://segmentnext.com/escape-from-tarkov-ammo-chart)
- **Community numbers.** Per-ammo damage and penetration by distance are tracked in community charts. — [ProGameGuides ballistics chart](https://progameguides.com/escape-from-tarkov/escape-from-tarkov-ballistics-chart-ammo-damage-penetration-by-distance/); [NoFoodAfterMidnight charts via EsportsTales](https://www.esportstales.com/escape-from-tarkov/eft-ammo-and-armor-charts-nofoodaftermidnight)
- **Material-based penetration and ricochet in Unity.** One reference uses per-material properties to drive penetration and ricochet. — [Christian Schott, "Ballistics" docs, Ballistic Material](https://christianschott.github.io/docs/ballistics/book/material.html) (Unity asset documentation, undated)

### Inferences
**Recommended Unity model (small team):**
1. **Projectile simulation on a fixed tick** (e.g. 60 Hz), as plain structs in a manager. No GameObject per bullet; use Burst/Jobs later if needed.
   - Each step: `v += g·dt − k·|v|·v·dt` (quadratic drag, with k fitted so muzzle velocity and ballistic coefficient give plausible drop).
   - Raycast from previous to new position, using `Physics.RaycastNonAlloc` or batched `RaycastCommand`.
2. **Penetration.**
   - On a hit, look up a `SurfaceMaterial` ScriptableObject (via `PhysicsMaterial` name, a tag or a component) with `penetrationResistance` (mm-RHA-equivalent per cm) and `ricochetAngle`.
   - Find the exit point by raycasting *backwards* from `hit.point + dir·maxThickness` to get thickness.
   - If `penetrationPower > thickness × resistance`, subtract, reduce velocity proportionally, add small angular deviation and continue. Otherwise stop and spawn a decal.
3. **Ricochet.** If the incidence angle is grazing (for example under 10–20° to the surface) and the material is hard, reflect with energy loss and random scatter.
4. **Damage.** Damage scales with kinetic energy at impact (∝ v²), times a hit-zone multiplier, then the armour check (Tarkov-like penetration vs class with a probability curve, and durability loss).
5. **Server is authoritative over projectiles.** Clients spawn cosmetic tracers immediately. For hitscan at short indoor ranges, use lag-compensated raycasts (§5).

### Gaps
- No primary BSG or BlackFoot technical talk was found. The Tarkov formulas are community-reverse-engineered.
- The Ground Branch source is from 2012, and no newer dev post on ricochet or penetration was found.
- Real ballistic coefficients and drag tables (G1/G7) were not researched.

---

## 4. Bot AI for realistic shooters (TDM bots): perception, cover selection, squad behaviour, difficulty, avoiding robotic behaviour, and Unity tools

### Takeaway
Shipped tactical shooters use **utility AI** (Ready or Not) or **planning (GOAP) over a tiny FSM** (F.E.A.R.). Perception is gated (sight cones, detection time) and there is explicit "commitment" to avoid oscillation. Players most often complain that bots are "too accurate / aimbot" and have "instant detection"; Tarkov's 2025–2026 patches specifically nerfed bot aim and *increased* detection time. Unity's toolset is the **AI Navigation package** (NavMeshSurface/Agent/Link) plus the **Unity Behavior package** (behaviour graphs, v1.0.x, latest 1.0.15 changelog on 2026-02-02), or a custom utility system.

### Cited Findings
- **Ready or Not utility AI (80.lv interview, May 26, 2023).**
  - Suspects and civilians use a "Utility-Based AI System" that scores each action per frame and picks the highest.
  - Actions are built from **considerations** (e.g. health) combined additively, subtractively, multiplicatively or divisively, with designer weights.
  - Scores pass through **response curves** (linear, easing, exponential, sinusoidal, custom).
  - **Gates** are binary preconditions such as cooldowns. They were added because AI surrendered or acted without a stimulus.
  - **Commitment time** prevents frame-to-frame oscillation, and "Commit Interrupts" let specific actions break it.
  - There are about **50 archetypes** defining personalities.
  - Concrete actions (breaching, picking up weapons) use **state machines** in an **Activity System** (BaseActivity, TeamBreachAndClearActivity, DoorBreachActivity).
  - **FallInActivity** makes SWAT follow in a snake chain, each member following the nearest AI ahead.
  - NavMesh-based "World Data" generates **stack-up points, clear points and threat levels**, and a **SWAT Manager** world subsystem issues orders.
  - "Military-trained suspects will take cover, suppress, and flank," while civilians flee or rush.
  - Suspects were slowed and made more readable, with "surprise" animations as a grace period.

  — [80.lv, "Ready or Not Devs on the Game's Mechanics, NPC AI…" (2023)](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **Ready or Not: ongoing AI work and perception changes.** VOID's Jan 2025 briefing lists continued refinement of SWAT, Suspect and Civilian AI. A "cone" visibility feature was reported as replacing a detection model that "made the AI feel unfair." — [VOID Interactive Dev Briefing Vol. 82](https://voidinteractive.net/?p=2429); [Destructoid](https://destructoid.com/?p=511560)
- **Ready or Not: player complaints about SWAT AI.** Teammates stand in the open, ignore commands and are inconsistent. — [Steam discussions](https://steamcommunity.com/app/1144200/discussions/0/3550553789963664098) (anecdotal)
- **F.E.A.R. (Jeff Orkin, GDC 2006).**
  - The character FSM has only **three states (Goto, Animate, UseSmartObject)**, and A* plans *action sequences* as well as paths, STRIPS-like.
  - The squad behaviour "Get-to-Cover" moves all members not in valid cover into cover **while one lays suppression fire**.
  - A secondary summary says the much-praised "flanking" was really cover-to-cover movement plus barks.

  — [Orkin, "Three States and a Plan: The AI of F.E.A.R." (GDC 2006 PDF)](https://pages.cs.wisc.edu/~dyer/cs540/handouts/gdc2006_orkin_jeff_fear.pdf); [GDC Vault listing](https://gdcvault.com/play/1013394/Three-States-and-a-Plan); [GameSpot designer diary](https://www.gamespot.com/articles/fear-designer-diary-2-a-study-of-smart-ai-part-ii/1100-6134022/)
- **Tarkov bots (news; no primary technical source).**
  - Patch 0.16.2.0 made bots **turn their head toward the presumed target** to get better vision and stopped regular bots taking cover in vegetation. — [Insider Gaming, AI upgrade patch](https://insider-gaming.com/escape-from-tarkov-ai-upgrade-patch/)
  - A 2026 patch **nerfed enemy aim** across scavs, raiders and bosses and **increased AI detection time** after "aimbot" complaints. — [PCGamesN](https://www.pcgamesn.com/escape-from-tarkov/patch-notes-enemy-aim); [Express Tribune (Mar 2026)](https://tribune.com.pk/story/2577596/escape-from-tarkov-patch-reduces-ai-accuracy-and-detection-speed-following-player-frustration)
  - An earlier PvE update with "homing AI" that tracked down player locations caused backlash. — [80.lv](https://80.lv/articles/escape-from-tarkov-s-latest-major-update-on-pve-outraged-players)
  - A totally new AI system is reported for early 2027. — [Insider Gaming exclusive](https://insider-gaming.com/exclusive-escape-from-tarkov-new-ai-system-coming-2027/)
  - Patch 0.12.7 was billed as "more human-like bots." — [Gamepressure](https://www.gamepressure.com/newsroom/more-human-like-bots-in-escape-from-tarkov-127/z42101)
- **Unity Behavior package.**
  - A graph-based tool for authoring and running behaviour trees, called "behavior graphs" because branches can merge back.
  - Node types: action, modifier, sequencing and join.
  - Runtime classes: `BehaviorGraph`, `BehaviorGraphAgent` (lifecycle plus blackboard on a GameObject) and `Blackboard`.
  - Changelog 1.0.15 (2026-02-02) made blackboards overridable from the agent inspector, and the Unity 6.0 package list shows up to 1.0.16.

  — [Unity Manual, com.unity.behavior (6000.x)](https://docs.unity3d.com/Manual/com.unity.behavior.html); [Behavior graph docs](https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/behavior-graph.html); [Changelog](https://docs.unity3d.com/Packages/com.unity.behavior@1.0/changelog/CHANGELOG.html) (versions taken from search snippets; check the Package Manager)

### Inferences
**Recommended architecture for TDM bots (small team, Unity 6):**
- **Decision layer: utility AI.** Use Ready or Not's structure: considerations → response curves (`AnimationCurve` in ScriptableObjects) → gates → commitment time → archetypes.
  - Example actions: Engage, TakeCover, Reposition/Flank, Reload-in-cover, Investigate-sound, Push/Clear-room, Retreat-to-team, ThrowGrenade.
- **Execution layer.** Use small FSMs or Unity Behavior graphs per action (move-to-cover → peek → fire burst → un-peek). Unity Behavior is a good fit for *execution* sequences. Utility scoring is easy to write in plain C#; avoid putting the whole brain in one giant BT.
- **Perception (per bot, ticked at 5–10 Hz, staggered across bots).**
  - Sight: vision cone (about 120° peripheral, about 60° focused), max range by light level, several raycasts to target bones (head/chest/pelvis). Visibility fraction raises an *awareness meter*, and detection takes time scaled by distance, stance, movement, light and peripheral angle.
  - Hearing: gunshots, footsteps (by surface and speed) and doors are emitted to a sound-event bus with a radius. Bots get an investigate position with error.
  - Memory: keep last-known position with a confidence that decays.
  - Tarkov's 2026 patch shows detection *time* is a key tuning knob.
- **Cover selection (EQS-like query in Unity).** Pre-bake cover points offline: sample NavMesh edges and raycast for low and high cover, storing normal and height. At runtime:
  1. Gather candidate points within radius R with `NavMesh.SamplePosition` or a spatial hash.
  2. Filter by "protected from threat" (raycast from the threat's eye to the point at chest height is blocked) and "can peek" (an offset point has line of sight).
  3. Score by path distance (`NavMesh.CalculatePath`), distance to threat (preferred band), flanking angle, teammate spacing and not-recently-used.
  4. Spread the queries over frames and use `RaycastCommand` batches.
- **Squad/team.** Use a lightweight team blackboard with known enemies, claimed cover points (prevents stacking) and roles (suppress/move, following F.E.A.R. Get-to-Cover). For CQB, Ready or Not-style pre-generated stack-up and clear points on doorways and rooms are generated from the NavMesh.
- **Avoiding "robotic" behaviour and tuning difficulty.**
  - Add reaction delay (about 150–400 ms by difficulty) before first shot.
  - Aim error starts large and converges over time on target. Higher if the target is moving or the bot is suppressed or moving.
  - Fire in bursts with pauses, add randomised commitment times, use barks/callouts, look at sounds before turning the body, and give "surprise" animations (Ready or Not).
  - Expose these as ScriptableObject difficulty profiles. Never let bots track players through walls ("homing AI" backlash).
- **Navigation.** Use AI Navigation 2.x: `NavMeshSurface` per agent type, `NavMeshLink` for vaults, `NavMeshObstacle` (carve) for doors. Drive the CharacterController/animator from `agent.desiredVelocity` with `updatePosition=false` for smoother root-motion-friendly movement.

### Gaps
- No primary technical talk on Tarkov AI architecture was found. Only patch-note journalism.
- No Zero Hour (M7 Productions) AI dev source was found.
- Killzone/Horizon cover-selection talks (Guerrilla's "Killzone AI" position-evaluation papers) were not fetched due to budget.
- AI Navigation package version numbers for Unity 6.3 were not verified.

---

## 5. Multiplayer architecture recommendations for a Unity FPS (2025–2026)

### Takeaway
For a competitive or tactical FPS you need server-authoritative movement with **client-side prediction plus reconciliation** and **server-side lag compensation (hitbox rollback)**.
- **NGO (Netcode for GameObjects)** has no full prediction or lag compensation, only "client anticipation."
- **Netcode for Entities** has both but requires ECS.
- **Photon Fusion 2** has built-in lag-compensated hitboxes (Host/Server modes) and tick-based prediction, but is a paid CCU service.
- **Fish-Net** is MonoBehaviour-based and has prediction and collider rollback. Raycast rollback is a Pro feature.

For a small GameObject/HDRP team, the practical picks are **Photon Fusion 2 (Host/Server mode)** or **Fish-Net (+Pro)**. NGO only fits co-op or low-stakes play.

### Cited Findings
- **NGO has no prediction or lag compensation (Unity staff).** "There is no prediction or lag compensation in Netcode for GameObjects, but Netcode for Entities already supports both." — [Unity Discussions, "Is NGO viable for a mid scale FPS?"](https://discussions.unity.com/t/is-netcode-for-gameobjects-viable-for-a-mid-scale-fps/899584) (thread date c. 2022–2023)
- **NGO 2.x offers client anticipation instead.**
  - NGO "doesn't support full client-side prediction and reconciliation, but it does support client anticipation."
  - `AnticipatedNetworkTransform` (a NetworkTransform subclass) and `AnticipatedNetworkVariable<T>` expose `AnticipateMove/Rotate/State`, `AuthoritativeState` and `Smooth`.
  - Anticipation is only relevant in client-server topology.

  — [NGO 2.2 docs, client anticipation](https://mp-docs.dl.it.unity3d.com/netcode/2.2.0/advanced-topics/client-anticipation); [AnticipatedNetworkTransform API (NGO 2.6)](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.6/api/Unity.Netcode.Components.AnticipatedNetworkTransform.html)
- **Cheating risk with client-driven anticipation.** A community thread reports that an anticipation-based movement setup let clients change their movement speed. — [Unity Discussions, NGO prediction and reconciliation](https://discussions.unity.com/t/netcode-for-gameobjects-prediction-and-reconciliation/1575393)
- **Unity's official guidance (2020, updated Mar 2023).**
  - Fast-paced competitive games → **Netcode for Entities** (prediction, interpolation, lag compensation).
  - Casual or co-op → **NGO**.
  - Fish-Net isn't covered and Fusion isn't evaluated. The article says its 2020 evaluation may be outdated.

  — [Unity Blog, "How to choose the right netcode for your game" (Brandi House, Sep 8, 2020; upd. Mar 2023)](https://unity.com/blog/games/how-to-choose-the-right-netcode-for-your-game)
- **Photon Fusion 2 lag compensation.**
  - Works only in **Server and Host modes**. In Shared Mode each client has authority and decides what it hits.
  - Enable it in NetworkProjectConfig.
  - Put a `HitboxRoot` on the top node and `Hitbox` components below it.
  - `HitboxManager` offers lag-compensated `Raycast`, `RaycastAll` and `OverlapSphere`.
  - `LagCompensatedHit` says whether the hit was a Fusion Hitbox or a PhysX collider.

  — [Photon Fusion 2 manual, Lag Compensation](https://doc.photonengine.com/fusion/current/manual/lag-compensation); [HitboxManager API (Fusion 2.1.1)](https://doc-api.photonengine.com/en/fusion/current/class_fusion_1_1_hitbox_manager.html)
- **Fusion pricing advice.** Fusion is suggested for "server-authoritative without managing infrastructure, but model your CCU costs carefully." — [dev.to comparison of FishNet, Mirror and Photon](https://dev.to/oceanviewgames/cross-platform-multiplayer-networking-in-unity-fishnet-mirror-and-photon-compared-3m36)
- **Fish-Net lag compensation.**
  - Raycast lag compensation (collider rollback) **requires Fish-Networking Pro**. Projectiles over time can use a non-Pro approach.
  - Add a `RollbackManager` on the NetworkManager and `ColliderRollback` on objects. Put hitboxes on their own child transform.
  - `Maximum Rollback Time` caps rollback; the docs note typical latencies are under 100 ms.
  - The smoother's interpolation should match the RollbackManager's interpolation / Additional Ticks.
  - `NetworkCollider` gives predicted trigger callbacks for primitive shapes only.

  — [Fish-Net docs: ColliderRollback](https://fish-networking.gitbook.io/docs/manual/guides/components/colliderrollback); [RollbackManager (Pro)](https://fish-networking.gitbook.io/docs/fishnet-building-blocks/components/managers/rollbackmanager-pro-feature); [Raycast lag compensation](https://fish-networking.gitbook.io/docs/guides/features/lag-compensation/raycast); [NetworkColliders](https://fish-networking.gitbook.io/docs/manual/guides/prediction/using-networkcolliders)
- **Fish-Net in community discussion.** It is described as built on the classic GameObject/MonoBehaviour pattern, and commonly recommended alongside NGO for teams without networking or ECS experience. — [Unity Discussions, physics-based FPS netcode decision](https://discussions.unity.com/t/netcode-architecture-decision-for-physics-based-movement-fps-gameobjects-vs-full-dots-entities-seeking-guidance/1716252); [NGO vs Mirror vs FishNet thread](https://discussions.unity.com/t/so-what-is-the-difference-between-netcode-for-gameobjects-mirror-and-fishnet-which-one-is-better-for-fast-co-op/1678432)
- **Lag compensation concept.** The server rewinds state to what the shooter saw at fire time, tests the hit against that snapshot, then returns to the present. — [search-result summary of Unity netcode resources](https://unity.com/blog/games/how-to-choose-the-right-netcode-for-your-game) (concept only)
- **Vendor bandwidth claims.** Reactor (a third party) claims 9.5× less transform bandwidth than Fusion 2 and NGO. This is a self-reported vendor benchmark. — [Unity Discussions, Reactor](https://discussions.unity.com/t/reactor-a-server-authoritative-unity-multiplayer-engine-9-5x-less-transform-bandwidth-than-photon-fusion-2-and-ngo/832040)

### Inferences
**Decision for a small team using Unity 6 HDRP GameObjects, macOS-first:**
1. **Bots-only / single-player first.** Build the game loop offline with bots. Structure the code for networking (input-command structs, a tick-based simulation step, deterministic seeded spread) from day one.
2. **Photon Fusion 2 in Host or Dedicated-Server mode** is the fastest path to correct FPS netcode (tick prediction plus built-in lag-compensated hitbox raycasts). Downsides: CCU pricing, vendor lock-in, and Shared Mode is unsuitable for competitive hit validation.
3. **Fish-Net (Pro)** is the best open-source GameObject alternative. You own the transport and hosting, and it has prediction plus collider rollback. Check current Pro licensing.
4. **NGO** only for co-op or casual play. You would implement your own rollback (history ring buffer of hitbox transforms per tick, rewind by `RTT/2 + interpolation delay`, capped at about 200 ms). It is cheat-prone if movement is client-authoritative.
5. **Netcode for Entities** is the "correct" Unity-first-party answer, but it means converting gameplay to ECS. That is too much for a small HDRP GameObject team.
6. **Mirror** is mature and free, but prediction and lag compensation are DIY or community add-ons (not researched in depth here).

**Standard parameters (industry convention, unsourced here):** tick 30–64 Hz; client interpolation delay about 2 snapshots (≈ 50–100 ms); max lag-compensation rewind about 200–250 ms; send input redundantly (last 3 commands per packet).

**Bodycam-specific caveat.** Remote players' bodycam footage is not simulated. Only the local player's camera exists, so camera wobble is never networked; only aim yaw/pitch, lean, stance and weapon state are.

### Gaps
- The Valve "Source Multiplayer Networking" wiki (canonical values: tick, interp 100 ms, lag-comp formula) returned **403** and could not be cited.
- The Overwatch GDC 2017 talk (Tim Ford, "Overwatch Gameplay Architecture and Netcode") was not fetched.
- Current Fish-Net Pro pricing and licensing, Photon Fusion 2 2026 pricing and Mirror prediction status were not verified.
- No 2025–2026 independent benchmark comparing Fusion, Fish-Net and NGO for an FPS was found.
- macOS dedicated-server builds and Apple Silicon-specific networking issues were not researched.

---

## 6. Code architecture: data-driven weapons (ScriptableObjects), state machines, event systems, testing and automation

### Takeaway
Use ScriptableObjects for **immutable config data** (weapon stats, ammo, materials, AI archetypes and difficulty, recoil curves) and for **event channels** that decouple systems. Keep **mutable runtime state in plain C# classes or networked components**, not in SO assets. Weapons and reloads are best modelled as explicit state machines. Utility/commitment patterns from Ready or Not apply to AI.

### Cited Findings
- **Ryan Hipple's ScriptableObject architecture (Unity "Three ways to architect your game with ScriptableObjects", last updated Jan 2020):**
  - Shared variables as SO assets, so a health bar can watch HP without knowing about the Player. Copy the initial value into a runtime value so play mode doesn't overwrite the asset.
  - `GameEvent` SO plus `GameEventListener` (UnityEvent) to broadcast events like player death to UI, camera, music and enemies without the Player script knowing them. These can be raised from test code or an Inspector button.
  - Pass references instead of using singletons, so test or tutorial versions can be swapped in.
  - Keep the game data-driven and editable at runtime, and expose debug state in the Inspector.

  — [Unity, "Three ways to architect your game with ScriptableObjects" (Jan 2020)](https://unity.com/how-to/architect-game-code-scriptable-objects)
- **Ready or Not's structure.** It separates *decision* (utility scoring with gates and commitment) from *execution* (state machines in an Activity System with BaseActivity subclasses), and uses data archetypes (about 50) shared across many AI. — [80.lv (2023)](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **Ready or Not weapon grouping.** Weapons are grouped into types with similar stats so tactics matter more than gun choice. This is a design choice that data-driven weapon definitions make easy. — [80.lv (2023)](https://80.lv/articles/ready-or-not-devs-on-the-game-s-mechanics-npc-ai-early-access-experience)
- **F.E.A.R.'s minimal FSM.** Complex behaviour lives in a planner while the executor FSM stays tiny (Goto, Animate, UseSmartObject). — [Orkin GDC 2006](https://pages.cs.wisc.edu/~dyer/cs540/handouts/gdc2006_orkin_jeff_fear.pdf)

### Inferences
- **`WeaponDefinition : ScriptableObject` fields:**
  - fire modes, RPM, muzzle velocity, ammo type (→ `AmmoDefinition`: damage, penetration, drag k, armour damage)
  - mag size, reload times (tactical vs empty, with stage timestamps for mag-out, mag-in and bolt)
  - recoil profile (→ `RecoilProfile` SO: kick impulses, climb curve, random cone, spring half-lives)
  - sway mass, ADS time and FOV, equip/holster times, `HitZoneMultipliers`, audio and VFX references, viewmodel prefab and sight-alignment transform
- **Weapon state machine.** States: Holstered → Equipping → Idle ⇄ Firing ⇄ (Cycling) → Reloading{MagOut, MagIn, Chamber} → Holstering, plus Inspect and Jammed.
  - Make reload *interruptible* with partial-progress semantics: interrupting after MagIn keeps the new magazine.
  - Drive transitions from animation events, *or*, better for netcode, from timestamps in the definition, with animation as presentation only.
  - Weapon switching = current Holstering → next Equipping. A "quick swap" can skip stages.
- **Damage model.**
  - Hitboxes are child colliders on ragdoll bones on a `Hitbox` layer, each with `HitZone` (Head, Neck, Thorax, Stomach, ArmL/R, LegL/R) and a multiplier.
  - Realism example: head ×3–5 or instant kill, thorax ×1, limbs ×0.5–0.7. Limb damage adds effects (leg → slow, arm → sway ×1.5).
  - For networking, hitboxes must be the lag-compensated ones (Fusion `Hitbox`, Fish-Net `ColliderRollback` children).
- **Events.** Use SO event channels for cross-system *presentation* events (UI, audio, killfeed). Use plain C# events or a message bus inside gameplay code for performance and testability. Gameplay-critical events in multiplayer should be server-originated RPCs or state.
- **Testing and automation.**
  - Unity Test Framework EditMode tests for pure logic: ballistics step, penetration math, utility scoring, spring functions, damage tables.
  - PlayMode tests for "bot clears room in N seconds" smoke tests.
  - Headless `-batchmode` builds in CI with a bot-vs-bot soak test that logs stuck agents and NaNs.
  - A deterministic seeded RNG makes tests reproducible.
- **macOS/Metal practicalities (inference).** Test IL2CPP Apple Silicon builds early. Shader-variant stripping issues like the custom-pass normal-map bug in §1 surface only in player builds.

### Gaps
- No sourced reference on weapon reload state machines from a shipped tactical shooter was found.
- No sourced hit-zone multiplier tables from Ready or Not, Ground Branch or Zero Hour were found. The values above are illustrative.
- The Unity Test Framework and CI specifics (Unity Build Automation, GameCI) for Unity 6 were not researched in this pass.
- Ryan Hipple's original Unite Austin 2017 talk and "runtime sets" were not on the fetched page.
