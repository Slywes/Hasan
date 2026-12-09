# Four crafts for a realistic tactical / bodycam-style multiplayer FPS: level design, game design, VFX, UI/UX (applied to the "metro construction site" bot TDM map, Unity 6 HDRP)

Research date: 2 December 2026. About 20 tool calls (searches and page fetches). Each fact has an inline source. Anything without a source is marked as an inference or listed under Gaps. Several primary pages, such as Valve's Deathmatch Map Design Theory wiki, returned 403 and were read only through search snippets. Those points are flagged.

---

## 1. Level design for a competitive / tactical FPS (lanes, chokepoints, sightlines, cover, spawns, metrics, CQB, metro maps)

### Takeaway
Competitive layouts follow a small set of rules. Use 2–3 lanes. Keep few entries per contested area ("less is more"). Draw a clear line of scrimmage between the sides. Cluster spawns per team, out of sight of the enemy but close enough to find a fight quickly. Base all scale on fixed player metrics. In Unity terms: halls at least 2 m wide, doors about 1.25 × 2.5 m, walls about 3 m, stairs at about 32° with landings every 12–16 steps. Battlefield's Operation Metro is both the template and the warning for a metro map: three lanes plus tight chokepoints became a famous "meat grinder" that players loved and also hated for stalemates. Its successor added flank routes.

### Cited Findings

**Lanes, chokepoints, line of scrimmage**
- Counter-Strike co-creator Jess Cliffe wanted every CS map to have 2–3 lanes. Dust 2's mid/catwalk effectively makes about 3.5 lanes. — [Fandom: Breaking Down Dust 2 with its creator](https://www.fandom.com/articles/counter-strike-dust-2)
- Curtis Gaunt (Game Developer blog, 5 Apr 2017) argues "less is more". Every entry into an objective is a chokepoint. Dust II gives each bombsite exactly two entries, and a third or fourth would overwhelm a 5-player defending team and leave the other site unused. — [Game Developer: Analyzing Level Layouts to Improve Level Design in Competitive FPS](https://gamedeveloper.com/design/analyzing-level-layouts-to-improve-level-design-in-competitive-fps)
- The same article describes the "line of scrimmage": an invisible divider that gives each team a "side". Players tend to stay on their side unless they need to push. In Dust II it runs through the upper third of the map. — [Game Developer, Gaunt 2017](https://gamedeveloper.com/design/analyzing-level-layouts-to-improve-level-design-in-competitive-fps)
- **Fluid-spawn TDM example:** CoD: Ghosts' *Sovereign* has fluid respawns (teams can spawn on either side). It is largely symmetrical and breaks into three lanes, with the main chokepoints directly on the line of scrimmage. Placing objectives near that line lets one map host several modes (CTF, KOTH). — [Game Developer, Gaunt 2017](https://gamedeveloper.com/design/analyzing-level-layouts-to-improve-level-design-in-competitive-fps)
- Verticality can be layered without changing core pathing. Overwatch's Temple of Anubis has three approaches on different height tiers: one minor and two heavily contested chokepoints. — [Game Developer, Gaunt 2017](https://gamedeveloper.com/design/analyzing-level-layouts-to-improve-level-design-in-competitive-fps)
- Settle layout and mechanics before aesthetics. — [Game Developer, Gaunt 2017](https://gamedeveloper.com/design/analyzing-level-layouts-to-improve-level-design-in-competitive-fps)
- Valve's developer wiki says to plan on paper first ("much more difficult to change the fundamental layout once you start adding detail") and to block out with simple brushes, using ramps instead of stairs at first. — [Valve Developer Wiki: How to Develop a Map That Works](https://developer.valvesoftware.com/wiki/How_to_Develop_a_Map_That_Works)
- Community analysis: about four central chokepoints for a CS map, and varied chokepoints create rhythm variation in Dust 2. This is opinion and fan-level. — [Game Developer / Dust2 analysis](https://gamedeveloper.com/design/why-is-de_dust2-s-level-design-so-popular-), [TWHL Map Layout Theory for CS](https://twhl.info/wiki/page/Tutorial%3A_Map_Layout_Theory_for_CS/136)

**Spawns and spawn protection (TDM)**
- Valve DM theory (via search snippet; the page returned 403): spawns should be far enough apart that players don't see each other on spawn, yet close enough to find each other quickly. In team modes, cluster a team's spawn points and keep the clusters a reasonable distance from enemy clusters. Spawn camping has no single fix. — [Valve Developer Wiki: Deathmatch Map Design Theory](https://developer.valvesoftware.com/wiki/Deathmatch_Map_Design_Theory)
- Halo 3's spawn system (fan analysis, not official Bungie) uses weighted spawn points and zones. "Buddy" spawns near teammates outweigh plain spawn zones, and captured territory adds weight. — [fyrewulff Halo 3 spawn system](https://halo.bungie.org/misc/fyrewulff_spawnsystem)
- TF2 protects spawns physically with no-entry spawn rooms and enemy-blocking overlays. Keep spawn entities away from doors so respawning players aren't exposed. — [Valve: TF2 Respawn Areas](https://developer.valvesoftware.com/wiki/Team_Fortress_2_level_design/Respawn_Areas), [Valve: Creating a Spawnroom](https://developer.valvesoftware.com/wiki/Team_Fortress_2_level_design/Creating_a_Spawnroom)
- No source covered how Call of Duty's influence-map spawn logic works (see Gaps).

**Metrics (The Level Design Book, "Metrics" page)**
- Unity reference player bounding box: 1.0 × 1.8 m (or 1.0 × 2.0 m), eye height 1.5–1.7 m. Unreal: 60 × 176 cm, eye 152 cm. Source/Quake: 32 × 72 in, eye 64 in. Real US adult: 20 × 69 in, eye 66 in. In-game eye height is often below real eye height. — [Level Design Book: Metrics](https://book.leveldesignbook.com/process/blockout/metrics)
- Architecture table:

  | Reference | Interior wall (depth × height) | Min. hall width | Door (W × H) | Step (rise × run) |
  |---|---|---|---|---|
  | Unity | 0.1 × 3.0 m | 2.0 m | 1.25 × 2.5 m | 0.1 × 0.15 m |
  | Unreal | 20 × 300 cm | 150 cm | 110 × 220 cm | 15 × 25 cm |
  | Source | 16 × 128 in | 64 in | 56 × 112 in | 8 × 12 in |
  | Real US | 6 × 96 in | 48 in | 36 × 80 in | 7 × 11 in |

  Min hall width should be at least 2× player width, and that still feels narrow. Doors are narrower than halls to leave room for frames. Stairs have landings every 12–16 steps at a 30–35° slope (≈32°). — [Level Design Book: Metrics](https://book.leveldesignbook.com/process/blockout/metrics)
- TF2 combat-range metrics: close range ≤256 units, medium ≤1024, snipers/rocket spam up to 2048. Max fall without damage 256 units. Walls mostly 128/256 units tall. — [Level Design Book: Metrics](https://book.leveldesignbook.com/process/blockout/metrics)
- FOV: Quake defaulted to 90° horizontal, and competitive players used 120°. Many commercial games offer a 60–90° slider. Fix camera height early because it strongly affects how big the world feels. — [Level Design Book: Metrics](https://book.leveldesignbook.com/process/blockout/metrics)

**Lighting for readability (realistic visuals)**
- "Brightly lit doorways help players understand the flow of the room." Light entrances and exits on the critical path. Build a hierarchy where main exits look brighter and more important. Darkness tells players something is not a primary exit. — [Level Design Book: Lighting](https://book.leveldesignbook.com/process/lighting)
- Lighting can foreshadow encounters, show battle lines and possible flanks, and make threats readable (a strong light behind enemies gives silhouettes). Use "motivated" lights: a visible fixture justifies the engine lights. — [Level Design Book: Lighting](https://book.leveldesignbook.com/process/lighting)
- Workflow: four passes (global → wayfinding → gameplay → detail/mood), started early once core gameplay exists. Keep albedo roughly in the 50–100% brightness range, because very dark albedo kills bounce light. Use the fewest lights possible and bake where you can. — [Level Design Book: Lighting](https://book.leveldesignbook.com/process/lighting)

**CQB / realism (Ready or Not, Rainbow Six Siege)**
- VOID Interactive (Ready or Not) runs a "prototype pass" that builds several versions of a level to find what's fun before alpha, followed by lead review, cross-department coordination and QA in beta. — [VOID Development Briefing Vol. 82](https://voidinteractive.net/?p=2429)
- A VOID developer said they can bend some rules, such as widening a corridor, but cannot place a door arbitrarily. Spaces must feel real. — [Yahoo Tech article](https://tech.yahoo.com/gaming/articles/indie-game-dev-pushing-tactical-100000742.html)
- Rainbow Six Siege: destruction is material-based and must react "logically and consistently" (Julien L'Heureux, GDC 2016 "The Art of Destruction"). Ubisoft calls the hard part a level-design and gameplay challenge, and creating new doorways in walls is core to Siege's map strategy. — [Ubisoft interview with L'Heureux](https://news.ubisoft.com/en-us/article/4GHX2yepSaKkflLjLAlpwO/the-art-of-destruction-in-rainbow-six-siege-an-interview-with-julien-lheureux), [GDC Vault](https://gdcvault.com/play/1023003/The-Art-of-Destruction-in), [PC Gamer](https://www.pcgamer.com/rainbow-six-siege-interview-how-destruction-works-moddability-hostage-design/2), [Ubisoft map buff dev blog](https://www.ubisoft.com/en-us/game/rainbow-six/siege/news-updates/6JguYEHgWGjfPAWrdE7SFW/dev-blog-map-buff-philosophy)
- Brian Upton (Rainbow Six / Ghost Recon lead) gave GDC 2007 "Shaping Player Experience through World Geometry", drawing on theme parks, landscaping and city planning. — [Game Developer](https://gamedeveloper.com/game-platforms/post-gdc-i-rainbow-six-i-s-upton-talks-landscaping-game-worlds)

**Metro maps**
- Battlefield 3's Operation Metro: more linear than typical BF maps, three lanes, brutal chokepoints, almost no vehicles, and a middle section that becomes a grinder. Players praised the concentrated firefights and hated the stalemates. Sources are fan or reference, not a developer postmortem. — [Giant Bomb](https://giantbomb.com/operation-metro/3035-3740/), [Destructoid](https://vip-develop.destructoid.com/dont-get-tunnel-vision-in-battlefield-vs-operation-underground-map), [EA forum](https://forums.ea.com/discussions/battlefield-6-general-discussion-en/meatgrinder-maps/12925696/replies/12925897)
- EA billed Battlefield V's Operation Underground as Metro's spiritual successor with more flanking routes. — [EA: Maps of Battlefield V Operation Underground](https://www.ea.com/games/battlefield/news/maps-of-battlefield-v-operation-underground), [Kotaku](https://kotaku.com/battlefield-v-finally-has-a-metro-map-and-i-love-the-c-1838782433)

### Inferences (applying the above to "metro construction site", bot TDM)
- **Macro layout:** Use three lanes that each run vertically through both layers. (a) A main stairwell or escalator lane (the Metro-style chokepoint). (b) A secondary service stair or maintenance shaft (the flank, the lesson from Operation Underground). (c) A long open lane on the surface or the platform (long sightlines). Spawn team A on the surface construction yard and team B at the far end of the platform/tunnel, or put both spawn clusters at opposite ends of each layer. The line of scrimmage sits around the stairwells, where the main chokepoints belong.
- **Avoid the meat grinder:** Each lane needs at least one loop. A route that only goes one way is a dead end bots will choke on. Give at least two vertical connections plus a third, riskier one (a construction shaft or ladder, or an open hoarding gap) so a stalled stairwell can be flanked.
- **The train as a cover spine:** A parked train along the platform gives natural mid-height and full cover. Open doors make shoot-through "windows". Walking through a carriage is a CQB flank, and the gap between train and platform edge is a long sightline lane. Break the platform's length with pillars, benches and kiosks so no sightline runs the full platform. For realistic weapons, keep most engagements under about 30–40 m. That number is an inference from the TF2 range bands, not a sourced value.
- **Metrics in Unity:** Corridors at least 2 m (service corridors 2–2.5 m, main concourses 4–8 m). Doors 1.25 × 2.5 m in blockout, which can be narrower for realism (VOID-style "bend but don't break"). Stairs at about 32° with a landing every 12–16 steps. A landing is a natural mid-stair fight spot. Ceilings at least 3 m in service areas and higher on platforms.
- **Lighting as guidance:** Surface is daylight, underground is fluorescent. Use the transition (dark stairwell to bright platform) on purpose. Light every stairwell mouth brightly ("lit doorways"). Make each team's spawn readable by colour temperature: warm sodium construction lights versus cool platform fluorescents. Put enemies against bright backgrounds at chokepoints so silhouettes read in a low-contrast realistic palette.
- **Landmarks:** The crane, the train, the station name sign, and the escalator bank. Each lane should have one unique landmark so callouts and bot debugging are easy.
- **Bots:** Spawn clusters with weights work for bots too. Pick the spawn farthest from enemies that has no line of sight to them, using a raycast check. This is a common practice, and our sources did not cover it in detail.

### Gaps
- No sourced numbers for crouch or stand cover heights, or window heights. The Level Design Book explicitly leaves these open. Common practice (unsourced here): crouch cover around 1.0–1.1 m, standing cover at least 1.8–2.0 m. Measure against your own controller's crouch eye height.
- No reliable source on map size per player count (m² per player) for TDM.
- Valve's DM theory page and the Call of Duty spawn system could not be read in full. No primary source on CoD influence-map spawning.
- No sourced analysis of Metro Exodus level design or of CS subway-style maps was found in this pass.

---

## 2. Game design: what makes realistic shooters fun (modes, TTK, movement, no-crosshair fairness, respawn pacing, bots, game feel)

### Takeaway
Realistic shooters are fun when tension and lethality are high: low TTK, few bullets, information scarcity. Fairness comes from consistency and readable feedback, not from HUD aids. Bodycam itself ships a small set of short arcade modes (DM, TDM, a bomb mode, plus seasonal Zombie) on top of its "no crosshair, no ammo counter, no HUD" premise, and it has tuned match length by raising kill limits. "Game feel" (Swink) is about real-time control plus simulated space plus polish. In a realistic game the polish has to come from physically plausible cues (recoil, sound, impacts) rather than cartoon juice.

### Cited Findings
- **Bodycam's premise:** The Steam page states "No crosshair. No ammo counter. No HUD." — [Steam: Bodycam](https://store.steampowered.com/app/2746700)
- A fan wiki says the game simulates the lens distortion, chromatic aberration and motion blur of a GoPro or Axon body camera. This is not a studio statement. — [Shapes/Fandom deep dive](https://shapes.inc/fandom/body-cam/deep-dive)
- Critic view: the bodycam perspective is the core value proposition, and removing it would erase what makes the game unique in a crowded genre. — [Superjump Magazine](https://www.superjumpmagazine.com/bodycams-unique-perspective-demands-your-attention/)
- **Bodycam modes:** Deathmatch, Team Deathmatch, and Body Bomb (bomb mode). V0.1.2.8 added a 1v1 duel and "traditional" TDM, and renamed the older TDM "Versus". A late-Nov 2025 patch adjusted the bomb timer "to avoid rounds ending too quickly" and moved from UE 5.2 to UE 5.5 (Lumen + Virtual Shadow Maps). — [SteamDB patch notes V0.1.2.8](https://steamdb.info/patchnotes/15181007), [Gamewitted modes explained](https://www.gamewitted.com/bodycam/all-bodycam-game-modes-explained), [EGW Update 5.5](https://egw.news/gaming/news/30782/bodycam-update-55-patch-notes-deliver-a-wide-techn-G0tJGE4lj)
- **Match length tuning (V0.8.7, 3 Sep 2026):** TDM kill limit raised from 50 to 75 and DM from 30 to 40 ("makes matches longer"). Zombie mode disabled. Zombie mode had been made permanent in Dec 2025. — [jeu.video V0.8.7](https://jeu.video/en/article/bodycam-patch-notes-v0-8-7-makes-matches-longer-disables-zombie-mode), [Patchbot V0.8.7](https://patchbot.io/games/bodycam/articles/1317-patch-notes-v087), [Worthplaying Dec 2025](https://www.worthplaying.com/article/2025/12/11/news/148462-bodycam-get-steam-early-access-update-makes-halloween-zombie-mode-permanent-trailer)
- Reissad Studio is French, founded in 2017 by brothers Luca and Leo Dassier, and grew from 2 to about 30 people. — [80.lv interview](https://80.lv/articles/bodycam-developer-talks-the-studio-s-growth-bodycam-development-future-plans)
- **TTK:** Tactical shooters pair realistic ballistics with low TTK, so players die in very few hits. — [Wikipedia: Tactical shooter](https://www.wikipedia.org/wiki/Soldier_sim)
- CoD reference points: about 310 ms (AR) and about 270 ms (SMG) TTK reported for 2019 Modern Warfare. Sledgehammer raised MW3 (2023) TTK by about 0.15 s. — [Dexerto](https://dexerto.com/call-of-duty/modern-warfare-3-players-rejoice-as-time-to-kill-is-slower-than-mw2-2327434), [GameRevolution](https://www.gamerevolution.com/?p=954897)
- Design debate: bullets-to-kill shapes perceived TTK more than raw milliseconds, and the same TTK can come from different damage and RPM combinations. A very fast TTK turns fights into "who saw whom first". This is forum or opinion. — [EA forum](https://forums.ea.com/discussions/battlefield-6-general-discussion-en/ttkttd-it%E2%80%99s-hard-to-kill-a-soidler/12658766/replies/12659126), [TheGamer](https://www.thegamer.com/too-old-for-warzone/)
- Responsiveness: about 50 ms button-to-screen latency in CoD MW3 (2011) versus 116 ms in BF3 is offered as one reason CoD "feels" responsive. — [Kotaku](https://kotaku.com/is-this-the-reason-people-love-call-of-duty-5859159)
- **Tarkov's tension:** Minimal HUD. In alpha there was no HUD at all: "If I want to know how many bullets I have in my magazine, I eject it and count the brass." This is an early preview, so dated. — [PC Gamer](https://pcgamer.com/escape-from-tarkov-wants-to-be-pc-gamings-most-hardcore-fps), [Wikipedia](https://www.Wikipedia.org/wiki/Battlestate_Games)
- **Game feel definition:** Steve Swink, *Game Feel* (2008): "real-time control of virtual objects in a simulated space, with interactions emphasized by polish." Polish (animation, sound, particles, camera shake) "sells" the interaction. — [arXiv 2011.09201](https://arxiv.org/pdf/2011.09201), [Wikipedia: Game feel](https://en.wikipedia.org/wiki/Game_feel), [Swink ch.1 PDF](https://puccjogos.github.io/balanceamento-2017-1s/materiais/GameFeel_Chap1.pdf)
- **Ready or Not's realism basis:** VOID consulted police teams on rules of engagement. — [IndieDB](https://www.indiedb.com/games/ready-or-not), [Wikipedia](https://www.Wikipedia.org/wiki/Ready_or_Not_(video_game))

### Inferences (design recommendations for the bot TDM)
- **Match structure:** Copy Bodycam's lesson. Short sessions with a kill limit plus a time limit (for example, first to 50–75 team kills or 10 minutes), tuned by playtest. Expect to raise the limit if matches feel too short, as Bodycam did in Sep 2026.
- **Respawn pacing:** A 3–5 s respawn delay with a short death-cam (the bodycam "signal lost" moment) keeps tension without long downtime. Combine it with the spawn-cluster rules from §1. Optional 1–2 s spawn protection that ends early if the player fires. This is common practice, not sourced.
- **TTK:** Aim for 1–3 torso hits and a 1-hit headshot for rifles. Equalise weapons through recoil and handling rather than more health. Because realistic TTK makes "who sees first" dominant, the map must give flank and loop options (§1) so position, not reflexes alone, decides fights.
- **No-crosshair fairness:** Hip fire stays usable at close range through consistent weapon-pointing, meaning the gun model points where the bullets go with no random cone surprise. ADS is precise. A weapon-mounted laser can be an attachment or toggle that acts as a diegetic crosshair. Offer an optional small centre dot in settings for an accessibility or casual mode, while ranked or "hardcore" keeps it off.
- **Bots:** Expose difficulty as reaction time, aim error cone, and awareness (FOV / hearing radius). Do not use health multipliers, which break realism. Bots should "check corners", meaning they pause at doorways, to match the CQB pacing.
- **Juice vs realism:** Keep juice that is physically plausible: recoil kick, camera shake on nearby explosions, hit sounds and thumps, impact dust. Drop cartoon juice such as hit-stop, big hitmarkers and score popups, or make it optional. In Swink's terms, cut the polish layer, not the control layer. Keep input latency low.
- **Onboarding:** A 2-minute firing range or tutorial that teaches pointing without a crosshair, mag checks and leaning, plus a "practice vs bots" offline mode.

### Gaps
- No measured TTK figures were found for Tarkov, Ready or Not or Bodycam. All of them depend on armor and body-part settings.
- No developer interview from Reissad explaining the no-crosshair decision directly.
- No sourced data on TDM respawn timers or spawn-protection durations in realism shooters.
- No sources on bot difficulty design specific to tactical shooters.

---

## 3. VFX for realism (muzzle flash, impacts, blood, smoke, shells, light shafts; VFX Graph vs Shuriken on Metal; flipbooks/EmberGen; budgets)

### Takeaway
Realistic muzzle flashes last 1–2 frames, with random size and shape variants, separate first- and third-person versions, and a brief point light. Build smoke and dust as flipbooks, ideally EmberGen-baked with six-way lighting, because overdraw from stacked transparent quads is the main cost. In Unity 6 HDRP on macOS (Metal), VFX Graph is supported wherever HDRP is (it needs compute/SSBO support). Shuriken still fits CPU, physics-colliding things like shell casings and sparks. Germany historically forced blood removal, but since 2023 the USK rates violence on a scale. A blood toggle is still good practice.

### Cited Findings

**Muzzle flash**
- A real firearm's flash appears in a single frame at a random point in the discharge. — [Maxon Red Giant: BANG](https://maxon.net/en/red-giant/vfx/bang)
- Real Time VFX forum (game VFX artists): in a realistic setting the flash is on screen "1–2 frames max". Keep timing tight. Use very short lifetimes. — [realtimevfx.com thread](https://realtimevfx.com/t/wondering-how-good-muzzle-flashes-are-made/13540)
- Structure: a round core billboard plus longer directional billboards for front and side jets. Combine locally attached flashes (which can look wrong when turning fast) with world-space flashes (which can linger). Use flipbooks of 4 or 8 variants chosen at random. Randomly pick small, medium or large systems, and make some elements optional (for example a flame that emits 50% of the time). — [realtimevfx.com](https://realtimevfx.com/t/wondering-how-good-muzzle-flashes-are-made/13540)
- Fade flat directional billboards at grazing angles with Fresnel. Additive blending washes to white on bright backgrounds. Add a small light or bloom at the muzzle to blend. Modern guns show fewer sparks than players expect. Build separate first-person and third-person emitters. — [realtimevfx.com](https://realtimevfx.com/t/wondering-how-good-muzzle-flashes-are-made/13540)
- Wrong intensity, colour or timing relative to sound breaks the illusion. Suppressed weapons don't produce a dramatic flash. Slow-motion stock footage must be sped up. — [MyCreativeFX](https://mycreativefx.com/blog/muzzle-flash-vfx-realistic-gunfire-effects-for-action-films-production-guide), [StudioBinder](https://www.studiobinder.com/blog/muzzle-flash-effect-download)

**Smoke / dust / flipbooks / performance**
- Overdraw from overlapping transparent particles is the main cost. One HDRP developer saw bullet-hit smoke drop performance up close but not at distance. Diagnose with Rendering Debugger → transparency overdraw (Window > Analysis > Rendering Debugger). — [JangaFX forum](https://forums.jangafx.com/t/how-well-does-it-work-with-unity-vfx-graph/476), [Unity discussions](https://discussions.unity.com/t/vfx-graph-introducing-six-way-lighting-for-smoke-dust-and-clouds-vfx/906564)
- EmberGen users mostly export flipbooks. Six-way (six-point) lighting textures fake volumetric lighting well. Unity's VFX Graph supports six-way lighting for smoke, dust and clouds "at a reasonable cost in performance and memory". — [Unity: six-way lighting](https://discussions.unity.com/t/vfx-graph-introducing-six-way-lighting-for-smoke-dust-and-clouds-vfx/906564), [JangaFX forum](https://forums.jangafx.com/t/how-well-does-it-work-with-unity-vfx-graph/476)
- VFX Graph drives frames with the Flipbook Player block. In a Shader Graph output, set the Flipbook node's width and height to the sheet's columns and rows. Unity published free VFX image-sequence flipbooks. A third-party EmberGen flipbook shader on the Asset Store supports only URP and Built-in, not HDRP. — [Unity docs: Flipbook Player](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.5/manual/Block-FlipbookPlayer.html), [Unity blog: free flipbooks](https://blog.unity.com/cn/technology/free-vfx-image-sequences-flipbooks), [Asset Store: Flipbook Shader for EmberGen](https://assetstore.unity.com/packages/vfx/shaders/flipbook-shader-for-embergen-276899)
- Unity published an updated Unity 6 VFX Graph e-book for artists. — [Unity blog](https://unity.com/en/blog/unity-6-vfx-graph-ebook)

**VFX Graph vs Shuriken, Metal**
- Unity 6 comparison: Shuriken supports Built-in, URP and HDRP, handles "thousands" of particles, works with Unity's physics system, and gives full per-particle C# read/write access plus collision events. VFX Graph supports URP and HDRP, handles "millions" of particles, collides only with what the graph defines (such as the depth buffer), is scripted through exposed properties and events, and in HDRP only can sample the colour and depth buffers. Both can be used in one project when compute shaders are available. — [Unity 6 Manual: Choosing your particle system](https://docs.unity.com/en-us/engine/6000.0/manual/visual-effects/particle-systems/choosing-your-particle-system)
- HDRP supports macOS on Metal only if the device supports compute shaders. The HDRP 17.3 docs list min macOS 10.13. VFX Graph supports every platform HDRP supports, and needs SSBO support (17.3 docs). It does not support OpenGL ES. Some Metal devices lack 16-bit half support. — [HDRP 17.3 System Requirements](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.3/manual/System-Requirements.html), [VFX Graph 17.3 System Requirements](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.3/manual/System-Requirements.html), [Unity 6 Metal requirements](https://docs.unity3d.com/6000.0/Documentation/Manual/metal-requirements-and-compatibility.html)
- Idle VFX Graph objects can still cost GPU time (forum report). — [Unity discussions](https://discussions.unity.com/t/vfx-graph-idle-vfx-objects-wasting-a-lot-of-gpu/1689550)

**Blood / ratings**
- Germany historically ran a de facto "zero blood" approach. Publishers recoloured or removed blood, or swapped humans for robots, as with Half-Life in Germany. Bulletstorm got USK 18 but with blood, dismemberment and ragdolls removed. The 2018 USK change was about Nazi symbols (§86a "social adequacy"), not blood. Since Jan 2023 the USK uses content descriptors, and USK 18 covers "brutal, strong bloody violence". — [Wikipedia: USK](https://en.wikipedia.com/wiki/USK), [GamesRadar: censorship around the world](https://gamesradar.com/game-censorship-around-the-world/2), [Index on Censorship](https://indexoncensorship.org/tag/bulletstorm), [USK](https://usk.de/en/?p=1723608)

### Inferences (VFX pipeline for this project)
- **Muzzle flash recipe (HDRP):** A VFX Graph or Shuriken burst with a 1–2 frame lifetime (about 0.02–0.04 s at 60 fps), 4–8 flipbook variants, a random scale tier, a Fresnel-faded side-jet quad, and an HDRP point light enabled for one frame with intensity tuned against exposure. Add a faint lingering smoke wisp of about 0.5–1 s, which is cheap and sells realism more than flame size does. Build first- and third-person versions separately. Bots firing at distance need only the third-person version plus the light.
- **Impacts per material:** Use a lookup from physics material to effect: concrete gives grey dust puff plus chips plus a decal; metal gives sparks plus a small bright decal; wood gives splinters plus brown dust; dirt/sand (construction site) gives a soil spurt; glass gives shards plus a crack decal; flesh gives a small mist plus a blood decal (toggle). Use HDRP Decal Projectors with a pooled cap (for example 100–200 total) and fade the oldest.
- **Shell casings:** Shuriken or pooled rigidbodies so they collide with physics and play a clink sound. VFX Graph can't use PhysX colliders.
- **Dust in light beams (metro):** Use HDRP volumetric fog with local volumetric fog plus spot lights in stairwells and platform skylights, and a few slow GPU dust motes in VFX Graph. This strongly helps the "underground" read and the wayfinding (§1 lighting).
- **Smoke and flashbang:** Smoke grenades use six-way-lit EmberGen flipbooks with few large particles to limit overdraw. For the flashbang, a full-screen white overexposure plus a tinnitus audio low-pass is mostly post-process and audio, not particles.
- **Budget:** Profile on the weakest target Mac. Watch the transparency overdraw view. Prefer fewer, larger, opaque-ish particles. Pool everything. No sourced ms budgets were found (see Gaps).
- **Blood:** Ship blood intensity as a setting (Off / Reduced / Full). That covers ratings markets and streamer preferences, and it fits the face-blur censorship the project already has.

### Gaps
- No primary source gave concrete VFX ms or particle-count budgets for a realistic FPS on HDRP or Metal.
- No 80.lv breakdown specific to realistic bullet impacts was read in this pass.
- Australian classification rules were not researched.

---

## 4. UI/UX: minimal and diegetic HUD (Bodycam, Tarkov, Ready or Not), kill feed, scoreboard, accessibility, PC settings, bodycam overlay styling

### Takeaway
Diegetic ammo works. Peacocke et al. (2018) found an in-world ammo number outperformed HUD ammo. Health is better on a HUD: HUD numbers performed best, and blood-splatter health is discouraged. A realism game can therefore hide ammo, using mag checks or weapon-mounted counters, and still give a subtle health cue. A real Axon Body 3 watermark carries date, time and serial number in the upper-right corner. That is the authentic reference for a bodycam overlay. PC players expect an FOV slider (CoD offers 60–120, default 80, with a motion-sickness warning), subtitles with size and background options, and three colourblind modes.

### Cited Findings
- **Empirical HUD study:** Peacocke, Teather, Carette, MacKenzie, McArthur, "An Empirical Comparison of First-person Shooter Information Displays: HUDs, Diegetic Displays, and Spatial Representations", *Entertainment Computing* 26 (2018). Custom Unity FPS, 20–24 expert players per experiment.
  - Ammo: number-in-game (diegetic) was best, with about 35% fewer shots before reloading than the worst option (icons-on-HUD) and about 26% faster reloads.
  - Health: HUD number was best (76% escape rate). Bar-on-HUD at top was worst (46%). Players nonetheless preferred the bar.
  - Weapon: differences were not significant. The in-front weapon display was strongly preferred.
  - Navigation: a navigation line or rotating minimap was best and the compass worst (56.4 s/waypoint, 42% incomplete).
  - The authors advise against blood-splatter health indicators and say designers should prioritise the task over immersion trends. Limitations: each display was tested in isolation, the game had no fiction, and the players were experts. — [York University: Peacocke et al. 2018](https://www.yorku.ca/mack/ec2018.html)
- **Tarkov:** Minimal HUD. A UX case study criticises that health, hydration and buffs require opening the inventory, which breaks flow, and proposes partial redesigns. — [Tarkov UX case study](https://viniciuspim.github.io/TarkovCaseStudy.html), [Wikipedia](https://www.Wikipedia.org/wiki/Battlestate_Games)
- **Bodycam:** "No crosshair. No ammo counter. No HUD." — [Steam](https://store.steampowered.com/app/2746700)
- **Real bodycam overlay:** Axon Body 3 can add a permanent watermark with date, time and camera serial number in the upper-right corner of videos. In Axon Evidence playback, a metadata overlay sits upper-left with a "Viewed by" UTC timestamp. The Oct 2025 release notes list "new options for watermark time" for Body 3. — [Axon Body 3 settings](https://www.axon.com/help/axon-body-3/cameras-and-sensors/body/settings.htm), [Axon Evidence metadata](https://www.axon.com/help/axon-evidence/software/axon-evidence/evidence/manage-evidence/metadata.htm), [Axon release notes 2025-10](https://cdn.mediavalet.com/usva/axon/b66rfR6prEG4fmfJeu60fA/VSdljkdMRU6w3ZPzUIUZBQ/Original/Axon%20Release%20Notes%202025-10%20-%20EN_US.pdf)
- **Accessibility and settings baselines:**
  - Subtitles: BF2042 on by default with size options. Black Ops Cold War has Regular or Large size plus 0–100 background opacity. — [EA Able: BF2042 PC](https://ea.com/able/resources/battlefield-2042/pc/accessibility), [Activision: BOCW accessibility](https://support.activision.com/content/atvi/support/web/en_au/black-ops-cold-war/articles/black-ops-cold-war-accessibility.html)
  - Colourblind: Apex offers protanopia, deuteranopia and tritanopia modes. NFS Unbound adds UI-targeted contrast profiles. — [EA Able: Apex](https://ea.com/able/resources/apex-legends/pc)
  - FOV: CoD Vanguard defaults to 80, range 60–120, with a motion-sickness warning. BF2042 has a vertical FOV slider of 50–105 on foot. — [EA Able: BF2042](https://ea.com/able/resources/battlefield-2042/pc), [Gamepur](https://gamepur.com/?p=251742)

### Inferences (UI for this project)
- **In-match HUD (default "realistic"):** No crosshair. No ammo number. Show ammo through a mag-check animation that gives an approximate state: "full / more than half / about half / nearly empty" (Tarkov-like). Optionally show a brief diegetic count when the player checks. Health: no bar by default, but add subtle cues such as desaturation, vignette, heavier breathing and slower ADS. The study shows health is the one stat where a HUD helps, so offer an optional minimal health number in settings.
- **Kill feed:** Small, top-right, monospaced, fades after about 4 s, showing names only (no weapon icons) in realistic mode. It sits under the timestamp block so it reads as "camera metadata". The scoreboard appears on hold-Tab only. Team colours must survive the colourblind modes, so use shape or letter as well as colour.
- **Bodycam overlay styling:** Mimic Axon. Upper-right white monospaced text, for example a date, a 24h time with seconds, and a unit/serial ID (`AXON BODY 3 X81234567`-style; do not use the real Axon brand in a commercial product, invent a fictional maker). Add a small blinking red REC dot, a slight text bloom, and keep it unaffected by lens distortion, because the real watermark is burned in after the lens. The exact Axon date-string format was not confirmed (see Gaps).
- **Death and spectate:** Brief "signal lost" or static, then a respawn timer. That is the only large HUD element.
- **Settings checklist for PC:** FOV slider (horizontal or vertical, labelled, about 60–110+). Mouse sensitivity plus separate ADS sensitivity, invert Y, raw input. Key rebinding. Subtitles (size and background). Colourblind modes (3 types). Toggles for motion blur, chromatic aberration, film grain, lens distortion and camera bob, which are important because bodycam effects cause motion sickness. Graphics presets plus resolution scaling (Upscaling or DLSS/FSR as available in Unity 6 HDRP). Frame cap and V-Sync. Blood intensity. Audio sliders.
- **Menus:** Keep the realistic tone with a dark, high-contrast UI and minimal animation. Main menu: Play vs Bots (map, difficulty, team size), Firing Range, Settings, Quit.

### Gaps
- No direct designer interview explaining Ready or Not's HUD choices was found in this pass.
- The exact Axon Body 3 timestamp string format (order, separators, time-zone label) was not confirmed.
- No sourced study on kill-feed or scoreboard design for realism shooters. Game UI Database was not fetched.
- Ready or Not's and Bodycam's in-game settings menus were not catalogued from primary sources.
