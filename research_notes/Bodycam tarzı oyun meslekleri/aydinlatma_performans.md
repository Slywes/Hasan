# Lighting Artist and Performance Engineer Craft: Photorealistic FPS in Unity 6 HDRP on macOS / Apple Silicon (Metal)

Research date: 2026-12-02. Versions checked: Unity 6.0 (6000.0) to 6.6 (6000.6, "current" in the docs); HDRP package 17.0 to 17.4. Unless noted, the HDRP 17.x manual pages cited apply to all Unity 6 minors.
Method note: about 25 searches and fetches. Primary sources are Unity docs and blog posts, Unity Discussions, Apple, the Unity Issue Tracker and lamp datasheets. Anything not backed by a fetched source is in **Inferences** (marked as practitioner knowledge) or **Gaps**.

---

## Q1. Which GI approach for a small team (outdoor construction site plus underground metro, HDRP on Mac)? How to bake APV well? Bake times?

### Takeaway
On Mac the realistic choice is **Adaptive Probe Volumes (APV)** for baked indirect light, used with **Sky Occlusion** if time of day must change, **Lighting Scenarios** for states such as metro power on and power off, and **Rendering Layers** to separate the metro from the outdoors. Add **SSGI** only where testing shows it is affordable. HDRP ray-traced GI is DX12 and console only, so it is not available on Metal. Enlighten Realtime GI is end-of-life after Unity 6. Lightmaps are optional, mainly for hero static surfaces. I found no published APV bake-time benchmarks.

### Cited Findings
**APV basics (Unity 6)**
- APV places light probes automatically according to geometry density. Probes sit in "bricks" of 64 probes (4×4×4): dense areas get more and backgrounds fewer. Min and Max Probe Spacing set the subdivision levels. Unity's leak example uses about 1 m probe spacing. — [Unity blog, "New ways of applying GI in Unity 6"](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6)
- APV gives per-pixel lighting with **better directionality than lightmaps**. It also lights **volumetric fog and VFX Graph particles**, and probe data can stream disk→CPU→GPU. — [Unity blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6)
- Unity's comparison: lightmaps need authored lightmap UVs, extra probes for dynamic objects and large textures that use runtime memory. APV automates probe placement, iterates faster and supports time-of-day and lights-on/off changes. — [Unity blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6)
- **Sky Occlusion** needs one bake and handles only sky lighting, not indirect light from the sun or punctual lights. In HDRP the ambient probe updates automatically from Physically Based Sky. — [Unity blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6). HDRP 17 notes say Sky Occlusion enables "dynamic time of day for exteriors that have a sun light". — [What's new in HDRP 17](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/whats-new-17.html)
- Sky Occlusion defaults: **Samples 2048, Bounces 2, Albedo Override 0.6**. Dilation is enabled by default. More samples give more accurate data but longer bakes. — [APV Lighting panel reference (HDRP 17.0)](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/probevolumes-lighting-panel-reference.html)
- **Lighting Scenarios**: several baked versions (for example day and night) can be switched or blended at runtime through the `ProbeReferenceVolume` API, which Timeline can animate. Only baked APV data changes. Sky, lights, fog and reflection probes must be switched separately; the Oasis sample uses a custom script for this. — [Unity blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6)
- New in HDRP 17: a probe-only baking backend that runs independently of lightmaps. It can bake a subset of probes or override sample counts per region. A toggle turns off Streaming Assets for APV so the data works with Asset Bundles and Addressables, at the cost of disk streaming. — [What's new in HDRP 17](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/whats-new-17.html)
- In the Unity 6 beta Unity added the option to bake **only Probe Volume data**, which "significantly" shortens iteration compared with baking lightmaps too. — [Unity Discussions, GI changes in Unity 6 Beta](https://discussions.unity.com/t/feedback-request-global-illumination-changes-with-the-unity-6-beta-2023-3-release/941601)

**Enabling APV in HDRP (exact paths)**
- Quality > HDRP > Lighting > Light Probe Lighting: set **Light Probe System = Adaptive Probe Volumes**. In Frame Settings, enable APV under Camera > Lighting, and also for Realtime and Baked/Custom Reflection. Add GameObject > Light > Adaptive Probe Volumes > Adaptive Probe Volume and set Mode to Global. Lights must be Mixed or Baked. Objects need Contribute GI on. Mesh Renderers need Receive GI = Light Probes. Then Lighting window > APV panel > Baking Mode (Single Scene or Baking Set) > Generate Lighting. — [HDRP 17 "Use APV"](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/probevolumes-use.html)

**Fixing leaks (crucial for a metro under an outdoor area)**
- Fixes in recommended order:
  - Raise probe density with Min/Max Probe Spacing.
  - Adjust the Dilation validity threshold, search radius and iterations.
  - Reduce the Virtual Offset **Search Distance Multiplier** and **Ray Origin Bias**.
  - Place a **Probe Adjustment Volume** (touch-up volume) with Mode = **Invalidate Probes** over the leaking probes. Smaller volumes win where volumes overlap, and many volumes slow the bake. The "Update Probes" button recomputes only lighting and validity, not spacing, Virtual Offset or Sky Occlusion.
  - Use **Rendering Layer Masks** (up to 4; need Light Layers enabled in the HDRP Asset) to split interior from exterior.
  - Tune **Normal Bias** and **View Bias**.
  - Make walls about as thick as the local probe spacing.
  - Avoid very low settings, or Dilation and Virtual Offset can stop working.
  — [HDRP 17 "Fix issues with APV"](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/probevolumes-fixissues.html)
- Rendering Layers for APV arrived in **6000.1.0f1** (up to 4 masks). **Leak Reduction Mode = Quality** has been the default since **6000.0.3f1**: it makes up to 3 sampling attempts and adds slight runtime overhead. Performance mode can still leak. **Seam removal** between subdivision levels (6000.0.4f1) is computed at bake time and costs nothing at runtime. — [Unity blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6)

**Other GI options and their status**
- **Ray-traced GI**: "HDRP only supports ray tracing using the DirectX 12 API" (plus specific consoles), so it is not available on Metal. — [HDRP 17.3 Ray tracing getting started](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.3/manual/Ray-Tracing-Getting-Started.html)
- **Enlighten Realtime GI**: "Unity 6 is the last supported release for Enlighten Realtime GI." — [Unity blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6). The Unity 6 upgrade guide also says the Enlighten *baking* backend is removed and replaced by the Progressive Lightmapper. — [Upgrade to Unity 6](https://docs.unity.com/en-us/engine/6000.0/manual/upgrade-guides/upgrade-guide-unity6)
- In a recent thread a user reports that Realtime GI "appears available in URP/HDRP but does not work at runtime". — [Unity Discussions](https://discussions.unity.com/t/realtime-global-illumination-appears-available-in-urp-hdrp-but-does-not-work-at-runtime/1700312)
- **Bakers**: the GPU Light Baker is out of preview in Unity 6 under the New Light Baking Architecture. A baking profile trades memory use against speed. Auto Generate was replaced by Interactive GI Debug Preview. — [Unity blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6)
- In Unity 6.6 the **Unity Compute Light Baker** is opt-in and recommended over the **deprecated Progressive CPU Lightmapper**. It is slower than the Progressive GPU Lightmapper when it falls back to compute-emulated ray tracing. — [Unity 6.6 manual, Compute Light Baker](https://docs.unity3d.com/Manual/unity-compute-light-baker.html) (via search summary)
- On Unity 6.2 a user's GPU Progressive bake failed on a PC but **worked on an M4 Max Mac**. Unity staff blamed the CPU-built BVH data not fitting in GPU memory, which points to an advantage of Apple's unified memory for big bakes. Another user's large indoor level had APV bakes fail after upgrading to Unity 6. — [Unity Discussions, APV bakes failing](https://discussions.unity.com/t/unity-6-adaptive-light-probe-bakes-failing/1573623); [GPU lightmapper not responding](https://discussions.unity.com/t/unity-not-responding-when-light-baking-with-progressive-gpu/1558896) (via search summary)

### Inferences
- **Recommended setup for this map** (inference from the sources above):
  - One Baking Set covering both the construction site and the metro, or two scenes in one Baking Set if the map is split for streaming.
  - Global APV plus a denser local APV over the metro platform and stairwells, with Min spacing about 1 m indoors (Unity's own leak example) and larger Max spacing outdoors.
  - Two Rendering Layers, "Exterior" and "Metro".
  - Probe Adjustment Volumes at stair and escalator mouths and tunnel portals.
  - Lighting Scenarios such as "Power On" and "Emergency / Power Off" if gameplay needs a blackout.
  - Sky Occlusion only if time of day changes. For a single fixed time, a plain bake is simpler.
- **SSGI** can add bounce from dynamic objects and fill gaps in probe resolution outdoors, but it is screen-space: off-screen sources vanish and it shimmers. Treat it as a High/Ultra option on Mac after profiling.
- **Lightmaps** are worth adding only if the APV detail on large flat concrete is not good enough. Small teams usually skip them because of the UV2 authoring and memory cost the blog describes.
- **Bake hardware**: the CPU Progressive Lightmapper is deprecated and the GPU bakers are memory-bound, so for large bakes an Apple Silicon Mac with lots of unified memory (M-series Max/Ultra) is a sensible bake machine. One anecdote supports this.

### Gaps
- I found **no published APV bake times** (CPU-only or GPU) for a scene of comparable size. Unity docs give no default Min/Max Probe Spacing values; the panel reference only describes them as metres. In past HDRP versions the defaults were 1 m min and 27 m max (from memory, not re-verified for 17.x). Measure your own bakes.
- The exact defaults for the Dilation validity threshold and Virtual Offset multipliers in HDRP 17.x were not stated on the pages I fetched.
- I could not confirm whether Enlighten Realtime GI still works in HDRP 17 at all, as opposed to merely being "supported through Unity 6". Avoid it in any case.

---

## Q2. Physically correct values (lux, lumen, EV100, color temperature) for outdoor daylight and metro scenes

### Takeaway
Use HDRP's physical light units throughout: sun in **lux** (about 100–120k for direct sun), sky via Physically Based Sky or an HDRI calibrated to about 20k lux, interior lamps in **lumen** using real datasheet values (T8 fluorescent about 3–5k lm, HPS street lamp about 6–34k lm at about 2000–2100 K), and exposure that follows the real EV ladder (about 14–15 for sun, about 10 for overcast, about 4–7 for interiors).

### Cited Findings
- HDRP's natural light reference (lux): very bright sunlight **120,000**; bright sunlight **110,000**; blue sky at midday **20,000**; overcast midday **1,000–2,000**; clear night with moon **<1**; starry night without moon **0.002**. — [HDRP 17 Physical Light Units](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Physical-Light-Units.html)
- Artificial light (lumen): candle **12.57**; small LED decorative **<100**; decorative lamp **200–300**; regular-room ceiling lamp **400–800**; large bright room **800–1,200**; bright street light **1,000–40,000**. — [same page](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Physical-Light-Units.html)
- Target illuminance for interiors (lux): office **300–500**; supermarket **750–1,000**; kitchen **300–750**; bedroom **150–300**; **city street at night 30**. — [same page](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Physical-Light-Units.html)
- The page's cheat-sheet image lists EV values: **−2 EV moonless, 1 EV moonlit, 4 EV interior, 7 EV low sun, 10 EV cloudy, 14 EV sunlit**. These were read from the image's description, not the image itself, so they are to be confirmed. — [same page](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Physical-Light-Units.html)
- **Fluorescent tubes**:
  - T8 58 W, 1500 mm: **5,200 lm** at 3000 K, Ra85 (Sylvania) — [RS](https://uk.rs-online.com/web/p/fluorescent-tubes/7117054)
  - T8 58 W: 5,200 lm at **4000 K** (Osram) — [RS](https://uk.rs-online.com/web/p/fluorescent-tubes/6561315)
  - T8 58 W: 4,600 lm (Philips) — [RS](https://uk.rs-online.com/web/p/fluorescent-tubes/3779692)
  - T8 36 W, 1200 mm: **3,350 lm** — [RS](https://uk.rs-online.com/web/p/fluorescent-tubes/6621414)
  - T8 36 W, 1200 mm: as low as **2,800 lm** (Narva) — [RS](https://sg.rs-online.com/web/p/fluorescent-tubes/7959546)
- **High-pressure sodium**:
  - 70 W HPS: **6,300 lm, 2000 K** — [1000bulbs](https://www.1000bulbs.com/product/60059/PLT-991404.html)
  - Philips 70 W SON-T: 84 lm/W, 2000 K — [Philips](https://www.assets.lighting.philips.com/is/content/PhilipsLighting/fp928152800035-pss-global)
  - Roadway HPS luminaires (delivered lumens, 2100 K CCT): **100 W ≈ 7,486 lm; 250 W ≈ 19,153 lm; 400 W ≈ 34,158 lm** — [DTE HPS product sheet](https://aem-qan1.newlook.dteenergy.com/content/dam/dteenergy/deg/website/quick-links/municipalities/outdoor-lighting-municipalities/HPSRoadwaySeries-OPLProductsheetsNov2019.pdf)
- HDRP performance blog: set the Exposure override to **Fixed** where possible, because it is cheaper than automatic exposure. — [Unity blog, HDRP settings for performance](https://unity.com/blog/engine-platform/get-acquainted-with-hdrp-settings-for-enhanced-performance)

### Inferences
- **Outdoor construction site (day)**:
  - Directional light 100,000–110,000 lux at about 5500–6500 K (HDRP can derive sun color from temperature).
  - Physically Based Sky, or an HDRI whose sky intensity is calibrated so the upper hemisphere gives about 20,000 lux (HDRI Sky "Lux value" mode).
  - Exposure: Automatic Histogram with limits around EV100 12–16, or Fixed ≈ 14–15 if the camera never goes indoors.
  - Overcast variant: sun about 1,000–2,000 lux total and EV about 10 to 11.
- **Metro station**:
  - Model the fixtures as real lamps: T8 ≈ 3,000–5,200 lm per tube at 4000 K, or modern LED battens, as **tube / rectangle area lights** (Mixed/Baked for APV), with emissive diffusers matched in nits.
  - Platform target about 100–300 lux. The HDRP page has no metro row, so this is an extrapolation from its office and street rows.
  - Interior EV ≈ 4–7, with auto exposure limits set so the player gets realistic adaptation when walking from 14 EV daylight down stairs to about 5 EV.
  - Use **adaptation speeds** (Dark→Light faster than Light→Dark) to mimic eye or camera adaptation. Bodycam-style footage often clips the outdoors when you are inside.
- **Sodium vapour** (service tunnels, street above): about 2000 K with HPS lumen values from the datasheets above. LPS (about 1800 K, almost monochrome) suits old tunnels.
- Keep albedos physically plausible (concrete about 0.3–0.4, never above about 0.9) so that real lux values give correct brightness. This is standard PBR practice; no source fetched.

### Gaps
- The EV ladder comes from the cheat-sheet image description, not text. Verify against the image or a photographic EV table.
- I found no authoritative lux measurements for metro platforms (EN 12464 or transit standards were not fetched).
- I fetched no source for low-pressure sodium lumen values.

---

## Q3. How AAA realistic-shooter lighting artists work, and what Lumen gives Bodycam that Unity must replace

### Takeaway
Bodycam (Reissad Studio, UE5) relies mainly on **Lumen** for dynamic GI and reflections and on **Virtual Shadow Maps** since its 2.0 / UE 5.5 update, plus Megascans assets. In HDRP on Mac none of these exist natively. The replacement is a baked/hybrid stack: APV (+ Sky Occlusion and Lighting Scenarios), reflection probes, SSR, SSGI, contact shadows and cascaded or cached shadow maps. AAA reference talks (TLOU, Battlefield 3) stress strong ambient and indirect light and art direction grounded in reference.

### Cited Findings
- Reissad Studio is a French studio founded in **2017 by two brothers**. Bodycam began as a side project to test UE5 realism, and the team uses **Lumen** primarily for realism "while assuring good performances". — [80.lv, developing a game with realistic graphics in UE](https://80.lv/articles/developing-a-game-with-realistic-graphics-in-unreal-engine/); [80.lv update](https://80.lv/articles/an-update-on-bodycam-a-hyperrealistic-ue5-powered-shooter-game/)
- Bodycam **2.0** migrated to **UE 5.5**, bringing Lumen and **Virtual Shadow Maps** plus performance improvements. — [OpenCritic news](https://opencritic.com/news/23750/bodycam-2-0-arrives-with-unreal-engine-5-5-upgrade); [PCGH](https://www.pcgameshardware.de/Spiele-Thema-239104/News/Wichtiger-Patch-hebt-Shooter-auf-Unreal-Engine-5-5-1487595/)
- The Steam listing mentions Megascans assets. — [Steam](https://store.steampowered.com/app/2406770/Bodycam/)
- Naughty Dog's "**Lighting Technology of The Last of Us Part II**" (Hawar Doghramachi, SIGGRAPH 2020) is the reference talk. — [SIGGRAPH archive](https://history.siggraph.org/?p=76961). TLOU2's mostly overcast settings made **ambient light** central to its renderer. — [NeoGAF summary](https://www.neogaf.com/threads/naughty-dog-tech-breakdown-of-tlou-ii-from-siggraph.1595351/) (secondary source)
- Vivian Ding's GDC talk on the original TLOU covered in-game and cinematic lighting: concept-art inspiration, pipeline experiments, **directionality and ambient**. — [GDC Vault](https://gdcvault.com/play/1020475/contactUs)
- DICE "Lighting you up in Battlefield 3" (Kenny Magnusson, GDC 2011) covers Frostbite 2 real-time radiosity (Enlighten) for destructible environments, plus deferred rendering, HDR and particle lighting. — [EA/Frostbite PDF](https://media.contentapi.ea.com/content/dam/eacom/frostbite/files/gdc11-lightingyouupinbattlefield3.pdf)
- "Lighting encyclopedia" by Joey Lenz on 80.lv is a practitioner breakdown resource. — [80.lv](https://80.lv/articles/lighting-encyclopedia-from-joey-lenz/) (not read in full)

### Inferences
- **Mapping from Lumen and UE5 to HDRP on Mac** (the HDRP side is all inference):
  - Lumen dynamic GI → APV (static bounce) + Sky Occlusion (time of day) + Lighting Scenarios (state changes) + optional SSGI for dynamic objects.
  - Lumen reflections → baked or realtime Reflection Probes placed per room or space, with blend distance and box projection, plus SSR (and planar reflections for wet metro floors only if needed).
  - VSM → cascaded shadow maps (4 cascades for the sun), **shadow caching / OnDemand** updates for static punctual lights, contact shadows for small-scale detail, and PCSS only on hero lights.
  - Emissive meshes lighting the scene (Lumen does this) → bake emissive into APV or use matching area lights.
  - Dynamic flashlight GI (Lumen bounces a torch) → no cheap equivalent. Fake it with a low-intensity, wide "bounce" point light attached to the flashlight and tinted by the surface hit, which is a common practitioner trick.
- **How lighting artists get a "real" look**:
  - Match reference photos shot at known exposure.
  - Use physical units and correct color temperatures: daylight about 5500–6500 K, fluorescent 3000–4000 K, HPS about 2000 K.
  - Avoid flat ambient by adding strong key/fill contrast and occlusion (APV + SSAO + contact shadows).
  - Use inverse-square falloff (HDRP's default for punctual lights).
  - Mix color temperatures; let fog reveal light shapes.
  - Keep albedo calibrated.
  - Treat these as practitioner conventions consistent with the talks above; no single source fetched states them all.

### Gaps
- I did not find an official GDC/Unite talk on Escape from Tarkov's lighting (Tarkov uses Unity, which makes it a relevant comparison). No source was fetched.
- No Bodycam developer interview gives specifics on their Lumen settings, exposure or post stack.
- The TLOU2 detail comes from a secondary forum summary; the primary slides were not read.

---

## Q4. Mac specifics: ray tracing on Metal? STP / MetalFX? Real-world fps on M1/M2/M3? What to disable?

### Takeaway
As of HDRP 17.3 / Unity 6.6, **HDRP ray tracing is DX12 and console only, not Metal**. HDRP itself runs on **macOS Metal only** (not iOS) and needs compute shaders. **STP** is an HDRP upscaler "for all platforms" and runs on compute (SM5.0), but there is a known HDRP+STP macOS bug (gray objects, UUM-138183). **MetalFX** has no official Unity integration; a $34.99 third-party asset claims HDRP support. Mac fps reports are scarce and anecdotal: an M1 with an empty HDRP scene can run at 16–20 fps if PB Sky, fog and resolution are left at defaults.

### Cited Findings
**Platform**
- HDRP supports "MacOS (minimum version 10.13) using Metal graphics". Devices must support compute shaders; OpenGL and GLES are not supported. — [HDRP 17.3 System Requirements](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.3/manual/System-Requirements.html)
- The Unity 6.6 Metal compatibility table says HDRP on Metal is "**Yes (macOS only)**". It also says "Metal doesn't support geometry shaders". — [Unity 6.6 Metal requirements](https://docs.unity.com/en-us/engine/current/manual/platform-specific/cross-platform-features/graphics-apis/metal/requirements-and-compatibility)
- A Unity forum answer says HDRP on iOS has no official support. — [Unity Discussions](https://discussions.unity.com/t/hdrp-with-ios-support/902633) (via search summary)

**Ray tracing**
- "HDRP only supports ray tracing using the DirectX 12 API" (Windows Editor and Player on DX12, x86_64 builds) plus specific consoles. Metal is not mentioned. — [HDRP 17.3 RT getting started](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.3/manual/Ray-Tracing-Getting-Started.html)
- A Unity roadmap card "HDRP raytracing effects on Metal" exists, saying Unity is exploring Metal support for the RT API and HDRP RT effects. It was not fetchable (404) and its status is unknown. — [Unity roadmap (search result)](https://activation.unity3d.com/roadmap/2220-hdrp-raytracing-effects-on-metal)
- An older thread on M1 Pro/Max: HDRP is "OK" on an M1 Max 32-core GPU but not fast enough for ray tracing, and Unity said at the time there were no plans for RT on macOS. — [Unity Discussions](https://discussions.unity.com/t/path-ray-tracing-for-macos-and-the-new-m1-pro-max/859303)
- The **UnifiedRayTracing API** (from 6000.3.0a) uses hardware RT when available and falls back to compute. It is separate from HDRP effects. — [Unity Discussions](https://discussions.unity.com/t/introducing-the-unifiedraytracing-api/1680597)

**Upscaling and dynamic resolution**
- HDRP upscalers:
  - Catmull-Rom
  - CAS (avoid below 50%)
  - **FSR1** (sharpness 0–1)
  - **FSR2 (2.2.1)**
  - **TAA Upscale** (locks TAA to High Quality)
  - **STP** (needs TAA, stays active at render scale 1.0)
  - **DLSS 4**: Windows DX11/DX12/Vulkan only.
  — [HDRP 17.3 Dynamic Resolution](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.3/manual/Dynamic-Resolution.html)
- **Hardware dynamic resolution** is the default and works on "PCs that use DX12, Vulkan or **Metal**". Screen percentage ranges 5–100%, and the best practice is **to keep it above 50%**. STP without hardware DRS needs a fixed render scale. — [same page](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.3/manual/Dynamic-Resolution.html)
- STP was added "for all platforms" in HDRP 17. It looks better than TAAU, but DRS works only in hardware DRS mode. — [What's new in HDRP 17](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/whats-new-17.html). STP is a compute-based software upscaler that needs **Shader Model 5.0**. — [Unity STP docs](https://docs.unity3d.com/6000.1/Documentation/Manual/urp/stp/stp-upscaler.html)
- **Known bug UUM-138183**: "GameObject becomes gray when using HDRP and STP together on macOS". It is a regression, listed under consideration for 6000.6.x when indexed; fix status unknown. — [Unity Issue Tracker](https://issuetracker-mig.prd.it.unity3d.com/issues/gameobject-becomes-gray-when-using-hdrp-and-stp-together-on-macos)
- **MetalFX**: Apple's API offers temporal antialiased upscaling and spatial upscaling. — [Apple WWDC22 "Boost performance with MetalFX Upscaling"](https://developer.apple.com/videos/play/wwdc2022/10103/)
- The third-party Asset Store package "MetalFX – Upscaling for Unity" costs **$34.99**. It claims Built-in, URP and HDRP support on macOS 13+ (Apple Silicon only), iOS 16+ and tvOS. — [Asset Store](https://assetstore.unity.com/packages/tools/utilities/metalfx-upscaling-for-unity-388280)
- Apple developer forum posts report HDRP + MetalFX problems: the camera target is cleared after MetalFX submits, falling back to native rendering after a few frames (Unity 2022.3 HDRP). — [Apple Dev Forums](https://www.developer.apple.com/forums/thread/807096)
- A Unity 6.7 scripting reference lists an `AMDUnityPlugin` (the FSR integration API). — [docs.unity.com](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/amd/amdunityplugin) (search result only; whether FSR3 runs on Metal is not confirmed)

**Real-world Mac performance reports**
- Unity 6, **M1**: an empty HDRP project drops to about **18–20 fps** in play mode, with PlayerLoop taking much of the frame; disabling scene objects did not help. The thread is tagged as a bug with no resolution. — [Unity Discussions](https://discussions.unity.com/t/hdrp-empty-project-on-mac-m1-goes-to-20-fps/1611131)
- Unity 6, **M1 Air**: about 16 fps fullscreen. Replies blamed Physically Based Sky and free-aspect resolution; turning off fog and the sky volume gave about 30 fps. — [itch.io thread](https://itch.io/t/4220994/unity-hdrp-project-lags-in-fullscreen)
- Older test: HDRP sample scene at **10–18 fps at 1920×1200 on an M1** Mac. — [Unity Discussions, Apple silicon known issues p.8](https://discussions.unity.com/t/unity-on-apple-silicon-and-big-sur-known-issues-and-workarounds/799639?page=8)
- **Unity 6.2 → 6.3 HDRP regression** (not Mac-specific): one project fell from 90 to 55 fps. — [Unity Discussions](https://discussions.unity.com/t/hdrp-performance-regression-after-upgrading-from-unity-6-2-to-6-3/1691742)
- M3 Pro memory bus is 192-bit, about 150 GB/s versus 200 GB/s for M1 Pro and M2 Pro. — [Wikipedia: Apple M3](https://en.wikipedia.org/wiki/Apple_M3)

### Inferences
- **Disable on Mac**:
  - All ray tracing (it would not compile or run on Metal anyway). Set Ray Tracing off in the HDRP Asset to strip variants.
  - Path tracing and DLSS.
  - Volumetric clouds, unless the map needs them (they are expensive and invisible underground).
  - Subsurface scattering on non-character materials.
  - Distortion, low-res transparency and transparent backface if unused.
  - Planar reflections.
  - High-quality volumetrics.
  - Water, unless used.
- **Recommended upscaling on Mac**: test STP first at about 67–77% screen percentage (hardware DRS on Metal). If the UUM-138183 gray-object bug appears on your version, fall back to **TAAU** or **FSR2**, and evaluate the MetalFX asset only on a non-critical branch.
- **Base-chip M1/M2 (8–10 GPU cores) at native resolution is not a realistic target** for photoreal HDRP. Aim for M1 Pro/M2 Pro/M3 Pro class and above at upscaled 1440p, and treat base chips as a Low tier at 50–60% render scale. This extrapolates from the anecdotes and bandwidth figures above.

### Gaps
- **No reliable, controlled fps benchmarks** of Unity 6 HDRP on M2, M3 or M4 were found. All data is anecdotal and from M1.
- I could not confirm whether the HDRP-on-Metal ray tracing roadmap item has moved since the RT page (HDRP 17.3) still says DX12 only. Check 6000.6 and 6000.7 release notes.
- Whether FSR3 (the AMD plugin) supports Metal in HDRP was not confirmed.
- I found no current confirmation that the MetalFX asset works with Unity 6 HDRP render-graph builds.

---

## Q5. Optimisation checklist with numbers: frame budget, profiling on Mac, batching/GPU Resident Drawer, occlusion, LOD, shadows, textures, build size, quality tiers

### Takeaway
Budget **16.6 ms (60 fps)** or **8.3 ms (120 Hz ProMotion)**. Strip unused HDRP Asset features first: Unity's own test went from **4.6 ms to 2.45 ms** just by disabling unused features. Use per-camera Frame Settings, one HDRP Asset per quality tier, the GPU Resident Drawer and GPU occlusion culling (Unity 6), shadow caching and Fixed exposure where possible. Treat volumetric fog as one of the most expensive single features.

### Cited Findings
- **Unity's HDRP test**:
  - Setup: 2880×1620, IL2CPP, VSync off, i9-10980HK + RTX 2080.
  - Default HDRP: **4.6 ms** mean frame time (GPU-bound). After disabling unneeded features: **2.45 ms**.
  - Disable in the HDRP Asset if unused: Decals, Low-res Transparency, Transparent Backface, Depth Prepass/Postpass, SSAO, SSR, Contact Shadows, Volumetrics, SSS, Distortion.
  - Disable per extra camera: Refraction, Post-Process, After Post, Transmission, Reflection Probe, Planar Probe, Big Tile Prepass, and Motion Vectors on static-only cameras.
  - Use **Fixed Exposure**.
  - Use **Low/Medium/High (/Ultra) tiers** with a different HDRP Asset per quality level, plus the Material Quality keyword in Shader Graph.
  - Cap max directional, punctual and area lights on screen and the cookie atlas and LUT sizes in Global Light Loop settings.
  — [Unity blog, HDRP settings for performance](https://unity.com/blog/engine-platform/get-acquainted-with-hdrp-settings-for-enhanced-performance)
- Frame Settings can only toggle features already enabled in the HDRP Asset, so the asset decides what is compiled and available. — [HDRP Frame Settings](https://docs.unity3d.com/Packages/hdrp/manual/Frame-Settings) (via search summary)
- Volumetric fog anecdote: one project fell from 190 fps to 90 fps on an RTX 2080 when volumetric fog was enabled (2019-era HDRP). — [Unity Discussions](https://discussions.unity.com/t/hdrp-significantly-lower-frame-rate-than-built-in/816103) (via search summary)
- The volumetrics "High Quality" option "increases the resource intensity greatly". — [HDRP Volumetric Lighting](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@12.1/manual/Volumetric-Lighting.html) (older version, via search summary)
- HDRP 17 improved volumetric lighting performance. — [What's new in HDRP 17](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/whats-new-17.html)
- Community tips: keep volumetric cloud primary and light steps as low as possible; HDRP has supported shadow caching since 2021.1. — [Mega runtime performance tips thread](https://discussions.unity.com/t/mega-runtime-performance-tips-thread-unity-hdrp-guide-to-better-runtime-unity-performance/855438)
- **GPU Resident Drawer (GRD)**:
  - Feeds MeshRenderers into BatchRendererGroup for instanced drawing. Skinned meshes, VFX Graph and particles are not handled.
  - **GPU Occlusion Culling** is built on GRD, enabled with a checkbox on the SRP asset, and helps scenes with heavy overdraw.
  - Render Graph compilation is now cached frame to frame.
  - SpeedTree wind is 5–10× faster on CPU.
  — [What's new in HDRP 17](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/whats-new-17.html)
- **GRD requirements** (URP page; HDRP is similar):
  - Graphics APIs that support compute (not GLES). MeshRenderer only.
  - **Project Settings > Graphics > Shader Stripping > BatchRendererGroup Variants = Keep All**, which increases build time. SRP Batcher must be on.
  - Consider disabling **Static Batching**, enabling Fixed Lightmap Size and disabling mipmap limits.
  - Gains show in Play mode and builds more than in the Scene view. The Frame Debugger shows "Hybrid Batch Group".
  — [Unity 6 GPU Resident Drawer manual](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/in-urp/reduce-draw-calls-urp/reduce-rendering-work-on-cpu/gpu-resident-drawer)
- **Area lights**: rectangle and tube lights use a new "pillow" windowing function for range attenuation in HDRP 17, and LTC table CPU memory is reduced. — [What's new in HDRP 17](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/whats-new-17.html)
- **Profiling**: the Profiler timeline shows whether you are GPU-bound. Unity used Nsight on PC; the Render Pipeline Debugger shows the Frame Settings override stack and the active volumes. — [Unity blog](https://unity.com/blog/engine-platform/get-acquainted-with-hdrp-settings-for-enhanced-performance)

### Inferences
Practitioner knowledge, not re-verified this session.

**Mac profiling workflow**
1. Unity Profiler connected to a **development build** (not the Editor). Check CPU main and render threads and GPU time. On Mac, wait-for-present markers appear instead of DXGI.WaitOnSwapChain.
2. **Frame Debugger** to count passes and batches and confirm the Hybrid Batch Group.
3. **Rendering Debugger** for lighting, APV and material debug views.
4. **Xcode Metal frame capture / GPU counters** on the built .app (or Instruments > Metal System Trace) for per-pass GPU cost. This is Apple's equivalent of Nsight, and Unity's Editor can also trigger Xcode frame capture.

**Starting HDRP settings for Apple Silicon** (starting points to profile, not sourced numbers)
- **Shadows**:
  - Directional shadow resolution 2048 (High tier) or 1024 (Low), 4 cascades outdoors, distance about 150–200 m for an FPS.
  - Punctual shadow atlas 4096 (High) or 2048 (Low), with metro ceiling lights mostly **non-shadow-casting** or **OnDemand/cached**.
  - At most about 4–8 realtime shadowed punctual lights in view.
  - Contact shadows on the sun and the player flashlight only.
  - PCSS only on hero lights or High+.
- **Volumetric fog**: Fog Control Mode = Balance. Volumetric budget about 0.1–0.33 on Low/Med; denoising "Gaussian" or reprojection; avoid High Quality on Mac.
- **SSAO**: half resolution and low step count on Low/Med. **SSR**: Low/Medium quality, or off on Low, with reflection probes carrying the load. **SSGI**: off below High.
- **Reflection probes**: baked by default, a cube cache sized to the number of probes in view, realtime probes avoided.
- **GPU Resident Drawer + GPU occlusion culling**: on for the metro and construction props (many repeated meshes). Set BRG variants to Keep All, keep the SRP Batcher on and turn static batching off.
- **LODs**: LOD Group with 3–4 levels and cross-fade dithering. LOD bias 1.0 (High) / 0.7 (Low). HDRP 17 SpeedTree/GRD LOD paths.
- **Texture memory**:
  - Mipmap streaming on, with a memory budget sized per tier.
  - Unified memory means VRAM is shared with CPU RAM, so target about 2–3 GB of textures on 8 GB machines.
- **Texture compression**: Apple Silicon GPUs support both BC (DXT/BC7) and ASTC. Unity macOS standalone builds default to BC formats. Crunch compression shrinks download size for DXT but not BC7, and costs some quality.
- **Quality tiers** (one HDRP Asset each):
  - Low (base M1/M2): 50–60% STP or TAAU, no SSR or SSGI, half-res SSAO, volumetrics minimal.
  - Medium (M-Pro): about 67%.
  - High (M-Max): about 77–100%, SSGI optional.

### Gaps
- I found no official Unity numbers for shadow atlas sizes, light count limits, SSAO/SSR/volumetric quality presets or GRD CPU savings in HDRP 17; the blog names the settings but gives no values. The defaults in the HDRP Asset reference (e.g. the 4096 punctual shadow atlas default) were not re-fetched.
- I fetched no source this session on **ASTC vs BC defaults for macOS standalone in Unity 6**, Crunch support for BC7, or Xcode frame capture with Unity 6 HDRP. Verify these before writing them up as fact.
- I found no HDRP-specific GPU occlusion culling page; the HDRP doc URL 404'd. Requirements are inferred from the URP GRD page and the HDRP 17 release notes.
- I found no published per-chip Apple Silicon frame-time budget breakdown for HDRP passes (e.g. volumetrics ms on M2 Pro).
