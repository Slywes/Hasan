# Bodycam (Reissad Studio, UE5, Early Access since 7 June 2024): product, modes, camera, HUD, content, reception

Research date: 2 December 2026. The current build is v0.9.2 (27 Nov 2026).

Primary source: the official Steam announcements feed. All 73 posts from Jan 2024 to Nov 2026 were pulled through the Steam News API (`ISteamNews/GetNewsForApp`, appid 2406770) and read in full. Citations below link to the Steam post pages.

Source reliability:
- **High:** Steam store page, Steam announcements, Wikipedia.
- **Medium:** press reviews.
- **Low:** fan wiki "bodycamgame.wiki". It reads like auto-generated SEO content and contradicts itself, so it is flagged wherever used.
- **Opinion only:** Steam community threads.

Version timeline, for orientation:

| Version | Date | Content |
|---|---|---|
| v0.1.x | Jun 2024 | Launch |
| v0.2 | 30 Jul 2024 | Gun Game |
| v0.3 | 20 Sep 2024 | TDM, Versus rename, The Pit |
| v0.4 | 31 Oct 2024 | Zombies / Asylum |
| v0.5 | 11 Dec 2024 | Rome, Logistics |
| v0.6 | 14 Mar 2025 | Hardpoint, bots, Paintball |
| v0.7 | 25 Nov 2025 | UE 5.2 to 5.5, CQB Powergun, Zombie Village |
| v0.8 "Locked & Loaded" | 2 Sep 2026 | Loadouts, Trenches, Wingman replaces Body Bomb, tablet UI, host migration |
| v0.9 "The Dead & Damned" | 13 Nov 2026 | Zombies back, Zombie Trenches, Easy Anti-Cheat |

---

## 1. Game modes, structure, rules, player counts, maps, spawns, death handling

### Takeaway
Bodycam is a peer-to-peer, player-hosted lobby shooter. Lobbies hold at most 10 players. It uses familiar CS/CoD-style modes:
- **Respawn modes:** Deathmatch, Team Deathmatch, Gun Game, Hardpoint.
- **Round-based, no respawn:** Versus, Wingman 2v2 bomb (which replaced the original Body Bomb 5v5 in Sept 2026), and the earlier Duel / The Pit 1v1.
- **Co-op PvE:** Zombies for up to 4 players.

Score limits have been tuned repeatedly: TDM 100 kills, then 50, then 75. DM 30, then 40. Hardpoint 200 points. The maps are small to mid-size real-world locations: abandoned houses, a hospital, a pool, airsoft and paintball fields, and an all-outdoor trench map. The developer itself admits the simple mode set made the game feel "like a tech demo." A "signature" mode is promised for 2027.

### Cited Findings

**Current mode list (store page, Dec 2026):** Wingman (2v2 Search & Destroy), Body Bomb (5v5), Team Deathmatch, Deathmatch, Hardpoint, Gun Game, Zombies (round-based co-op). The store copy still names Body Bomb even though it was retired in v0.8. — [Steam store](https://store.steampowered.com/app/2406770/Bodycam/)

Wikipedia's mode list: Wingman, Team Deathmatch, Versus, Hardpoint, Gun Game, Deathmatch, Zombies, plus a training tutorial. — [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game))

**Modes at launch (June 2024):** Deathmatch, Team Deathmatch and Body Bomb, multiplayer only, up to 10 players per lobby, no offline or single-player mode. — [Gamepressure](https://www.gamepressure.com/newsroom/bodycam-modes-single-player-offline-coop-and-pvp-explained/za6e96)

**Pre-launch playtests (Jan 2024):** three maps (Worn House, Russian Building, Airsoft House) and two modes ("solo deathmatch and team deathmatch"). — [Steam: Playtest #1, 19 Jan 2024](https://store.steampowered.com/news/app/2406770/view/5510784213101694883)

**Match length:** "Match time nerf: around 5 min max" (patch of 9 Jun 2024). — [Steam: Patch notes 9–12 Jun 2024](https://store.steampowered.com/news/app/2406770/view/6890025005365102932)

**Deathmatch spawns:**
- 10 Jun 2024: spawns changed "to avoid spawn kills as much as possible."
- 12 Jun 2024: "Deathmatch Spawn time reduced."
- Source: [Steam: Patch notes Jun 2024](https://store.steampowered.com/news/app/2406770/view/6890025005365102932)

**Gun Game (added 30 Jul 2024):**
- "Each player begins with a basic pistol. You're upgraded to the next weapon every time you kill 3 enemies… When someone cycles through all weapons, the match ends."
- New Gun Game weapon pools came with v0.8.
- Sources: [Steam: v0.2.0](https://store.steampowered.com/news/app/2406770/view/5963413094366690731); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**Team Deathmatch and Versus (v0.3, 20 Sep 2024):**
- New TDM: "2 teams with respawn enabled, first team to reach 100 kills wins."
- The old round-based "Team Deathmatch" was renamed **Versus**.
- Teams are now picked at match start and cannot be changed mid-match.
- The spawn system now spawns players "automatically next to your allies in modes that allow it."
- The same update added **The Pit**: "1V1 duel with the map changing each round" on an arena with randomized layouts. It was later renamed "Duel" in v0.5.
- Source: [Steam: v0.3.0](https://store.steampowered.com/news/app/2406770/view/6341720536506812123)

**Timers on TDM and DM:** a timer was added on 25 Sep 2024 "to prevent games from dragging on, especially when the lobby isn't full." — [Steam: v0.3.1](https://store.steampowered.com/news/app/2406770/view/6339469370179921939)

**Versus rounds (v0.5, Dec 2024):** rounds to win cut from seven to five. Sides switch "after two or three rounds, depending on progress." — [Steam: v0.5.0](https://store.steampowered.com/news/app/2406770/view/1785774543498400)

**Body Bomb (v0.5, Dec 2024):**
- Added "strategic A, B, and C planting zones. Planting here cuts detonation time in half… Default planting rules remain." This means the bomb could also be planted outside the zones.
- Plant and detonation timers were also adjusted.
- Source: [Steam: v0.5.0](https://store.steampowered.com/news/app/2406770/view/1785774543498400)

**Body Bomb round count (unverified):** one community guide says "first team to 10 round victories wins." The win conditions are explode/defuse or eliminate the other team. Not confirmed in official notes. — [Steam guide (via search snippet)](https://steamcommunity.com/sharedfiles/filedetails/?id=3309072467)

**Hardpoint (v0.6, 14 Mar 2025):**
- Rotating capture zone.
- "The team that reaches 200 points first, or has the most points by the end of the timer wins."
- More teammates on the point means more points.
- The 16 Mar 2025 hotfix confirms "Hardpoint mode now ends at 200 points."
- Sources: [Steam: v0.6.0](https://store.steampowered.com/news/app/2406770/view/1794102528121987); [Steam: v0.6.1](https://store.steampowered.com/news/app/2406770/view/1794102528159809)

**Bots (v0.6):**
- Fill empty slots and leave as real players join.
- Adaptive difficulty.
- Plant and defuse bombs and capture Hardpoints.
- A bot kill is worth one quarter of a player kill in points.
- Temporarily limited to filling lobbies up to 4 players.
- Source: [Steam: v0.6.0](https://store.steampowered.com/news/app/2406770/view/1794102528121987)

**Wingman 2v2 replaces Body Bomb 5v5 (v0.8, 2 Sep 2026):**
- Bodybomb was retired and replaced by Wingman as "the default competitive mode… designed around faster rounds, tighter encounters."
- Side switching and round flow were adjusted.
- "Matches cannot be joined once they are in progress."
- Solo queue only.
- Ranks and ELO are earned only in Wingman.
- Source: [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**Score limits raised (v0.8 #1, 3 Sep 2026):** TDM from 50 to 75 kills, DM from 30 to 40 kills. The earlier change from 100 to 50 in TDM is not documented in the posts that were read. — [Steam: v0.8 #1](https://store.steampowered.com/news/app/2406770/view/1842846814444061)

**What happens on death:**
- In round modes the player becomes a spectator after ragdolling. The v0.7 notes fixed "players stayed stuck in ragdoll and never switched to spectator."
- June 2024: "Death POV: if all member of your team are dead you will see the other team's POV."
- There is no kill cam. The 2025 Q&A says "No plans for now."
- GamingBolt describes the feed as "cutting out" on death.
- Sources: [Steam: v0.7.0](https://store.steampowered.com/news/app/2406770/view/1816849002023561); [Steam: v0.1.1](https://store.steampowered.com/news/app/2406770/view/5842939267310197341); [Steam: Q&A 2025](https://store.steampowered.com/news/app/2406770/view/1792751526050806); [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)

**Health:** "Players now regenerate health over time" (31 Oct 2024). ixbt (Sept 2026) criticizes regeneration and respawns as hurting the experience. — [Steam: v0.4.0](https://store.steampowered.com/news/app/2406770/view/6146943657173911235); [ixbt.games review](https://ixbt.games/en/reviews/2026/09/17/435008-obzor-takticeskogo-sutera-bodycam-pustyska-v-obertke-realizma.amp.html)

**Team-kill rule:** players are auto-kicked after 3 team kills (v0.6). — [Steam: v0.6.0](https://store.steampowered.com/news/app/2406770/view/1794102528121987)

**Match flow:**
- Map voting at match end (v0.7).
- "Waiting for Players" phase with countdown audio and voice announcements (v0.8).
- Round-start radio voice lines (v0.6).
- **Weather and lighting:** a "Lighting & Weather Scenario system" is randomized per match and per round, with weighted probability. It replaced the dynamic time of day, partly for performance.
- Sources: [Steam: v0.7.0](https://store.steampowered.com/news/app/2406770/view/1816849002023561); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**Networking:**
- "Bodycam's multiplayer runs peer to peer."
- Host migration (v0.8): a new host is picked by ping and the match restarts "from the latest known game state, in a range of maximum 5 sec."
- Before that, a leaving host disconnected the whole lobby.
- Quick Play and the Server Browser are solo-only. To play with friends you host a Custom game for "up to 10 friends."
- The party system was delayed again in v0.9. The studio abandoned an external provider and is now building on EOS.
- Sources: [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066); [Steam: v0.9 announcement](https://store.steampowered.com/news/app/2406770/view/1847920302235981); [Steam: v0.9 out now](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Zombies:**
- Launched 31 Oct 2024 on the **Asylum** map.
- Infinite round-based waves, generators and electric doors, random weapon crates, EMF motion detectors.
- "No Jumping, Climbing, or Team Killing."
- Up to 4 players.
- Around 600,000 players logged on for Asylum at Halloween 2024.
- **Village** (v0.7, Nov 2025) was described as "the largest map in the game."
- Zombies was disabled in v0.8 and returned in v0.9 as permanent.
- **Zombie Trenches (v0.9):** "hold out for 10 minutes" under rain, lightning and fog, with radio callouts at 5, 2 and 1 minutes remaining.
- Respawns happen at the next wave, with a spectator HUD showing "respawning next wave."
- Asylum's special wave now comes every 5 waves.
- Zombie health no longer scales with waves, and sprinters die to one shot.
- Sources: [Steam: v0.4.0](https://store.steampowered.com/news/app/2406770/view/6146943657173911235); [Steam: The Zombie Mode](https://store.steampowered.com/news/app/2406770/view/1816849002015455); [Steam: v0.9 out now](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Maps named in official notes (cumulative):**

| Map | Introduced | Notes |
|---|---|---|
| Worn House | launch | Rebuilt from scratch in v0.7 as the optimization benchmark; has a basement |
| Russian Building | launch | |
| Airsoft House | launch | |
| Tumblewood | launch | Outdoor; reduced 50% in size for performance in Jun 2024; later disabled; not in v0.8 |
| Abandoned Hospital | 18 Jun 2024 | "long corridor" |
| Bomb House | Jul 2024 | Body Bomb only at first; later reworked as a structured real house with bedroom, balcony, entrance and staircase |
| Backrooms | Jul 2024 | Easter-egg map |
| Public Pool | Sep 2024 | "close quarters combat and open areas"; least-played map after v0.8; visually reworked in v0.9 |
| The Pit | Sep 2024 | 1v1 arena |
| Rome | Dec 2024 | "large… mix of open spaces and tight corridors"; bomb mode |
| Logistics | Dec 2024 | "one of the smallest maps"; Versus and 1v1 |
| Oil Rig | Dec 2024 | Returned then; not in v0.8 |
| Paintball Arena | Mar 2025 | Symmetrical; "no elevated areas"; small scattered cover |
| CQB Powergun | Nov 2025 | "our largest map to date"; replica of a real French airsoft site, a former orphanage in a forest |
| Shooting Range / Lobby hub | | |
| Warehouse | | |
| Trenches | Sep 2026 | Entirely outdoor; flooded and dry trenches, tunnels, burnt forest, central church, destructible trees |

Sources: [Steam posts Jun 2024–Nov 2026 as linked above]; [Steam: v0.1.2 Hospital](https://store.steampowered.com/news/app/2406770/view/6890025005367569943); [Steam: CQB Powergun](https://store.steampowered.com/news/app/2406770/view/1817483467040455); [Steam: Roadmap 2026](https://store.steampowered.com/news/app/2406770/view/1826362059925643)

**Fan map list (unverified):** callouts.io lists 14 maps, including CQB, Worn House, Airsoft, Bomb House, Hospital, Paintball, Public Pool, Rome, Russian Building and Backrooms, plus zombie maps Asylum, Trenches and Village. — [callouts.io](https://callouts.io/bodycam/)

### Inferences
- The genre standard set by Bodycam is small player counts (10 max, 2v2 for ranked) on compact, dense interiors, with short matches. The 5-minute cap at launch was later replaced by score limits.
- The designers moved away from 5v5 bomb toward 2v2 because large-team bomb on P2P with high lethality was hard to balance and fill. This is inferred from the stated "faster rounds, tighter encounters."
- Respawn modes and health regeneration were added for accessibility. Critics say they dilute the "realism" pitch, so an original game should decide early which side it is on.

### Gaps
- No official numbers for round counts in Wingman or Body Bomb, bomb plant and defuse durations, round time, or DM respawn delay in seconds.
- No official map sizes in square meters.
- Exact current team sizes for Hardpoint and TDM. The store says 5v5 for Body Bomb only.

---

## 2. Camera presentation: mount, height, FOV, lens, effects, face blur

### Takeaway
The developers say plainly that the "bodycam" framing exists to justify deliberate **image degradation**. They found that lens effects mimicking action cameras were "the only way to push realism from 'realistic' to 'photorealistic'."

The confirmed visual elements are:
- a wide, fisheye or Pannini-like projection
- chromatic aberration
- film grain or noise
- motion blur and depth of field
- strong camera shake
- lens dirt and flares
- auto-exposure ("eye adaptation") swings
- a "bodycam border" frame overlay

Character faces are pixelated (mosaic). No official FOV number or mount height was found. Community analysis says the camera sits at chest height with a very wide FOV plus a post filter.

### Cited Findings

**Developer rationale (Feb 2025 Q&A):**
- "During our prototypes, we discovered that the only way to push realism from 'realistic' to 'photorealistic' was by degrading the image using lens effects that mimic action cameras… everything moves, everything is blurry, making it harder to distinguish details and, ultimately, making the scene feel more believable."
- "This degradation would feel odd if it came directly from the player's eyes. So, we justified this effect by incorporating bodycams equipped by soldiers."
- Source: [Steam: Q&A 2025](https://store.steampowered.com/news/app/2406770/view/1792751526050806)

**Visual effects listed by Wikipedia:** "dynamic fisheye distortion, chromatic aberration, realistic lighting, and camera sway," with viewmodels imitating real bodycam footage including wide-angle fisheye lenses. — [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game))

**Mount and FOV (community explanation, unofficial, Nov 2024):**
- "The camera sits at chest height instead of head height," and the FOV is "raised until the image has a 'fishbowl' look," with a bodycam-style post-process on top.
- Another poster says the projection keeps resolution at the center, unlike a ReShade barrel filter. That suggests a Pannini-type projection rather than a post-process warp.
- No developer reply in the thread.
- Source: [Steam discussion "How Fisheye effect work"](https://steamcommunity.com/app/2406770/discussions/0/6306822998896675912/)

**FOV lock (low-reliability fan wiki):** says FOV is "locked to keep the bodycam lens consistent," while another page on the same wiki advises lowering FOV. Contradictory and not confirmed officially. — [bodycamgame.wiki sensitivity guide](https://bodycamgame.wiki/guides/sensitivity-and-aim/); [bodycamgame.wiki accessibility guide](https://bodycamgame.wiki/guides/crosshair-and-accessibility/)

**ixbt (Sept 2026):** "fixed field of view, constant shaking, a distorted image, and noise, resembling cheap action-camera footage." Damage shows as a gradual loss of image color. Lighting can blind the player. — [ixbt.games](https://ixbt.games/en/reviews/2026/09/17/435008-obzor-takticeskogo-sutera-bodycam-pustyska-v-obertke-realizma.amp.html)

**GamingBolt (Jun 2024):** "slight lens flares, and heavy light emphasizes dirt on the lens." The view comes from the body camera, "not their eyes." — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)

**Settings and toggles added over time:**

| Date | Change |
|---|---|
| Launch | Camera Shake toggle |
| 9 Jun 2024 | Motion Blur option |
| 10 Jun 2024 | Sharpness option ("if you find that the game is too blurry") |
| 12 Jun 2024 | Grain off toggle |
| v0.8 #1, 3 Sep 2026 | Film Grain setting |
| v0.8 #5, 18 Sep 2026 | Film Grain converted to a toggle |
| v0.8 | Gamma calibration |
| v0.9 | Gamma max lowered from 4.0 to 3.0; film grain no longer applied inside scopes |

Sources: [Steam: Accessibility tips](https://store.steampowered.com/news/app/2406770/view/5746109972545617519); [Steam: Patch notes Jun 2024](https://store.steampowered.com/news/app/2406770/view/6890025005365102932); [Steam: v0.8 #1](https://store.steampowered.com/news/app/2406770/view/1842846814444061); [Steam: v0.8 #5](https://store.steampowered.com/news/app/2406770/view/1844115010495008); [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Official motion-sickness stance (5 Jun 2024):**
- Players feel sick mostly "while watching videos of the game," and it is "significantly reduced" when playing.
- Recommended fixes: lower sensitivity, turn off camera shake, use toggle versus hold lean.
- Source: [Steam: Accessibility & Performance Tips](https://store.steampowered.com/news/app/2406770/view/5746109972545617519)

**Post-process history:**
- v0.7 (Nov 2025): "Enhanced post process visual feedback such as motion blur, depth of field and chromatic aberration." On Russian Building: "Restored the characteristic blur effect, now applied consistently across all maps for visual cohesion."
- Eye adaptation fixes were made because auto-exposure "could break player visibility."
- So the developer *increased* rather than reduced the degradation in 2025. No reduction of fisheye or distortion was found in any patch note.
- Source: [Steam: v0.7.0](https://store.steampowered.com/news/app/2406770/view/1816849002023561)

**Camera behavior inside the game world (Roadmap Mar 2026 / v0.8):**
- "Move too fast and the Operator will adjust the bodycam… Leave the game, they will turn it off."
- The Operator covers their eyes after a nearby grenade.
- The bodycam shake system was "reworked… to find the right spot in terms of realistic shaking."
- v0.8 #1 then removed "a disruptive camera-correction animation that could heavily obstruct the view while the bodycam was readjusting." This is a rollback after player complaints.
- v0.8 also improved "bodycam border scaling across aspect ratios and bodycam post-process handling." So there is a frame or border overlay.
- Sources: [Steam: Roadmap 2026 Part 1](https://store.steampowered.com/news/app/2406770/view/1826362059925643); [Steam: v0.8 #1](https://store.steampowered.com/news/app/2406770/view/1842846814444061); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**Audio is treated as "through the bodycam mic":**
- "You're hearing through the mic of your bodycam in the game. Not human ears."
- v0.9 thunder has "a bodycam-style distortion."
- The 2025 Q&A said more lens effects were planned ("Snow, blood, and more immersive effects").
- Sources: [Steam: Roadmap 2026](https://store.steampowered.com/news/app/2406770/view/1826362059925643); [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325); [Steam: Q&A 2025](https://store.steampowered.com/news/app/2406770/view/1792751526050806)

**Face censoring:**
- "Character faces are pixelated to mimic redacted law enforcement footage."
- Only faces are pixelated, not whole bodies.
- Sources: [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game)); [Steam thread "Blurred faces," 5 Jun 2024, 180 replies](https://steamcommunity.com/app/2406770/discussions/0/4339860988907547860)
- **Player debate:** some players defend it as copying real bodycam footage and avoiding uncanny 3D faces. Others want visible faces to recognize enemies. No developer response was found.
- **Mod evidence:** a Nexus mod ("UE4SS") lets players toggle the "mosaic" face effect. This implies the effect is always on, not death-only, but the mod page returned 403 and could not be verified. — [Nexus Mods Bodycam mod 15](https://www.nexusmods.com/bodycam/mods/15)

**Viewmodel:**
- The weapon moves independently of screen center, with simulated inertia and procedural recoil.
- v0.8 rebuilt the first-person arms ("high-detail arm mesh, with full gloves, clothing, and collars").
- v0.8 added a "stressed animation layer" for reloads.
- Left-handed POV was rejected ("would require a completely new set of animations").
- Sources: [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game)); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066); [Steam: Q&A 2025](https://store.steampowered.com/news/app/2406770/view/1792751526050806)

### Inferences
- The look comes from a chest-height camera, a very wide FOV with a Pannini/fisheye-style projection, chromatic aberration, grain, motion blur and DoF, heavy procedural shake, lens dirt and flare, and strong auto-exposure, all inside a bodycam border.
- The genre standard is wide FOV plus degradation plus a face mosaic. Accessibility toggles are expected for shake, grain, motion blur and sharpness, and probably FOV and distortion.
- Bodycam itself never shipped a distortion or FOV slider in its official notes. This is a gap an original game could fill.
- The face mosaic seems to serve both the "redacted footage" fiction and avoiding uncanny faces. The pixelation was on faces only.

### Gaps
- No official FOV value in degrees, no projection type, no mount height in cm, no distortion strength.
- No confirmation of whether an FOV or distortion slider exists in current settings. The fan wiki contradicts itself.
- No OSD timestamp, "REC", or Axon-style text overlay is mentioned in any official source. Only a "bodycam border" is confirmed. Its existence and exact content need verification against gameplay footage.
- Whether the face pixelation is still present after the v0.8 rebuild is not confirmed.

---

## 3. HUD and aiming without a crosshair

### Takeaway
The store page says there is no crosshair, ammo counter or HUD. Players aim using:
- the physical weapon in frame
- toggleable **lasers** (key L, visible to everyone, added 27 Jun 2024)
- weapon-mounted **flashlights**
- optics. Picture-in-picture magnified scopes arrived in v0.8.

Ammo is read from magazine-check and inspect animations, where visible bullets show full or empty. The diegetic HUD elements that do exist:
- a green-square teammate marker plus friendly names
- on-screen markers for Hardpoint and bomb zones
- a TAB scoreboard
- an in-world tablet for menus, loadout and the scoreboard

### Cited Findings

**No HUD:** "no crosshair, ammo counter, or HUD" — [Steam store](https://store.steampowered.com/app/2406770/Bodycam/). Players check ammo and switch weapons using visual and audio cues. — [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game))

**Laser (27 Jun 2024):**
- "We have activated a laser on the weapons (default key: L) in addition to the flashlight which can help you to target enemies without needing to aim. Be careful, the laser is visible to everyone."
- Later fixes: lasers "unintentionally lit up entire rooms," then lasers invisible to others, then toggle-state sync (v0.9.1).
- Sources: [Steam: v0.1.1](https://store.steampowered.com/news/app/2406770/view/5842939267310197341); [Steam: v0.6.0](https://store.steampowered.com/news/app/2406770/view/1794102528121987); [Steam: v0.9.1](https://store.steampowered.com/news/app/2406770/view/1849458702690351)

**Flashlights:**
- v0.9 added a side-mount slot "so barrels and attachments no longer block the light."
- Green, Blue and Warm Yellow flashlight variants exist.
- Flashlights no longer light volumetric fog.
- GamingBolt: turning on a flashlight can get you killed.
- Sources: [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325); [Steam: v0.9.1](https://store.steampowered.com/news/app/2406770/view/1849458702690351); [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)

**Ammo by animation (v0.8):**
- "Added inspect and magazine check animations across all weapons."
- v0.8 #6 improved "bullet visibility logic so ammunition displays more consistently during mag checks."
- TK-9 has "magazine checks showing full or empty."
- Sources: [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066); [Steam: v0.8 #6](https://store.steampowered.com/news/app/2406770/view/1844751498224827); [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Hip fire:** v0.9 reduced hip-fire spread on every weapon. — [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Team identification:**
- A "Friendly 'Green Box'" and friendly name UI. v0.6 stopped it disappearing at close range "minimizing confusion and accidental team kills."
- Described as the "Bodycam detection icon (green square)."
- Drones and RCs have team LEDs.
- Sources: [Steam: v0.6.0](https://store.steampowered.com/news/app/2406770/view/1794102528121987); [Steam: v0.7.0](https://store.steampowered.com/news/app/2406770/view/1816849002023561); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**Other on-screen markers:** "On-screen markers (players, Hardpoint and bomb zones, interactions)" — [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Tablet UI (v0.8):**
- Menus are an in-world tablet. No pause, and you stay vulnerable while using it.
- A full-screen accessibility mode is available.
- Sources: [Steam: Roadmap 2026](https://store.steampowered.com/news/app/2406770/view/1826362059925643); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**Hit and damage feedback:**
- No hitmarkers were mentioned in any official note.
- Feedback is diegetic: blood clouds, flesh-impact effects, ragdoll "stumbling," bullet whiz and crack audio, "clearer feedback when taking incoming fire."
- Damage shows as color loss (ixbt).
- Sources: [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066); [ixbt.games](https://ixbt.games/en/reviews/2026/09/17/435008-obzor-takticeskogo-sutera-bodycam-pustyska-v-obertke-realizma.amp.html)

**Optics (v0.8):**
- Picture-in-picture magnified optics.
- Glass shader with dirt and coated-lens reflections.
- Reticle shader with "edge distortion, ghost reticle effects, and circular blur."
- Canted optics.
- A DoF driver with autofocus.
- Source: [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**Optional reticle (low reliability):** the fan wiki claims Devlog 4 (v0.8) added an optional "faint reticle," off by default, under Settings > Accessibility. This is not in the official v0.8 patch notes and should be treated as unverified. — [bodycamgame.wiki](https://bodycamgame.wiki/guides/crosshair-and-accessibility/)

### Inferences
- The genre convention is crosshair-less aiming made possible by a centered viewmodel, lasers and flashlights that carry a visibility trade-off, and optics. Ammo is read through animation. Teammates get a minimal diegetic marker because team kills are a real problem without it.
- No minimap was mentioned anywhere.

### Gaps
- Whether hitmarkers or kill notifications or a killfeed exist. No source mentions them.
- An official confirmation of an optional crosshair.

---

## 4. Content: weapons, attachments, factions, customization, economy

### Takeaway
By v0.9 there are roughly 25 or more firearms across pistols, machine pistols, SMGs, rifles, DMR/sniper, shotguns and a crossbow, plus about 400 attachments with real stat effects. Also included: knives (including thrown knives), frag, flash, sticky and impact grenades, FPV drones and RC cars. Up to 7 loadouts. Progression uses "Reissad Points." Operator skins are cosmetic; real-money purchases are disabled since v0.8. Factions are thin: one team name, OMFOR, appears in official text.

### Cited Findings

**Weapons named in official notes:**

| Type | Weapons |
|---|---|
| Pistols | Glock, Deagle, Revolver, CR-75 |
| Machine pistols | SG9-X, SG5-X, Veaper, TK-9 (also called TEC-9 in one post) |
| SMGs | UMP45, MP5 ("30-round capacity… faster fire rate" than UMP45) |
| Rifles | FN FAL ("mix between a sniper and an AR"), M4, AKS-74U, SCAR (model was "~24% smaller than intended" and fixed), RaiderX, F88, SVD |
| Sniper | Rivington |
| Shotguns | Pump shotgun, FOSTECH (automatic), BK-101 |
| Other | Crossbow (Tenpoint Stealth), G67 grenade |

Sources: [Steam: Jun 2024 patches](https://store.steampowered.com/news/app/2406770/view/6890025005365102932); [Steam: v0.1.1](https://store.steampowered.com/news/app/2406770/view/5842939267310197341); [Steam: v0.4.0](https://store.steampowered.com/news/app/2406770/view/6146943657173911235); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066); [Steam: v0.8 #2](https://store.steampowered.com/news/app/2406770/view/1842846814446966); [Steam: v0.8 #4](https://store.steampowered.com/news/app/2406770/view/1843481262695778); [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Attachments (v0.8):**
- "Around 400 attachments."
- Stat effects: ADS speed, switch speed, reload speed, horizontal and vertical recoil, spread, kick, ammo capacity.
- Categories: barrels, muzzles (suppressor with per-weapon audio, flash hider, compensator), upper barrel, side rail, optic mounts, optics (iron, close, medium, long range, canted), magazine, trigger, grips, stocks, ammo types, stickers.
- Loadout slots: Operator, Primary, Secondary, Melee, Explosive, Gadget. Loadouts can be changed mid-match from the tablet.
- Sources: [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066); [Steam: Roadmap 2026](https://store.steampowered.com/news/app/2406770/view/1826362059925643)

**Gadgets:**
- FPV drones with Stabilized and Acro modes. Acro top speed was cut from about 300 to 150 km/h in v0.9.
- RC cars, which can carry explosives.
- Deployment cooldowns.
- The drones are "intentionally limited… rare and meaningful."
- Sources: [Steam: Roadmap 2026](https://store.steampowered.com/news/app/2406770/view/1826362059925643); [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Economy:**
- Players start with a base weapon and unlock items with Reissad Points.
- After v0.8 complaints, attachment prices were cut 25–30% and private lobby earnings restored at 50%.
- The point cap is 50,000.
- ixbt reports about 100 credits per Gun Game or FFA match, 400–500 per TDM or Hardpoint match, and about 1,000 for a roughly 10-minute bot match.
- Sources: [Steam: v0.8 #3](https://store.steampowered.com/news/app/2406770/view/1842846814456347); [Steam: v0.8 #6](https://store.steampowered.com/news/app/2406770/view/1844751498224827); [ixbt.games](https://ixbt.games/en/reviews/2026/09/17/435008-obzor-takticeskogo-sutera-bodycam-pustyska-v-obertke-realizma.amp.html)

**Cosmetics:**
- Moved from modular parts (300+ items) to full character skins in Nov 2024 for performance.
- Real-money skin shop disabled in v0.8.
- Seasons of about 60 days with rank resets (Season 2 began Mar 2025).
- Sources: [Steam: v0.4.1](https://store.steampowered.com/news/app/2406770/view/1783238125291197); [Steam: v0.6.0](https://store.steampowered.com/news/app/2406770/view/1794102528121987); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**Factions:** "Get OMFOR out if they are camping…" is the only faction or team name found. No police-versus-criminal framing appears in official text. Players are "Operators." — [Steam: Roadmap 2026](https://store.steampowered.com/news/app/2406770/view/1826362059925643)

### Inferences
- The genre now expects deep, realistic gun customization, with real-world-like parts and visible ammo, and diegetic gadgets.
- Faction identity is weak in Bodycam ("Operators" versus "OMFOR"). An original game can differentiate with stronger factions.

### Gaps
- A full current weapon roster with stats.
- Full faction names for both sides.
- Night-vision rounds were promised in 2025 and are not confirmed as shipped.

---

## 5. Reception: Steam reviews, players, sales, praise and criticism, patch history

### Takeaway
Launch reception was mixed. Steam reviews hovered around 50% in the first week, and press gave 6/10 and 70/100. Despite that, it was the best-selling game on Steam in its first week, with about 800k sales and about €20M by July 2024.

By Dec 2026 the Steam rating is **Very Positive: 80% of 43,210 English reviews, and 82% of 9,317 recent reviews.** The v0.8 Locked & Loaded update set a new all-time peak of about 38.9k concurrent players on 6 Sep 2026, against a launch peak of 16,457. Before August 2026 the game averaged under 500 concurrent players.

Praise goes to visuals, sound and gunplay feel. Criticism covers:
- performance
- P2P netcode and hit registration
- cheaters (no anti-cheat until v0.9)
- thin content and modes
- no party system
- slow progression
- visibility and darkness
- motion sickness from videos

### Cited Findings

**Current Steam rating:** Recent: Very Positive, 82% of 9,317 reviews. All English: Very Positive, 80% of 43,210 reviews. Price $33.32. Uses Easy Anti-Cheat (kernel). Will stay in Early Access "for several years." — [Steam store](https://store.steampowered.com/app/2406770/Bodycam/)

**Launch sales:**
- Best-selling game on Steam in its first week despite mixed reviews.
- 800,000 units sold by July 2024, about €20M in sales (Les Echos, via Wikipedia).
- Studio founded by Luca and Leo at ages 17 and 20, based in Nanterre.
- Source: [Wikipedia](https://en.wikipedia.org/wiki/Bodycam_(video_game))

**Launch reviews:**
- Windows Central reported early reviews at about 50% on Steam. Headline: "seems to be ripping off another game" (Unrecord).
- PC Gamer headline: "Bodycam is out on Steam and feels more like a horror game than a competitive shooter." It notes Unrecord is single-player and Bodycam multiplayer.
- Sources: [Windows Central](https://www.windowscentral.com/gaming/bodycam-which-seems-to-be-ripping-off-another-game-is-getting-hammered-by-early-reviews) (body not retrievable; figure via search snippet); [PC Gamer](https://www.pcgamer.com/games/fps/bodycam-is-out-now-and-feels-more-like-a-horror-game-than-a-competitive-shooter) (paywalled; headline only)

**GamingBolt, 20 Jun 2024, 6/10 "Fair":**
- Atmosphere "borderline terrifying," oppressive bodycam view, good lean.
- Few modes. No dedicated servers, and "if you leave, everyone gets booted."
- Wants stronger anti-cheat. Motion-sickness caveat.
- Source: [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)

**Game8, 70/100:** praised the high skill ceiling and presentation. Flagged high-end PC requirements, lobby and UI problems, and limited content. — [Game8](https://game8.co/articles/reviews/bodycam-game-review-early-access) (via search snippet)

**ixbt, 17 Sep 2026, post-v0.8:**
- Visuals and cinematic firefights stand out.
- Modes, maps and progression are simple.
- Regeneration, respawns and unstable hit registration (delayed kills and damage) hurt the experience.
- Peak online about 39k after Trenches, about 30k at the time of writing.
- Recommended only for fans of "deliberately inconvenient" games.
- Source: [ixbt.games](https://ixbt.games/en/reviews/2026/09/17/435008-obzor-takticeskogo-sutera-bodycam-pustyska-v-obertke-realizma.amp.html)

**Concurrent players:**
- SteamDB recorded peak: 38,912 on 6 Sep 2026.
- Previous peak: 16,457 on 8 Jun 2024.
- Outlets reported about 32.3–32.9k on launch day of v0.8.
- DLCompare: averaged under 500 concurrent in June–July 2026.
- Sources: [SteamDB](https://steamdb.info/app/2406770/charts); [PCGH](https://www.pcgameshardware.de/Spiele-Thema-239104/News/Bodycam-Locked-und-Loaded-Early-Access-hyperrealistischen-Shooter-1552742/); [DLCompare](https://www.dlcompare.com/gaming-news/bodycam-smashes-its-steam-record-as-players-flock-back); [games.gg](https://games.gg/news/bodycam-peak-player-count-locked-loaded/)

**Wishlists:** 1M on 23 May 2024, 3M (then 3.1M) on 30 Aug 2026. — [Steam: 1M wishlists](https://store.steampowered.com/news/app/2406770/view/5741605105608442215); [Steam: 3M wishlists](https://store.steampowered.com/news/app/2406770/view/1842212951308447)

**Team growth:** two founders at launch, "over 100 passionate people" by Nov 2025, including external partners. — [Steam: v0.7.0](https://store.steampowered.com/news/app/2406770/view/1816849002023561)

**Developer-acknowledged problems:**
- Optimization was "the biggest issue for Bodycam right now" (Sep 2025).
- DLSS was removed for conflicting with FSR, then returned in Apr 2025.
- Cheaters: Steam bans, then Easy Anti-Cheat in v0.9 (13 Nov 2026).
- Sept 2026 host remote-crash exploit, followed by review bombing.
- Progression "too slow."
- No party system, delayed twice.
- Sources: [Steam: Behind the Scenes Sep 2025](https://store.steampowered.com/news/app/2406770/view/1811772772353877); [Steam: v0.6.2](https://store.steampowered.com/news/app/2406770/view/1797185861709737); [Steam: v0.8 #3](https://store.steampowered.com/news/app/2406770/view/1842846814456347); [Steam: v0.9](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Developer admission on modes (Nov 2026):** "We chose simple, familiar multiplayer modes… that approach could sometimes make it feel like a tech demo. Now it's time to build the signature multiplayer experience." A plan and 1.0 roadmap are expected early 2027. — [Steam: v0.9 out now](https://store.steampowered.com/news/app/2406770/view/1849192144188325)

**Tech milestones:**
- UE 5.2 to 5.5 (Nov 2025), with Lumen plus Virtual Shadow Maps and about 90% of textures moved to Virtual Textures.
- v0.8 added DLSS 4.5, FSR 4, XeSS 3 and frame generation, and moved core logic from Blueprints to C++ using GAS with server-authoritative validation.
- Sources: [Steam: v0.7.0](https://store.steampowered.com/news/app/2406770/view/1816849002023561); [Steam: v0.8](https://store.steampowered.com/news/app/2406770/view/1842846814441066)

**System requirements:** minimum RTX 2070 or RX 5700 (8 GB), Ryzen 7 3700X or i7-9700K, 8 GB RAM. Recommended RTX 3060 12 GB or RX 6600 XT, 16 GB RAM. 50 GB SSD. — [Steam store](https://store.steampowered.com/app/2406770/Bodycam/)

### Inferences
- The visual hook drives sales and wishlists even when the game underneath is thin. Retention collapsed until a systemic update (loadouts plus a new outdoor map) brought players back.
- For an original game, the core loop and netcode quality decide retention more than the look does.
- The developer never cut back the distortion. Instead it added comfort toggles (shake, grain, motion blur, sharpness, gamma) and kept or restored the "characteristic blur."

### Gaps
- PC Gamer and Windows Central article bodies were not retrievable (paywall or truncation).
- No RPS, IGN or Eurogamer reviews were found.
- No quantified share of motion-sickness complaints in reviews.
- Exact launch-week review percentage from Steam itself.

---

## 6. Comparison: Unrecord and other bodycam-style games

### Takeaway
Unrecord (DRAMA, France, UE5) is the genre's origin point and is single-player and narrative. It went viral in Oct 2022, was announced on 19 Apr 2023, and still had no release date in Dec 2026. Bodycam turned the same presentation into a multiplayer arena shooter and was accused at launch of copying it. Both use bodycam-justified degradation and pixelated faces.

### Cited Findings

**Unrecord basics:**
- Single-player "tactical and narrative" shooter by DRAMA, founded by Théo "Foda C" Hiribarne and Alexandre Spindler. UE5, PC.
- Seen through a police body camera.
- Has accessibility and adjustable camera settings to reduce motion sickness.
- The trailer shows unidentified gunmen with pixelated faces.
- Sources: [Wikipedia: Unrecord](https://en.wikipedia.org/wiki/Unrecord); [Steam: Unrecord](https://store.steampowered.com/app/2381520)

**Unrecord trailer controversy:**
- Accused of being "very, very fake." Disproved with editor footage and verified by IGN.
- Ethical debate about resemblance to real US police shooting footage.
- DRAMA said the game won't take a biased stance on police violence.
- Sources: [Wikipedia: Unrecord](https://en.wikipedia.org/wiki/Unrecord); [NME](https://www.nme.com/news/trailer-for-ultra-realistic-bodycam-shooter-unrecord-sparks-ethics-debate-3433215)

**Unrecord release status:** "To be announced" on Steam. GamePressure's 2027 estimate is unofficial. — [Steam: Unrecord](https://store.steampowered.com/app/2381520); [GamePressure](https://www.gamepressure.com/games/movie.asp?ID=47347)

**Bodycam versus Unrecord:**
- Graphics compared to Unrecord, which "shares some graphic elements."
- "The biggest difference… Unrecord is singleplayer and Bodycam is multiplayer."
- GamingBolt: "those seeking something substantial may want to wait until Unrecord drops."
- Sources: [Wikipedia: Bodycam](https://en.wikipedia.org/wiki/Bodycam_(video_game)); [PC Gamer](https://www.pcgamer.com/games/fps/bodycam-is-out-now-and-feels-more-like-a-horror-game-than-a-competitive-shooter); [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass)

**Other bodycam-style titles seen in search, not researched in depth:**
- "RECORDED BODYCAM" on Steam — [Steam](https://store.steampowered.com/app/4091210/RECORDED_BODYCAM?l=swedish)
- "BODY CAM 2026" on Epic — [Epic](https://store.epicgames.com/p/bodycam-2026-bef3f5)
- Ready or Not bodycam mods — [Nexus](https://www.nexusmods.com/readyornot/mods/2634?tab=posts)
- GTA V LSPDFR Axon-style overlay mods with OSD text — [LCPDFR](https://www.lcpdfr.com/files/file/47429-head-camera-axon-overlay/)

### Inferences
- The Axon-style overlay convention (timestamp, "AXON BODY" text, REC dot) lives mostly in mods and police-sim content. Bodycam does not obviously rely on it.
- An original game could pick either a "clean lens + border" approach like Bodycam or a "full OSD" approach. Neither is required by the genre.
- To stand out from both titles: ship a single-player or co-op narrative (which Unrecord has not delivered) or a distinct multiplayer mode (which Bodycam admits it lacks). Offer distortion and FOV comfort sliders.

### Gaps
- Unrecord's exact camera parameters and HUD details.
- Reception data for the minor bodycam clones.
