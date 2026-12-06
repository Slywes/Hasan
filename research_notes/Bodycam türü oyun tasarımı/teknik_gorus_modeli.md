# First-Person Weapon Viewmodels, Procedural Animation and Aim Assistance (Unity 6 / HDRP)

Scope note: about 20 search/fetch calls. Primary sources: Daniel Holden's spring article, Scott Lembcke's lerp-smoothing article, Unity Animation Rigging docs, a Unity 6 / HDRP 17 forum thread with Unity staff replies, Kinemation docs, The Astronauts' Witchfire aim-assist post, Epic's first-person rendering docs and GDC Vault listings. Much FPS viewmodel knowledge is only shared in forums (Roblox DevForum, Unreal forums). Those are cited as community practice, not authority. Unsourced engineering guidance is kept under **Inferences**.

---

## 1. Procedural weapon animation (springs, recoil, bob, inertia, ADS, ready poses, wall collision)

### Takeaway
Base everything on frame-rate-independent smoothing: an exponential-decay lerp for simple follow, and an exact critically damped spring, parameterised by **halflife**, for anything that needs velocity or overshoot (sway, recoil recovery, inertia). Treat sway, recoil, bob, ADS and wall push-back as additive offsets on one weapon pivot, applied in a fixed order. Kinemation's commercial framework is built the same way: aim first, then recoil and sway on top.

### Cited Findings

**Spring math (Daniel Holden, "Spring-It-On"):**
- Halflife to damping: `d = 4·ln(2) / halflife` (code `(4.0f*0.69314718056f)/(halflife+eps)`). Frequency to stiffness: `s = (2π·f)²`. Damping ratio `r = d / (2·√s)`, where r = 1 is critical, r < 1 under-damped (overshoots) and r > 1 over-damped. Inverse: `s = (d/(2r))²` and `d = 2r·√s` — [Holden, Spring-It-On](https://theorangeduck.com/page/spring-roll-call)
- Exact critically damped update, stable for any dt: `y=d/2; j0=x-c; j1=v+j0*y; eydt=negexp(y*dt); x=eydt*(j0+j1*dt)+c; v=eydt*(v-j1*y*dt);`. Here `c = g + d·q/s` (g = goal, q = goal velocity). With zero goal velocity this simplifies to `x = eydt*(j0+j1*dt)+x_goal` — [Holden](https://theorangeduck.com/page/spring-roll-call)
- "Decay" variant (goal = 0): `j1 = v + x*y; x = eydt*(x + j1*dt)`. This fits additive offsets such as recoil kick that must return to zero — [Holden](https://theorangeduck.com/page/spring-roll-call)
- Fast exp approximation: `negexp(x) ≈ 1/(1 + x + 0.48x² + 0.235x³)` — [Holden](https://theorangeduck.com/page/spring-roll-call)
- Inertialization: at a transition, store the offset `off_x = (src_x + off_x) - dst_x`, decay it to zero with the decay spring and add it to the new pose. There is no overshoot and transition times need not be stored. This suits pose switches such as hip to ADS or weapon swaps — [Holden](https://theorangeduck.com/page/spring-roll-call)
- The halflife sets the trade-off between smoothness and responsiveness. Short halflives filter jitter well — [Holden](https://theorangeduck.com/page/spring-roll-call)

**Frame-rate-independent lerp (Lembcke / Holmér):**
- `value = lerp(target, value, exp2(-rate*dt))`. At rate 1 the value covers half the remaining distance each second, so the halflife is 1/rate s. To convert an old per-frame coefficient: `rate = -fps*log2(1-coef)` — [Howling Moon Software, Improved Lerp Smoothing](https://howlingmoonsoftware.com/improved-lerp-smoothing/)
- Godot's docs use the same form, weight = `1 - exp(-speed*delta)`, and cite Freya Holmér's "Lerp smoothing is broken" — [Godot docs: Interpolation](https://docs.godotengine.org/en/stable/tutorials/math/interpolation.html)
- `Lerp(a, b, Time.deltaTime)` is a known Unity anti-pattern that jitters and depends on frame rate — [Unity Discussions](https://discussions.unity.com/t/lerp-slerp-and-the-quest-for-perfect-framerate-independence/543516)

**How a commercial Unity framework structures sway and recoil (Kinemation):**
- Sway layer settings include a per-axis **Spring Data** for Rot and Loc (Stiffness, Damping, Speed, Mass, Max Value clamp, per-axis Scale), **Free Aim Data** (dead-zone aiming: Scalar, Max Value, Speed) and **Move Sway Data** (Max Move Loc/Rot Sway, Loc/Rot interpolation speeds). The docs give no default values — [Kinemation Sway Layer](https://kinemation.gitbook.io/fps-animation-framework/fundamentals/animation-layers/sway-layer)
- In the newer FPS add-on, recoil and sway are ordered modifiers in a Procedural Animation Settings asset. The aiming modifier runs first and recoil and sway layer on top. The Sway Modifier also applies additive idle and movement animations — [Kinemation Procedural Animation Setup](https://kinemation.gitbook.io/character-animation-system-docs/fps-addon/quickstart/procedural-animation-setup)
- Recoil pattern parameters: **Smoothing**, **Acceleration** (how speed changes per shot), **Step** (vertical amount), **Horizontal Variation** (random range), **Aim Ratio** (recoil scale while aiming), **Camera Weight** (0 = camera fully follows recoil, 1 = camera fully compensates) and **Camera Restore Speed**. Camera shake uses a per-axis curve, Pitch/Yaw/Roll random ranges (Vector4), Smooth Speed and Play Rate — [Kinemation Weapon Setup](https://kinemation.gitbook.io/fps-animation-framework/tutorial/getting-started/weapon-setup)
- Weapons need an **AimPoint** (sight socket, with a Scopes list for multiple optics), a **PivotPoint** (physical pivot used only for procedural motion) and an optional **Left Hand Target** for the left-hand IK layer. The model faces +Z — [Kinemation Weapon Setup](https://kinemation.gitbook.io/fps-animation-framework/tutorial/getting-started/weapon-setup)

**ADS alignment:**
- Common technique: express the sight or aim point in camera space with `inverse(Camera.CFrame) * AimPart.CFrame`, then offset the viewmodel by the negative of that so the sight lands on the camera axis — [Roblox DevForum](https://devforum.roblox.com/t/calculating-the-offset-between-center-of-camera-and-a-part-aim-down-sights/383845)
- In Unreal practice, "procedural aiming" brings the sight to a fixed position in front of the camera, with no second camera, so optics are easy to swap — [Unreal forums, PeaceSells](https://forums.unrealengine.com/t/peacesells-shooter-procedural-aiming/2421921/90). Another variant gets the hand bone's transform in the sight socket's local space, then places the hand in camera space while aiming — [Unreal forums, Gun Sight Aligner](https://forums.unrealengine.com/t/gun-sight-aligner/128256?page=2)
- Reported pitfall: sight yaw drifts slightly when looking up and down if the camera pivot does not match the alignment pivot — [Unreal forums](https://forums.unrealengine.com/t/true-first-person-shooter-camera-with-2d-aim-offset-body-rotation-weapon-position-issues/127807)
- Insurgency: Sandstorm's scopes magnify only the scope portion (picture-in-picture), not the whole field of view. Low stamina increases sway, and suppression increases sway and obscures vision — [Xbox Wire, NWI](https://news.xbox.com/en-us/2021/09/13/creating-immersion-and-intensity-in-insurgency-sandstorm/)

**Wall collision:**
- Community practice: cast a ray forward over the viewmodel's length. On a hit, add a backward offset of `goalLength − hitDistance`, and optionally cast a sideways ray for width — [Roblox DevForum tutorial](https://devforum.roblox.com/t/tutorial-preventing-viewmodel-clipping-from-wall-by-moving-the-viewmodel-back/3601958); [Roblox DevForum](https://devforum.roblox.com/t/preventing-fps-viewmodel-clipping-by-backing-it-up/1990110)
- Known bugs: a ray that starts inside a wall ignores it, so start the ray from behind the camera. Arms flicker near walls without smoothing — [Roblox DevForum](https://devforum.roblox.com/t/need-help-smoothing-my-anti-clipping/3819639)
- Alternatives: rotate the weapon up toward about 90° (high ready) or pull it to the chest near walls, and disable firing until the player backs off — [Unreal Answers](https://answers.unrealengine.com/questions/156115/view.html). Pure Z push-back can look like zooming rather than avoiding the wall — [Urho3D forum](https://urho4d.github.io/t/preventing-weapons-from-going-through-walls/2826)

### Inferences
- **Recommended stack**, applied each LateUpdate to a `WeaponPivot` child of the camera, in order: base pose (hip / ADS blend) → wall-obstruction pose blend → look sway (inertia) → move sway / bob → recoil (pos + rot) → idle breathing. Sum position offsets and multiply rotation offsets, as Kinemation does with aim first and additives after.
- **Unity C# translation of Holden's exact spring**, one per axis or per Vector3, using `Time.deltaTime`:
  ```csharp
  static float HalflifeToDamping(float hl) => (4f * 0.69314718056f) / (hl + 1e-5f);
  static float NegExp(float x) => 1f / (1f + x + 0.48f*x*x + 0.235f*x*x*x);
  // critically damped toward goal (goal velocity 0)
  static void Spring(ref float x, ref float v, float goal, float halflife, float dt) {
      float y = HalflifeToDamping(halflife) * 0.5f, j0 = x - goal, j1 = v + j0*y, e = NegExp(y*dt);
      x = e*(j0 + j1*dt) + goal;  v = e*(v - j1*y*dt);
  }
  ```
  For a deliberately bouncy, under-damped spring (sway "wobble"), use a semi-implicit integrator with `stiffness` and `damping = 2·r·√stiffness` and r ≈ 0.5–0.8. Holden's ratio formula gives the conversion.
- **Starting values** (not from a source; tune by feel, assuming a pivot about 0.3 m from the eye):
  - Look-sway halflife 0.05–0.12 s. Rotation lag = −mouseDelta × 0.02–0.06 deg per input unit, clamped to ±3–6°. Position lag about 1–3 cm per axis.
  - Hip↔ADS blend: 0.15–0.30 s for pistols, 0.25–0.40 s for rifles. A critically damped spring with halflife ≈ blendTime/4 settles in about the blend time.
  - Recoil per shot: rotation kick (pitch up) 1–4°, random yaw ±0.3–1.5°, roll ±1–3°, back kick 1–4 cm. Recover with the decay spring at halflife 0.04–0.10 s for rotation and 0.03–0.08 s for position. Make the kick an impulse on the spring velocity (`v += kick`), not a position snap; the impulse naturally gives a fast punch with smooth recovery. Split recoil between camera and viewmodel (Kinemation's "Camera Weight").
  - Bob tied to footsteps: phase = distance travelled / stride length (≈1.4–1.8 m per cycle when walking), not time. Vertical `sin(2φ)·A_y` with A_y ≈ 0.5–1.5 cm walking and 2–4 cm sprinting. Lateral `sin(φ)·A_x` at about half A_y. Fire the footstep event at each vertical trough so audio and bob stay in sync. Multiply bob by about 0.1–0.2 while aiming.
- **ADS sight-alignment math (Unity):**
  ```csharp
  // WeaponRoot is the moved transform; sight = AimPoint transform on the weapon
  Vector3 sightInRoot = weaponRoot.InverseTransformPoint(sight.position);
  Quaternion sightRotInRoot = Quaternion.Inverse(weaponRoot.rotation) * sight.rotation;
  // ADS target pose in camera space: sight at (0,0,eyeRelief) looking along +Z
  Quaternion adsRot = Quaternion.Inverse(sightRotInRoot);
  Vector3 adsPos = new Vector3(0,0,eyeRelief) - adsRot * sightInRoot;
  // then blend weaponRoot.localPosition / localRotation between hip pose and (adsPos, adsRot)
  ```
  Typical eye relief: 0.08–0.15 m for red dots and irons, matching the optic for scopes. Compute this per optic so attachments work automatically. Fade sway and bob before the end of the blend, or the sight wanders off centre.
- **Low ready / high ready / wall:** use a SphereCast (radius about 0.05–0.08 m) from about 0.2 m behind the camera along camera forward, length = muzzle distance. Map `t = 1 − hit/length` to a blend weight, smoothed with a halflife of about 0.08 s. Blend first a push-back (≤ 10–15 cm), then above t ≈ 0.5 a rotation to high ready (pitch up 45–70°, roll 10–20°) or low ready. Block firing above t ≈ 0.8. This avoids the "zoom" look of pure Z translation.

### Gaps
- No primary AAA source (GDC talk or postmortem) found with numeric spring stiffness or halflife values for weapon sway or recoil. All numbers above are inferred starting points.
- Kinemation docs list parameter names but no defaults.

---

## 2. Viewmodel rendering in Unity 6 HDRP (separate FOV, clipping, shadows, lighting)

### Takeaway
HDRP has no camera stacking and, in HDRP 17 (Unity 6), no built-in "Override Camera FOV" checkbox on Draw Renderers custom passes. The practical options:
- **(A)** A custom pass calling `CustomPassUtils.RenderFromCamera` with a disabled second camera that sets the FOV. It loses shadows and SSS.
- **(B)** A single camera with a Shader Graph vertex reprojection that rescales view-space XY to a viewmodel FOV. Unity staff recommend this; it keeps SSS and casts shadows, but self-shadowing is wrong.
- **(C)** Downscale the viewmodel physically.

Each has shadow trade-offs.

### Cited Findings
- On Unity 6 / HDRP 17.0.3, a user reports there is no "Override Camera" checkbox in the Draw Renderers Overrides foldout, although older videos show one. The workaround adapts alelievr's **FPSForegroundV2** pass. `AggregateCullingParameters` adds the FirstPerson layer to culling. The pass sets `FirstPersonCamera.CopyFrom(ctx.hdCamera.camera)`, `fieldOfView = FOV` (45 in the sample) and `cullingMask = FirstPersonMask`, uses depth state `DepthState(true, CompareFunction.LessEqual)`, then calls `CustomPassUtils.RenderFromCamera` — [Unity Discussions, Override camera FOV for arms/gun HDRP](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- Problems with that custom pass: SSS materials render **black**, and objects on the FirstPerson layer cast **no shadows**. Making the main camera render Everything fixes shadows but draws arms twice — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- Unity staff (antoinel_unity) in that thread:
  - A custom pass "renders a list of objects at a single point in the pipeline" and is not part of other passes.
  - Custom passes can't cast shadows through the normal path, and the shadow call has no layer filtering.
  - For SSS, staff recommend a regular object with the vertex-shader approach.
  - "HDRP doesn't have a per-object shadow system"; suggested alternatives are contact shadows and PCSS tuning.
  - Custom passes render only in Forward, so set Lit Shader Mode to "Both". Strict shader variant matching exposed missing variants, which render pink — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- Vertex reprojection HLSL used in Shader Graph: `viewPosition.xy *= -rcp(UNITY_MATRIX_P[1][1] * tan(0.5 * FIRST_PERSON_FOV * PI / 180));`. The shadow pass returns early with unmodified geometry. It works with SSS, FSR and underwater effects. Self-shadowing is wrong because visible and shadow geometry differ, and wall clipping is not solved — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- The user's final hybrid setup:
  - The custom pass draws the arms and gun on top with their own FOV.
  - **Duplicate shadows-only meshes** on the Default layer cast correct world shadows; the main camera excludes the FirstPerson layer.
  - SSS is disabled on the arms material.
  - Remaining issues: shadow flicker and stair-stepping on the arms even with the first cascade at 2 units, and normals disappearing in builds, worked around with a separate Lit shader graph — [same thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075)
- Custom Pass Volume ordering: if two volumes are Global the order is undefined. With Mode = Camera the volume runs only for its Target Camera — [Unity HDRP 16 docs, Custom Pass Volume workflow](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@16.0/manual/Custom-Pass-Volume-Workflow.html)
- `CustomPassUtils.RenderFromCamera(in CustomPassContext, Camera, LayerMask, RenderQueueType, Material, int, RenderStateBlock)` exists, plus overloads that take target RTHandles and a clear flag — [Unity HDRP 15 API](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@15.0/api/UnityEngine.Rendering.HighDefinition.CustomPassUtils.RenderFromCamera.html)
- Drawing a weapon "on top" with custom passes can make **decals** project onto the gun as if it were transparent — [Unity Discussions, Custom Pass and Decals](https://discussions.unity.com/t/custom-pass-and-decals/858108). Ambient occlusion can also interact badly with on-top custom passes — [Unity Discussions](https://discussions.unity.com/t/hdrp-render-object-in-front-of-everything-with-custom-passes-when-ambient-occlusion-is-on/847894)
- Unity's old FPS Sample reportedly scaled first-person arms and weapon to **0.3 on all axes** to avoid clipping, plus a renderer FOV setting that newer HDRP users could not find — [Unity Discussions, HDRP camera help](https://discussions.unity.com/t/hdrp-camera-help/765489)
- Two-camera setups (URP/Built-in style): a frequent bug is that weapon FOV changes "do nothing" because the weapon mesh is on the wrong layer — [Unity Discussions](https://discussions.unity.com/t/why-does-using-multiple-cameras-behave-this-way/765915)
- Unreal comparison: UE 5.5+ has native **First Person Field of View** and **First Person Scale** camera settings. The scale shrinks first-person geometry toward the camera to avoid most wall intersections — [Epic docs, First Person Rendering](https://dev.epicgames.com/documentation/en-us/unreal-engine/first-person-rendering). Users report long rifles still clip at 0.5 scale in 5.6.1 — [Unreal forums](https://forums.unrealengine.com/t/first-person-rendering-feature-clipping-issues/2500287). A bug where depth prepass ignored the FP FOV/scale was logged and marked resolved — [UE-250355](https://issues.unrealengine.com/issue/UE-250355)

### Inferences
- **Recommended for Unity 6 HDRP with a realistic, bodycam-like look:** the single-camera **vertex-reprojection + scale** shader (Unity staff's preferred route), applied to the arms and weapon materials.
  - In the vertex stage, (1) rescale view-space XY to the viewmodel FOV, (2) compress view-space Z toward the eye (scale about 0.2–0.4, like Epic's "First Person Scale") so the gun never penetrates walls in depth, and (3) leave the ShadowCaster pass unmodified so the world shadow is correct.
  - Motion vectors must use the same transform on both current and previous positions, or TAA/DLSS ghosting appears. This follows from how TAA works and was not verified in a source.
- Viewmodel FOV values seen in practice are commonly 50–70° vertical while world FOV is 60–90°. This is not sourced here; the Unity sample used 45 and the shader example 60.
- Near clip: set the main camera near plane to 0.01–0.05 m when the viewmodel stays in the main pass. Depth compression (above) is preferable to extreme near planes because of depth precision.
- Lighting: keep the viewmodel in the main pass so it gets HDRP lighting, probes, volumetrics and the flashlight. Add **contact shadows** on the key light and flashlight, and use a small bias, for self-shadow detail at tiny scale. The arms need a shadowed or occluded look in dark rooms, or they read as "floating".
- For a bodycam game, a wide world FOV with lens distortion (Panini or barrel) can make a separate viewmodel FOV less necessary. Rendering the viewmodel in the same projection plus distortion may look more "camera-real". This is a design choice to test.

### Gaps
- No official Unity sample for viewmodel FOV in HDRP 17 found. alelievr's HDRP-Custom-Passes repo (FPSForeground) was referenced but not fetched.
- No source verified motion-vector/TAA behaviour for vertex-reprojected viewmodels in HDRP.

---

## 3. Animation approaches (authored vs procedural, Animation Rigging, frameworks)

### Takeaway
Modern FPS setups use a **hybrid**: a small set of authored clips (idle pose, reload, draw/holster, inspect) on the arms Animator, with procedural layers on top (sway, recoil, bob, ADS, wall avoidance) and IK pinning the support hand to the weapon. In Unity this means an Animator plus Animation Rigging `TwoBoneIKConstraint` for the left hand, often the right hand as well, with a procedural `WeaponPivot`.

### Cited Findings
- `TwoBoneIKConstraint`:
  - Chain: Root (upper arm) → Mid (forearm) → Tip (hand), plus a Target and an optional Hint (elbow direction).
  - Weights: **Target Position Weight**, **Target Rotation Weight** and **Hint Weight**.
  - **Maintain Target Offset** keeps the starting offset for position, rotation or both.
  - The context menu's "Auto Setup from Tip Transform" creates the Target and Hint — [Unity Animation Rigging 1.3 docs](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/manual/constraints/TwoBoneIKConstraint.html)
- Kinemation's FPS Animation Framework for Unity is layered:
  - **Look layer**, with an Aim Offset Table
  - **Left Hand IK layer**, using the weapon's Left Hand Target
  - **Recoil layer** (RecoilAnimData)
  - **Sway layer**
  - an **Overlay Pose** (a static anim sequence that defines the hold pose, with a blend-in time)
  - The weapon's default position is authored by playing a static pose, positioning the weapon relative to the right hand and saving it into the WeaponAnimAsset. Generic and Humanoid clips aren't interchangeable — [Kinemation Weapon Setup](https://kinemation.gitbook.io/fps-animation-framework/tutorial/getting-started/weapon-setup); [Kinemation Sway Layer](https://kinemation.gitbook.io/fps-animation-framework/fundamentals/animation-layers/sway-layer)
- Kinemation's newer system orders modifiers explicitly: aim first, then recoil and sway — [Kinemation FPS add-on](https://kinemation.gitbook.io/character-animation-system-docs/fps-addon/quickstart/procedural-animation-setup)
- The Unreal community describes "true first person" (one full body) setups as feeling stiff, with the weapon locked forward. They contrast this with older games where the weapon swayed and followed, which needs extra inertia layers — [Unreal forums](https://forums.unrealengine.com/t/how-should-problems-with-true-first-person-gun-handling-animation-weighting-inertia-be-fixed/111525)
- Lyra and GASP (Game Animation Sample) use custom camera managers that do not pick up UE 5.5's first-person FOV setting without code changes — [Unreal forums](https://forums.unrealengine.com/t/5-5-first-person-rendering-fov-with-cameramanager-lyra-or-gasp/2224698)

### Inferences
- Unity layout:
  ```
  CameraRoot (look pitch/yaw) → ViewmodelRoot (procedural stack) → WeaponPivot → Weapon (AimPoint, LeftHandGrip, RightHandGrip)
  Arms rig (Animator + RigBuilder):
    Two Bone IK on both arms, targeting the weapon grips; Target Rotation Weight = 1
    Hint objects placed outboard/down for natural elbows
  ```
  - Authored clips animate the weapon bone (or the IK targets follow the weapon), so reload clips still work. Blend IK weight to 0 during reloads where the left hand leaves the gun, using animation curves.
- Run the procedural stack after the Animator and before Animation Rigging evaluation, or move the IK targets with the weapon, so the hands stay glued. In Unity, Animation Rigging evaluates in the animation stream; procedural transform edits made in LateUpdate after it can detach the hands. A common fix is to move the weapon pivot before rig evaluation or to drive IK targets from it. This ordering issue is common practice and not verified in a source here.
- Additive animator layers (an Avatar Mask on the arms) suit breathing, flinch and hit reactions. Keep the gun-hold base pose as a single-frame clip per weapon, as in Kinemation's Overlay Pose.

### Gaps
- Could not fetch details on Low Poly Shooter Pack, Unity FPS Microgame internals (`PlayerWeaponsManager`, weapon camera/bob) or Lyra/GASP's FPS animation graphs; searches returned no primary docs.
- No sourced detail on how Insurgency: Sandstorm or Ground Branch structure their FP animation beyond the scope picture-in-picture note.

---

## 4. Weapon switching (holster/draw)

### Takeaway
I found no authoritative technical source on switch timing. Below is engineering practice only.

### Cited Findings
- None found with specific timing or blend data. Kinemation lists per-weapon clips and blend-in times for overlay poses, which implies authored draw/holster clips plus a pose blend — [Kinemation Weapon Setup](https://kinemation.gitbook.io/fps-animation-framework/tutorial/getting-started/weapon-setup)
- Holden's inertialization (store the pose offset at the switch and decay it with a spring) is a general technique for blending discontinuous poses without crossfade cost — [Holden](https://theorangeduck.com/page/spring-roll-call)

### Inferences
- State machine: `Idle → Holstering (clip or procedural drop: pitch down 30–60°, translate down 15–25 cm, 0.2–0.4 s) → swap mesh at the bottom, hidden below the frame → Drawing (reverse, 0.3–0.6 s, with a small overshoot from an under-damped spring) → Ready`. Allow cancelling holster back into draw. Block firing until roughly 80% of the draw.
- A "quick swap" can overlap: start the draw at about 70% of the holster. Sound cues (holster rustle, draw click) carry much of the perceived quality.

### Gaps
- No primary source on AAA switch timings.

---

## 5. Aim assistance without a crosshair

### Takeaway
Two families exist:
1. **Bullet magnetism**: bend the shot toward a target near the aim ray. It is invisible, works for mouse and controller, and suits realism.
2. **Friction/slowdown**: reduce look sensitivity near targets. Usually controller-only.

Without a crosshair, players aim with the physical weapon, so the weapon's true bore direction must match what is shown: sights, a laser, or "weapon direction = screen centre" when aiming. Assist should be per-weapon cones that scale with distance, with stronger help in hip fire than in ADS.

### Cited Findings
- **Witchfire (The Astronauts)** uses five circles **attached to the gun**:
  - two outer circles for **stickiness**: slowdown begins when the larger circle touches the enemy and is full at the smaller one
  - a larger blue circle that pulls the impact point toward its edge, though the shot can still miss
  - a smaller blue circle where any enemy part inside guarantees a hit
  - a tiny white circle that redirects to the head or other critical areas when inside
  - Per-weapon circle sets: a sniper is less generous than an SMG.
  - Viewed from the side these form imperfect cones. Strength grows with distance up to the weapon's maximum effective range, then drops off sharply.
  - Stickiness traces only key bones (spine) to avoid false slowdowns from limbs.
  - Stickiness is **controller-only**; magnetism applies to mouse/keyboard too, because shots that look correct but miss make the game "feel buggy".
  - There are no curved bullets and no enlarged hitboxes — [The Astronauts, Witchfire aim assist](https://www.theastronauts.com/2019/02/witchfire-aim-assist)
- **Halo** (community wiki, not official):
  - **Auto-aim** subtly modifies bullet trajectory toward an enemy near the reticle; the angle shrinks when zoomed.
  - The red-reticle range varies per weapon and between hip and zoom.
  - **Magnetism** (Halo's name for friction) is controller-only and slows turning within a per-weapon radius.
  - Spread is applied **after** auto-aim — [Halopedia, Auto-aim](https://www.halopedia.org/Auto-aim); [Halopedia, Magnetism](https://www.halopedia.org/Magnetism)
- Naming varies across sources. "Friction", "stickiness", "slowdown" and Halo's "magnetism" all mean sensitivity reduction; "bullet magnetism" and "auto-aim" mean shot bending — [Halopedia, Friction](https://www.halopedia.org/Friction)
- GDC 2013, Nick Weihs (Insomniac, Resistance 3), "Techniques for Building Aim Assist in Console Shooters": camera acceleration, deadzoning, **magnetism, centering and friction**, and how they interact with mission design. Only the abstract was accessible — [GDC Vault](https://gdcvault.com/play/1017942/Techniques-for-Building-Aim-Assist)
- An academic comparison found **bullet magnetism** and **area cursor** worked well across many situations — [ACM CHI 2014 via springermedizin](https://www.springermedizin.de/doi/10.1145/2556288.2557308)
- Insurgency: Sandstorm's realism levers are scope-only magnification, stamina-driven sway and suppression-driven sway, which make aiming harder rather than assisted — [Xbox Wire](https://news.xbox.com/en-us/2021/09/13/creating-immersion-and-intensity-in-insurgency-sandstorm/)

### Inferences
- **Core principle without a crosshair:** fire bullets from the weapon's **AimPoint/muzzle forward** (the true bore line), never from the camera centre while the gun points elsewhere. In ADS the sight is aligned to camera centre (Section 1 math), so the bore and the screen centre coincide and the sight itself is the "crosshair". In hip fire, keep the weapon's procedural sway bounded so the bore stays within a few degrees of centre. Players then learn "point shooting" from the gun's silhouette.
- Visual aids that stay diegetic: **red dot / holo** (emissive reticle on a sight plane, with parallax done in the shader via a far-projected UV), **laser** (a line renderer from the muzzle plus a decal or dot at the raycast hit, visible in dark bodycam scenes), **flashlight hotspot** aligned to the bore (a natural point-shooting cue at night), and **muzzle-aligned tracers**.
- **Implementable magnetism (Witchfire-style), at the moment of firing:**
  1. Gather candidates in a cone around the bore: `angle = Vector3.Angle(boreDir, (bonePos - muzzle))`.
  2. Assist radius in metres at distance d: `r(d) = clamp(d * tan(θ_assist), r_min, r_max) * falloff(d/effectiveRange)`, with θ_assist around 1–3° in hip fire and 0.3–1° in ADS (inferred values). Multiply by 0 beyond 1.2× effective range.
  3. If the miss distance (closest point on the bore ray to the target bone) is less than r, rotate the shot direction toward the bone by the minimum needed. Use the head bone if it lies within a smaller radius.
  4. Apply spread after the assist, as Halo does.
- **Friction for controller only:** `sensMultiplier = lerp(1, 0.4–0.6, proximity)` when the bore cone overlaps a target's spine capsule. Optional "adhesion": rotate the camera by a fraction (about 20–40%) of the target's angular velocity while the player is actively moving the stick. Never pull the camera when there is no input, which keeps it fair and realistic.
- Keep assist invisible: no reticle colour change. Expose a difficulty/accessibility slider. Disable assist on non-hostiles and civilians, which matters in a police/bodycam game.

### Gaps
- No official numeric cone angles from Halo, CoD or Witchfire. Values above are illustrative.
- Could not access the full Weihs GDC talk content.

---

## 6. Common pitfalls that make viewmodels look amateur

### Takeaway
The recurring failures are: no inertia (the weapon is locked to the camera), frame-rate-dependent smoothing (jitter and inconsistent feel), wrong FOV or scale (a tiny gun or stretched arms), clipping through walls or naive Z push-back that reads as zoom, missing shadows/occlusion on arms ("floating"), and pops on transitions.

### Cited Findings
- A stiff, locked-forward weapon without sway and follow is the main complaint in true first-person setups — [Unreal forums](https://forums.unrealengine.com/t/how-should-problems-with-true-first-person-gun-handling-animation-weighting-inertia-be-fixed/111525)
- `Lerp(a,b,Time.deltaTime)` smoothing jitters and depends on frame rate; use the exponential form — [Unity Discussions](https://discussions.unity.com/t/lerp-slerp-and-the-quest-for-perfect-framerate-independence/543516); [Howling Moon](https://howlingmoonsoftware.com/improved-lerp-smoothing/)
- Moving the weapon only along Z near walls "looks like zooming" — [Urho3D forum](https://urho4d.github.io/t/preventing-weapons-from-going-through-walls/2826). Unsmoothed anti-clip causes flicker — [Roblox DevForum](https://devforum.roblox.com/t/need-help-smoothing-my-anti-clipping/3819639)
- Viewmodel in a separate pass: no shadows, black SSS, flickering self-shadows and decals projecting onto the gun — [Unity Discussions HDRP FOV thread](https://discussions.unity.com/t/override-camera-fov-for-arms-gun-in-first-person-mode-hdrp/1595075); [Custom Pass and Decals](https://discussions.unity.com/t/custom-pass-and-decals/858108)
- Wrong layer assignment silently breaks weapon-camera FOV — [Unity Discussions](https://discussions.unity.com/t/why-does-using-multiple-cameras-behave-this-way/765915)
- Long weapons clip even with scale-based fixes; check the worst case (rifles) — [Unreal forums](https://forums.unrealengine.com/t/first-person-rendering-feature-clipping-issues/2500287/5)
- A sight that is not exactly on the camera axis drifts with pitch — [Unreal forums](https://forums.unrealengine.com/t/true-first-person-shooter-camera-with-2d-aim-offset-body-rotation-weapon-position-issues/127807)

### Inferences
- Further pitfalls (practitioner consensus, not individually sourced):
  - The weapon sits too low or small in frame. Aim for the gun to cover about 15–25% of the lower-right screen at hip.
  - Arms too long or too thin because of FOV stretching. Use a lower viewmodel FOV or the reprojection shader.
  - Identical motion for every weapon. Scale spring halflives and recoil by weapon mass.
  - The same sway in hip and ADS. Cut it by 70–90% in ADS.
  - Bob driven by time rather than distance and footsteps, so it slides while running into walls.
  - Recoil only on the camera or only on the gun. Split it.
  - Hard cuts between poses. Use spring or inertialized blends.
  - Hands detaching from the weapon during procedural motion, because of IK ordering.
  - No idle breathing micro-motion.
  - The muzzle flash or laser not originating from the muzzle when the viewmodel FOV differs. Fire from world-space bore data, not viewmodel-space.
  - Viewmodel unaffected by the flashlight or a dark room, which looks pasted on.
- Specific to the separate-FOV approach: gameplay raycasts must use the **world** weapon transform. The rendered viewmodel is distorted, so lasers and tracers drawn from the viewmodel muzzle need a reprojection, or should start from a world-space muzzle socket placed where the distorted muzzle appears.

### Gaps
- No quantitative study of "amateur vs professional" viewmodel features found. The screen-coverage numbers are inferred.
