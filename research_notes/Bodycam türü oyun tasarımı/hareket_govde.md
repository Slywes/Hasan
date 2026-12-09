# Player Movement and Body Presence in Realistic First-Person / Bodycam Shooters

Scope: Bodycam (Reissad Studio), Unrecord (DRAMA Studio), Ready or Not, Ground Branch, Escape from Tarkov, Insurgency: Sandstorm, Arma 3 / Arma Reforger, Squad. Target: numeric reference values for an original Unity bodycam-style game.

Reliability legend used throughout:
- **[measured/community]** = number published by a community wiki, clan manual or fan post (not official).
- **[official/dev]** = developer forum, patch note or developer blog.
- **[ESTIMATE]** = my own engineering estimate or general knowledge, NOT from a cited source. These appear only under "Inferences" and must be treated as starting points for tuning, not facts.

Research note: several primary pages could not be fetched (Tarkov Fandom wiki returned HTTP 402; Bohemia Community Wiki pages for Arma 3 Stamina and Infantry Controls returned HTTP 403). Values from those pages are therefore missing or come only from search snippets.

---

## 1. Movement speeds, acceleration/momentum, turning inertia, stamina, jump/vault/mantle

### Takeaway
The genre clusters around: slow/tactical walk about 1.3-1.4 m/s, combat/tactical pace about 2.5-3.3 m/s, jog/run about 3.8-3.9 m/s, sprint about 5.0-5.9 m/s. Speed is commonly modulated by carried weight, and the "heavy" feel comes mostly from acceleration/inertia and stamina rather than from low top speed (Tarkov's inertia system, Insurgency's weight-driven acceleration/deceleration). Ready or Not has no sprint at all.

### Cited Findings

**Arma 3 (fixed, discrete speed states)**
- Arma 3 human targets "only have a few predetermined movement speeds": Full Sprint 5.0 m/s; Running 3.9 m/s; Combat Pace gun up 3.0 m/s; Combat Pace gun down 2.8 m/s; Walking gun down 1.4 m/s; Walking gun up 1.35 m/s. Method of measurement not stated. [measured/community] — [UNITAF Force Manual, "Moving targets: calculation"](https://future.unitedtaskforce.net/handbook/block/607/moving-targets-calculation)
- A 2013 BI forum thread reports standing tactical pace was sped up to 11 km/h (about 3.06 m/s) and crouched tactical pace was 9 km/h (about 2.5 m/s). Predates later patches; may be outdated. [official/dev-era forum, via search snippet] — [BI Forums, "Movement speed tweaking"](https://forums.bistudio.com/topic/144224-movement-speed-tweaking/)
- Official field manual: pressing C moves "more slowly and silently in combat pace"; tactical pace is best for moving slowly while keeping a steady aim (i.e., a dedicated slow, aim-stable gait). [official, via search snippet; page itself returned 403] — [Arma 3 Field Manual - Infantry Controls](https://community.bistudio.com/wiki/Arma_3_Field_Manual_-_Infantry_Controls)
- Arma 3 has a dedicated Stamina system page (fatigue, load affecting sway); page could not be fetched (403), so no numbers. — [Arma 3 Stamina (BI wiki)](https://community.bistudio.com/wiki/Arma_3_Stamina)

**Arma Reforger**
- Standard infantry jog about 3.8 m/s, sprint about 5.5 m/s; past roughly 55 kg carried weight there is a sharp drop in movement speed. [server-host blog, secondary; treat as approximate] — [XGamingServer, Arma Reforger Stamina & Weight Guide](https://xgamingserver.com/blog/arma-reforger-stamina-weight-guide/)
- A Reforger workshop mod ("AFO Combat Jog") states typical rifleman/assaulter loadouts can move "toward approximately 3.8 m/s" with the mod, implying a dedicated combat jog gait is something players wanted added. [mod page] — [AFO Combat Jog, Reforger Workshop](https://reforger.armaplatform.com/workshop/6A5A73518F5C8B9B)

**Squad**
- 2018 community mechanics post: walk max 3.3 m/s, sprint max 5.9 m/s; soldiers have 100 stamina points "similar to health". Old (2018); not verified against current builds. [measured/community] — [r/joinsquad "Squad game mechanics post" (mirror)](https://reddit.rtrace.io/r/joinsquad/comments/7xeh9g/squad_game_mechanics_post)
- Squad players complained movement felt slow; a defender argued equal, not-too-fast speed and finite stamina "limited how far you could run" — i.e., stamina is a deliberate pacing tool. — [Steam discussion, Squad](https://steamcommunity.com/app/393380/discussions/6/1746720717342613215)

**Escape from Tarkov**
- Three base speed modes: default walk, slow walk (Caps Lock toggle) and sprint (Shift); mouse wheel steps speed in small increments (continuous speed control). — [Gamepressure, EFT controls](https://www.gamepressure.com/escape-from-tarkov/controls/zccf12); [GameSpot controls guide](https://www.gamespot.com/articles/escape-from-tarkov-guide-for-controls-and-hotkeys/1100-6472601/)
- Sprinting drains stamina and is the noisiest gait. — [Gamepressure, starting tips](https://www.gamepressure.com/escape-from-tarkov/starting-tips/zacf0a)
- Overweight effect triggers around 26 kg and affects movement speed and acceleration. [guide site; thresholds have changed across patches] — [Gamepressure, starting tips](https://www.gamepressure.com/escape-from-tarkov/starting-tips/zacf0a)
- Strength skill: +0.4% movement and sprint speed per level, +20% at Elite. — [EFT Fandom wiki, Strength](https://escapefromtarkov.fandom.com/wiki/Strength)
- Inertia system was introduced in patch 0.12.12 (alongside Lighthouse map and VOIP). — [Gamepressure newsroom, 0.12.12](https://www.gamepressure.com/newsroom/escape-from-tarkov-patch-01212-adds-new-map-and-voip/z03dd5)
- Inertia effects: speed drops when direction changes frequently; recovering movement after jumping from height takes longer; equipment weight affects crouching/standing; heavier loads need more effort to reach full speed or to stop. — [The Nerd Stash, "What is inertia in EFT"](https://xk29r8zq-origin.thenerdstash.com/what-is-inertia-in-escape-from-tarkov)
- Exact m/s values for Tarkov gaits were NOT found (wiki fetch blocked).

**Insurgency: Sandstorm**
- Movement speed is largely influenced by stamina and weight, and weight influences acceleration, deceleration, friction, slide speed and lean speed; lighter characters move faster in general. [community wiki] — [Insurgency Fandom, Game Mechanics](https://insurgency.fandom.com/wiki/Game_Mechanics)
- Developer (New World Interactive) on Xbox Wire: "you can definitely sprint, but it'll cost you a lot in accuracy" and you are more likely to give away your position; sprinting drains stamina which affects weapon sway. [official/dev] — [Xbox Wire, "Creating immersion and intensity in Insurgency: Sandstorm"](https://news.xbox.com/en-us/2021/09/13/creating-immersion-and-intensity-in-insurgency-sandstorm/)

**Ready or Not**
- No sprint command; speed depends on loadout (armor weight) and readiness stance; Low Ready vs Ready toggled with Space (PC). Heavier armor significantly lowers speed. — [Gameranx, "Ready or Not: can you run?"](https://gameranx.com/features/id/544621/article/ready-or-not-can-you-run/)
- A popular speed-controller mod exposes separate speeds for base movement, low ready, crouching, walking, leaning, side strafing and backwards strafing — showing the game internally uses distinct per-state/per-direction speed multipliers (strafe and backpedal slower than forward). The author notes speed also feeds ADS sway. — [Nexus Mods, Ready or Not mod 3987](https://www.nexusmods.com/readyornot/mods/3987)
- A SteamDB patch snippet mentions "walk 190 to 270, run 400 to 550" (Unreal cm/s) but the snippet did not name the game, so it is NOT attributed here.

**Bodycam (Reissad)**
- Reviewer: "Movement feels weighty"; also "Movement can feel clunky" and "Movement and animations can feel clunky at times." — [GamingBolt, Bodycam Early Access Review](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)
- Small objects (desks, debris, small steps) can halt the player unexpectedly, attributed to body and camera not lining up. — [summary of reviews returned for Bodycam; see Indie-Games.eu review](https://www.indie-games.eu/?p=38945)

### Inferences
- [ESTIMATE] A defensible Unity baseline matching the genre cluster: slow walk 1.3 m/s, walk/tactical 2.5-3.0 m/s, jog 3.8 m/s, sprint 5.0-5.5 m/s; crouch walk about 60-70% of walk (Arma's 9 vs 11 km/h ratio = 0.82 for tactical crouch; many games go lower), prone crawl about 0.5-0.8 m/s. Strafe about 85-90% and backpedal about 60-75% of forward, consistent with RoN exposing separate strafe/back speeds.
- [ESTIMATE] Acceleration: real humans reach jog speed in roughly 0.4-0.7 s; a "weighty" feel is usually acceleration 6-10 m/s^2 and deceleration somewhat higher (10-14 m/s^2) so stops feel controlled, scaled down by carried weight (Tarkov/Insurgency both scale accel/decel with weight).
- [ESTIMATE] Turning inertia: Tarkov-style direction-change penalty can be implemented as temporarily reducing max speed proportional to the angle between current velocity and desired direction (e.g., 180-degree reversal briefly drops to 30-50% speed).
- Squad's 100-point stamina model and Insurgency's "stamina -> sway" link suggest stamina should primarily affect aim stability and sprint availability rather than hard-stopping the player.

### Gaps
- No verified m/s values for Tarkov, Ground Branch, Insurgency: Sandstorm, Ready or Not, Bodycam or Unrecord gaits (wiki pages blocked; no official tables found).
- No numeric acceleration/deceleration curves for any title.
- Jump/vault/mantle: no numeric data found (jump heights, vault max obstacle height). Tarkov added vaulting in later patches but details were not retrieved.
- Tarkov stamina numbers (Endurance page) could not be fetched (HTTP 402).

---

## 2. Leaning, freelean and stance system

### Takeaway
Two lean paradigms exist: binary/keyed full lean (Q/E in Ground Branch, Insurgency, RoN, Bodycam) and analog/incremental lean (Tarkov Alt+A/D partial lean that holds position). Tarkov and Arma offer continuously adjustable stance heights between stand and crouch. Insurgency explicitly makes lean speed depend on carried weight. Exact lean angles/offsets were not published for any title.

### Cited Findings
- Tarkov: holding Left Alt + A/D gives a gradual lean so you can peek partway; the slow lean holds the position reached; Q/E returns upright / full lean. — [GameSpot EFT controls guide](https://www.gamespot.com/articles/escape-from-tarkov-guide-for-controls-and-hotkeys/1100-6472601/); [Prima Games EFT controls](https://primagames.com/tips/escape-from-tarkov-complete-controls-guide)
- Tarkov: holding C + mouse scroll smoothly changes posture between standing, crouching (and prone) — multiple "walk pose" heights to match cover height. — [Gamepressure EFT controls](https://www.gamepressure.com/escape-from-tarkov/controls/zccf12); [beginner controls gist](https://gist.github.com/xXPhenomXx/f6fce8b49b247a1c3fc6e9c9511e8c4b)
- Tarkov: overhead blind fire (W + Left Alt) is a separate pose, not an overhead lean. — [GameSpot EFT controls guide](https://www.gamespot.com/articles/escape-from-tarkov-guide-for-controls-and-hotkeys/1100-6472601/)
- Ground Branch: leaning implemented early on Q/E with stated intent to polish per community feedback; a later hotfix ("Build Update #035: Leaning vs. Running Hotfix") addressed a lean-while-running issue introduced in V1032.1. — [Ground Branch Build Update #035](https://groundbranch.com/2022/03/30); [Ground Branch build-update archive](https://groundbranch.com/category/build-update/page/2)
- Ground Branch known issue (older build): prone stance did not conform to terrain angle; right foot "hovers" while walking/running with a primary weapon (illustrates full-body foot-placement pitfalls). — [Ground Branch build-update archive](https://groundbranch.com/category/build-update/page/2)
- Insurgency: Sandstorm lean speed is affected by weight (heavier = slower lean); default lean keys Q/E. — [Insurgency Fandom, Game Mechanics](https://insurgency.fandom.com/wiki/Game_Mechanics)
- Ready or Not internally has a separate leaning movement speed (moving while leaned is slower), exposed by a speed mod. — [Nexus Mods RoN mod 3987](https://www.nexusmods.com/readyornot/mods/3987)
- Bodycam reviewer: "The peeks around the corners feel right, especially when leaning in." — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)
- Arma-community feature request (BI feedback tracker) for a lean bind that works like freelook: hold the bind and move the mouse to set lean amount — the "mouse freelean" concept. — [BI Feedback Tracker T67855](https://feedback.bistudio.com/T67855)
- Unity asset "FP Motion" documents a lean motion-effect component (reference implementation for Unity). — [FP Motion docs, Lean](https://unfinishedstudios1.gitbook.io/fp-motion/components/motion-effects/lean)

### Inferences
- [ESTIMATE] Typical genre lean: camera roll 10-20 degrees, lateral camera/pivot offset 0.30-0.45 m, lean-in time 0.15-0.30 s (weight-scaled). Pivot the lean at the pelvis/spine (not the camera) so the head arcs outward and slightly down; this is what makes a peek expose head+shoulder realistically.
- [ESTIMATE] Implement analog lean as a float in [-1,1] driven by (a) Q/E to target ±1, (b) Alt+A/D incremental steps that hold, (c) optional Alt+mouse-X freelean. Clamp by a capsule/sphere cast toward the lean side so the head cannot clip into walls.
- [ESTIMATE] Adjustable stance: a continuous height value (e.g., 5-7 steps between stand and crouch via C+scroll), with crouch at about 65-70% of standing eye height. Lean while crouched should use a smaller lateral offset.
- Weight-scaled lean speed (Insurgency) and slower move-while-leaned (RoN) are cheap ways to add "body mass" to leaning.

### Gaps
- No published numeric lean angles, lateral offsets or peek speeds for any of the eight titles.
- Ground Branch freelean specifics (whether it is mouse-driven or keyed increments) not confirmed by any retrieved source.
- Arma 3 stance-adjust step count (Ctrl+W/S high/low stances) not retrieved due to 403.

---

## 3. Character height and eye height; chest bodycam vs head camera

### Takeaway
Real anthropometry puts the 50th-percentile US adult male's standing eye height at about 1.64 m (stature about 1.75 m), roughly 11-12 cm below the top of the head. A real chest-mounted bodycam sits much lower than eye level; genre games appear to keep the gameplay camera near eye/head height and simulate the bodycam look via lens/FOV/sway, but no game published its camera height.

### Cited Findings
- US adults (Ergonomics Center of NC summary tables): Stature 50th percentile 69.09 in (1.755 m) male / 64.02 in (1.626 m) female; Eye height 50th percentile 64.57 in (1.640 m) male / 59.72 in (1.517 m) female; male 5th-95th eye height 60.47-69.02 in (1.536-1.753 m). Column sex assignment inferred from standard table layout. — [NCSU Ergonomics Center, Anthropometric Summary Data Tables](https://www.ergocenter.ncsu.edu/wp-content/uploads/sites/18/2017/09/Anthropometric-Summary-Data-Tables.pdf)
- NASA-derived table (DoD DENIX): male eye height 50th about 64.7 in (1.64 m), SD 2.4 in. — [DENIX Anthropometric Guidelines](https://www.denix.osd.mil/ergo-wg/denix-files/sites/58/2016/04/AnthropometricGuidelines.doc)
- Sitting eye height (above seat) male 50th about 31.65 in (0.80 m) (ANSUR II summary). — [NCSU Ergonomics Center tables](https://ergocenter.ncsu.edu/wp-content/uploads/sites/358/2026/02/01-Anthropometry-Summary-Tables.pdf)
- NIOSH publishes law-enforcement-officer (LEO) specific anthropometry (relevant if modelling police officers with gear). — [NIOSH LEO anthropometry](https://cdc.gov/niosh/data/datasets/rd-1081-2024-0/files/LEO-anthropometry-detailed-measurements_NIOSH_508Compliant.pdf)
- Unity developers discuss proper Cinemachine camera placement on a full-body first-person model (common issue: camera inside head mesh / wrong height). — [Unity Discussions](https://discussions.unity.com/t/proper-cinemachine-camera-placement-on-full-body-first-person-model/1590365)

### Inferences
- [ESTIMATE] For an officer of about 1.78-1.80 m: standing eye about 1.66-1.68 m; crouch (deep, one knee or squat) eye about 1.05-1.20 m; prone eye about 0.30-0.40 m. A chest/sternum-mounted camera on such a person sits at about 1.30-1.45 m, i.e., 25-35 cm below the eyes.
- [ESTIMATE] Putting the gameplay camera at true chest height makes players feel short and makes cover heights read wrong (waist-high cover blocks the view). Practical compromise used by the genre's look: keep the camera at about eye/forehead height (1.60-1.70 m) or at most 5-10 cm lower, and sell the "chest cam" with wide FOV (about 90-110 horizontal equivalent / fisheye lens distortion), barrel distortion, the weapon held low in frame, and the torso/arms reacting with a delay (see Unrecord, section 4).
- [ESTIMATE] Unity CharacterController: height 1.80 m, center 0.90 m, radius 0.3-0.35 m, camera local Y about 1.62-1.68 m; crouch height about 1.10-1.20 m.
- "Feeling short" also comes from too-narrow FOV and too-slow speed relative to door/corridor scale; real door 2.0-2.1 m, corridor 1.2-1.5 m [ESTIMATE].

### Gaps
- No published camera heights for Bodycam, Unrecord, Ready or Not, Ground Branch, Tarkov, Insurgency, Arma or Squad.
- No source on how specific games avoid "feeling short."
- No crouch/kneel/prone eye-height anthropometric data found (only standing and sitting).

---

## 4. Full-body awareness vs floating arms; camera attachment

### Takeaway
"True first person" = camera driven by an animated full body (camera on/under the head bone), as in Mirror's Edge; it adds presence but causes head-bob/motion-sickness and collision/clip problems, mitigated by damping the camera toward the head bone and authoring locomotion with a stable head. Unrecord's signature is a camera that reacts to chest/hand motion with a delay rather than a rigid view.

### Cited Findings
- "True First Person" is also called "Body Awareness": camera attached to an animated body instead of a floating camera; Mirror's Edge cited as example. In that UE4 implementation "the camera is attached to the head, which means the body animation drives it"; camera position/rotation is never set directly. Chain: PlayerController -> Character -> Mesh -> AnimBlueprint -> Camera. — [Game Developer, "True First Person Camera in Unreal Engine 4"](https://www.gamedeveloper.com/programming/true-first-person-camera-in-unreal-engine-4)
- Same article: aim offset with 10 one-frame additive poses (mesh space); pitch clamped to ±(90 - threshold) degrees, yaw clamped to ±91 degrees relative to body; a one-frame camera lag bug arose because the character ticks after the AnimInstance (fixed by updating camera data at end of PlayerController tick); during montages, control pitch is interpolated back to 0 at 300 deg/s to avoid doubled head rotation. — [Game Developer](https://www.gamedeveloper.com/programming/true-first-person-camera-in-unreal-engine-4)
- Same article on motion sickness: keep the head steady in looping walk/run animations; use an aim/look-at constraint so the head looks at a distant fixed point; add extra body motion in code as a player-toggleable option. Also notes separate arms/body meshes make full-body actions (e.g., landing recoveries) hard to keep in sync. — [Game Developer](https://www.gamedeveloper.com/programming/true-first-person-camera-in-unreal-engine-4)
- Developer forum practice: parenting the camera straight to a head socket introduced a lot of head bob; fixes were to offset the camera with a tolerance so small head movements are ignored, or damp the camera so it "chases" the head bone; author first-person animations keeping the head bone flat in Z with controlled rotation. — [Unreal forums, true first person](https://forums.unrealengine.com/t/true-first-person-in-blueprint-how-to-make-true-first-person/304371); [Unreal forums, FPP/TPP with full body](https://forums.unrealengine.com/t/fpp-tpp-with-full-body/457182.md); [GameDev.net, ways to set up true first person](https://gamedev.net/forums/topic/669278-ways-to-setup-true-first-person-viewpoint/)
- Unrecord reveal coverage: the camera follows the hands' motion on a delay "as if genuinely responding to movements of the chest"; The Long Dark creator Raphael van Lierop noted head movement and aiming appeared to work separately ("only possible in VR"). Developers said movement/gunplay aim to feel as realistic as possible while playing like a traditional FPS, with accessibility/camera options planned for motion sickness. (Search summary of reveal coverage; specific outlet per claim not pinned.) — [PC Gamer, Unrecord noclip video](https://www.pcgamer.com/unrecord-dev-posts-noclip-video-to-prove-the-realistic-bodycam-fps-isnt-fake); [Galaxus, "A game that looks almost uncomfortably realistic"](https://www.galaxus.de/en/page/a-game-that-looks-almost-uncomfortably-realistic-27450); [Kotaku](https://kotaku.com/bodycam-fps-police-shooting-unrecord-unreal-engine-1850358473)
- Bodycam: "your weapon moves slightly independently of your view and sways when aiming down sights"; teammates' animation "janky"; on death "you simply watch as the body slumps to the floor before the feed is lost" (camera stays on the body through death). — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)
- Bodycam: collisions with small props attributed to body and camera not lining up. — [Indie-Games.eu review](https://www.indie-games.eu/?p=38945)
- A commercial UE "Realistic First Person Controller" used to recreate the bodycam look lists: smooth camera rotation and rotation delay, smooth movement, 75 customisation parameters, 7 camera shakes, bodycam lens effect, interactive vignette, VHS effect, dynamic crouch/run. — [80.lv](https://80.lv/articles/developer-recreates-bodycam-game-using-realistic-first-person-controller)
- Ground Branch foot "hover" known issue shows full-body leg animation must sync with stride/IK. — [Ground Branch build-update archive](https://groundbranch.com/category/build-update/page/2)

### Inferences
- [ESTIMATE] Recommended Unity setup for a bodycam game: full-body character (shadow-casting, legs visible when looking down) with head/neck hidden or scaled to 0 for the owner camera; camera on a separate rig that follows a "chest/head anchor" bone via critically-damped spring (position lag about 0.05-0.10 s, rotation lag small), not hard-parented. Weapon/arms positioned by IK with their own sway so the weapon lags the view (Bodycam/Unrecord behavior).
- [ESTIMATE] Use near clip plane about 0.03-0.05 m and render arms/weapon on a separate layer or with a custom FOV only if not using a true full-body; with true full-body, avoid separate FOV to keep body and arms consistent.
- Keep collision decisions on the capsule, not the animated body, to avoid Bodycam's "stuck on small desks" complaint; add step offset about 0.3-0.4 m [ESTIMATE].

### Gaps
- No official technical breakdown from Reissad (Bodycam) or DRAMA (Unrecord) on camera attachment (head vs chest bone, damping values).
- No retrieved GDC talk on full-body awareness (Mirror's Edge, Battlefield, Star Citizen) — search did not surface one.
- Which of Tarkov/Ground Branch/RoN/Insurgency use true full body vs separate arms not confirmed by retrieved sources.

---

## 5. Head bob, footstep cadence, camera motion, surface sounds, motion sickness mitigation

### Takeaway
Motion sickness is the dominant criticism of the bodycam perspective; camera roll/tilt during strafing and looking, plus shaking camera and swaying gun, are named triggers. Mitigation in practice = camera-shake toggle (Bodycam) and planned accessibility camera options (Unrecord), plus steady-head animation authoring.

### Cited Findings
- Bodycam player (itch.io): quit after two minutes because "the camera tilt when looking around or strafing gave me motion sickness"; developer replied they would consider more control options and pointed to the camera-shake toggle in settings. — [itch.io post](https://itch.io/post/9582658)
- Bodycam: "the perspective doesn't exactly help those prone to motion sickness." — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)
- Bodycam: shaking camera and swaying guns "might overwhelm certain people" and may not be easily resolved. — [SuperJump Magazine](https://www.superjumpmagazine.com/bodycams-unique-perspective-demands-your-attention/)
- Bodycam: camera has slight lens flares and heavy light emphasising dirt on the lens. — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)
- Unrecord developers said accessibility options and adjustable camera settings would be implemented to reduce motion sickness. — [PC Gamer](https://www.pcgamer.com/unrecord-dev-posts-noclip-video-to-prove-the-realistic-bodycam-fps-isnt-fake) (via search summary)
- True-first-person guidance: keep head steady in loops; head look-at a distant point; extra body motion as an opt-in toggle. — [Game Developer](https://www.gamedeveloper.com/programming/true-first-person-camera-in-unreal-engine-4)
- Tarkov sprint is the noisiest gait (gait-dependent footstep loudness). — [Gamepressure](https://www.gamepressure.com/escape-from-tarkov/starting-tips/zacf0a)

### Inferences
- [ESTIMATE] Human walking cadence is about 1.7-2.0 steps/s at 1.3-1.4 m/s (stride about 0.7-0.8 m), running about 2.6-3.0 steps/s. Drive head-bob and footstep events from distance travelled / stride length (or from animation foot-plant events), not a fixed timer, so cadence matches speed.
- [ESTIMATE] Head-bob amplitude: vertical about 1-2 cm walking, 3-5 cm sprinting; lateral about half of vertical; roll 0.5-1.5 degrees max. Expose: Head Bob (0-100%), Camera Shake (0-100%), Camera Tilt/Roll on strafe (on/off), Weapon Sway (0-100%), Motion Blur, FOV slider, Lens Distortion intensity, and a "stable horizon" option.
- [ESTIMATE] Footsteps: surface via physics material/tag raycast at foot-plant; 4-8 variations per surface, pitch ±5%, gait-scaled volume (crouch quieter, sprint loudest as in Tarkov), plus gear rattle layer scaled by load.

### Gaps
- No numeric head-bob amplitudes, cadence values or surface lists found for any title.
- No source detailing the full accessibility menus of Bodycam, Unrecord or RoN.

---

## 6. Freelook, turn-rate limits, mouse smoothing/acceleration

### Takeaway
Freelook (look without turning body/weapon) is a standard genre feature (Tarkov, Arma). Some bodycam builds use camera rotation delay/smoothing for the look; true first-person implementations clamp head yaw relative to the body (about ±90 degrees).

### Cited Findings
- Tarkov freelook binding is reported inconsistently: hold middle mouse button vs "Mouse Wheel Down" (sources conflict; check in-game). — [Prima Games](https://primagames.com/tips/escape-from-tarkov-complete-controls-guide); [GameSpot](https://www.gamespot.com/articles/escape-from-tarkov-guide-for-controls-and-hotkeys/1100-6472601/)
- BI feedback request models freelean on the freelook hold-and-move-mouse paradigm (freelook is the established Arma pattern). — [BI Feedback Tracker T67855](https://feedback.bistudio.com/T67855)
- True-first-person example clamps yaw at ±91 degrees relative to the body and pitch at ±(90 - threshold). — [Game Developer](https://www.gamedeveloper.com/programming/true-first-person-camera-in-unreal-engine-4)
- Bodycam-recreation controller features "smooth camera rotation" and "camera rotation delay". — [80.lv](https://80.lv/articles/developer-recreates-bodycam-game-using-realistic-first-person-controller)
- Bodycam weapon moves slightly independently of the view (a weapon-lag / deadzone style). — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)
- Unrecord: observers noted head and aim appear decoupled. — [Galaxus](https://www.galaxus.de/en/page/a-game-that-looks-almost-uncomfortably-realistic-27450) (via search summary)

### Inferences
- [ESTIMATE] Freelook: hold Alt; yaw ±100-120 degrees, pitch ±60-70 degrees relative to body; on release, return over 0.15-0.25 s; disable fire or keep weapon pointing forward.
- [ESTIMATE] Mouse: use raw input, no OS acceleration; keep mouse-to-camera 1:1. Express "weight" through weapon sway/lag behind the camera, not through camera smoothing, because camera smoothing/delay is a common motion-sickness and aim-frustration source. If a "bodycam delay" is used, make it a slider defaulting low (e.g., 0-40 ms).
- [ESTIMATE] Optional turn-rate limit only for sprint (e.g., max 180-270 deg/s while sprinting) and when heavily loaded; never cap ADS turn rate hard.

### Gaps
- No official data on mouse smoothing defaults or turn-rate caps in any of these titles.
- Ground Branch, RoN and Insurgency freelook implementations not documented in retrieved sources.

---

## 7. Reviewer/player praise and criticism of movement feel

### Takeaway
Praise centres on "weighty", tense, cautious movement and well-feeling corner peeks; criticism centres on clunky animation, getting stuck on small geometry, motion sickness from camera tilt/shake, and (for Tarkov inertia, Squad) movement feeling sluggish.

### Cited Findings
- Bodycam praise: "Movement feels weighty, and tensions are high as you navigate each corner like it's your last"; perspective "impacts movement and weapon aiming in unique ways"; "The peeks around the corners feel right". — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)
- Bodycam criticism: "Movement and animations can feel clunky at times"; janky teammate animation. — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)
- Bodycam criticism: halting on desks/debris/small steps. — [Indie-Games.eu](https://www.indie-games.eu/?p=38945)
- Bodycam motion sickness from camera tilt while looking/strafing. — [itch.io](https://itch.io/post/9582658)
- Bodycam early Steam reception about 50% and accusations of copying Unrecord/using same asset pack (context for reception, not movement). — [Windows Central](https://www.windowscentral.com/gaming/bodycam-which-seems-to-be-ripping-off-another-game-is-getting-hammered-by-early-reviews)
- Tarkov inertia: streamers criticised it (summit1g: it "feels like dogs**t"; Dr Disrespect: inertia added more weight to walking, strafing, turning and jumping, a major gripe). — [Sportskeeda](https://www.sportskeeda.com/esports/feels-like-dogs-t-summit1g-voices-opinion-adding-inertia-escape-tarkov); [Dexerto](https://www.dexerto.com/escape-from-tarkov/dr-disrespect-biggest-gripe-escape-from-tarkov-1746307/)
- SPT (single-player Tarkov) mod removes "modern movement that has inertia, and other hidden values that made the game way slower" — demand for snappier movement persists. — [SPT Forge, Old Tarkov Movement (No Inertia)](https://forge.sp-tarkov.com/mod/1895/old-tarkov-movement-no-inertia)
- Squad: players called movement slow; defenders valued equal pacing and finite stamina. — [Steam discussion](https://steamcommunity.com/app/393380/discussions/6/1746720717342613215)
- Reforger players made a "combat jog" mod to add a mid-speed gait. — [AFO Combat Jog](https://reforger.armaplatform.com/workshop/6A5A73518F5C8B9B)
- Insurgency devs frame sprint as a deliberate risk/accuracy trade-off. — [Xbox Wire](https://news.xbox.com/en-us/2021/09/13/creating-immersion-and-intensity-in-insurgency-sandstorm/)

### Inferences
- Players accept slow top speeds if (a) there is a useful mid-speed "combat jog" gait, (b) responses to input are immediate (inertia should affect top speed and direction changes, not input latency), and (c) small geometry does not snag them.
- Weight should be conveyed through weapon/arm lag, footstep/gear audio and sway; heavy camera roll/shake should be opt-in given repeated motion-sickness complaints.
- For a single-player bodycam game, offering an "inertia strength" slider would sidestep the Tarkov-style split between immersion fans and snappiness fans [ESTIMATE/design suggestion].

### Gaps
- No retrieved in-depth reviews of Ground Branch, Ready or Not or Insurgency movement feel specifically.
- Unrecord is unreleased (release date still unknown per coverage), so there is no player feedback on its actual movement.
