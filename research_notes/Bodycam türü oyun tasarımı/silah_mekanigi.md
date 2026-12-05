# Weapon Handling and "Gun Feel" in Realistic / Tactical FPS (Bodycam, Unrecord, Tarkov, Insurgency: Sandstorm, Ground Branch, Ready or Not, Squad, Arma)

Scope note: most of these studios publish their handling systems in qualitative terms only. Public numbers are scarce: I found almost no official degree, second or multiplier values. Every cited line below comes from a source. Numbers in the "Inferences" sections are my own **estimates** for a Unity implementation and are labelled as such. Research date: 2026-12-02. Some fetches failed: the Tarkov fandom wiki returned HTTP 402, and forge.sp-tarkov.com is outside this session's allowed network.

---

## 1. Free aim / weapon deadzone, sway, inertia, ADS vs hip, aiming without a crosshair

### Takeaway
Across the genre, the weapon is a physical object that lags behind, overshoots and drifts away from the camera's centre. The usual layers are breathing sway (vertical, scaled by fatigue), grip or arm jitter (scaled by weapon weight, arm fatigue and injury), and turn inertia (sights misalign in the direction of motion, then realign). An optional deadzone lets the gun move inside a box before the camera turns. Shots leave the muzzle, not the screen centre, so the sights or the weapon itself act as the crosshair.

### Cited Findings
**Free aim and deadzone**
- In Arma Reforger, a community "Aiming Deadzone" mod lets the weapon move independently of the camera, so the view does not rotate immediately. It is "inspired by the Arma 3 deadzone system", is off by default, and exposes Shape, Horizontal and Vertical limits, and Catch-up speed. It "does not affect multiplayer balance", which shows vanilla Reforger has no deadzone — [Reforger Workshop: Aiming Deadzone](https://reforger.armaplatform.com/workshop/684608DD7C7E0DFB)
- Arma 3 players describe the deadzone as the weapon moving independently of the view. Known complaints: sensitivity is much lower inside the zone than outside it, which makes fine adjustment hard, and acceleration at the zone edge is instant. A community "Aiming Deadzone Fix" mod lets you turn while moving the weapon even at high deadzone settings. These come from player and bug-tracker sources — [BI Feedback Tracker / Steam discussions, via search](https://feedback.bistudio.com/T60482); [Bohemia Forums: Aiming Deadzone Fix](https://forums.bohemia.net/forums/topic/227453-aiming-deadzone-fix/)
- Insurgency: Sandstorm players complain that the "aiming dead zone coupled with player movement… feels way off" compared with Insurgency (2014). This is a user complaint — [Focus forums](https://forums.focus-entmt.com/post/98360)
- Unrecord (Drama Studios) uses "an original aiming system that allows for free and authentic aiming as well as unrestricted hand movements". Aiming is independent of where the player looks, which helps when leaning out from cover. The bodycam sits at the chest (centre of mass), not the eyes, and the camera follows the hands on a delay — [PC Gamer](https://www.pcgamer.com/unrecord-announcemen/); [Game8](https://game8.co/articles/reviews/unrecord-gameplay-and-story-info)
- A player criticism of Unrecord: with a chest camera, ADS would not look like real bodycam footage, because "the weapon will always stay relatively centred in your view" — [Steam discussion](https://steamcommunity.com/app/2381520/discussions/0/3883848063130922497)
- Ground Branch: "Bullets originate from the muzzle of the weapon rather than the center of the screen", so the point you look at is not necessarily where shots hit — [Ground Branch FAQ](https://www.groundbranch.com/faq)

**Sway, breathing, fatigue (Arma 3, the most detailed dev source)**
- In the 2014 rework, Arma 3 sway models **breathing and grip as separate forces** so it is "more predictable — and thus manageable". The old sway was random and penalised skill — [Arma 3 OPREP: Weapon Sway & Fatigue](https://dev.arma3.com/post/oprep-weapon-sway-fatigue)
- Breathing moves the aim **up and down**, and its magnitude and speed scale with fatigue. Holding breath temporarily cancels it, and hold duration depends on remaining lung oxygen. When you exhale, or when oxygen runs out, a temporary spike in breathing penalty follows, scaled to the oxygen remaining — [same](https://dev.arma3.com/post/oprep-weapon-sway-fatigue)
- Stance: prone is steadier than crouched, which is steadier than standing. Basic stances are steadier when still but distort more when turning. Injuries hurt grip much more than breathing, and the effect depends on which body part is damaged. Fatigue gains are multiplicative ("snowball"). Rifles tire you more than pistols, launchers more than rifles, and running with a raised weapon costs more than with it lowered — [same](https://dev.arma3.com/post/oprep-weapon-sway-fatigue)

**Inertia (Arma 3)**
- Moving the weapon slightly **misaligns the sights in the direction of motion**, and after you stop they take a short time to realign. Sway is temporarily distorted depending on stance and cursor speed. Heavier and larger weapons are worse. SMGs and carbines misalign less and realign faster, while long rifles and MGs misalign more and for longer. Holo sights help; suppressors and high-magnification optics amplify the effects. Bullpups get a small bonus from their centre of mass, and fatigue and damage lengthen realignment — [Arma 3 OPREP: Weapon Inertia](https://dev.arma3.com/post/oprep-weapon-inertia)
- BI explicitly **rejected** having weapons lag behind the cursor or slowing cursor movement. Instead they misalign the sights so the player keeps full camera control. Their config guidance says "ratios between parameters of the same class matter more than exact values". No numbers were published — [same](https://dev.arma3.com/post/oprep-weapon-inertia)

**Ground Branch**
- Build 1030 encumbrance has two stamina pools. **Stamina** is drained by running, sprinting, jumping and climbing, faster with heavier loads, and when low it adds a visible breathing pattern to aim sway. **Arm strength** drains while the weapon is held at Ready or Engaged (ADS), faster with heavier builds, and when low it increases aim jitter over time. It recovers at Low Ready, High Ready or Close Ready, or with the weapon holstered — [Ground Branch Build Update #025 (v1030)](https://groundbranch.com/2020/09/10)
- "Steady Aim" means holding Sprint while stationary briefly stabilises aim for a few seconds, shown by a corner vignette. Crouching further reduces sway. **Weapon inertia causes the weapon to overshoot a few degrees then bounce back, more with heavier builds.** Movement starts and stops gradually, and sprint carries momentum for a few steps. The encumbrance meter runs from 5 to 55 kg (Light / Medium / Heavy) — [same](https://groundbranch.com/2020/09/10)
- 2012 weapon positions: tapping aim toggles low and high ready, and holding aim toggles engaged and ready. An obstructed position (high or low) is chosen automatically from weapon angle and stance. The rationale is better awareness from a less visible weapon and a freer off-hand — [Ground Branch: Weapon Positions](https://groundbranch.com/2012/10/weapon-positions)
- For V1.0 the team reworked handling toward "more natural movement wobble and aiming sway patterns" in place of the stiffer V1035 movement — [groundbranch.com, via search](https://groundbranch.com/author/glauco-costa88/page/2)

**Squad**
- Infantry Combat Overhaul (v6.0, 2023): sway raises initial target-acquisition time, especially when running and gunning, but fades quickly enough to allow accurate long shots. A second layer rotates the weapon to **misalign the sights**, plus lateral and vertical offset. "The amount of sway is driven by Stamina, Movement, and Stance." ADS is faster crouched and fastest prone or on a bipod. The hold-breath benefit "now fade[s] in over a couple of seconds" — [Squad: Infantry Combat Overhaul](https://joinsquad.com/archive/infantry-combat-overhaul-10b70)
- v6.0.1 adjusted DMR and sniper inertia to match other rifles and make point-shooting easier — [GINX patch notes](https://www.ginx.tv/en/patch-notes-32)
- Update 10.5.2 (Aug 12, 2026): sway speed can now be tied to suppression level, stamina and movement, with sway rebuilt around a suppression curve. Hold breath is disabled while suppressed, though zoom still works — [patched.gg](https://patched.gg/games/squad/squad-1052-patch-notes); [gamemonitoring.net](https://gamemonitoring.net/users/news/84243)

**Tarkov**
- **Ergonomics** governs ADS speed and sway; high ergonomics means faster aiming and less sway. It is not direct recoil control. Low ergonomics also costs stamina and can slow turning — [Ludo guide](https://www.ludo.guide/guide/escape-from-tarkov/the-ultimate-survival-guide/combat-tactics/10-5-recoil-control-techniques); [CyberPost](https://cyberpost.co/?p=171714); [EFT Wiki – Performance modifiers (index only)](https://escapefromtarkov.fandom.com/wiki/Performance_modifiers)

**Insurgency: Sandstorm**
- Crouching reduces both recoil and sway — [GamersDecide](https://gamersdecide.com/articles/insurgency-sandstorm-how-to-aim)
- A Workshop mod that reproduces "Sandstorm-styled sway" says the system originates from Red Orchestra 2. This is a community claim — [smods catalogue](https://catalogue.smods.ru/archives/109101)

### Inferences
- The common architecture is a layered weapon offset rotation, added on top of the camera, with no visual crosshair:
  1. Deadzone: the weapon yaw/pitch moves inside an elliptical box before the camera turns.
  2. Turn inertia: a spring–damper driven by look velocity, giving lag, overshoot and settle.
  3. Breathing: a vertical sine or Perlin wave whose amplitude and frequency scale with stamina.
  4. Grip jitter: Perlin noise whose amplitude scales with arm fatigue, weapon weight and injury.
  5. Movement bob.
  6. Recoil (section 2).
- **Estimates for Unity:**
  - Deadzone: 2–5° horizontal and 1.5–3° vertical, off by default, user-tunable.
  - Inertia spring: frequency around 6–10 Hz, damping ratio around 0.5–0.7 to give the "few degrees overshoot".
  - Breathing: amplitude about 0.1–0.3° rested and 0.8–1.5° exhausted, period about 3–4 s rested and about 1 s exhausted.
  - Hold breath: about 4–8 s, with a 1–2 s penalty spike after exhale.
  - Stance multipliers: standing 1.0, crouch about 0.6, prone or rested about 0.3.
  - Heavier weapons scale inertia and arm drain roughly by mass ratio, since Arma says ratios matter more than absolutes.
- Following Arma, misalign the sights instead of slowing the cursor. This keeps camera control and avoids the "drunk mouse" complaint.
- In a bodycam-style game (Bodycam, Unrecord), firing from the muzzle combined with a chest-mounted camera makes the gun itself the reticle. A laser or point-of-aim only exists through the sights.

### Gaps
- No official deadzone sizes in degrees for any of the games. Arma's setting is a slider without published units in the sources found.
- No numeric sway or inertia values from Tarkov (the wiki was unreachable), Insurgency: Sandstorm, Ready or Not, Bodycam or Unrecord.
- Bodycam's (Reissad Studio) aiming model is not documented in any patch note or article found.

---

## 2. Recoil models (procedural vs pattern, vertical/horizontal, recovery, camera vs weapon split)

### Takeaway
Tactical games use **procedural, randomised recoil**: per-shot vertical and horizontal impulses plus angular misalignment of the weapon in the sights. Muzzle climb is usually player-controllable, while misalignment and dispersion are not. Tarkov adds strong auto-compensation ("convergence") and a separate camera-recoil layer. Developers have repeatedly reduced recoil after player complaints.

### Cited Findings
- **Squad ICO:** recoil misalignment rotates the weapon on more axes, creating a "cone of fire" pattern. "Muzzle climb is controllable, but recoil misalignment is not." Follow-up accuracy suffers, which creates a trade-off between slow accurate fire and volume of fire — [Squad: Infantry Combat Overhaul](https://joinsquad.com/archive/infantry-combat-overhaul-10b70)
- **Tarkov components:** vertical and horizontal recoil, dispersion, convergence (auto-compensation, the speed at which the weapon returns to rest after a shot; higher means a faster return) and visual or camera recoil — [VK article (RU), via search](https://vk.ru/@metadvijenie-otdacha-v-eft)
- Tarkov's camera recoil reportedly scales with the FOV setting: wider FOV gives more camera recoil. The source is a Reddit-derived report — [AltChar](https://www.altchar.com/game-news/escape-from-tarkov-did-you-know-field-of-view-affects-camera-recoil-aAMgO2C2Re39)
- Tarkov patch 0.13.0.2 (Jan 2023) reduced the recoil angle for all weapons and **cut camera recoil by 20%** — [AFK Gaming](https://afkgaming.com/esports/news/escape-from-tarkov-recoil-changes-more-latest-patch-notes); [GGRecon](https://www.ggrecon.com/guides/escape-from-tarkov-0-13-0-2-patch-notes/). A later change **cut vertical recoil on all weapons by 15%** — [Gamepressure](https://www.gamepressure.com/newsroom/escape-from-tarkov-with-fundamental-change/za5498). Patch 0.14.0.0 reworked recoil with attention to semi-auto and burst fire and rebalanced all parameters — [Mein-MMO](https://mein-mmo.de/en/the-best-change-in-years-escape-from-tarkov-makes-drastic-changes-and-the-players-love-it,1072889)
- A popular SPT (offline Tarkov) mod describes stock Tarkov as "auto-compensation with very fast convergence". The mod replaces it with a traditional system where weapon and camera recoil combine into an S-pattern. This comes from the search snippet only, since the page was unreachable — [SPT Forge: Fontaine's Recoil Overhaul](https://forge.sp-tarkov.com/mod/718/fontaines-recoil-overhaul)
- Tarkov's attachments shift recoil by percentage and ergonomics by flat points, as tabled on the wiki — [EFT Wiki – Weapon mods](https://escapefromtarkov.fandom.com/wiki/Weapon_mods)
- Squad 7.2 completely reworked sway on G3, FAL, SKS and Mosin rifles and on the Minimi and RPD MGs — [Squad 7.2 release notes](https://www.joinsquad.com/updates/squad-7-2-release-notes)
- For comparison from adjacent games, Six Days in Fallujah reduced **camera** recoil while leaving **weapon** recoil unchanged, and removed flinch except when hit — [Six Days devlog: Aiming and Shooting](https://support.sixdays.com/support/solutions/articles/154000168459-devlog-update-notes-aiming-and-shooting). Battlefield 6 made recoil directions "more consistent & predictable" — [EA BF6 gunplay](https://www.ea.com/en/games/battlefield/battlefield-6/news/bf-combat-gunplay)
- **Bodycam:** reviewers call the recoil "extremely realistic" and full-auto "hard to control due to significant recoil, rewarding those who manage their shots carefully", but also "a pain to master" — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass); [Game8](https://game8.co/articles/reviews/bodycam-game-review-early-access); [tryhardguides](https://tryhardguides.com/bodycam-early-access-review/)
- **Ready or Not:** players say recoil "needs serious help", and that shotgun swing comes from suppression and aim punch rather than recoil. This is user discussion — [Steam discussion](https://steamcommunity.com/app/1144200/discussions/0/4036979713114075963)

### Inferences
- Recommended split, following Tarkov, Squad and Six Days:
  - **Weapon (viewmodel) recoil:** kick-back translation plus pitch, yaw and roll misalignment of the sights. This is the large, visible part.
  - **Camera recoil:** a smaller pitch climb the player must counter. It is a fraction of the weapon recoil and partially auto-recovers.
  - Devs consistently reduce camera recoil first when players complain, because it causes discomfort.
- **Estimates per shot (camera pitch climb, horizontal random range):**
  - 9 mm pistol: about 1.5–3° climb, ±0.5°, recovery about 0.15–0.25 s.
  - 5.56 rifle: about 0.6–1.2° climb, ±0.3–0.6°.
  - 7.62×39 rifle: about 1.0–1.8° climb, ±0.6–1.0°.
  - 12 ga shotgun: about 4–8° climb, ±1.5°, with a large weapon kick-back (5–10 cm) and recovery about 0.3–0.5 s.
  - Weapon misalignment: about 30–60% of the camera value, recovering with a spring.
- **Estimate for full-auto:** ramp the per-shot multiplier from about 1.0 to 1.3–1.6 over the first 5–8 rounds, randomise horizontal drift with a bias (for example a slight right-drift for right-handed shooters), and cap total climb. Tarkov-style fast convergence makes full-auto pull back down automatically; the S-pattern alternative feels more traditional.
- Stance or bipod multipliers should reduce both climb and misalignment, as with the crouch effect in Sandstorm and Squad.

### Gaps
- No per-weapon numeric recoil values were reachable (Tarkov wiki tables blocked).
- No developer description of Bodycam's or Unrecord's recoil implementation was found.

---

## 3. Camera shake and screen feedback (firing, being hit, suppression), motion-sickness mitigation

### Takeaway
Suppression is the core "screen feedback" system in tactical shooters. It comes in tiered levels that blur distance while keeping the foreground readable, raise sway, add flinch and block hold-breath, and fade more slowly at higher levels. Firing shake itself is kept small. Studios reduce camera recoil and flinch over time to manage comfort.

### Cited Findings
- **Squad suppression:** blurs distance but keeps the foreground navigable, has multiple levels with new VFX as severity increases, and higher levels take longer to fade. It causes a sway and flinch penalty. MGs suppress faster, harder and longer, and heavier weapons suppress more. Explosions suppress in an area of effect. Players in protected emplacements are less susceptible — [Squad: Infantry Combat Overhaul](https://joinsquad.com/archive/infantry-combat-overhaul-10b70)
- Squad 10.5.2 reworked suppression visuals, accumulation and decay, rebalanced per-weapon suppression values, and disabled hold breath while suppressed — [gamemonitoring.net](https://gamemonitoring.net/users/news/84243)
- A player criticises Squad's "realistic" sway and suppression for making accurate shots hard — [Steam review](https://steamcommunity.com/id/_Scripted/recommended/393380)
- Ready or Not players describe a suppression effect that "messes up your screen" plus aim punch — [Steam discussion](https://steamcommunity.com/app/1144200/discussions/0/4036979713114075963)
- Six Days in Fallujah removed player flinch except when actually hit, and reduced camera recoil — [Six Days devlog](https://support.sixdays.com/support/solutions/articles/154000168459-devlog-update-notes-aiming-and-shooting)
- Ground Branch uses a corner vignette to signal Steady Aim — [Ground Branch v1030](https://groundbranch.com/2020/09/10)
- **Vlambeer "The Art of Screenshake"** (Jan Willem Nijman, INDIGO 2013) shows about 30 small tweaks. In the Nuclear Throne pistol example, firing plays the sound, kicks the camera back **6 px** from the aim point and **adds 4 to the screenshake**, which decays quickly — [Game Developer](https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games); [DEV write-up](https://dev.to/dat_one_dev/the-art-of-screen-shake-33bi). The talk's topic list includes lower enemy HP, bigger explosions, permanence (smoke and debris) and slow motion — [Univ. Bayreuth GxD-10 slides](https://medienwissenschaft.uni-bayreuth.de/wp-content/uploads/GxD-10-Game-Feel.pdf)
- Bodycam is described as feeling "more like a horror game than a competitive shooter", which reflects its disorienting bodycam presentation — [PC Gamer](https://www.pcgamer.com/games/fps/bodycam-is-out-now-and-feels-more-like-a-horror-game-than-a-competitive-shooter)

### Inferences
- Vlambeer's arcade trick of adding a constant to a decaying shake translates to FPS as a **trauma value**: shake = trauma², rotational only, Perlin noise, decaying at about 1.5–3 per second.
- **Estimate for firing a rifle:** add 0.1–0.2 trauma, giving a maximum of about 0.3–0.6° rotational shake. Prefer viewmodel kick over camera shake to avoid nausea.
- **Estimates for suppression, from Squad's pattern:**
  - Accumulate a 0–1 value from near-miss bullets (inverse distance to the bullet path, scaled by calibre).
  - Use 3 tiers:
    - About 0.3: vignette and slight desaturation (−10–20% saturation).
    - About 0.6: distance-only depth-of-field blur, sway ×1.5, hold breath disabled.
    - About 0.9: heavy blur, a muffled low-pass audio filter (cutoff about 800–1500 Hz) and tinnitus.
  - Decay over about 3–8 s depending on tier, with a longer fade at higher levels.
- **Estimate for flinch when hit:** a 1–3° random camera kick, reduced by armour.
- **Comfort options:** a camera-shake slider, a "reduce camera recoil" slider, vignette and blur toggles. Never roll the main camera heavily, and keep FOV changes small.

### Gaps
- No numeric suppression radii, blur strengths or durations were published by Squad, Ready or Not or Insurgency: Sandstorm in the sources found.
- No source on Bodycam's or Unrecord's specific hit or suppression post-processing.

---

## 4. Hit feedback without hitmarkers

### Takeaway
Tactical shooters remove UI hitmarkers. Players confirm hits through audio (the flesh-impact sound and the enemy's vocal reaction), visual impact effects (blood puff vs dust or sparks), enemy animation (flinch, stagger, ragdoll) and, in some games, the absence of return fire. Sources on exact implementations were thin.

### Cited Findings
- Ground Branch fires bullets from the muzzle, not the screen centre, so the impact point must be read in the world rather than from UI — [Ground Branch FAQ](https://www.groundbranch.com/faq)
- Tarkov uses body-zone health. The head has 35 HP and the thorax 85 HP (one source says 80), and either reaching zero kills. The stomach (70 HP) does not cause instant death, and thorax bleeds continue after zero — [Gamepressure: health and injuries](https://www.gamepressure.com/escape-from-tarkov/health-and-injuries/z1cf2f); [win.gg healing guide](https://win.gg/news/the-ultimate-tarkov-healing-guide-2024/)
- In Arma 3, injuries degrade the shooter's grip depending on the damaged body part, which is feedback on being hit — [Arma 3 OPREP: Sway & Fatigue](https://dev.arma3.com/post/oprep-weapon-sway-fatigue)

### Inferences
- **Recommended stack:**
  1. A distinct, close-mic'd "thwack" flesh-impact sound on any confirmed body hit, played 2D for the shooter at low volume. This is the de facto hit confirmation in milsims.
  2. A pain or grunt bark from the enemy with a short delay (about 50–150 ms).
  3. A blood mist particle plus decals on the body and the wall behind.
  4. A per-bone additive hit-reaction animation lasting about 0.2–0.4 s, plus a stagger for legs, with ragdoll and an impulse on death.
  5. A different material impact for misses (dust, sparks, plaster) so misses are clearly distinguishable.
- Body-part health in the Tarkov style (separate head, thorax and limbs, with head and thorax fatal) gives meaningful hit-location consequences without UI.

### Gaps
- No developer documentation found on Ready or Not, Insurgency: Sandstorm or Bodycam hit-reaction or ragdoll systems, or on audio hit-confirmation design.

---

## 5. Weapon switching, reloads, magazine management

### Takeaway
Tactical shooters model reloads as multi-stage, interruptible processes. They distinguish tactical reloads (magazine retained, chambered round kept) from speed reloads (magazine dropped and faster), and track ammo per magazine. Players frequently criticise slow reloads. Weapon "ready positions" (low or high ready) are part of handling. I found no published second values.

### Cited Findings
- **Insurgency: Sandstorm:** the reload is split into several parts on one key and "isn't a purely binary process". A tactical reload retains the magazine, and you can swap weapons mid-reload and come back without losing progress. A chambered round can be fired without reloading. A double-tap gives a speed reload that drops the magazine on the ground and "saves a noticeable amount of time", and the dropped magazine can be picked up later — [Alienware Arena: anatomy of a reload](https://na.alienwarearena.com/ucf/show/1824702/boards/gaming-news/News/get-to-know-your-gun-as-insurgency-sandstorm-breaks-down-the-anatomy-of-a-reload-1); [yekbot guide](https://www.yekbot.com/insurgency-sandstorm-bullet-penetration-and-reload-mechanics/)
- Sandstorm counts ammo per magazine, not as a pooled total — [yekbot](https://www.yekbot.com/insurgency-sandstorm-bullet-penetration-and-reload-mechanics/)
- Sandstorm players call the reloads "obnoxiously slow". This is anecdotal — [Focus forums](https://forums.focus-entmt.com/post/81284)
- Ground Branch: arm strength recovers in Low Ready, High Ready or Close Ready, or with the weapon holstered (keys 1 and 2) — [Ground Branch v1030](https://groundbranch.com/2020/09/10)
- Bodycam's V0.8.7 patch (Sep 3, 2026) fixed a bolt-action reload issue and removed a camera-correction animation — [PatchBot](https://patchbot.io/games/bodycam/articles/1317-patch-notes-v087); [jeu.video](https://jeu.video/en/article/bodycam-patch-notes-v0-8-7-makes-matches-longer-disables-zombie-mode)
- Bodycam's Steam page markets "dynamic reloads", "realistic weapon handling" and hundreds of attachments, yet reviewers note the weapon is randomised each round — [Steam](https://store.steampowered.com/app/2406770/Bodycam/); [search summary of reviews](https://www.indie-games.eu/?p=38945)

### Inferences
- **Estimates for a realistic-but-playable feel (not sourced):**

  | Weapon class | Draw | Holster | Tactical reload | Empty reload |
  |---|---|---|---|---|
  | Pistol | 0.4–0.6 s | 0.4–0.5 s | 1.6–2.0 s | 2.0–2.4 s (slide release) |
  | Rifle / carbine | 0.8–1.2 s | 0.7–1.0 s | 2.3–2.8 s | 3.0–3.6 s (bolt release or charging handle) |
  | Pump shotgun | 0.9–1.2 s | — | 0.5–0.7 s per shell + 0.6 s start/end | — |
  | Bolt rifle | 1.0–1.3 s | — | 0.9–1.2 s per round (cycle) | — |

  - Rifle to pistol transition: about 0.6–0.9 s.
  - A speed reload (drop the magazine) saves about 0.4–0.7 s versus a retention reload.
- Make the magazine-insert moment the commit point: before it, cancel and resume (Sandstorm); after it, the magazine is loaded. Track rounds per magazine, so partial magazines persist, and keep a chambered +1.

### Gaps
- No datamined or official per-weapon draw or reload timings were found for any of the listed games.

---

## 6. Ballistics (hitscan vs projectile, drop, penetration, damage, TTK)

### Takeaway
The realistic tier (Arma, Tarkov, Squad, Sandstorm, Ground Branch) fires projectiles from the muzzle, with drop and penetration, and uses body-zone damage where head and thorax are lethal. Sources with numbers were limited.

### Cited Findings
- Ground Branch fires bullets from the muzzle, not the screen centre — [Ground Branch FAQ](https://www.groundbranch.com/faq)
- Tarkov zones: head 35 HP and thorax 85 HP are fatal at zero, and a 36-damage hit to the head is an instant kill. The stomach is 70 HP and non-fatal — [Gamepressure](https://www.gamepressure.com/escape-from-tarkov/health-and-injuries/z1cf2f); [win.gg](https://win.gg/news/the-ultimate-tarkov-healing-guide-2024/)
- Sandstorm models bullet penetration, per a mechanics guide (title only) — [yekbot](https://www.yekbot.com/insurgency-sandstorm-bullet-penetration-and-reload-mechanics/)
- PC Gamer has an article explaining Arma 3's full ballistic model, but the body could not be retrieved — [PC Gamer](https://www.pcgamer.com/what-happens-in-arma-3-when-you-fire-a-gun)

### Inferences
- **For an indoor bodycam game (estimate):** use hitscan raycasts from the **muzzle** along the barrel direction for engagements under about 50 m, or a fast projectile (about 350–950 m/s by calibre) with gravity, which costs little.
- **Penetration estimate:** a per-material thickness table, for example drywall 1.0, wood 0.6, brick 0.1 and metal 0.05 damage retention per 10 cm, with a residual-damage multiplier.
- **Damage estimate:** about 1–2 rifle hits to the thorax or 1 to the head to kill, with limbs causing slowdown or sway penalties. This gives the "short TTK" these games share.

### Gaps
- No retrieved numeric penetration tables, muzzle velocities or damage values for Sandstorm, Ready or Not, Squad or Bodycam.

---

## 7. Firearm sound design

### Takeaway
Realistic shooters use environment-aware gunshots: indoor vs outdoor reverb, room size, distance falloff and occlusion. They also preserve the transient (roughly the first 30 ms) for punch.

### Cited Findings
- Insurgency: Sandstorm: "All sounds are affected by distance, occlusion from walls, objects and the environments. The sound of the gunshot can tell you if the person is outside or inside a building. Even room size is taken into account." — [Gaming Audio News (2018)](https://gamingaudionews.com/2018/08/10/video-how-the-sound-design-in-insurgency-sandstorm-can-be-useful-to-players/)
- The Unreal Engine spotlight on Sandstorm says the team gathered photos and video of every weapon part, and "firing an assault rifle in a small shop will sound very different to firing the same weapon outdoors" — [Unreal Engine spotlight](https://www.unrealengine.com/spotlights/how-insurgency-sandstorm-raises-the-bar-for-realistic-first-person-shooters)
- A forum explanation, not confirmed as from the developers: the first 30 ms of a gunshot is the transient, and over-compressing it makes shots unsatisfying, so the punch is often boosted — [Focus forums](https://forums.focus-entmt.com/post/141304)
- Xbox Wire's 2021 Sandstorm feature covers "creating immersion and intensity" — [Xbox Wire](https://news.xbox.com/en-us/2021/09/13/creating-immersion-and-intensity-in-insurgency-sandstorm/)

### Inferences
- **Layer stack per shot (estimate):**
  1. Mechanical close layer (bolt, spring, trigger), 2D, only for the shooter.
  2. Transient "crack" and body, kept uncompressed.
  3. Environment tail picked by a raycast room probe: small room, hall or outdoor.
  4. A distant layer crossfaded in beyond about 50–100 m, with a low-pass filter for occlusion.
  5. Shell casing tinkles on the floor material.
- In Unity, use an AudioMixer snapshot or reverb zones per room, and add a supersonic crack plus a delayed boom for distant shooters.

### Gaps
- No GDC or postmortem audio breakdown was found for any of the listed titles.

---

## 8. Player praise and criticism per game

### Takeaway
Players praise weight, punch and authenticity, and criticise heavy sway, suppression, slow reloads, opaque deadzones, input lag and recoil that is hard to learn. Studios tend to respond by reducing camera recoil and smoothing sway.

### Cited Findings
- **Bodycam:**
  - Praised: "extremely realistic" recoil and guns with "punch and weight".
  - Criticised: hard to master, early-access "input lag and a crazy sensitivity", gunplay that felt "very awkward", clunky movement, randomised weapons — [GamingBolt](https://gamingbolt.com/bodycam-early-access-review-through-the-looking-glass); [Game8](https://game8.co/articles/reviews/bodycam-game-review-early-access); [indie-games.eu](https://www.indie-games.eu/?p=38945)
  - An ixbt review (Sep 2026) calls it "emptiness wrapped in realism" — [ixbt.games](https://ixbt.games/en/reviews/2026/09/17/435008-obzor-takticeskogo-sutera-bodycam-pustyska-v-obertke-realizma.amp.html)
- **Unrecord:** praised for photoreal free aim. It is skeptically criticised because chest-cam ADS would not look like real footage — [Steam discussion](https://steamcommunity.com/app/2381520/discussions/0/3883848063130922497)
- **Tarkov:** recoil changes are polarising. Players "lament" some changes ([TechRadar](https://techradar.com/gaming/pc-gaming/escape-from-tarkov-players-lament-new-recoil-changes-and-upcoming-microtransactions)), while another rework was hailed "the best change in years" ([Mein-MMO](https://mein-mmo.de/en/the-best-change-in-years-escape-from-tarkov-makes-drastic-changes-and-the-players-love-it,1072889)). Players also demanded recoil fixes in 2021 ([PiunikaWeb](https://piunikaweb.com/2021/12/28/escape-from-tarkov-recoil-fix-demanded-directional-audio-bug-audio-lag/))
- **Insurgency: Sandstorm:** weapons "function authentically… minus the obnoxiously slow reload speeds" ([Focus forums](https://forums.focus-entmt.com/post/81284)), and the deadzone with movement "feels way off" ([Focus forums](https://forums.focus-entmt.com/post/98360))
- **Squad:** "realistic" sway and suppression make accurate shots hard — [Steam review](https://steamcommunity.com/id/_Scripted/recommended/393380)
- **Ready or Not:** recoil "needs serious help", and the suppression screen effect is disliked — [Steam discussion](https://steamcommunity.com/app/1144200/discussions/0/4036979713114075963)
- **Arma 3:** the deadzone has lower sensitivity inside the zone and instant acceleration at the edge, which makes fine aim hard — [BI Feedback Tracker](https://feedback.bistudio.com/T60482)

### Inferences
- The lesson for an original game is to make the systems **predictable and learnable**, not random. Arma's stated goal was "authentic, learnable, manageable". Keep camera recoil modest, expose comfort sliders, keep reloads interruptible and not overly long, and keep deadzone sensitivity continuous across the zone edge, with a smooth catch-up rather than instant acceleration.

### Gaps
- I did not research Zero Hour or Arma Reforger-specific handling in depth, beyond the Reforger deadzone mod: no reliable sources surfaced within the search budget.
- No YouTube transcript analyses were retrieved.
