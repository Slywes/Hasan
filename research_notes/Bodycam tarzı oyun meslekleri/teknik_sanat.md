# Technical Art for a Photorealistic Bodycam Game: Simulating a Body-Worn Camera Image in Unity 6 HDRP (macOS Metal)

Research date: 2 December 2026. Source dates are given inline. Unity docs moved partly from docs.unity3d.com to docs.unity.com during 2026, and several old HDRP 17.0 manual URLs now return 404. HDRP 17.x is the HDRP version that ships with Unity 6. Items under "Inferences" are engineering judgement or prior knowledge that I did not re-verify this session. Treat them as starting values to tune, not as facts.

## 1. What real body-worn camera footage looks like: sensor, lens, frame rate, exposure, compression, overlay, audio

### Takeaway
Real body cameras use small multi-megapixel sensors (Axon Body 4: 5 MP) behind very wide lenses. The diagonal field of view is usually about 150-164°, with roughly 128-130° horizontal and 68-73° vertical. They record 1080p or 1440p at up to 30 fps (some older units 25 fps) to MPEG-4/H.264 and burn a date/time/serial watermark into the top-right corner. The giveaways that matter for simulation are strong edge stretching, slow or blown exposure on light transitions, low-light noise, compression smearing, and rolling-shutter wobble/banding. Vendor sheets publish FOV and resolution but almost never sensor size, WDR figures or bitrate.

### Cited Findings
**Field of view / lens (vendor sheets)**
- Axon Body 4 (launched 2023): 160° field of view, 4:3 aspect-ratio option, "5 MP sensor", video resolution options 1440 / 1080 / 720 / 480, MPEG-4 format, 128 GB storage, battery 13+ h (one sheet) or 14 h (AU sheet). No frame rate is stated in the Body 4 sources found. — [Axon Body 4 Product Card EN_GB](https://cdn.mediavalet.com/usva/axon/lRL_NrK760OIbgl2z9W-bA/ixJhWEJZgU2E2WMqwDxsOw/Original/Axon%20Body%204%20Product%20Card%20Enterprise%20EN_GB.pdf); [Axon Body 4 Product Card EN_AU](https://cdn.mediavalet.com/usva/axon/4kQlURq_UEehDb7qo2kT4A/tQEC0HitokuIRoK98KeRXA/Original/Axon%20Body%204%20Product%20Card%20EN_AU.pdf); [Axon product page](https://www.axon.com/products/axon-body-4)
- The size of the FOV gain is contested. One source calls 160° an 18% increase over prior models, while Axon's Canada page cites a "39% visibility" gain, which is a different metric. — [Axon CA](https://www.axon.com/en-ca/products/axon-body-4); [Officer.com](https://www.officer.com/on-the-street/body-cameras/product/55377397/axon-body-4)
- Axon Body 2 (older): up to 30 fps, low light < 0.1 lux. — [Axon Body 2 spec sheet](https://axon-2.cdn.prismic.io/axon-2/93a03ad8-7a59-4afc-807d-76b2daa92017_Spec+Sheet+-+Axon+Body+2+-+ENG+-+UK.PDF)
- Axon Body Mini (spec sheet dated 18 May 2026): low light < 0.1 lux. — [Axon Body Mini Specs](https://cdn.mediavalet.com/usva/axon/ZcSXZCI2DUiwgseIubG-5w/Ea0M4hsKZUeH3BIw-3PhjA/Original/Axon%20Body%20Mini%20Specs%20-%2018%20May%202026%2C%20EN_US.pdf)
- Axon Body 3 marketing claims only "reduced motion blur and improved low-light performance", with no numbers. — [Axon Body 3 product card (reseller, 2026)](https://www.radiocoms.co.uk/wp-content/uploads/2026/03/Axon-Body-3-Product-Card-Radiocoms.pdf)
- Motorola Si500 (discontinued speaker-mic camera, datasheet Feb 2016): optical FOV diagonal 164° / horizontal 128° / vertical 68°; the camera head articulates 210°; low light is described only as "optimised". — [Si500 datasheet](https://motorolasolutions.com/content/dam/msi/docs/products/body-worn-cameras/si500/si500_datasheet_global_final_15-02-2016.pdf)
- Motorola V500: FOV H 130° / V 71° / D 150°, sensor 0.1 lux, 1920×1080 / 1280×720 / 640×360. This comes from a reseller-hosted sheet (2026 upload), not confirmed on Motorola's own site. — [V500 data sheet (reseller)](https://www.sflmobileradio.co.uk/wp-content/uploads/2026/06/v500-data-sheet_eng.pdf)
- WatchGuard/Motorola V300: 130° horizontal / 73° vertical, with an electronic "turret" that tilts the view +15° / −20°; up to 1080p (also 720p and 480p); Motorola markets it as "distortion-free" video. The older V200 recorded at 25 fps. — [V300 datasheet](https://aem-cloud-prod-cdn.motorolasolutions.com/content/dam/msi/docs/products/body-worn-cameras/v300-datasheet.pdf); [V300 product page](https://www.motorolasolutions.com/en_us/video-security-access-control/body-worn-cameras/v300.html); [V200 datasheet](https://www.motorolasolutions.com/content/dam/msi/docs/products/body-worn-cameras/v200_body_camera_data-sheet_anz.pdf)

**Perceived distortion**
- Police1 (Sgt. Jamie Borden, ret., 16 Aug 2024) compared an Axon 4 with a 50 mm lens on a crop-sensor camera. The wide lens stretches objects at the frame edges and makes subjects look farther away. The distance error can be "several feet or meters" depending on distance and focal length, which can change how time, speed and threat onset are perceived. — [Police1](https://www.police1.com/officer-safety/uncovering-the-hidden-distortions-in-body-worn-camera-footage)

**Frame rate, motion blur, low light, transitions**
- A 2015 BJA expert panel said frame rates below 25 fps suffer increased motion blur, and its storage estimates assumed 30 fps. Low-light compensation improves low-light video "but can affect scene and motion detail". H.264 was the industry standard, with H.265 compressing significantly more. — [BJA technical panel notes, 2015](https://bja.ojp.gov/sites/bja/files/media/document/bja-notes-from-expert-panel-technical-discussion-panel_update_5_8_15.pdf)
- Force Science (via BJA): "Going suddenly from bright to dim light or vice versa, a camera may briefly blank out images altogether." The camera records only in 2-D, so distances are hard to judge, and the automatic timestamp is "a gross number". — [Force Science / BJA](https://bja.ojp.gov/sites/bja/files/media/document/force-science-body-cameras.pdf)

**Compression**
- Recording devices "almost always compress video, both spatially (within each frame) and temporally (between the frames)", and compression artifacts degrade or distort visual information. — [Police1, 10 limitations of body cams](https://www.police1.com/police-products/body-cameras/articles/10-limitations-of-body-cams-you-need-to-know-for-your-protection-Y0Lhpm3vlPTsJ9OZ/)

**Rolling shutter**
- A forensic-video blog lists rolling shutter as the root cause of "jello cam, wobble cam, skew, fluorescent light banding, partial exposure", and says software fixes fail on complex curvature, banding and high-frequency wobble. The article itself returned 403, so only the search snippet was seen. — [Forensic VR on Medium](https://medium.com/forensic-vr/rolling-shutter-problems-and-solutions-for-law-enforcement-cameras-part-1-9d8bddb35d4b)

**Timestamp watermark**
- On Axon Body 3, the Evidence.com device profile has a watermark option that places date, time and camera serial number in the upper-right corner as a permanent overlay. A separate Axon help article covers time zone and DST in the watermark. — [Axon AB3 settings help](https://www.axon.com/help/axon-body-3/cameras-and-sensors/body/settings.htm); [Axon AB3 troubleshooting](https://www.axon.com/help/axon-body-3/cameras-and-sensors/body/troubleshooting.htm)
- A fan-made FiveM recreation uses an ISO-8601 date and a font it claims matches Axon's. This is a third-party source, not Axon documentation. — [cfx.re "Realistic Axon Body 3"](https://forum.cfx.re/t/dev-release-realistic-axon-body-3/4756138)

### Inferences
- **Choosing a lens target.** 160° on the Axon Body 4 is a diagonal figure. The Motorola sheets show that 150-164° diagonal corresponds to about 128-130° horizontal and 68-73° vertical. That vertical value is less than the horizontal value divided by 16/9 would give, which means a strongly non-rectilinear (fisheye-type) projection. A good target is about 128-130° H by 70° V, with a fisheye-style mapping and slightly stretched edges, not a rectilinear 130° camera.
- **Lens character not on spec sheets (prior knowledge, not verified):**
  - Mild chromatic aberration (CA) and corner softness.
  - Strong in-camera sharpening, which leaves bright/dark halos on high-contrast edges.
  - Deep blacks crushed by the codec.
  - Highlights that clip to white with a slight color shift instead of rolling off softly.
  - Auto white balance that drifts under sodium-vapor or LED light.
- **Auto exposure behaviour (prior knowledge plus Force Science).**
  - Body cams adapt in about 0.5-2 s and visibly "hunt".
  - Walking from outdoors into a dark interior gives a near-black image that then brightens.
  - A flashlight or muzzle flash pulls exposure down for a few frames.
  - WDR/HDR modes lift the shadows and flatten contrast. When the subject is backlit, faces often stay dark.
- **Low-light noise (prior knowledge).** It is mostly chroma and luma noise that the camera's temporal denoiser smooths out. The result looks like smeary blotches that trail behind moving objects, not like film grain. In the darkest areas the codec quantizes the noise into flat blocks.
- **Compression look (prior knowledge).** H.264 at body-cam bitrates (very roughly 4-8 Mbit/s at 1080p) looks like this:
  - 16×16 macroblocking in flat dark gradients.
  - Smearing and loss of detail when the camera moves fast. Bitrate collapses during running or turning.
  - "Breathing" detail that pulses with each keyframe (GOP) interval.
  - 4:2:0 chroma subsampling, so red/blue edges look soft and blocky.
- **Rolling shutter (prior knowledge).** The scanline readout on small CMOS sensors is about 15-30 ms. Fast yaw (turning) skews vertical lines. LED/fluorescent lights at 100/120 Hz flicker give rolling dark bands. A muzzle flash can light only part of the frame (a horizontal band).
- **Stabilization and mounting (prior knowledge).** Most chest-mounted cameras have little or no strong electronic image stabilization (EIS). The image bobs with each footstep at chest height, which is below eye height. The weapon is often out of frame or only at the bottom edge. The view is offset from where the player is looking, because a chest camera does not follow head turns.
- **Audio (prior knowledge).** A small omnidirectional mic with automatic gain control (AGC) hard-clips on gunshots. AGC then ducks or pumps the audio for about 0.5-1 s afterwards. Clothing rustle and wind noise come through as well.
- **Typical overlay (unverified; check real exports before shipping).** Something like `2024-03-14 T21:07:33 -0500 AXON BODY 3 X6xxxxxxx`, in a small white sans font with a dark outline, at the top right. In a game, avoid copying the Axon trademark exactly; fictionalize the brand name and serial.

### Gaps
- No primary spec found for: sensor size or model, frame rate for the Axon Body 3/4, bitrate or GOP length, WDR dB figures, auto-exposure adaptation timing, or EIS presence. Vendors do not publish these.
- The exact Axon watermark string format was not verified. The "Axon Camera Video Watermark Timestamp" help article could not be opened.
- The rolling-shutter article returned 403, so no readout-time numbers were obtained.
- No sourced information was found on mic clipping or AGC behaviour of specific models.

## 2. How Bodycam (Reissad) and Unrecord (DRAMA) achieved the look, and what players think is overdone

### Takeaway
Both games are UE5. The realism comes mostly from photogrammetry or scanned assets plus Lumen lighting. The "camera" layer is post-process materials on top:
- fisheye edge distortion
- a black border/vignette image placed in front of the camera, which moves with camera shake and picks up scene light
- chromatic aberration
- noise
- bloom/lens dirt
- interlacing or pixelation
- exposure swings (sky blowing out and recovering)
- camera sway

Neither studio has published parameter values. The main community complaints are motion sickness from sway and shake, and unwanted grain or chromatic aberration (CA).

### Cited Findings
- **Reissad Studio (Bodycam), 80.lv interview, 28 Sep 2023.**
  - The visuals were based on police bodycams and VHS because "the only camera with this type of degradation was either police bodycams or VHS".
  - Fisheye is built with a post-process volume using materials that distort the image edges.
  - The black borders are an image placed in front of the camera, so they react to camera shake, character movement and surrounding light.
  - Chromatic aberration and noise are layered on top.
  - Lighting is mainly Lumen plus HDRIs.
  - No parameter values are given.
  — [80.lv](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine/)
- **Bodycam on Wikipedia.** Lists dynamic fisheye lens distortion, chromatic aberration, camera sway and a minimal HUD with no crosshair. Viewmodels are simulated to imitate real police and military bodycam footage. Early Access began 7 June 2024. — [Wikipedia: Bodycam](https://en.wikipedia.org/wiki/Bodycam_(video_game))
- **Unrecord coverage.** The illusion is credited to lens distortion plus video effects like "interlacing, bloom, and pixelated faces". Coverage also points to the exposure effect where the sky goes from overblown to cloudy, and to photogrammetry. — [Digital Trends](https://www.digitaltrends.com/computing/unrecord-took-internet-by-storm/); [LevelUp](https://www.levelup.com/en/originals/unrecord-the-fps-that-is-revolutionizing-video-game-realism-how-does-it-look-like-this/)
- **Unrecord's developer published noclip/free-cam footage** to prove it was real-time. — [PC Gamer](https://www.pcgamer.com/unrecord-dev-posts-noclip-video-to-prove-the-realistic-bodycam-fps-isnt-fake)
- **Community recreations.**
  - Gorka Aranzabal made a UE5 "wobbly bodycam" tutorial modelled on Unrecord (80.lv, 25 Apr 2023). It covers material-editor post-process and distortion tips; values are only in the video. — [80.lv](https://80.lv/articles/tutorial-setting-up-an-unrecord-style-bodycam-effect-in-ue5); [YouTube](https://www.youtube.com/watch?v=JokvXpfVSEA)
  - A Fab "Bodycam Post-Process All-in-One" shader bundles fisheye, CA, lens dirt, digital sharpening and a date/time/session-ID overlay. — [Fab listing](https://www.fab.com/listings/cc5f9ed8-de14-4a59-996a-68744a2df36e)
  - A Ready or Not ReShade adds grain, distortion, compression artifacts, CA, vignette, bloom with lens dirt and an overlay. — [Nexus Mods](https://www.nexusmods.com/readyornot/mods/4866)
  - There is also an Unreal forums community tutorial. — [Unreal forums](https://forums.unrealengine.com/t/community-tutorial-how-to-create-a-bodycam-effect-in-unreal-engine/1922846)
- **Player reception.**
  - Steam users call the style a "motion sickness simulator" that causes tunnel vision. — [Steam discussion](https://steamcommunity.com/app/2381520/discussions/0/3883848063130922497)
  - Unrecord's developers said accessibility options and adjustable camera settings would be added against motion sickness. — [Wikipedia: Unrecord](https://en.wikipedia.com/wiki/Unrecord)
  - Commenters argue realism is "mainly the scanned high res assets and textures", and that the camera effects only add to the illusion. — [Steam discussion](https://steamcommunity.com/app/2381520/discussions/0/3883848063130922497); [TechSpot thread](https://www.techspot.com/community/topics/unreal-engine-5-game-unrecord-demos-stunningly-realistic-bodycam-graphics.280130/page-2)
  - A Dying Light bodycam ReShade says it looks better without the game's own film grain and CA. — [Nexus Mods](https://www.nexusmods.com/dyinglight/mods/1331)

### Inferences
- **What sells realism:**
  - Correct fisheye geometry with edge stretch.
  - Exposure that lags and over/under-shoots on light changes.
  - Clipped highlights and crushed blacks.
  - Chest-height camera with footstep bob and an offset from aim.
  - A 30 fps cadence look (heavy per-frame motion blur, not smooth 120 Hz motion).
  - In-camera sharpening halos.
  - Light compression smear during motion.
  - The burned-in timestamp.
- **What reads as fake or overdone:**
  - Uniform film grain everywhere, including bright skies. Real sensor noise lives in the shadows and is smeared by the denoiser.
  - Heavy RGB-split CA across the whole frame.
  - VHS tracking lines and glitch effects, which are not body-cam traits.
  - Constant random shake that is not tied to footsteps.
  - Heavy vignette.
- **Ship accessibility toggles from day one:** sway/bob intensity, distortion strength, grain, CA, motion blur, and an optional "clean" mode.

### Gaps
- No published post-process parameter values exist for either game. A frame-by-frame analysis of trailers or real footage would be needed.
- Real Reddit threads were barely represented in the search results. Sentiment is sampled from Steam, Nexus and news coverage.

## 3. Implementing it in Unity 6 HDRP (17.x): custom post-process, fullscreen Shader Graph, lens, exposure, rolling shutter, motion blur, sharpening, grain

### Takeaway
Use HDRP's built-in overrides where they are good enough: Exposure (Automatic Histogram or Physical Camera), Bloom with lens dirt, Vignette, Chromatic Aberration, Motion Blur and Film Grain. Implement the body-cam specific parts as one or two Custom Post Process volume components, written either as a Fullscreen Shader Graph or as HLSL:
- true fisheye remap
- rolling shutter
- sharpening halos
- noise weighted by luminance
- compression blocks
- watermark

Register them in the Custom Post Process Orders list. On Metal, avoid many separate full-screen passes: merge the effects into one shader.

### Cited Findings
- **Required files.** An HDRP custom effect needs a C# Custom Post Process Volume plus a full-screen shader, either a shader file or a Fullscreen Shader Graph created via Assets > Create > Shader Graph > HDRP. — [HDRP 17.0: Create and apply a custom post-processing effect](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/custom-post-processing-create-apply.html)
- **Ordering.** Effects must be registered under Project Settings > Graphics > Pipeline Specific Settings > HDRP > Custom Post Process Orders. There is one list per injection point, and HDRP executes them top to bottom. The injection point is chosen by an enum in the C# volume class. — same source
- **Wiring a Shader Graph to the volume.** Use the Fullscreen Master Stack, then set `const string kShaderName = "ShaderGraphs/Fullscreen_PostProcess";` in the volume script to match the graph's name and subcategory. — [HDRP 17.2: Use a full-screen shader with custom post-processing](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.2/manual/custom-post-processing-use-full-screen-shader.html)
- **Reading scene color in the graph.** In a Fullscreen Shader Graph, use the HD Sample Buffer node with source "Post Process Input". — [HDRP 17.0 create/apply](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/custom-post-processing-create-apply.html)
- **Dynamic resolution and DLSS.** The custom PP docs have a dedicated page on computing UVs correctly under dynamic resolution and DLSS. — [HDRP 17.0 Custom post-processing index](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Custom-Post-Process.html)
- **Custom Pass injection points** (the separate Custom Pass system) are documented with buffer availability per point. — [HDRP 17.0 Custom Pass Injection Points](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Custom-Pass-Injection-Points.html)
- **Built-in Lens Distortion.** Properties are Intensity, X Multiplier, Y Multiplier, Center and Scale (Scale zooms in to hide broken border pixels). The doc does not mention FOV or fisheye. — [HDRP 17.0 Lens Distortion](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Post-Processing-Lens-Distortion.html)
- **Exposure.** All HDRP exposure values are in EV100, and there are exposure debug modes in the Rendering Debugger. — [HDRP 17.0 Exposure](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Override-Exposure.html)
- **Physical camera.** ISO, Shutter Speed and Aperture only affect exposure when the Exposure override mode is "Use Physical Camera". Aperture also drives depth of field, and blade count/curvature shape the bokeh. — [HDRP Camera docs](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@13.0/manual/HDRP-Camera.html); [Unity Discussions](https://discussions.unity.com/t/is-hdrp-production-ready-the-physical-camera-seems-to-suggest-not/786969)
- **Platform requirements.** HDRP requires compute-shader-capable devices. macOS is a Metal target, and OpenGL is not supported. — [HDRP 17.3 System Requirements](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.3/manual/System-Requirements.html)
- **No ray tracing on Metal.** As of an April 2025 roadmap item ("Under Consideration"), the HDRP ray-tracing API is not supported on Metal. Plan around SSR/SSGI, probes, APV and screen-space effects on Mac. — [Unity roadmap](https://activation.unity3d.com/roadmap/2220-hdrp-raytracing-effects-on-metal)

### Inferences (implementation recipes and starting values; unverified, tune against real footage)

**Pipeline order (one custom "BodycamLens" pass plus one "BodycamSensor" pass)**
1. Camera:
   - Unity FOV is vertical. For a 16:9 target matching 130° H, render rectilinear at roughly V ≈ 100° (V = 2·atan(tan(65°)/1.777) ≈ 100.6°), with a small overscan.
   - Rendering rectilinear above about 110-120° H wastes resolution at the edges. That is acceptable because the fisheye remap compresses the edges back.
2. Built-in overrides (HDRP):
   - **Exposure.** Use Automatic Histogram with metering Center Weighted.
     - Adaptation Progressive. Prior-knowledge defaults are dark→light 3 and light→dark 1. For body-cam "hunting", try about 1.5-2.5 dark→light and 0.8-1.5 light→dark.
     - Clamp Limit Min/Max per level, for example interiors EV100 ≈ 4-8 and night ≈ −1 to 3.
     - A slightly positive compensation lifts shadows the way WDR does.
     - Histogram percent range around 40-90 ignores flashlight and sky hotspots. (Prior knowledge; verify property names in 17.x.)
   - **Alternative: Physical Camera mode.** Drive ISO, shutter and aperture from script. Shutter about 1/30-1/60 s makes motion blur match exposure time. Use high ISO in the dark, with noise scaled by ISO in your own sensor pass.
   - **Motion Blur.** Moderate intensity, sample count 8-12, and clamp camera rotation. A 30 fps camera at 1/30-1/60 s shutter gives about a 180-360° shutter equivalent, so blur is heavier than in typical games. This is expensive at high sample counts.
   - **Bloom** with Lens Dirt texture and a high threshold, plus **Vignette** (light, about 0.2-0.3), plus **Chromatic Aberration** (low, about 0.05-0.15, edge-only by nature).
   - **Film Grain.** Built-in grain has a luminance Response parameter that reduces grain in bright areas. Keep intensity low, or replace it with custom shadow-weighted noise.
   - **Tonemapping.** ACES or a custom LUT with crushed toe and hard-clipped shoulder, low saturation, and a cool/green tint typical of body cams.
3. Custom pass A, "Lens", at the AfterPostProcess injection point (before the UI):
   - **Fisheye remap.** For each output pixel, compute normalized radius r. Equidistant model: θ = r·θmax, then sample the rectilinear buffer at r_src = tan(θ)/tan(θmax_src). Equisolid model: r = 2f·sin(θ/2), for a softer edge.
   - Built-in Lens Distortion uses a polynomial barrel and cannot express angle-correct fisheye. It is fine only for a mild look.
   - Add radial CA by sampling R/G/B at slightly different radii (three taps), plus a corner blur/softness tap.
   - Draw the black rounded border/vignette mask. Following Reissad, offset it slightly with camera shake.
4. Custom pass B, "Sensor and codec", AfterPostProcess, after Lens:
   - **Rolling shutter.** Use the motion-vector buffer, which is available in custom PP. Use uv_src = uv − motionVector·(uv.y − 0.5)·k, where k ≈ readout/frameTime ≈ 0.5-0.8. This is cheap (one extra fetch) and gives skew on fast yaw.
   - **LED flicker banding.** A sin(uv.y·N + time·ω) multiplier, applied only near emissive LED lights. Optional.
   - **Sharpening halos.** A 5-tap unsharp mask on luma, amount about 0.3-0.6, clamped. Cheap. This is the single most "camera-like" trait. Alternatively use TAA sharpening or CAS, but a custom pass gives control over halos.
   - **Noise.** Gaussian luma and chroma noise weighted by (1 − luma)², scaled by exposure/ISO. Blur the chroma noise (sample at half resolution) and temporally smooth it to imitate the camera denoiser. Avoid noise on bright pixels.
   - **Compression look (cheap version):**
     - Quantize color in 8×8 or 16×16 blocks using a block-average blend on low-gradient, dark regions.
     - Reduce chroma to 4:2:0: sample chroma at block-center or half resolution.
     - Scale the strength by the average screen motion-vector magnitude, so bitrate starvation appears while moving or turning.
     - A true DCT/quantize pass is possible in compute, but it is expensive. Not worth it.
   - **Frame-rate cadence (optional "30 fps look").** Hold frames by copying the history buffer every other frame at 60 fps. Many players dislike this, so make it an option.
   - **Watermark.** Use a UI Toolkit or Canvas overlay in screen space, not in the post stack, so it stays crisp. Use a monospace font with an outline and a fictional brand string.
5. **Camera motion (not post).**
   - Chest-height pivot.
   - Footstep-synced bob plus a small low-frequency sway driven by locomotion. No random Perlin shake while idle.
   - Optional "turret" offset so the weapon sits low in frame.
6. **Audio.** Add a soft-clip/limiter stage on the bodycam bus, plus AGC-like ducking after gunshots (side-chain compressor). See the audio research files.

**Cost notes (Mac and Metal)**
- Each full-screen pass at 1440p on Apple Silicon costs roughly 0.2-0.5 ms when simple. Merge Lens and Sensor into one or two passes.
- Expensive items:
  - Motion blur at high sample counts.
  - Bloom at high quality.
  - A DCT-based codec simulation.
  - Temporal noise needing history RTs.
  - Volumetric fog.
  - SSGI and SSR at full resolution.
- Ray tracing is unavailable on Metal.
- Custom post-process volumes evaluate per camera. Keep IsActive() false when intensity is 0 to skip the pass.
- Fullscreen Shader Graph is easier to iterate on. Hand-written HLSL gives tighter control of texture fetches and half precision, which matters on Metal.
- With TAA or upscalers (DLSS is not on Mac; FSR/STP may be), put noise and grain after upscaling (AfterPostProcess). Otherwise TAA smears the noise into blotches. Put the fisheye before or after TAA consistently: after is simpler, but loses some resolution.

### Gaps
- Exact default values and property names for HDRP 17.x Exposure (adaptation speeds, histogram range), Motion Blur and Film Grain could not be re-verified. The 17.0 reference pages now return 404 after the 2026 docs migration. Check the Inspector or the docs.unity.com HDRP manual.
- No public Unity HDRP bodycam breakdown (ArtStation, YouTube or GDC) was found in the time available.
- No benchmark numbers for HDRP post-process passes on Apple Silicon were found.

## 4. General tech-art toolkit in HDRP: PBR validation, decals, detail maps, triplanar, vertex paint, streaming, Shader Graph on Metal

### Takeaway
Use the Rendering Debugger's material validation views to enforce PBR albedo and metal ranges. Unity's published validator ranges are 50-243 sRGB albedo for non-metals and 186-255 for metals, though those ranges are documented for the Built-in pipeline's Material Validator. Use HDRP Decal Projectors for dirt, blood and bullet holes. HDRP decals on Metal had at least one historical breakage (texture atomics), long fixed. Ray-traced features are off the table on Mac.

### Cited Findings
- Unity's Material Validator (Built-in RP docs, Unity 6.x):
  - Albedo luminance should be 50-243 sRGB for non-metals and 186-255 sRGB for metals.
  - Specular should be 40-75 sRGB for non-metals and 155-255 for metals.
  - Pixels below the minimum are marked red and pixels above the maximum blue.
  - Presets can be overridden via `EditorGraphicsSettings.albedoSwatches`.
  - The Built-in RP is deprecated but supported through the Unity 6.7 LTS lifecycle.
  — [Unity 6.7 Manual: Material Validator](https://docs.unity.com/en-us/engine/6000.7/manual/materials-and-shaders/materials/troubleshooting/material-validator-validate)
- An HDRP decal shader error on Metal ("texture atomics are not supported in Metal") once broke decals entirely. It was fixed in HDRP 6.9.2 / 7.1.0, which are old versions. — [Unity Issue Tracker](https://issuetracker.unity3d.com/issues/hdrp-macos-shader-error-in-hdrp-slash-decal-texture-atomics-are-not-supported-in-metal)
- Unity's Metal requirements page for Unity 6 is the reference for feature support on Mac. — [Unity 6 Metal requirements](https://docs.unity3d.com/6000.0/Documentation/Manual/metal-requirements-and-compatibility.html)

### Inferences (prior knowledge, not re-verified)
- **PBR checking in HDRP.** The HDRP Rendering Debugger (Material panel) has albedo and metal range validation modes (Diffuse Color / Metal & Reflectance validation) to enforce ranges like the above.
  - Calibrated photo-scans (Megascans/Fab) usually fall in range.
  - Hand-painted or AI textures often have albedo that is too dark or too bright.
  - Charcoal is about 30-50 sRGB and fresh snow about 240. Very dark materials go near the lower bound, never pure black.
- **Decals:**
  - Use HDRP Decal Projector with a Decal Shader Graph for bullet holes. Use normal plus mask-map (smoothness/AO) blending, and use the "Affects" toggles to limit what each decal writes.
  - Use Decal Layers so decals do not land on the viewmodel or characters.
  - Set Max Decals on Screen and the Atlas size in the HDRP asset.
  - Prefer the DBuffer decal mode for full-material decals.
  - Pool bullet-hole decal projectors (they are GameObjects) with a cap, for example 128, and fade the oldest.
  - For blood on characters, use mesh decals or a masked layer in the character shader instead of projectors.
- **Detail and tiling:**
  - Use HDRP Lit detail maps (detail albedo/normal/smoothness at high tiling) for close-up fidelity; the bodycam is often close to walls.
  - Use LayeredLit (up to 4 layers) blended by vertex color for wear, dirt and wet patches. Paint vertex colors with Polybrush.
  - Triplanar (Shader Graph Triplanar node, or LayeredLit triplanar mapping) suits rocks, terrain cliffs and debris without UVs. It costs about 3× texture samples, so use it sparingly.
- **Streaming and memory:**
  - Enable Mipmap Streaming (Quality settings, with a memory budget) and the Texture Streaming debug view.
  - 4K photoscans should be BC7 (color) / BC5 (normal) on Mac. Apple Silicon supports BC formats on macOS.
  - Use 2K as the default and 4K only for hero assets close to the camera.
  - Keep texel density consistent at about 10.24 px/cm (1024 px per meter) for first-person.
- **Shader Graph on Metal:**
  - Watch variant counts. Use local keywords, `shader_feature` over `multi_compile`, and strip unused HDRP features in the HDRP asset to cut build time and shader compile hitches.
  - Use a Shader Variant Collection or PSO prewarming for first-use hitches.
  - Use half precision where possible.
  - Avoid large loops and dynamic branching on per-pixel noise.
  - Test in a Metal player build, not only in the editor.
- **Realism priorities (from Section 2).** Scanned assets plus lighting (APV, baked GI or SSGI, with good reflection probes) contribute more to perceived realism than any post effect. Spend tech-art time there first.

### Gaps
- No HDRP-specific source page for the Rendering Debugger material validation ranges was fetched this session.
- No current (2026) list of HDRP features unsupported on Metal beyond ray tracing was found. Check HDRP 17.x System Requirements and the feature comparison pages.
- No GDC tech-art talk specific to bodycam rendering was found.
