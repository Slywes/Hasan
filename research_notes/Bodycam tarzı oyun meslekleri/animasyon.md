# Animation craft for realistic FPS / bodycam games (first-person, procedural, bots, IK, mocap) — applied to Unity 6 HDRP

Research date: 2026-12-02. About 21 tool calls. Several primary sources could not be fetched: the CG Cookie FPS tips page returned 403, the PC Gamer Infinity Ward AMA article came back without its body text, and the CryEngine procedural weapon page only returned its table of contents. Search snippets from these pages are cited, marked "(snippet)".
**Source quality warning:** sources on how Bodycam and Unrecord were made are scarce. Neither studio has published an animation breakdown that I could find. Claims about them below are limited to what marketing copy and press coverage say.

---

## 1. First-person animation: keyframe vs mocap, clip set, timing, weight/anticipation, camera bone

### Takeaway
AAA first-person weapon animation is mostly hand-keyed. Reference comes from range time and military advisors, and mocap is used selectively. Realism comes from weapon-specific weight (heavier weapons are stiffer), "active" muscular idles rather than floaty sway, and physically correct reload variants (tactical vs empty with a rack). A camera driven from a skeleton bone keeps the view consistent with arm and weapon motion. I found no published, citable reload/equip timing standard.

### Cited Findings
- **CoD Modern Warfare (2019), Infinity Ward. Animation Director Mark Grigsby:**
  - The goal was "make sure that the weapons were animating to a degree that would make the players feel like a Tier 1 Operator."
  - Weapon motion reflects class and caliber, using weight data, so heavier weapons feel stiffer than ARs.
  - Navy SEAL advisors were used as reload reference, and animators fired the weapons at ranges.
  - All from [Activision blog, Jul 2019](https://blog.activision.com/it/call-of-duty/2019-07/Modern-Warfare-Initial-Intel-Detailing-Advancements-in-Animation-and-Authenticity).
- **MW2019 "Active Idle".** The team reworked the idle to avoid a swaying "ship-deck" feel: "we wanted to make sure it looked natural; real quick movements using your muscles." The weapon responds to stairs and head turns, and when looking around the head leads with the gun trailing behind — [Activision blog](https://blog.activision.com/it/call-of-duty/2019-07/Modern-Warfare-Initial-Intel-Detailing-Advancements-in-Animation-and-Authenticity).
- **MW2019 reload variants:**
  - Empty reload: "reload the weapon, rack it, and then you're good to go."
  - Tactical reload: "you maybe shot one or two rounds, and you want to replenish your magazine."
  - Magazine swaps are now fully physical, including extended and drum mags.
  - ADS reloads keep the weapon on target.
  - Scopes get slight magnification at the hip.
  - All from [Activision blog](https://blog.activision.com/it/call-of-duty/2019-07/Modern-Warfare-Initial-Intel-Detailing-Advancements-in-Animation-and-Authenticity).
- **Escape from Tarkov.** A 2026 developer diary with Technical 3D Animator Mikhail Ivanov says realism stays central to Tarkov's animation, mixed with "a bit of theatrical flair" — [search snippet via Insider Gaming / mein-mmo](https://mein-mmo.de/en/escape-from-tarkov-realismus-animationen,68145) (snippet). Tarkov is a Unity game — [Unity Made With](https://unity.com/made-with-unity/escape-from-tarkov).
- **GDC Animation Bootcamp, "Giving Purpose to First-Person Animation" (Ryan Duffin, EA/Danger Close).** The talk covers "the particular animation needs of hands, bodies and weapons to better immerse your player in their avatar" — [GDC Vault](https://gdcvault.com/play/1017633/Animation-Bootcamp-Giving-Purpose-to). The year is not shown in the snippet. The GDC Vault ID suggests about 2013, but I did not verify this.
- **Camera framing.** A May 2026 Animation Mentor tutorial by a game animator advises against fast, distracting camera moves and says a shooter's camera should stay fairly steady so aiming stays readable — [Animation Mentor](https://www.animationmentor.com/blog/tutorial-animate-first-person-pov-shots/) (snippet).
- **Camera bone.** A developer forum thread suggests driving the camera from a skeleton bone so weapon and arms stay consistent with camera rotation — [Unreal forums](https://forums.unrealengine.com/t/first-person-camera-tech/2670673) (snippet). The classic setup places the FP weapon mesh in front of the camera and tunes FOV and mesh offset to match the in-game look — [UDK docs](https://docs.unrealengine.com/udk/Three/CreatingAnimations.html) (snippet).
- **Halo 2 first-person animation (Halo MCC modding docs).** Microsoft documents the FP animation naming and setup used in Halo 2 — [Microsoft Learn](https://learn.microsoft.com/en-us/halo-master-chief-collection/h2/art/animation/animationsfpanims). It is a useful real-world reference for a production clip list. I did not fetch the full page.
- **Blender as a pro FP tool.** 80.lv covered gameplay animator Bogdan Gerasymenko's revolver animation set made in Blender — [80.lv](https://80.lv/articles/check-out-this-neat-revolver-animation-made-with-blender). A Blender (3.0+) FP animation rig is distributed for authoring Ready or Not weapon and gadget animations — [Nexus Mods](https://nexusmods.com/readyornot/mods/708).
- **Insurgency: Sandstorm.** The developers released a video breaking down "the anatomy of a reload," which press called an impressive piece of animation work — [Alienware Arena](https://na.alienwarearena.com/ucf/show/1824702/boards/gaming-news/News/get-to-know-your-gun-as-insurgency-sandstorm-breaks-down-the-anatomy-of-a-reload-1) (snippet).

### Inferences
These are synthesized from the sources above plus common industry practice. They are not individually sourced.
- **Standard FP clip set per weapon:**
  - idle, plus an optional "active idle" variants/fidget
  - walk (loop), sprint in/loop/out
  - ADS in/out and ADS idle
  - fire (hip), fire (ADS), last-round fire to a locked-back pose
  - dry fire
  - reload tactical, reload empty (with rack or bolt release)
  - inspect
  - equip/draw (first-time "raise" vs quick draw), holster/unequip
  - melee or bash
  - fire-mode switch
  - malfunction clear (if simulated)
  - weapon lowered (wall / safety)
  - optional: crouch / prone transitions, mount, grenade throw.

  Locomotion layers (walk/sprint) can be largely procedural. Hand-keyed effort should go to reload, equip, inspect and fire. That split matches the Overwatch-style "few base poses plus additives" approach in Section 2.
- **Keyframe vs mocap for FP arms.** Hand-keyed animation is preferred because FP arms are seen from a fixed, cheated camera. Arms are usually stretched or shortened and positioned for screen composition, which mocap does not respect. Mocap or self-filmed video works best as *reference*, as the MW team did with range time and SEAL advisors. Third-person bodies and bots benefit far more from mocap.
- **Weight and anticipation:**
  - Heavier weapons get slower ease-in, smaller overshoot amplitude and longer settle.
  - Have the hands "load" before big moves: a small counter-motion before a mag-strip, and a downward dip before slapping the mag in.
  - The impact frame (mag seat, bolt release) should be crisp, with a 2–4-frame hold, then a damped settle.
  - Camera motion should be a damped *echo* of the weapon motion, not 1:1.
- **Timing (unsourced, typical ranges seen in shipped shooters; no source found):**
  - tactical reload about 2–2.5 s for rifles, empty about 2.5–3.2 s
  - pistol reload about 1.5–2 s
  - equip about 0.4–0.8 s, holster about 0.3–0.5 s
  - ADS in about 0.15–0.35 s (rifle) and up to about 0.5 s (sniper / LMG)

  Realism-focused games (Tarkov, Ready or Not, Insurgency) run longer than arcade CoD. Treat these numbers as starting points to tune, and verify against shipped-game measurements before committing.
- **Camera bone in Unity.** Author a `camera` (or `cam_anim`) bone in the arms rig. Export its *additive* local motion and apply it to the real camera's local rotation (and possibly position) with a weight of about 0.3–1.0 and clamping. Never parent the gameplay camera directly to the bone, because aim must stay player-owned. MW's "head leads, gun trails" is the same idea in reverse: camera first, weapon lags on a spring.

### Gaps
- No primary-source timing standards (reload/equip seconds) from AAA studios were found. The PC Gamer article on the Infinity Ward animator Reddit AMA ([link](https://pcgamer.com/informative-infinity-ward-animator-talks-fps-design-animations)) likely has relevant statements, but its body could not be retrieved.
- I could not retrieve the content of Jonathan Cooper's Game Anim book or blog on FP specifically. A gameanim.com tag page for David Rosen exists — [gameanim.com](https://www.gameanim.com/tag/david-rosen/).
- The CG Cookie "10 tips for FPS animation in Blender" page returned 403 ([link](https://cgcookie.com/lessons/general-tips-for-any-fps-animation)).

---

## 2. Procedural layers: sway, bob, recoil, inertia, wall lowering, lean, breathing, ADS

### Takeaway
The modern standard is a small set of authored base poses (idle/walk), plus additive "aim suite" poses whose blend weights are driven by **damped springs** fed from aim speed, velocity and vertical velocity. This comes from Blizzard's Matt Boehm (Overwatch) GDC talk. Recoil uses the same spring or suspension model, applied to a weapon target or IK bone. Tarkov goes further with a fully procedural physics-based handling system. All of this maps directly to Unity via a custom spring library applied in `LateUpdate` or in Animation Rigging / Playables jobs.

### Cited Findings
- **Overwatch-style system** (from Matt Boehm's GDC talk, re-implemented by an indie dev for *Cloud Crashers*) — [sreitich FPP animation article](https://sreitich.github.io/fpp-animation):
  - **Base pose and inputs:** an Idle/Walk blend space driven by local velocity normalized to max speed, plus an airborne looping "Falling" state.
  - **Additives** are aim-offset blend spaces built relative to the first frame of Idle ("Aim Forward"), so zero input means no change:
    - *Movement sway:* lean toward or lag behind the movement direction (F/B, L/R).
    - *Aim sway* ("aim roll", "turning sway"): lead or lag when turning. Boehm calls the set of these poses the "aim suite."
    - *Falling offset:* a procedural jump/land driven by vertical velocity normalized by jump Z velocity. It replaces a jump state machine.
  - **Springs.** Raw normalized inputs made additives snap between poses, so each additive gets a damped spring (current value plus target value, using UE's `FloatSpringInterp`). The spring parameters are:
    - InterpSpeed: default 1, range −10..10. A negative value flips lead/lag.
    - Stiffness: default 25, range 0..100, multiplied internally by 35.
    - CriticalDampingFactor: default 0.5, range 0..1. 0 means full oscillation, 1 means no oscillation.
    - Mass: default 10, range 1..100.
    - The springs are tunable live in Play mode.
  - **Normalization and guards:**
    - Aim speed is normalized with max yaw 720°/s and max pitch 360°/s, because pitch only spans 180°.
    - The first frame is skipped to avoid a spike.
    - Spring updates are skipped when dt > 0.1 s.
  - **Principle:** "Bodies don't snap between poses. Muscles take time to start, may overshoot, and settle gradually." Per-character spring tuning gives each character a distinct feel.
- **CryEngine 3 / Crysis 3** — [CryEngine docs](https://cryengine.com/docs/static/engines/cryengine-3/categories/1114113/pages/1605638) (snippet):
  - Code offsets a **weapon target bone**. Because the arms are IK'd to it, "by just offsetting the weapon target bone it is possible to play any kind of procedural animations on the weapon."
  - Procedural recoil applies in both 1P and 3P, but with different algorithms.
  - The recoil uses "an identical mechanism found on car's suspensions," i.e. a spring-damper.
- **Escape from Tarkov.** The team built "an entirely procedural physics system to deal with weapon handling, recoil, wear etc." — [80.lv Tarkov tech overview](https://80.lv/articles/escape-from-tarkov-game-tech-overview/) (snippet). A forum thread points to a Tarkov developer diary (about 13:47) covering weapon weighting and inertia — [Unreal forums](https://forums.unrealengine.com/t/how-should-problems-with-true-first-person-gun-handling-animation-weighting-inertia-be-fixed/111525) (snippet; video not verified).
- **Godwalker devlog.** Per-weapon variables drive procedural kick and rotation, and "none of these animations change the rotation of the player's camera, or cause inaccuracy." This separates the visual weapon kick from gameplay aim — [Godwalker Substack](https://joshhirshfield.substack.com/p/procedural-animation-techniques-in) (snippet).
- **FocalRig (Maks Maisak, UE 5.8 GASP demo, 19 Aug 2026)** — [80.lv](https://80.lv/articles/true-first-person-mode-in-unreal-engine-s-game-animation-sample-project). This shows what a commercial procedural FP layer stack looks like in 2026:
  - Camera layer: head bob, idle sway, landing dip, foot IK, world collision.
  - Weapon layer: moving bob, idle sway, landing dip, recoil kick, aim lock.
  - The camera follows animation during vaults and takedowns, then hands control back smoothly.
  - Converting the GASP 3P character to 1P took about 10 minutes.
- **Overgrowth, David Rosen.** The GDC 2014 Animation Bootcamp talk "An Indie Approach to Procedural Animation" (about 30 min) shows simple procedural techniques producing fluid, interactive animation from very few keyframes, using Overgrowth, Receiver and Black Shades as examples — [GDC Vault](https://gdcvault.com/play/1020049/Animation-Bootcamp-An-Indie-Approach); [Game Developer speaker list](https://gamedeveloper.com/art/2014-gdc-animation-bootcamp-speakers). Much of Overgrowth's animation is keyed poses blended procedurally — [Polycount](https://polycount.com/discussion/comment/2093086) (snippet). Rosen's *Receiver* is especially relevant as a gun-handling simulation.
- **Unity community recoil.** Spring-based weapon recoil is a long-standing Unity community pattern — [Unity forum "weapon recoil as spring"](https://forum.unity.com/threads/weapon-recoil-as-spring.543542/) (snippet).

### Inferences — concrete Unity 6 implementation recipe
These are engineering synthesis, not sourced claims.

**Layer order.** Apply each layer as a local offset on a `WeaponPivot` transform between the camera and the arms root, in `LateUpdate` after the Animator:
1. authored animation (Animator)
2. ADS blend
3. movement bob (footstep-phased)
4. aim sway / inertia (spring)
5. movement sway (spring)
6. breathing / idle noise
7. recoil (spring, pos + rot)
8. lean
9. wall-avoid lowering
10. camera = weapon recoil × k + camera-bone additive + bob × k2

**Spring.** Use a critically-damped or under-damped spring with a frame-rate independent update. Options are a semi-implicit Euler with substeps, or Ryan Juckett / Daniel Holden style closed-form damped springs.
- Per axis: `v += (-k*(x - target) - c*v) * dt; x += v * dt;`
- Use a separate spring for position (Vector3) and rotation (Euler offsets or quaternion via angular velocity).
- Expose stiffness, damping ratio and mass per weapon in a ScriptableObject. That is the "heavier weapons are stiffer/slower" lever from MW2019.

**Recoil:**
- Each shot adds an *impulse* to the spring velocities:
  - positional kick: back along −Z (about 1–3 cm), slight random X
  - rotational: pitch up (about 1–4°), random yaw (±0.5–1.5°), random roll
- Run a separate, slower **camera recoil** spring that is a fraction of the weapon recoil. Gameplay aim punch is separate and optional (Godwalker separates them).
- For full-auto, add a "climb" accumulator with recovery.
- On ADS, scale the kick down (×0.3–0.6) and bias it toward pitch.

**Bob tied to footstep phase:**
- Derive a phase from the character controller: distance travelled ÷ stride length, or the foot-plant events in locomotion clips.
- Vertical bob = |sin(phase·π)|-like with a dip on foot-plant. Lateral = sin(phase·π/2). Add roll.
- Trigger footstep audio and camera micro-dip at the same phase, so audio and visual feel are locked.
- Scale by speed/sprint and reduce strongly in ADS (×0.1–0.2).
- For bodycam, bob is larger and lower-frequency at the camera because a chest mount moves with the torso.

**Inertia when turning:**
- target = −mouseDelta/dt normalized (max 720°/s yaw, 360°/s pitch, as in the Boehm-derived system), mapped to weapon yaw/pitch/roll offsets of a few degrees.
- A spring with damping about 0.4–0.6 gives an overshoot when the turn stops.

**Wall lowering / collision avoidance:**
- SphereCast or BoxCast from the camera along the weapon's forward axis with radius ≈ barrel thickness and length ≈ weapon length + muzzle.
- If hit distance < length, blend toward a "lowered/tucked" pose (pull back, rotate pitch down or cant) by `t = 1 - hitDist/length`, through a spring.
- Block firing past a threshold (Ready or Not / Tarkov-style "weapon blocked").
- Optionally blend a hand-keyed "lowered" pose via an additive layer rather than pure transforms. It looks more human.

**Lean:**
- Rotate the camera pivot around a point near the hips/chest (not the camera) by about 10–20°, and offset laterally about 0.3–0.5 m with a spring.
- Collision-check the lean target.
- In true-first-person or bodycam, drive the spine via Animation Rigging Multi-Rotation or Damped Transform so the visible body matches.

**Breathing / idle:** low-frequency Perlin noise (0.2–0.4 Hz) on weapon pitch/yaw. Amplitude rises with stamina loss and holding breath reduces it. Keep it muscular and short (MW's warning against "ship-deck" sway).

**ADS transition:**
- Animate a pivot so the sight's rear aperture aligns with the camera center. Compute the offset from a `SightAnchor` transform per optic, rather than authoring per-optic animations.
- Lerp with a curve (ease-in-out, 0.15–0.35 s).
- Simultaneously lerp the camera FOV and reduce bob, sway and lean.
- In HDRP, render the viewmodel with a separate FOV via a custom pass or the "FPS viewmodel FOV" technique to avoid distortion, and to prevent wall clipping without moving it.

**Where to run it:**
- Simple: MonoBehaviour transform offsets in `LateUpdate`, with script execution order after the Animator.
- More robust:
  - Animation Rigging `OverrideTransform` / `MultiParent` constraints whose weights and offsets are set by script.
  - A custom `IAnimationJob` (Animation C# Jobs) in a Playables graph for thread-safe per-bone procedural offsets.
  - Animation Rigging's `Damped Transform` constraint gives cheap spring-like follow for secondary parts (slings, attachments, chest rig).

### Gaps
- I could not retrieve the actual Matt Boehm GDC talk page or title (the sreitich article credits it but has no link). It is often cited as "Overwatch first-person animation" (GDC about 2017). Verify on GDC Vault.
- No primary source was found on Ready or Not's or Insurgency Sandstorm's procedural layer internals.
- I could not confirm whether Tarkov's procedural system is fully runtime physics or authored plus procedural. The 80.lv snippet says "entirely procedural physics system" for handling and recoil, but the video was not verified.

---

## 3. Bodycam specifics: chest-mounted camera, body awareness, true first person vs arms-only

### Takeaway
Bodycam (Reissad Studio, UE5) markets a proprietary "True Body" system in which arms, torso, legs and weapon are physically connected and move as one unit. That is true first person with a full body, not floating arms. Unrecord (DRAMA, UE5) is praised for free-aim and "unrestricted hand movements" plus subtle in-camera animation. I found **no source confirming Unrecord is mocap-heavy**. For a chest-mounted view, the camera should be parented to the upper spine/chest bone of a full-body rig, with the head (and gun) moving independently of the view.

### Cited Findings
- **Bodycam:**
  - Reissad Studio is a two-person French team (Luca and Leo).
  - The game is built on Unreal Engine 5, with no HUD, and simulates combat "through the lens of a body-worn camera."
  - Early Access began 7 June 2024.
  - Its "True Body" system has arms, torso, legs and weapon physically connected and moving as one unit, aiming at movement that is "smoother, more instinctive and more natural."
  - Under pressure the character can rush moves or fumble reloads.
  - Sources: [Steam](https://store.steampowered.com/app/2406770/Bodycam/); [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game)); [GamesRadar](https://gamesradar.com/games/fps/bodycam-brings-fps-action-to-an-ultra-realistic-world-that-has-to-be-seen-to-be-believed) (snippets; this is developer marketing framing).
- **Bodycam teaser coverage.** The 16 Jan 2024 teaser showed "shooting animations," a fisheye bodycam camera and promised ragdoll physics. There are no animation pipeline details — [80.lv, Jan 2024](https://80.lv/articles/an-update-on-bodycam-a-hyperrealistic-ue5-powered-shooter-game?amp=1).
- **Unrecord:**
  - Developer DRAMA, a small studio described as three people; co-director Alexandre Spindler; Unreal Engine 5.
  - The viral April 2023 trailer was proven real-time via an Unreal editor video, and IGN found it used purchasable UE5 level assets.
  - Coverage credits a "free-aiming system with authentic animation for aiming and unrestricted hand movements" and subtle in-camera animation techniques.
  - Sources: [Wikipedia](https://en.wikipedia.org/wiki/Unrecord); [mp1st](https://mp1st.com/news/unrecord-bodycam-fps-devs-prove-gameplay-footage-is-legit-by-sharing-unreal-engine-5-editor-video); [Axios, Apr 2023](https://www.axios.com/2023/04/25/unrecord-trailer-bodycam-studio-drama-columbine); [Creative Bloq on the "optical illusion" (lens/post-processing)](https://www.creativebloq.com/news/unrecord-is-an-optical-illusion) (snippets).
- **Zenzy Lab.** An animation studio was hired to make a promo "exactly like" the Unrecord trailer. It is a marketing case study with limited technical detail — [Medium/Zenzy Lab](https://medium.com/zenzylab/making-of-unrecord-hyperrealistic-promo-for-a-first-person-shooter-5aaeb10ebce8).
- **True first person via FocalRig (2026).** The camera follows the body animation (vaults, takedowns) and returns to player control smoothly. FocalRig adds head bob, idle sway, landing dip, foot IK and world collision on the camera, and keeps motion matching and foot placement working. A 3P motion-matched character was converted to 1P in about 10 minutes — [80.lv, Aug 2026](https://80.lv/articles/true-first-person-mode-in-unreal-engine-s-game-animation-sample-project).

### Inferences
- **Rig choice:**
  - *Arms-only viewmodel* is cheap and easy to compose, with a separate FOV and no clipping, but you cannot see your legs or body.
  - *True first person / full-body* is what Bodycam markets: one full-body skeleton, with the camera attached to a bone. Shadows, legs, vests and mirrors are all correct, but it is harder to compose and suffers clipping and FOV distortion.
  - *Hybrid* (common in AAA): a full body for legs, shadow and torso (head hidden, shadow-only for the head), plus a separately rendered arms/weapon viewmodel.

  For bodycam realism with "seeing your own arms and legs," true first person or the hybrid is needed. Whichever you choose, hide the head mesh with HDRP "Shadows Only" rendering (or a shrunk head bone) to keep its shadow.
- **Chest-mounted camera math.** The camera should be a child of `Spine2/Chest`, offset forward about 10–15 cm and slightly down. Players still aim with the mouse:
  - Rotate the *spine chain* (Animation Rigging Multi-Aim or Multi-Rotation spread across Spine/Spine1/Spine2, e.g. 30/30/40%) to point the chest at the aim point.
  - Let the weapon and arms aim via Two Bone IK to a target placed along the aim ray.
  - Let the head look-at lead slightly.

  This gives the bodycam signature: the view lags and bobs with the torso, the weapon can sit off-center or even partly out of frame, and turning feels "heavy."
- **Lens and post.** Unrecord's realism is partly an optical illusion: lens distortion, motion blur, exposure and compression artifacts.
  - HDRP: Lens Distortion with a negative barrel value for fisheye, Physical Camera, and Motion Blur, plus a custom post-process for compression/noise.
  - Animation should be authored and viewed *through* that lens. Fisheye distortion exaggerates hand motion near the edges.
- **Body awareness:**
  - Foot IK, so legs are visible when looking down.
  - Procedural crouch/lean in the spine.
  - Damped Transform on vest pouches and slings.
  - Hand IK to weapon grips (Two Bone IK) so weapon sway doesn't detach the hands.
  - "Fumbles" (Bodycam's mistakes under pressure) can be authored as reload variants chosen by stress level.

### Gaps
- **"Unrecord was mocap-heavy?"** I found no source confirming or denying mocap use in Unrecord's animation. Treat it as unverified.
- No source documents how Bodycam's "True Body" is implemented technically (UE5 Control Rig? physics-driven?). The marketing copy is all that is available.
- I found no developer talks from either studio.

---

## 4. Third-person bot animation: locomotion, strafing, aim offsets, hit reactions, ragdoll, cover; motion matching status in Unity

### Takeaway
For a small Unity 6 team, the pragmatic stack is:
- Mecanim, which Unity still recommends as the default
- 2D directional blend trees for strafing locomotion
- Animation Rigging (Multi-Aim on the spine/head, Two Bone IK for the off-hand) for aim offsets
- additive hit-react layers plus active-ragdoll / ragdoll blending for deaths

Unity's new animation system (graph-based, ECS/Burst, will ship as a package) was still "targeted during the Unity 6 lifecycle" with no committed version in the latest official update I found (March 2025). Kinematica stalled at 0.8 preview. Motion matching in Unity remains third-party (MxM / Motion Matching for Unity, Motion Matching System for Unity, open-source JLPM22).

### Cited Findings
- **Unity's new animation system:**
  - Unity is "targeting the release of the new Animation System during the Unity 6 release lifecycle," with no specific version. It "will exist as a package."
  - Old and new will coexist until the new one is "production ready."
  - Features: a hierarchical layered state machine, subgraphs, custom nodes, per-bone masking, layer blending, rigging, sockets, and skeleton remapping (retargeting-like).
  - It uses ECS, Jobs and Burst, and works with GameObjects too.
  - A delay was possible.
  - Motion matching and Kinematica were not mentioned.
  - Source: [Unity Animation Status Update Q1 2025 (Eric Dziurzynski, 19–28 Mar 2025)](https://discussions.unity.com/t/animation-status-update-q1-2025-gdc-roadmap/1614718).
- **Unity roadmaps.** Unity's 2025 roadmap said "preview later in the 6.x cycle." The 2026 roadmap (Unite 2025) emphasized stability, CoreCLR and verified packages. The Unity manual still calls Mecanim the recommended system — [Digital Production, Nov 2025](https://digitalproduction.com/2025/11/26/unitys-2026-roadmap-coreclr-verified-packages-fewer-surprises/); [CG Channel, Mar 2025](https://www.cgchannel.com/2025/03/unity-unveils-its-2025-product-roadmap); [Unity 6.2 manual](https://docs.unity.cn/6000.2/Documentation/Manual/AnimationSection.html) (snippets).
- **Kinematica.** Last docs are version 0.8 (preview). It does motion matching as a nearest-neighbour search over a pose library against a desired trajectory and requires an offline build step. Older versions were flagged "might not be safe to use in production" — [Kinematica 0.8 docs](https://docs.unity3d.com/Packages/com.unity.kinematica@0.8/manual/Overview.html). I found no post-0.8 release.
- **Third-party motion matching:**
  - **MxM** ("Motion Matching for Unity") by Kenneth Claassen / Vault Break Studios — [MxM docs](https://motion-matching-for-unity.readthedocs.io/en/latest/technical-reference/).
  - **"Motion Matching System for Unity"**, Asset Store, Unity 2022+ — [Asset Store](https://assetstore-fallback.unity.com/packages/tools/animation/motion-matching-system-for-unity-257707).
  - **JLPM22/MotionMatching**, open source, an active research project listing a SIGGRAPH Asia 2025 paper — [GitHub README](https://raw.githubusercontent.com/JLPM22/MotionMatching/main/README.md).
- **Animation Rigging package:**
  - Latest docs seen are 1.3, including the Two Bone IK Constraint (a limb tip reaches a target) and Multi-Aim.
  - Multi-Aim was fixed for order-independent rotation blending (2021 changelog).
  - Forum activity runs into 2026 (e.g., Feb 2026 Two Bone IK target issues).
  - Sources: [Two Bone IK API 1.3](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/api/UnityEngine.Animations.Rigging.TwoBoneIKConstraint.html); [Constraint components](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.2/manual/ConstraintComponents.html); [changelog 1.1](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.1/changelog/CHANGELOG.html); [Unity Discussions tag](https://discussions.unity.com/tag/com-unity-animation-rigging/160202).
  - Unity's blog "advanced animation rigging: character and props interaction" covers prop/hand interaction (MultiParent, IK to props) — [Unity blog](https://blog.unity.com/es/games/advanced-animation-rigging-character-and-props-interaction).
- **Crysis 3.** Procedural recoil also runs on third-person characters with a different algorithm, via the same weapon-target-bone IK — [CryEngine docs](https://cryengine.com/docs/static/engines/cryengine-3/categories/1114113/pages/1605638) (snippet).

### Inferences — Unity bot animation recipe
- **Locomotion:**
  - Use a 2D Freeform Directional blend tree (velocity X/Z in local space) with idle at the center and walk/run rings in 8 directions. Weapon-ready strafing clips (rifle-up) are mandatory for shooters.
  - Drive the NavMeshAgent with root motion off (in-place clips, agent moves) for crowds and simplicity. Use root motion for precise vaults, cover entry and turns-in-place (with `OnAnimatorMove` syncing `agent.nextPosition`).
  - Add a turn-in-place state (±90/180) triggered when aim yaw minus body yaw exceeds a threshold.
- **Aim offsets:**
  - Option A: Mecanim's 2D blend tree of aim poses (up/down/left/right) on an upper-body Avatar Mask layer, additive. This is the classic UE "aim offset" equivalent.
  - Option B (more procedural): Animation Rigging Multi-Aim on Spine, Spine1, Spine2, Neck and Head with descending weights toward an aim target, plus Two Bone IK keeping the support hand on the foregrip.
  - Mecanim's `OnAnimatorIK` + `SetLookAtWeight` gives cheap look-at for humanoids.
- **Hit reactions:**
  - (1) Additive flinch clips per body zone (head/chest/arms/legs, front/back), played on an additive layer at a weight scaled by damage.
  - (2) Procedural impulse: a spring offset on spine bones in the hit direction (the same spring library as the FP layer).
  - (3) Partial physical animation: an active ragdoll where joints track the animated pose with ConfigurableJoint drives, and on hit you lower drive strength on the hit limb for 0.2–0.5 s. Third-party "PuppetMaster" (RootMotion) is the long-standing Unity asset for this. I did not verify its 2026 status.
- **Death:**
  - Switch to a ragdoll, initializing rigidbody velocities from animated bone velocities so momentum carries over.
  - Apply the bullet impulse at the hit bone.
  - For "get up" or smoothing, blend the pose from ragdoll back to animation over about 0.3–0.5 s (pose-snapshot blending).
  - Bodycam games emphasize ragdoll realism (Bodycam promised ragdoll physics per [80.lv](https://80.lv/articles/an-update-on-bodycam-a-hyperrealistic-ue5-powered-shooter-game?amp=1)).
- **Cover:**
  - Use a cover state machine (enter / idle low/high / peek-fire left/right/over / exit), with root motion or a warp to snap to the cover point.
  - Animation Rigging Multi-Aim handles blind-fire direction.
- **Motion matching:** for a small team in late 2026, motion matching is worth it only if you have a large mocap locomotion set. Otherwise, blend trees plus procedural layers are cheaper to maintain. Monitor Unity's new animation system package, but don't plan a 2026 production around it.

### Gaps
- I found no official Unity 2026 animation status update. The latest official one found is Q1 2025. Check whether the new animation system shipped as an experimental package in 6.3/6.4.
- I did not verify the 2026 maintenance status of MxM or PuppetMaster on the Asset Store.
- I found no source on how Ready or Not / Insurgency animate AI hit reactions.

---

## 5. Mocap options for small teams (2026)

### Takeaway
Small teams in 2026 have three tiers:
- **Stock libraries:** $30–$500 packs, the fastest to integrate.
- **Inertial suits:** Rokoko Smartsuit Pro II about $2.3–3k plus gloves about $1k. Perception Neuron about $4–6k.
- **Markerless video:** Move.ai, Rokoko Vision, Plask, MediaPipe; cheap but needs cleanup.

Cleanup typically costs 2–8× the capture time. FP arms are still best hand-keyed. Mocap pays off for third-person bots, deaths and cover.

### Cited Findings
- **MoCap Online cost guide, 17 Mar 2026:**
  - **Suits:**
    - Rokoko Smartsuit Pro II about $2,999 (19 sensors), Smartgloves about $999
    - Perception Neuron Studio about $3,999–5,999
    - Xsens MVN about $15k–25k
    - pro software $100–500/yr (Rokoko Studio included)
  - **Markerless:**
    - Move.ai from about $99/month
    - Plask free tier / Pro about $30/month
    - MediaPipe + Blender free but heavy cleanup
    - Mixamo is free but is only retargeting/auto-rig, not capture
  - **Optical studio rental:** $500–5,000/day, mid-tier $1.5–3k/day; performers $200–600/day.
  - **Stock packs:** $30–500, a 200+ clip combat pack about $150–300, a locomotion pack about $100–200, about $0.50–3 per clip.
  - **Cleanup:** 2–8× raw capture time, editor $75–150/hr, a 200-clip day means 50–200 h of cleanup. Retargeting a pack takes 30 min to a few hours. Their example: Rokoko capture + cleanup about 20 h vs pack retarget about 4 h.
  - Source: [MoCap Online cost guide (vendor source, biased toward packs)](https://mocaponline.com/blogs/mocap-news/motion-capture-cost-guide).
- **Rokoko pricing.** Studio software has a free tier. Create Basic (paid monthly) includes Vision AI video processing at 600 s/month. An "Indie Creator Bundle" (suit + gloves + face) saves up to 30% — [Rokoko pricing](https://rokoko.com/pricing/); [Indie bundle](https://rokoko.com/mocap/indie-creator-bundle) (snippets). Third-party price reports for the Smartsuit Pro II vary ($2,295 / $2,499 / ~$2,999), so confirm on rokoko.com.
- **Move.ai pricing is inconsistent across sources.** Reports include pay-per-second (~$0.012/s), $20/month, ~$99/month, and Move One consumer at $15/month with Move Pro priced per-minute or per-project (May 2026 guide) — [youngju.dev May 2026](https://www.youngju.dev/blog/culture/2026-05-16-ai-motion-capture-animation-2026-move-ai-cascadeur-deepmotion-wonder-studio-rokoko-plask-animatediff-runway-deep-dive.en); [Film Threat](https://filmthreat.com/features/best-ai-motion-capture-tools-for-independent-filmmakers/) (snippets). Check move.ai directly.
- **Vendor guides.** Xsens published a "best motion capture solutions for indie game developers in 2026" guide (vendor source) — [Xsens](https://www.xsens.com/resources/best-motion-capture-solutions-for-indie-game-developers-in-2026). Rokoko published an Xsens vs Rokoko comparison (vendor source) — [Rokoko](https://www.rokoko.com/insights/xsens-vs-rokoko-honest-motion-capture-comparison-for-creators).
- **Mono-video capture in Unreal.** Epic's MetaHuman supports animation capture from mono video — [Epic docs](https://dev.epicgames.com/documentation/metahuman/metahuman-animation-from-mono-video-capture-in-unreal-engine). This is relevant only if you use UE as a capture/retarget tool and export.

### Inferences
- **Recommended small-team pipeline for a Unity 6 bodycam shooter:**
  1. **Bots:** buy a military/rifle locomotion + cover + death pack (MoCap Online, or Asset Store packs like Kevin Iglesias / RamsterZ / "Rifle Animset"). Retarget through Unity Humanoid. Humanoid retargeting works well for bodies but loses finger and prop precision, so fix weapon-hand alignment with Animation Rigging Two Bone IK at runtime.
  2. **Custom 3P moves** (bespoke breaches, arrests, surrender, door kicks; Ready or Not-style SWAT verbs): capture with markerless video (Rokoko Vision / Move.ai, one camera or two phones), or rent a suit. Clean in Blender: the decimate-F-curves / smooth-keys workflow, fixing foot sliding with IK locks, re-baking to the export skeleton.
  3. **FP arms/weapons:** hand-key in Blender or Maya on a dedicated FP rig with a camera bone, using filmed self-reference (airsoft/replica handling) and range footage.
  4. **Free sources:** the CMU Graphics Lab mocap database (free BVH, needs heavy cleanup and retarget) and Mixamo (free, but generic/arcadey, no weapon-specific realism, licensing fine for games). Use them for prototypes and background NPCs only.
- **Cleanup tools:** Blender is free and was used for Ready or Not FP rigs and pro revolver sets. MotionBuilder remains the industry standard for mocap editing and retargeting but costs a subscription. Cascadeur, which offers physics-based posing/AutoPhysics and an indie tier, is a good middle ground for making hand-keyed or cleaned mocap feel weighty. Its 2026 pricing was not verified.
- **Budget reality.** Per the vendor guide, retargeting packs is about 5× cheaper in hours than self-capture. Self-capture only when you need specific actions that no pack has.

### Gaps
- I could not confirm official 2026 Move.ai pricing. Sources conflict.
- I did not verify Rokoko Vision's current free-tier limits beyond the snippet (600 s/month on Create Basic).
- I did not verify CMU, Mixamo and Cascadeur details (license terms, 2026 pricing) with fetched sources in this session. Those statements in the Inferences come from general knowledge.
- I found no data on phone-based mocap accuracy for weapon handling specifically.
