# Sound Design and Audio Programming for Realistic FPS / Bodycam-Style Games (Unity 6, macOS, small team)

Research date: 2 December 2026. Sources range from 2009 (Frostbite HDR) to September 2026 (Bodycam v0.8 audio overhaul). Several primary pages could not be fetched in this session (Audiokinetic pricing and docs and the Unreal Engine Insurgency spotlight returned 403; the FMOD licensing page came back empty; Rob Maher's gunshot-acoustics PDF on exponent.montana.edu was blocked by the session's network settings). Where that happened, the finding relies on search-result snippets of the official page, and that is noted.

## 1. Gunshot sound design: layering, distance, indoor/outdoor, suppressed, cracks, casings, reloads; how the reference games do it

### Takeaway
The industry-standard gunshot is a set of separately rendered layers (transient, body, sub/LFE, mechanical, tail), assembled at runtime and driven by distance, environment, angle and rate of fire. Player weapons get every layer. NPC weapons get a cheaper close/far pair. Tails are swapped per environment. DICE moved from filtering a close sound to crossfading between real recordings made at several distances. Bodycam (Reissad Studio, UE5) rebuilt its whole weapon audio in September 2026 from new real-world acoustic recordings, tuned to how a body-camera mic hears gunfire.

### Cited Findings
**Layer template**
- Mark Kilborn's FPS gunshot template (Reaper) uses five independently routed layers, rendered separately for the engine: Body (core), Transient (initial attack), Sub/LFE, Mechanical (moving parts) and Tail (decay/reverb). He builds multiple variations of every shot so repeated fire is not identical. Plugins shown: FabFilter Pro-Q 3, Kazrog KClip 3, Waves Renaissance Bass, Black Box HG-2 and oeksound Soothe 2; the page does not say which plugin goes on which layer. Source material: the "King Collection: Guns" library — [Pro Sound Effects blog (page © 2024)](https://blog.prosoundeffects.com/how-to-sound-design-first-person-shooter-gunshot-sound-effects-with-mark-kilborn)
- Ronny Mraz (Splice, 3 June 2021):
  - Weapon layers are mechanics (mic mounted on the weapon), body/close detail, LFE ("intentionally engages the sub"), far detail and tail.
  - The tail is kept separate so it can be swapped by environment (e.g. rainforest vs desert) and can fire at a different time than the body.
  - Player weapons get full layering. NPC weapons get near and far layers only, to save RAM/CPU, allow more simultaneous instances and leave frequency space for the player's gun.
  - Example variation counts: 4 close, 3 mechanics, 4 tails and 2 detail layers, combined at runtime with randomised pitch and volume.
  - Millisecond offsets between layers avoid stacked transient peaks and add depth.
  - Gameplay can drive the sound, e.g. ammo depletion and ADS vs hip fire, through middleware (FMOD in the example) — [Splice](https://splice.com/blog/?p=16617)
- Recording tips from the same article: record from behind the shooter for FPS perspective, with a stereo pair (ORTF, MS or LCR) a few metres back. Use open fields for reflection-free mid/far takes. Avoid tree lines, hills and power lines, which add unwanted reflections — [Splice](https://splice.com/blog/?p=16617)
- One secondary guide says the mechanical layer reads best roughly 10–25 ms after the initial impulse (not a primary source) — [search summary of liortega.com / gamerforfun](https://www.liortega.com/post/first-person-shooter-gun-sound-design)

**Battlefield 1 (DICE, A Sound Effect interview, 10 Nov 2016)**
- Weapons were recorded at many distances and in many environments: forests, fields, mountains, trenches, barns and urban areas. Core-report sessions were held in deserts, where the report does not reflect.
- Microphones included dynamics, kick mics, shotguns and close lavaliers, plus stereo/surround arrays (AB, XY and stereo shotguns).
- Weapon foley was performed in-house with a stereo pair above the gun plus a lav on the weapon.
- Implementation: recordings were chopped into shared and unique pieces and reassembled in Frostbite ("synthesizers that used no synthesis"). The pieces vary with distance, environment, angle and rate of fire.
- Key quote: "Before, we had modeled the distance to a sound with filters. Now we can record the same event from several distances and just crossfade between them."
- The mix philosophy is film-like: loud sounds reduce quieter ones so fewer sounds play at once — [A Sound Effect](https://www.asoundeffect.com/battlefield-1-sound/)
- Ben Minto (DICE): "a weapon patch may combine many different layers at runtime... different reflections based on environment type or different tails depending on distance from the listener" — [A Sound Effect, Ben Minto](https://www.asoundeffect.com/game-audio-future-ben-minto/)

**Insurgency: Sandstorm (New World Interactive, UE4, 2018)**
- Uses "a layered playback system which allows us to alter any number of those individual weapon layers in real-time, in response to in-game events such as distance, occlusion, location, direction, spatialisation."
- Executive Producer Mark Winter: firing an assault rifle in a small shop sounds very different from firing the same weapon outdoors.
- These quotes come from search snippets of the Unreal Engine spotlight (24 Dec 2018); the page itself returned 403 — [Unreal Engine spotlight](https://www.unrealengine.com/spotlights/how-insurgency-sandstorm-raises-the-bar-for-realistic-first-person-shooters)
- A fan post citing a VentureBeat interview says each sound has "200+ components" mixed in-game. This is secondhand and unverified — [Focus forums](https://forums.focus-home.com/post/77684)
- Xbox Wire (13 Sep 2021): the sound design lets players "draw several conclusions just by listening", and identifying weapons by ear is "an acquired skill" — [Xbox Wire](https://news.xbox.com/en-us/2021/09/13/creating-immersion-and-intensity-in-insurgency-sandstorm/)
- A user who says he works in game audio criticised Sandstorm: the initial "PANG" is quieter and the reverb louder than in Insurgency (2014), so shots feel "compressed." This is opinion — [Focus forums](https://forums.focus-entmt.com/post/141304)

**Bodycam (Reissad Studio, UE5)**
- Devlog #2 (August 2026 previews) covers rebuilt audio tech, including "proprietary sound propagation systems developed after the team spent hours analyzing how gunshots actually sound through a body camera microphone" — [TechTimes, 19 Aug 2026](https://www.techtimes.com/articles/324962/20260819/bodycam-v08-devlog-stress-driven-reloads-lead-locked-loaded-overhaul.htm)
- The v0.8 "Locked & Loaded" update (press release dated 3 Sep 2026) remade the audio "from the ground up with fresh real-world acoustic recordings," with improved mixing and detailed suppression mechanics. The press release was only seen as a search snippet; the page returned 403 — [Gamespress](https://www.gamespress.com/Reissad-Studio-Releases-Locked-and-Loaded-Update-For-Ultra-Realistic-F)
- A post-release guide says:
  - Reissad built a new "Organic Reverb" system "that analyzes the environment in real time."
  - Weapon audio was rebuilt, along with footsteps, suppression effects, bullet cracks, bullet fly-bys and shockwaves.
  - Propagation was redesigned for corridors, rooms, stairwells, windows and open areas, "with improved vertical audio" — [dtgre guide, Sep 2026](https://www.dtgre.com/2026/09/bodycam-locked-loaded-guide-whats-new-v08-what-changed.html?m=1)
- Reissad's X account posted "Every reload sound has been remade" and "The Technology Behind Bodycam's Realistic Audio" (2026) — [X post](https://x.com/ReissadStudio/status/2093293424384381300), [X post](https://x.com/ReissadStudio/status/2090787388645687305)

**Escape from Tarkov (Battlestate, Unity)**
- The "Binaural Sounds" setting turns on Steam Audio — [guided.news](https://guided.news/en/gaming/escape-from-tarkov-steam-audio-explained/) (secondary)
- Patch 0.16.7 reworked the subsystem that checks obstructions between listener and source. Its notes list better penetration between floors and on stairways, better occlusion for windows and doors, and reduced bush loudness — [Wccftech](https://wccftech.com/escape-from-tarkov-patch-0-16-7-adds-fixes-for-audio-ai-and-several-highly-requested-quality-of-life-updates/)
- This matters for us because Tarkov is a large Unity title that relies on Steam Audio plus custom occlusion.

**Ground Branch (BlackFoot Studios)**
- The credited sound designer is Mikolaj "Mikson" Lawinski, who later moved to Infinity Ward. No technical write-up of the weapon audio was found — [groundbranch.com dev team](https://groundbranch.com/about/dev-team)

**Supersonic crack and thump (physics for flyby design)**
- A supersonic bullet's crack (shockwave) arrives before the muzzle "thump," because the crack travels at bullet speed and the thump at the speed of sound.
- The Army FM 23-10 rule of thumb is about 600 yards per second of crack-to-thump delay. The method is only reliable to about 500 m — [search summary citing FM 23-10 and shooter-location patents](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/7710828)

### Inferences
- **Unity layer recipe**
  - Player gun, per shot: one-shot `Transient+Body` (randomised from 4–6 variants), `Mech` (offset about 10–20 ms), `Sub` (2D, to the LFE-ish bus), and `Tail` chosen by an environment tag (Outdoor-Open, Outdoor-Urban, Indoor-Small, Indoor-Large, Tunnel/Concrete).
  - NPC guns: Close and Far clips crossfaded by distance (BF1 approach), plus a Distant "thump" clip beyond about 200–300 m, with the tail chosen by the shooter's environment.
- **Auto fire:** do not loop. Retrigger per round with variants, and play a separate "tail-out" when the trigger is released so tails don't stack into mush.
- **Crack/whiz:** when a supersonic round passes within a few metres of the listener (closest point of approach to the ray), play a crack at the CPA position immediately, then the muzzle report delayed by distance/343 m/s. Subsonic or suppressed rounds get a whiz/zip instead of a crack. This delay is the cheapest big win for realism.
- **Suppressed shots:** keep the mechanical/action layer loud (the bolt and the ejection are now dominant). Drop the low-mid boom, shorten and darken the tail, but keep the crack for supersonic ammo. No source covered suppressed design specifically; see Gaps.
- **Shell casings:** play a per-surface brass "tink" sample set (concrete, metal, wood, dirt/grass muffled), triggered by physics collision events on the pooled casing, with velocity mapped to volume and a cooldown so one casing does not spam.
- **Dry fire and reloads:** reloads are foley sequences split into animation-event-driven pieces (mag release, mag out, pouch, mag in, bolt/slide release). Splitting lets the reload adapt to tactical vs empty reloads. Bodycam remade all of its reload sounds in 2026, a sign of how much reload foley matters in this genre.

### Gaps
- No primary source on suppressed-weapon design specifics, Ground Branch's implementation, or a Tarkov sound-designer interview.
- No source on Unrecord's audio. DRAMA studio has published no audio interview that I found.
- No primary GDC talk text for Insurgency Sandstorm's weapon system, since the VentureBeat interview was not retrieved.

## 2. Environment acoustics: reverb zones, occlusion/obstruction, propagation through doorways, early reflections, metro tunnel vs open construction site

### Takeaway
Unity's built-in tools are listener-based reverb zones (a spherical blend between min and max distance) plus per-source filters. There is no geometry-aware occlusion, propagation or reflections. These come from Steam Audio (free, open source; occlusion, transmission, reflections, baked reverb and pathing), or from middleware (Wwise Spatial Audio rooms and portals; FMOD plus your own raycasts or Steam Audio's FMOD plugin). Steam Audio's Unity docs still list macOS as 64-bit Intel only, so Apple Silicon support for the Unity plugin is unconfirmed.

### Cited Findings
- **Unity 6.3 `AudioReverbZone`:**
  - Reverb is applied based on where the Audio Listener sits inside the zone.
  - Min Distance is the radius of full effect. Max Distance is where it begins to blend in. Outside that radius there is no effect.
  - It takes a Reverb Preset (e.g. `AudioReverbPreset.Cave`) and shares its parameters with the Audio Reverb Filter.
  - Zones "can be mixed." The page does not document how overlaps blend or whether occlusion applies; `AudioSource.reverbZoneMix` controls the send — [Unity 6.3 manual](https://docs.unity.com/en-us/engine/6000.3/manual/audio/reference/class-audio-reverb-zone)
- **Steam Audio for Unity, platforms and setup:**
  - Platforms: Unity 2017.3+; Windows 7+; Linux; macOS 10.7+ "64-bit Intel" only (Apple Silicon not listed); Android; iOS 11+.
  - Install: import `SteamAudio.unitypackage`. In Project Settings > Audio, set the Spatializer Plugin to "Steam Audio Spatializer" and the Ambisonic Decoder to "Steam Audio Ambisonic Decoder." Tick Spatialize on each AudioSource.
  - In Unity 2021.2+ the plugin adds a `STEAMAUDIO_ENABLED` define. Wrap Steam Audio code in it to avoid build errors on unsupported platforms — [Steam Audio Unity docs](https://valvesoftware.github.io/steam-audio/doc/unity/getting-started.html)
- **Steam Audio releases** (latest is v4.8.1, 11 Feb; v4.8.0 was 26 Nov; years not shown on the page but inferred as 2026/2025):
  - v4.8.1: Unity menu options to bake all pathing and reverb in the scene, and a fix for an exception when using middleware with pathing.
  - v4.8.0: multi-object editing for SteamAudioSource.
  - v4.7.0: Reverb Data Point component, and better pathing performance (baking and runtime).
  - v4.6.1: fix for a crash when using pathing.
  - v4.6.0: added Wwise as an audio engine. The Wwise plugin is explicitly listed as supporting macOS Intel and Apple Silicon.
  - All features are supported: HRTF, directivity, occlusion, transmission, reflections, reverb and pathing — [GitHub releases](https://github.com/ValveSoftware/steam-audio/releases)
- A GitHub issue reports "Pathing not working" on v4.6.1 with Unity 6 in a clean project (on Windows) — [Issue #439](https://github.com/ValveSoftware/steam-audio/issues/439)
- A third-party project notes that the 4.6.0 Apple Silicon claim covers the Wwise integration and is not proof for other builds. This is a personal source — [voice-compass issue](https://github.com/UtakataKyosui/voice-compass/issues/18)
- **Tarkov:** the occlusion rework improved penetration between building floors and on stairways, and occlusion for windows and doors, which shows the typical hard cases are stairs and vertical spaces — [Wccftech](https://wccftech.com/escape-from-tarkov-patch-0-16-7-adds-fixes-for-audio-ai-and-several-highly-requested-quality-of-life-updates/)
- **Bodycam 2026:** real-time environment-analysing "Organic Reverb," and propagation redesigned per corridor, room, stairwell, window and open area — [dtgre guide](https://www.dtgre.com/2026/09/bodycam-locked-loaded-guide-whats-new-v08-what-changed.html?m=1)
- **Insurgency: Sandstorm:** weapon layers respond in real time to occlusion and location — [Unreal Engine spotlight (snippet)](https://www.unrealengine.com/spotlights/how-insurgency-sandstorm-raises-the-bar-for-realistic-first-person-shooters)

### Inferences
- **DIY raycast occlusion in Unity (no middleware)**
  - Per active source, a few times per second (staggered across frames), raycast from the listener to the source against an "AudioOccluder" layer mask.
  - Count the hits, or sum a per-material thickness factor.
  - Drive an `AudioLowPassFilter` cutoff (about 22 kHz clear → about 1–2 kHz behind a wall) and a volume drop (−6 to −15 dB). Smooth with lerp to avoid zipper noise.
  - Obstruction (a direct path blocked but the same room) should mostly cut the direct path's highs while keeping the reverb send.
  - For doorway propagation without Steam Audio pathing: place portal nodes at doorways, run a BFS/A* over a room graph, and virtually reposition the source to the nearest portal on the path (the Wwise rooms/portals idea).
- **"DIY Organic Reverb" in Unity (an approximation of what Bodycam describes)**
  - Fire about 6–12 rays from the listener (up, sides, forward/back) every few hundred ms.
  - Estimate enclosure (percentage of rays hitting within N m) and average distance.
  - Map these to Audio Mixer exposed parameters (reverb decay, room level, early-reflection delay), or blend between mixer snapshots ("Outdoor", "Room", "Hall", "Tunnel").
- **Metro tunnel vs open construction site**
  - Tunnel: long, dense, low-mid-heavy decay (concrete and tile, about 2–4 s), strong flutter/slap along the tube axis, very short pre-delay, low ambience floor (electrical hum, ventilation, distant train rumble). Gunshots feel enormous and the tail dominates.
  - Construction site: mostly outdoor. Short or no tail, but discrete late echoes (slap-back) off concrete frames and buildings at 50–200 m, giving 150–600 ms delays. High wind and machinery ambience. Metal scaffolding rings on impacts. Shots read as a sharp crack, then sparse echoes.
  - Implement the slap echoes as a delay-based "echo emitter" placed at the nearest large façade (raycast), not as a reverb.
  - The Unity built-in reverb presets (Cave, Hangar, StoneCorridor, Parkinglot, City) are good starting points for each.
- **Built-in Unity limits**
  - Zones are listener-centric and spherical.
  - The built-in reverb sits on FMOD's single global reverb. Treat as unverified: many sources at once in different rooms all get the listener's reverb, not their own.
  - Better: per-environment tails baked into gunshot assets (point 1) plus mixer-bus reverbs, rather than relying on ReverbZones for weapons.

### Gaps
- Wwise Spatial Audio docs (Rooms/Portals/Diffraction) returned 403, so no direct citation for its propagation details.
- No confirmation of Steam Audio Unity Apple Silicon (arm64) native support as of v4.8.1. Must be tested on the target Mac: check whether the bundle contains arm64 slices with `lipo -info` on `phonon.bundle`.

## 3. Bodycam mic characteristics: what real bodycam audio sounds like and how to recreate it

### Takeaway
Real body-worn cameras historically used one small omnidirectional mic tuned for speech, mounted on the chest and partly covered by clothing. Newer units (Axon Body 3, 2019) use four omnidirectional mics with DSP to suppress wind and ambient noise in favour of voices. Field gunshot recordings typically clip and distort. Recorders near the radio speaker-mic get swamped by radio audio. Bodycam's developers explicitly modelled "how gunshots actually sound through a body camera microphone." Recreating that means degrading a clean mix with a mic/codec chain, not authoring "bad" source assets.

### Cited Findings
- **Axon Body 3 (article 3 Sep 2019):**
  - Four omnidirectional digital mics (up from one on the previous design), two on the front and two on the bottom, a few centimetres apart.
  - Sample rate raised to 48 kHz.
  - A Qualcomm DSP uses arrival-time differences to locate sources and "de-emphasize wind or ambient noise so human voices stay primary." Nokia OZO Audio was used initially.
  - Tested in wind on bike rides and with nail guns and blank-firing guns in a custom sound chamber.
  - Officers face traffic, shouting, crowds, dogs and music, while many audio technologies are designed for quieter environments — [Axon](https://www.axon.com/news/technology/the-making-of-axon-body-3-adventures-in-audio)
- Body cameras placed near a remote speaker microphone (shoulder radio) can be swamped by radio audio — [Motorola Solutions blog, 28 Sep 2017 (search snippet)](https://blog.motorolasolutions.com/en_us/body-worn-camera-audio-evidence)
- Forensic acoustics (Rob Maher, Montana State): recordings under carefully controlled conditions show no clipping or waveform distortion, "which is not typical of gunshot recordings made in the field." This comes from a search snippet; the PDF was blocked in this session — [Maher AES paper](https://exponent.montana.edu/rmaher/publications/maher_aesconf_0614_1-7.pdf)
- General audio: 0 dBFS is the digital ceiling. Loud sudden sounds clip, and wind on an exposed mic masks speech frequencies — [Insta360 guide (search snippet)](https://www.insta360.com/blog/how-to-fix-audio-clipping-muffled-sound.html)
- **Bodycam (Reissad):** audio propagation was developed after analysing gunshots through a body-camera mic (Devlog #2, Aug 2026) — [TechTimes](https://www.techtimes.com/articles/324962/20260819/bodycam-v08-devlog-stress-driven-reloads-lead-locked-loaded-overhaul.htm). Reissad also published a video, "This Is What Real Gunshots Sound Like in Bodycam" — [YouTube](https://www.youtube.com/watch?v=pExW0b_Qlng)

### Inferences
These are a design recipe from audio-engineering practice; they are not sourced to any bodycam game.

- **"Bodycam mic" master chain in Unity:** route everything diegetic to a `BodycamMic` mixer group with the following chain.
  1. Sum to mono (or near-mono), or make sources 2D-heavy with a low `spatialBlend`. The camera is one point on the chest, so HRTF and wide stereo work against the look. Offer an "Immersive HRTF" option vs a "Bodycam mono" option.
  2. Band-limit with a high-pass at about 150–250 Hz and a low-pass at about 7–10 kHz, which gives the small-capsule, speech-tuned character. The Unity mixer's Highpass/Lowpass/ParamEQ cover this.
  3. AGC emulation: a Compressor with high ratio, fast attack and slow release (about 0.5–2 s), plus heavy makeup gain. Quiet scenes come up noisy (room tone, hiss and rustle loud). After a gunshot everything ducks, then "breathes" back up, which is the pumping effect. Unity's built-in Compressor can be driven per shot by script through an exposed parameter that dips the makeup gain.
  4. Clipping: a Distortion or hard-clip stage, or pre-clipped gunshot variants, so the gunshot transient flat-tops. Real field recordings clip, and this is the signature crunch of bodycam gunfire. Also blend in a short "mic overload" noise burst and a brief dropout or low-level crackle after very close shots.
  5. Codec colour: light bit-crush or sample-rate reduction (subtle, e.g. 16–22 kHz equivalent band and mild quantisation noise), plus constant low-level hiss.
- **Diegetic layers specific to a chest mic**
  - Fabric and gear rustle, driven by player velocity and turn rate, which is very loud relative to the world because it is centimetres from the capsule.
  - Wind noise: low-frequency rumble bursts when running or outdoors, gated by player speed and wind volume.
  - The player's own breathing and voice, louder and drier than everything else.
  - Shoulder radio chatter: band-passed about 300–3400 Hz, distorted and clipped, often overloading the mic.
  - Handling bumps when the player hits walls, goes prone or vaults.
  - Clipping and pumping must be scaled for comfort and offered as an accessibility toggle, because harsh distortion causes listening fatigue.

### Gaps
- No technical write-up or interview found on Unrecord's (DRAMA) audio approach.
- No interview with Bodycam's sound staff explaining their mic emulation chain. Only marketing-level descriptions and the devlog video exist.
- No authoritative spec found on whether specific bodycam models record mono vs stereo, or on their AGC/limiter behaviour, beyond the Axon article.

## 4. Footsteps per surface, gear rattle, breathing/effort, voice lines

### Takeaway
I found little direct sourcing beyond the genre references: BF1 recorded weapon foley with a stereo pair plus a lav, and Bodycam's 2026 update rebuilt footsteps alongside weapons. The standard practice (surface-tagged footstep sets, velocity and stance-driven gear layers, stamina-driven breathing) has to come from general practice.

### Cited Findings
- **Battlefield 1 foley:** performed in-house with a stereo pair directly above the gun plus a lav on the weapon. Substitute objects with similar action and materials were often used. The interview's guidance on mics was "more is more" — [A Sound Effect](https://www.asoundeffect.com/battlefield-1-sound/)
- **Battlefield 1 voices:** BF1 voice actors played catch with cinderblocks while recording, to get genuine physical effort — [PC Gamer](https://www.pcgamer.com/battlefield-1s-voice-actors-played-catch-with-cinderblocks-while-recording-their-lines/)
- **Bodycam v0.8 (Sep 2026):** footsteps improved alongside weapon audio — [dtgre guide](https://www.dtgre.com/2026/09/bodycam-locked-loaded-guide-whats-new-v08-what-changed.html?m=1)

### Inferences
- **Footsteps**
  - Fire from animation events or distance travelled.
  - Raycast down to read a `PhysicMaterial` or a `SurfaceType` component/tag (concrete, metal grate, wood, gravel, dirt, puddle/water, tile, glass debris).
  - Use 6–10 variants per surface with no immediate repeats (shuffle bag), ±5% pitch and ±2 dB volume.
  - Separate heel and toe and "scuff" layers for walk, run, crouch and land.
  - Add a gear "jingle" layer per footstep scaled by loadout weight.
- **Gear and breathing**
  - Gear rattle: loop or one-shot layers keyed to movement speed, ADS raise and turn speed.
  - Breathing: stamina-driven state machine (calm → elevated → exhausted) with crossfades, plus hold-breath and exhale on ADS.
  - In bodycam framing, the player's breath and rustle should sit close-miked and dry.
- **Voice**
  - Short barks, with radio processing for team callouts.
  - Record effort lines physically, as with BF1's cinderblocks.

### Gaps
- No primary source on surface-footstep systems in Tarkov, Ground Branch, Bodycam or Unrecord.

## 5. Mixing: loudness targets, HDR audio, ducking, prioritisation and voice limits, attenuation curves, HRTF

### Takeaway
DICE's HDR audio (Frostbite; GDC 2007 and 2009) is the reference model for FPS mixing. It measures loudness at the listener and slides a window so the loudest sounds define the mix and quieter sounds drop out. It is "not compression": it works on logical loudness values, uses loudness as priority, and acts as a culling algorithm. Wwise has had HDR since v2013.1. Unity has no built-in HDR, so it must be approximated with mixer ducking or script-side priority.

### Cited Findings
- **DICE HDR audio**
  - GDC 2009, "How HDR Audio Makes Battlefield: Bad Company Go BOOM" (Anders Clerwall, DICE). HDR measures loudness at the listener position and scales all sources accordingly — [Frostbite/EA news](https://ea.com/frostbite/news/how-hdr-audio-makes-battlefield-bad-company-go-boom)
  - From the DICE deck: "HDR Audio is not compression, all sounds are played uncompressed." It works on logical loudness values, not the waveform. "Loudness is a good approximation for 'importance' especially in FPS game," and HDR functions as a culling algorithm. This comes from search snippets of the slides — [Frostbite slides via search](https://www.slideshare.net/slideshow/adaptive-mixing-in-frostbite/3128152)
  - Clerwall's summary: "every sound is important, but not at the same time" — [Designing Sound, L-X Buffoni, 21 Jun 2013](https://designingsound.org/2013/06/21/finding-your-way-with-high-dynamic-range-audio-in-wwise/)
- **Wwise HDR (same article)**
  - Introduced in v2013.1. It acts as a dynamic range compressor on the logical volume of voices, a "behavioral dynamics effect."
  - Artifacts: coloration (window moving too fast), pumping (attack/release badly set), and an unnatural lull after an impact if the system ignores the amplitude envelope.
  - Recommended practice:
    - Start with a traditional mix and push only a few sounds above the threshold.
    - Use a finite ratio rather than an infinite one.
    - Enable envelope tracking.
    - Hand-edit envelopes, e.g. a short silence before an explosion's main energy.
    - Don't rely entirely on extreme dB SPL values.
  - Earlier reference: Strandberg and Möllerstedt, GDC Austin 2007, "Adaptive Mixing in Frostbite" — [Designing Sound](https://designingsound.org/2013/06/21/finding-your-way-with-high-dynamic-range-audio-in-wwise/)
- **BF1 dynamic mix:** loud sounds reduce the amplitude of quieter ones, so fewer sounds play at once. BF1 also reduced the number of sounds per speaker for Dolby Atmos ceiling speakers on PC — [A Sound Effect](https://www.asoundeffect.com/battlefield-1-sound/)
- **Non-player weapons:** simplified to near/far layers to allow more simultaneous instances and keep frequency space for the player's weapon — [Splice](https://splice.com/blog/?p=16617)
- **Battlefield 6 (2025/26):** a forum thread complained about distant gunfire positioning, citing BF1 as the benchmark for distance-based sample blending. This is user opinion — [EA forums](https://forums.ea.com/discussions/battlefield-6-technical-issues-en/audio-follow-up-distant-gunfire-positioning/13594688)

### Inferences
- **Loudness targets**
  - Common practice for console and PC games, from the Sony ASWG-R001 recommendation (−24 LUFS integrated, ±2 LU, for home console; mobile/handheld about −18) and true-peak around −1 dBTP. Not verified in this session; cite ASWG directly before relying on it.
  - In a bodycam game, gunfire will hit the ceiling constantly. Keep a true-peak limiter on the master and leave headroom on buses.
- **Unity "poor man's HDR"**
  - Give each sound category a loudness value. A central `AudioManager` tracks the loudest currently playing event and computes a window top that decays with a release time.
  - Sounds more than about 30–40 dB below the top are skipped or virtualised, with their AudioSources returned to the pool.
  - Mixer side: Send from the `Weapons` group to a Duck Volume effect on the `Ambience`/`Foley` groups (sidechain ducking). Snapshots handle states (ADS, suppressed/tinnitus, underwater, menu).
- **Voice limits**
  - Unity Project Settings > Audio has Max Real Voices (default 32) and Max Virtual Voices (default 512). `AudioSource.priority` runs 0 (highest) to 256 (default 128).
  - Set player weapon = 0, nearby NPC guns about 32–64, ambience about 200.
  - Not verified against Unity 6.3 docs in this session.
- **Attenuation:** use custom rolloff curves (Logarithmic is too steep for guns). Pair the close/far sample crossfade with a flatter curve that keeps distant gunfire audible at hundreds of metres, because gunfire is a gameplay cue. Add air absorption via a low-pass filter over distance.
- **HRTF:** Steam Audio's spatializer gives binaural HRTF on headphones, as with Tarkov's "Binaural Sounds" option. For a bodycam mono aesthetic, consider HRTF for gameplay legibility but band-limited, or a player toggle.

### Gaps
- Could not fetch the original Frostbite HDR slide numbers (window size, release times).
- Did not verify current Unity 6.3 values for voice limits or the ASWG loudness numbers in this session.

## 6. Unity implementation: built-in vs Steam Audio vs FMOD vs Wwise on macOS; licensing; pooling; randomisation

### Takeaway
For a small Unity 6 team on macOS:
- **Built-in Unity audio** (Audio Mixer, snapshots, Duck Volume, filters) plus a custom pooled AudioSource manager and raycast occlusion is enough for a strong result at zero cost.
- **Steam Audio** is free and open source, adds physics-based occlusion, reflections and pathing, and integrates with Unity, FMOD and (since v4.6.0) Wwise. But its Unity docs still say macOS Intel only, so test on Apple Silicon.
- **FMOD Studio** is free for Indie (budget under $600k and company revenue under $200k/year) and is the most common middleware choice for small Unity teams.
- **Wwise** is free under about a $250k budget (secondary sources), with a 200-asset limit on the non-indie free trial.

### Cited Findings
- **FMOD licensing**
  - Free Indie licence for projects with a development budget under $600k. The FMOD Studio page describes Indie as "Free or $2,000/title" and "Free when company revenue <$200k." The official pages were seen via search snippets because the licensing page rendered empty — [fmod.com/licensing](https://fmod.com/licensing), [fmod.com/studio](https://fmod.com/studio)
  - Older articles cite a $500k budget ceiling, now superseded — [gamefromscratch](https://gamefromscratch.com/fmod-offer-indie-friendly-pricing-options/)
  - Paid tiers (secondary source, 2026): Basic $6,000/title for budgets of $600k–$1.8M, Premium $18,000/title above $1.8M — [tool.news](https://tool.news/compare/wwise-vs-fmod/)
- **Wwise licensing** (secondary sources; Audiokinetic's pricing page returned 403):
  - Free Indie licence under a $250k budget; Pro from $8,000 ($250k–$2M); Premium from $25,000 (over $2M).
  - The free trial without an Indie licence is limited to 200 media assets. Pricing is region-dependent, and one source mentions per-platform and DLC licences — [tool.news](https://tool.news/compare/wwise-vs-fmod/), [StraySpark 2026](https://www.strayspark.studio/blog/wwise-fmod-metasounds-audio-middleware-comparison)
  - Wwise is now Sony-owned — [LabHub 2026 middleware overview](https://labhub.hopto.org/blog/culture/2026-05-16-game-audio-middleware-2026-wwise-sony-fmod-steam-audio-resonance-tempest-3d-metasounds-deep-dive?lang=en) (secondary)
- **Steam Audio:**
  - Unity plugin platforms list macOS "64-bit Intel" only. Setup is via the Spatializer/Ambisonic Decoder settings. Use the `STEAMAUDIO_ENABLED` define — [Steam Audio Unity docs](https://valvesoftware.github.io/steam-audio/doc/unity/getting-started.html)
  - The Wwise plugin supports macOS Apple Silicon (v4.6.0). v4.8.1 is the latest release — [GitHub releases](https://github.com/ValveSoftware/steam-audio/releases)
- **Reverb Zone scripting:** add an `AudioReverbZone` component, then set `minDistance`, `maxDistance` and `reverbPreset` — [Unity 6.3 manual](https://docs.unity.com/en-us/engine/6000.3/manual/audio/reference/class-audio-reverb-zone)
- **Randomisation:** multiple exports per layer combined at runtime with randomised pitch and volume reduce ear fatigue — [Splice](https://splice.com/blog/?p=16617). Kilborn builds multiple variations for nonlinear playback — [Pro Sound Effects](https://blog.prosoundeffects.com/how-to-sound-design-first-person-shooter-gunshot-sound-effects-with-mark-kilborn)

### Inferences
- **Recommended stack for this project** (Unity 6, macOS, small team, already HDRP)
  1. Start with built-in Unity audio and an Audio Mixer: groups Master > {SFX > Weapons_Player, Weapons_NPC, Impacts, Foley, Footsteps; Ambience; Voice/Radio; UI; Music} > BodycamMic chain. Snapshots: Default, ADS, Indoors, Tunnel, Suppressed/Tinnitus, Pause.
  2. Write an `AudioManager` with an AudioSource pool (pre-instantiate about 32–64 sources, return them on `!isPlaying`), priority-based stealing, shuffle-bag clip selection and ±pitch/±volume jitter. Pooling avoids Instantiate/Destroy GC spikes and runaway voice counts.
  3. Add raycast occlusion (low-pass plus volume) and environment classification by ray probes, which swaps gunshot tail sets and mixer snapshots.
  4. Evaluate Steam Audio only after confirming arm64 support on the target Mac. If it is Intel-only, Unity's Apple Silicon editor and players will not load it natively. Possible workarounds (unverified): the Intel Unity editor under Rosetta, or Steam Audio through FMOD.
  5. Switch to FMOD (free Indie) if the team wants designer-authored events (multi-instrument weapon events with distance parameters, scatterer instruments for casings, built-in randomisation, Live Update on Mac). Wwise suits a team that needs Rooms/Portals propagation out of the box. Wwise's 200-asset trial limit and the stricter budget cap make it less attractive unless the Indie licence applies.
- **Unity 6 note:** keep gunshot clips "Decompress On Load" (short, frequent, latency-sensitive). Use "Compressed In Memory" for medium-length clips and "Streaming" for long ambience and music. Force mono on 3D one-shots to halve memory. This is common Unity practice and was not verified in this session.

### Gaps
- Could not verify FMOD for Unity's current macOS Apple Silicon status from official docs, though FMOD has long shipped universal macOS binaries; verify on install.
- Could not access official Wwise pricing to confirm 2026 numbers.
- Unity 6.x audio roadmap changes (any new audio system replacing the FMOD-based built-in engine) were not researched in this session.

## 7. Sound libraries (Boom, Soundly, free and CC0) and field recording tips

### Takeaway
The Sonniss GDC bundle (free, royalty-free, released yearly; 2026 edition about 7.47 GB, 347+ files from 17 vendors) is the best free starting point. Commercial gun libraries (e.g. King Collection: Guns, used by Mark Kilborn) give professional multi-perspective sources. For recording your own material, follow DICE and Splice practice: multiple distances, reflection-free open fields for core reports, mounted mics for mechanics, and stereo pairs behind the shooter.

### Cited Findings
- **Sonniss bundles**
  - Sonniss released a free GDC 2026 bundle: 347+ WAV files, 7.47 GB, from 17 vendors, "exactly the same files as we sell" — [Bedroom Producers Blog, 16 Mar 2026](https://bedroomproducersblog.com/2026/03/16/sonniss-gdc-2026-bundle/), [Rekkerd](https://rekkerd.org/sonniss-releases-gdc-2026-game-audio-bundle/)
  - Earlier bundles needed no attribution for commercial use and could be used in unlimited projects. Verify the 2026 licence text — [Bedroom Producers Blog](https://bedroomproducersblog.com/2026/03/16/sonniss-gdc-2026-bundle/)
  - Sonniss also gave away a "Historical Weapons Vol. 1" mini library free until 3 Sep 2026 — [Bedroom Producers Blog, 20 Aug 2026](https://bedroomproducersblog.com/2026/08/20/sonniss-free-sfx-august/)
- **Commercial:** Mark Kilborn's tutorial uses the King Collection: Guns library (Pro Sound Effects) — [Pro Sound Effects](https://blog.prosoundeffects.com/how-to-sound-design-first-person-shooter-gunshot-sound-effects-with-mark-kilborn)
- **Field recording tips**
  - BF1 recorded in deserts for reflection-free core reports, used dynamics, kick mics and lavs close up, and recorded the same event at several distances so it could be crossfaded — [A Sound Effect](https://www.asoundeffect.com/battlefield-1-sound/)
  - Record from behind the shooter. Use open fields for mid/far. Avoid tree lines, hills and power lines — [Splice](https://splice.com/blog/?p=16617)
- **Free source hub:** Freesound.org hosts CC0 and CC-BY content (licences vary per file) — [Freesound](https://freesound.org/forum/production-techniques-music-gear-tips-and-tricks/41636)

### Inferences
- **Libraries to evaluate** (no prices or terms checked this session):
  - BOOM Library: Assault Weapons, Guns, Gun Foley.
  - Soundly (subscription library plus free tier).
  - The Sonniss GDC archives from 2015–2026, all still downloadable.
  - Freesound, filtered to CC0.
  - For bodycam texture: record your own fabric rustle, gear and breath with a cheap lavalier or action camera worn on the chest. This is the most authentic way to capture the "chest mic" character, and it is free.
- Do not use recordings ripped from real bodycam footage. They raise copyright and ethical problems. Use them only as reference listening.
- Gunfire recording needs a licensed range, hearing protection, and recorders with dual-gain/32-bit float (e.g. Zoom F3/F6 class) to avoid clipping. Clipping can then be added deliberately in the bodycam chain.

### Gaps
- Did not verify current BOOM Library or Soundly pricing and licence terms as of late 2026.
- The 2026 Sonniss licence text was not read directly.
