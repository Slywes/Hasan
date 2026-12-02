# Performance Optimization for a Realistic FPS: Unity 6 HDRP on Apple Silicon (with Bodycam/UE5 as reference)

Scope: Unity 6000.x / HDRP 17.x on macOS (Metal, M1/M2/M3). Doc links point at HDRP 17.0–17.4 or Unity 6.x manuals where possible; older-version sources are flagged.

## 1. Bodycam (UE5) performance profile, requirements, FPS complaints and fixes (context)

### Takeaway
Bodycam is a UE5 (Lumen) Windows-only Early Access game whose minimum spec is already an RTX 2070 / RX 5700 (8 GB) class GPU. That is a high bar even for photoreal UE5, and it is above M1/M2 base-GPU class. Community fixes focus on lowering Lumen GI/reflections, resolution scale plus upscalers, and frametime stability (shader compilation, Engine.ini tweaks). They are not specific magic settings.

### Cited Findings
- Bodycam (Steam app 2406770, Reissad Studio, UE5, Early Access). Minimum: Windows 10/11, Ryzen 7 3700X / i7-9700K, 8 GB RAM, RX 5700 / RTX 2070 (8 GB), 50 GB with SSD recommended. Recommended: Ryzen 7 3800X / i7-10700K, 16 GB RAM, RX 6600 XT / RTX 3060 — [Steam store](https://store.steampowered.com/app/2406770/Bodycam/); [SystemRequirementsLab](https://www.systemrequirementslab.com/requirements/bodycam/23447); [ensigame](https://ensigame.com/games/bodycam/system-requirements)
- Sources disagree on recommended VRAM. DOTeSports lists 12 GB, while SystemRequirementsLab lists 8 GB for the RX 6600 XT — [dotesports](https://dotesports.com/general/news/bodycam-system-requirements-pc-specifications-listed); [SystemRequirementsLab](https://systemrequirementslab.com/cyri/requirements/bodycam/23447)
- The v0.8 "Locked & Loaded" update (Sept 2, 2026) reworked graphics presets and resolution-scale handling and added verified motion-blur and gamma controls. Supported upscalers are DLSS 4.5, FSR 4 and XeSS 3, plus DLSS/FSR frame generation. Developers describe performance, stability and networking work — [hone.gg](https://hone.gg/blog/bodycam-best-settings/)
- The hone.gg guide gives these stutter causes: frametime spikes from loading, shader compilation, memory pressure or background contention. It recommends turning frame gen off first, because generated frames "don't repair unstable base frametimes". It also advises using one frame limiter, a cap below peak FPS, and changing one setting at a time while tracking frametimes — [hone.gg](https://hone.gg/blog/bodycam-best-settings/)
- A community guide suggests starting Lumen GI at High or Medium because it "noticeably affects performance". It also suggests Reflections at Low and Shadows at Medium — [vgtimes (RU)](https://vgtimes.ru/guides/168587-luchshie-nastroyki-bodycam-dlya-fps-i-vidimosti-osen-2026.html)
- A Nexus Mods custom Engine.ini claims to "remove most stutters", improve performance and lower input latency. It is a third-party, unverified tweak — [Nexus Mods](https://www.nexusmods.com/bodycam/mods/11)
- Epic's Lumen guide says the Low/Medium scalability levels disable Lumen features. Lowering the GI quality group therefore switches the GI method, not just a detail level — [Epic Lumen performance guide](https://dev.epicgames.com/documentation/en-us/unreal-engine/lumen-performance-guide-for-unreal-engine)
- Bodycam multiplayer is peer-to-peer, so rubber-banding is often network-related rather than a rendering problem — [hone.gg](https://hone.gg/blog/bodycam-best-settings/)

### Inferences
- Bodycam's look comes from dynamic GI (Lumen) and dense geometry (Nanite) running on 8 GB+ discrete GPUs. A Unity HDRP game that tries to match it in real time on an M1/M2 (roughly 2.6–3.6 TFLOPS on the base chips, with shared memory bandwidth) must replace dynamic GI and screen-space effects with baked lighting, probes and cheap post-processing ("bodycam" grain, lens distortion and bloom are cheap and carry much of the realism).
- Bodycam has no macOS build, so there is no direct Mac benchmark to compare against.

### Gaps
- No official Bodycam per-setting FPS cost breakdown was found, and no benchmark article with numbers per setting.
- No Steam discussions thread was fetched directly. The complaints above come from guides that summarize player issues.

## 2. HDRP's most expensive features and recommended settings

### Takeaway
On Apple Silicon, the biggest HDRP GPU costs are volumetric fog/lighting (especially with many non-directional lights), the number and type of shadowed lights (point light = 6 shadow maps), shadow filtering quality and cascade count, screen-space effects (SSGI, SSR, SSAO, contact shadows), and TAA/post-processing at full resolution. The fix order: cut shadowed punctual lights and use cached/On-Demand shadows, lower the volumetric fog budget/resolution, disable SSGI/SSR, then render at a lower internal resolution with STP/TAA-upscale via dynamic resolution. DLSS and FSR2 are not available on macOS HDRP, and no official HDRP MetalFX integration was found.

### Cited Findings
**Shadows**
- The default shadow atlas is 4096×4096 (set in the HDRP Asset). One atlas fits sixteen 1024² maps. Punctual, area and directional lights use separate atlases, and cached shadows have their own atlases — [HDRP 17 Shadows](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Shadows-in-HDRP.html)
- Shadow maps per light: Spot = 1, **Point = 6** (one per cubemap face), Area = 1, Directional = 1 per cascade (default **4 cascades**, set in the HD Shadow Settings Volume override) — [HDRP 17 Shadows](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Shadows-in-HDRP.html)
- The HDRP Asset's "Max Shadows on Screen" setting means shadow maps beyond the limit are not rendered. "Dynamic Rescale" (Lighting > Shadows > Light Atlas) lowers shadow resolution for lights covering less screen area, but cached maps don't support it — [HDRP 17 Shadows](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Shadows-in-HDRP.html)
- Filtering Quality (HDRP Asset) has three presets for directional/punctual lights, and higher presets cost more GPU — [HDRP 17 Shadows](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Shadows-in-HDRP.html)
- Shadow Update Mode can be Every Frame, On Enable or On Demand (`RequestShadowMapRendering`). Mixed cached shadows cache static casters and draw only dynamic casters each frame, which "greatly improves performance in mostly static scenes". The cost is an extra blit and memory in both atlases. Directional cascades are view-dependent, so caching them needs frequent On Demand updates — [HDRP 17 Shadows](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Shadows-in-HDRP.html)
- Unity's high-end graphics guide: disable shadow casting where possible, since it reduces draw calls. Avoid point-light shadows (six passes vs one for a spot). Use a cookie cubemap instead of dynamic shadows where possible. Bake static lighting. Use Light Layers / culling masks to limit each light's influence — [Unity: Performance optimization for high-end graphics](https://unity.com/how-to/performance-optimization-high-end-graphics)

**Volumetric fog / lighting**
- Fog Control Mode has two options. **Balance** uses a Volumetric Fog Budget plus a Resolution Depth Ratio. **Manual** exposes "Screen Resolution Percentage" and "Volume Slice Count" (slices along the camera's focal axis) — [HDRP 16 Fog override reference](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@16.0/manual/fog-volume-override-reference.html); [HDRP 14 Override Fog](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@14.0/manual/Override-Fog)
- HDRP 17.4 troubleshooting: decrease Volume Slice Count to reduce GPU and memory use. Lower Screen Resolution Percentage "to limit how much memory and computation fog uses, especially if you have highly diffuse fog". Switch Denoising Mode to Gaussian to cut memory — [HDRP 17.4 Troubleshoot fog](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.4/manual/troubleshoot-fog.html)
- Values over 30 (Screen Resolution Percentage) "use a high amount of memory on the GPU". Low values suit diffuse fog. Global volumetric fog gives better performance and quality than local fog volumes (HDRP 14 doc) — [HDRP 14 Fog volume shader](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@14.0/manual/fog-volume-shader.html)
- Local Volumetric Fog is voxelized at 64 or 128 slices along the camera axis — [HDRP 17 Local fog](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/create-a-local-fog-effect.html)
- A historical issue reports that HDRP non-directional lights with volumetric fog had "horrible performance on macOS" (2020.3). This is old, but it shows Mac sensitivity to volumetric lighting from punctual lights — [Unity Issue Tracker](https://issuetracker.unity3d.com/issues/hdrp-lights-with-fog-non-directional-have-horrible-performance-on-macos-in-2020-dot-3-x)

**Anti-aliasing / Lit mode / reflections**
- MSAA is available only with Forward rendering (Lit Shader Mode = Forward Only in the HDRP Asset). FXAA is cheapest with a slight blur. SMAA is sharper. TAA gives higher quality at more cost, needs motion vectors, and can ghost — [Unity: high-end graphics](https://unity.com/how-to/performance-optimization-high-end-graphics)
- Set realtime Reflection Probes to **On Demand** and reduce Real-time Reflection features in Frame Settings (Project Settings > HDRP Default Settings) — [Unity: high-end graphics](https://unity.com/how-to/performance-optimization-high-end-graphics)

**Dynamic resolution and upscalers on macOS**
- HDRP uses hardware dynamic resolution by default, with a software fallback. Hardware DRS is supported on consoles and on PCs with DX12 **and Metal**. HDRP does not scale automatically: you drive the scale yourself, or newer versions provide an HD Dynamic Resolution component. The upscale filter is chosen in the HDRP Asset — [HDRP 13.1 Dynamic Resolution](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@13.1/manual/Dynamic-Resolution); [HDRP 17.2 Dynamic Resolution](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.2/manual/Dynamic-Resolution.html)
- Unity 6's general Dynamic Resolution covers macOS (Metal only), iOS/tvOS (Metal), Android (Vulkan) and Windows (DX12) — [Unity 6.4 Dynamic Resolution intro](https://docs.unity3d.com/Manual/DynamicResolution-introduction.html)
- HDRP 17 added the **STP (Spatial-Temporal Post-Processing)** upscaler "for all platforms". It needs Shader Model 5.0 (compute) and has no GLES support — [What's new in HDRP 17](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/whats-new-17.html); [Unity 6.1 STP](https://docs.unity3d.com/6000.1/Documentation/Manual/urp/stp/stp-upscaler.html)
- HDRP DLSS is not supported on Metal. A bug report says DLSS still appears in the HDRP sample's advanced-upscaler list on macOS even though it is unsupported — [HDRP 17.3 DLSS](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.3/manual/deep-learning-super-sampling-in-hdrp.html); [Issue Tracker](https://issuetracker.unity.com/issues/24059/dlss-is-added-to-advanced-upscalers-in-the-hdrp-sample-by-default-even-though-macos-doesnt-support-it)
- FSR 2.1 in HDRP 17 is listed for Windows (DX11/DX12/Vulkan, any GPU vendor) only — [What's new in HDRP 17](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/whats-new-17.html)
- MetalFX: the only result was an Apple developer forum post (iOS, Unity 2022.3) saying Unity doesn't appear to support MetalFX. No official Unity 6 HDRP MetalFX upscaler was found — [Apple Developer Forums](https://www.developer.apple.com/forums/thread/807096)

**Mac-specific gotchas**
- A Unity staffer said HDRP is not officially supported on iOS "because the performance isn't there". Apple Silicon macOS performance improvements were described as on the wishlist — [Unity Discussions](https://discussions.unity.com/t/hdrp-with-ios-support/902633)
- One bug report: Apple Silicon Game View FPS is very low on an external display (~300–500 FPS on the built-in screen vs ~20–50 FPS on an external monitor, M1 Pro) — [Unity Issue Tracker](https://issuetracker.unity3d.com/issues/apple-silicon-m1-game-view-fps-is-very-low-when-the-view-is-moved-to-an-external-display?page=1)
- Mac FPS "stuck at 60" in an empty scene was traced to VSync. Measure with VSync off, or note the cap — [Unity Discussions](https://discussions.unity.com/t/mac-m1-stuck-at-60-fps/853875)
- Tessellation has poor performance under Metal (URP issue, likely relevant to HDRP tessellation materials) — [Unity Issue Tracker](https://issuetracker.unity3d.com/issues/tessellation-has-poor-performance-in-urp-when-rendered-using-metal)
- Apple Silicon is bandwidth-constrained, so optimizations should target memory bandwidth (fewer full-screen passes, smaller render targets) — [Plasma engine GitHub issue](https://github.com/H-uru/Plasma/issues/1534)

### Inferences
- For "realistic lighting with severe FPS drops" on a Mac, the likely top offenders are: (a) several shadow-casting point/spot lights, especially lamps or flashlights set to Every Frame; (b) volumetric fog with non-directional lights contributing volumetrics; (c) SSGI/SSR/ray-marched effects at full resolution; (d) the full 4K-class shadow atlas plus 4 cascades at High filtering. A "Mac Low/Medium" profile should be: 2 cascades, Medium/Low filtering, 2048 punctual atlas, Max Shadows on Screen ~4–8, point-light shadows off or replaced by spots, cached/On-Demand shadows for static lights, volumetrics Balance mode with a low budget (or Manual ~8–12% screen resolution, 32–64 slices), SSGI/SSR off (baked probes and reflection probes instead), SSAO at half resolution or off, contact shadows only on the main light, motion blur off. These are inferred defaults, not Unity-published numbers.
- Render at about 67–77% internal resolution with DRS plus STP (or TAA Upscale) on Metal. That is the only official temporal upscaler path in HDRP on macOS.
- Deferred (the default Lit mode) is usually better with many lights. Forward Only is needed for MSAA. For a bodycam look with grain and TAA/STP, deferred plus TAA/STP is the natural choice. Avoid MSAA in HDRP because of its bandwidth on Apple GPUs (inference).
- Each custom post-process / full-screen pass costs a full-resolution read/write on a bandwidth-limited GPU. Merge bodycam effects (grain, vignette, distortion, chromatic aberration) into one custom pass where possible.

### Gaps
- No official per-feature millisecond costs for SSAO, SSGI, SSR, contact shadows or motion blur on Metal/Apple Silicon were found.
- No exact defaults were found for Max Shadows on Screen or for the per-tier values of HDRP 17 quality presets. Check the HDRP Asset in the project.
- MetalFX availability in Unity 6.x HDRP is unconfirmed. Treat it as unavailable unless verified in the specific 6000.x release notes.

## 3. Skinned mesh, animation, ragdoll and NavMesh costs

### Takeaway
Many skinned characters with `updateWhenOffscreen = true` and Animator culling set to Always Animate pay full animation and skinning cost even when not visible. Use Cull Completely plus Update When Offscreen = false, and set `PlayerSettings.meshDeformation` to GPU (Batched) on Metal. Keep Animator layers, IK and scale curves minimal, and verify with Profiler markers. GPU Resident Drawer does not help skinned meshes, because it only instances MeshRenderers.

### Cited Findings
- Unity's Mecanim performance guide: set the Animator's **Culling Mode = Cull Completely** and disable the SkinnedMeshRenderer's **Update When Offscreen** so animation isn't updated for off-screen characters. An Animator with no Controller costs nothing — [Unity 6.3 Mecanim performance](https://docs.unity.com/en-us/engine/6000.3/manual/animation-section/animation-mecanim/mecanim-peformanceand-optimization)
- The same guide: animated scale curves are more expensive than translation/rotation. Constant curves are optimized. A layer with weight 0 is skipped. Use Avatar Masks to drop unneeded IK goals/fingers on Humanoid. Root motion on Generic rigs costs extra, so don't specify a root bone if unused. Use `Animator.StringToHash` instead of string parameters. Single-clip playback with no blending can be slower than Legacy Animation because of blending buffers — [Unity Mecanim performance](https://docs.unity.com/en-us/engine/current/manual/animation-section/animation-mecanim/mecanim-peformanceand-optimization)
- AnimatorCullingMode: CullUpdateTransforms disables retargeting, IK and transform writes when not visible. CullCompletely disables animation entirely when renderers are not visible — [AnimatorCullingMode](https://docs.unity3d.com/ScriptReference/AnimatorCullingMode.html)
- Caveats: a forum report and an Issue Tracker entry say these toggles sometimes appear to have no effect. A "By Design" issue notes that skinned meshes are updated for every camera even when the camera's culling mask excludes them, which "massively impacts performance" with multiple cameras (relevant to bodycam/scope/minimap/render-texture cameras) — [Issue Tracker 939897](https://issuetracker.unity3d.com/product/unity/issues/guid/939897/); [Issue Tracker: culling mask](https://issuetracker.unity3d.com/issues/skinnedmeshrenderer-is-updated-for-a-camera-when-its-culling-mask-does-not-intersect-the-renderer); [Unity Discussions](https://discussions.unity.com/t/animation-update-when-offscreen-or-animate-only-if-visible-do-these-work/447561)
- In Unity 6, `PlayerSettings.gpuSkinning` is being replaced by `PlayerSettings.meshDeformation` (CPU / GPU / **GPUBatched**). GPU mode uses one compute dispatch per mesh and active blendshape. Batched mode is recommended with compute support and many skinned meshes, and it applies when 3+ batchable meshes (matching vertex layouts) exist in a frame. Otherwise it falls back to non-batched GPU. On some platforms GPU (non-batched) may be better because batching uses dynamic branching — [PlayerSettings.meshDeformation](https://docs.unity3d.com/ScriptReference/PlayerSettings-meshDeformation.html); [MeshDeformation.GPUBatched](https://docs.unity3d.com/ScriptReference/MeshDeformation.GPUBatched.html); [PlayerSettings.gpuSkinning](https://docs.unity3d.com/ScriptReference/PlayerSettings-gpuSkinning.html)
- An issue where the GPU Skinning dropdown was missing on some platforms was fixed in 6000.0.17f1 — [Issue Tracker](https://issuetracker.unity3d.com/issues/gpu-skinning-option-only-allows-for-enabling-or-disabling-it-when-the-windows-platform-is-selected)
- GPU Resident Drawer only instances GameObjects with a **Mesh Renderer**. Other renderers draw normally — [HDRP 17 GPU Resident Drawer](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/gpu-resident-drawer.html)

### Inferences
- PlayableGraph-driven animation follows the same rules: evaluate graphs only for visible or nearby characters, and use `PlayableGraph.SetTimeUpdateMode(Manual)` with reduced-rate evaluation for distant NPCs. This is not covered by the sources found.
- Ragdolls: keep ragdoll Rigidbodies kinematic or disabled (or not instantiated) until death, then let them sleep. After N seconds, freeze them or swap to a static pose mesh. Limit to about 10–15 bones per ragdoll and use capsule/box colliders. This is inferred from the physics best practices in section 5.
- NavMeshAgents: avoidance (obstacleAvoidanceType) and path recalculation are the main costs. Lower avoidance quality for distant agents and avoid calling SetDestination every frame. Not sourced here.
- LOD Groups on characters (fewer bones/vertices in lower LODs) and the Quality setting "Skin Weights" (2 bones on low settings) reduce skinning cost. Not directly sourced in this research.

### Gaps
- No Unity-published benchmark numbers for skinned mesh count vs ms on Apple Silicon.
- No sourced data on PlayableGraph-specific overhead or NavMeshAgent cost scaling.

## 4. Draw calls: SRP Batcher, GPU Resident Drawer, static batching, instancing, occlusion culling

### Takeaway
In Unity 6 HDRP, enable GPU Resident Drawer (Instanced Drawing) plus GPU occlusion culling for static and many-repeated MeshRenderer content, and keep the SRP Batcher on. Both need compute shaders, which Metal provides. Disable static batching when using GPU Resident Drawer. Expect longer builds, because BatchRendererGroup variants must be kept.

### Cited Findings
- GPU Resident Drawer setup:
  1. Project Settings > Graphics > Shader Stripping > **BatchRendererGroup Variants = Keep All**.
  2. HDRP Asset > Rendering > **GPU Resident Drawer = Instanced Drawing**.
  3. Optionally disable **Static Batching** (Player Settings).
  4. Optionally enable Lightmapping **Fixed Lightmap Size** and disable **Use Mipmap Limits**.

  It requires a compute-capable API/platform and works only for Mesh Renderers. Builds take longer, and speedups are smaller in Scene/Game view than in Play mode or builds. Verify with "Hybrid Batch Group" draw calls in the Frame Debugger and with lower SetPass calls/CPU time — [HDRP 17 GPU Resident Drawer](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/gpu-resident-drawer.html)
- GPU Resident Drawer uses the BatchRendererGroup API for automatic instancing. GPU occlusion culling moves hidden-object culling from CPU to GPU. Both reduce per-frame CPU work — [HDRP 17 Reduce rendering work on CPU](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/reduce-rendering-work-on-cpu.html)
- Greatest gains come in large scenes with many objects sharing the same mesh — [HDRP 17 GPU Resident Drawer](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/gpu-resident-drawer.html)
- Disabling shadow casting on small props reduces draw calls (each shadowed light re-renders casters) — [Unity: high-end graphics](https://unity.com/how-to/performance-optimization-high-end-graphics)

### Inferences
- In a bodycam scene, shadow-pass draw calls are multiplied by cascades plus shadowed lights (a point light renders casters 6 times). Reducing shadow casters often cuts more draw calls than batching the main pass.
- MaterialPropertyBlocks break SRP Batcher compatibility and GPU Resident Drawer instancing (known Unity behaviour, not verified in fetched sources). Prefer material variants or per-instance shader properties.
- Baked occlusion culling (Umbra) is still useful for indoor maps. GPU occlusion culling complements it for dynamic occluders.

### Gaps
- The GPU Resident Drawer opt-out page and GPU occlusion culling page details were not fetched. Exact Metal/Apple Silicon gains are undocumented.

## 5. Physics costs

### Takeaway
Simplify the Layer Collision Matrix. Use primitive colliders (or pre-baked, cooking-optimized MeshColliders) and NonAlloc/batched queries. Keep Auto Sync Transforms off and enable Reuse Collision Callbacks. Lower Maximum Allowed Timestep to stop "spiral of death" physics catch-up during frame drops.

### Cited Findings
- Enable "Prebake Collision Meshes" (Player Settings). Disable the MeshCollider cooking options EnableMeshCleaning, WeldColocatedVertices and CookForFasterSimulation for already-clean meshes. Bake runtime meshes via `Physics.BakeMesh` in jobs, because adding a MeshCollider bakes on the main thread — [Unity: Enhanced physics performance](https://unity.com/how-to/enhanced-physics-performance-smooth-gameplay)
- Fixed Timestep defaults to 0.02 s (50 Hz). Lowering **Maximum Allowed Timestep** (example 0.1 s) caps catch-up physics steps per frame — [Unity: Enhanced physics performance](https://unity.com/how-to/enhanced-physics-performance-smooth-gameplay)
- Simplify the Layer Collision Matrix and remove unneeded trigger callbacks. Keep Default Solver Iterations low and raise `Rigidbody.solverIterations` only where needed. Use Automatic Box Pruning or Multibox Pruning broadphase for large flat scenes — [Unity: Enhanced physics performance](https://unity.com/how-to/enhanced-physics-performance-smooth-gameplay)
- Keep Auto Sync Transforms disabled (each query can force a sync) and call `Physics.SyncTransforms()` manually. Use NonAlloc queries (e.g. `OverlapSphereNonAlloc`), `RaycastCommand` for many raycasts, and Reuse Collision Callbacks to cut GC — [Unity: Enhanced physics performance](https://unity.com/how-to/enhanced-physics-performance-smooth-gameplay)
- Move colliders that need to move via a kinematic Rigidbody (`Rigidbody.position`/`rotation`) — [Unity: Enhanced physics performance](https://unity.com/how-to/enhanced-physics-performance-smooth-gameplay)

### Inferences
- Continuous collision detection (Continuous / Continuous Dynamic / Speculative) should be reserved for fast small bodies such as thrown objects. Bullets should be raycasts, not rigidbodies. Shell casings and ragdoll limbs should use Discrete with a short lifetime and pooling. This is general practice; the fetched article does not quantify CCD cost.
- Convex MeshColliders are cheaper than non-convex ones for dynamic bodies, but primitive (box/capsule/sphere) compounds are cheaper still. Not quantified in the sources.

### Gaps
- No sourced numbers for rigidbody count thresholds or CCD overhead.

## 6. Texture and memory: mipmap streaming, compression on Mac

### Takeaway
No HDRP-17-specific mipmap streaming guidance was retrieved. On Apple Silicon, memory is unified, so GPU textures, render targets and the CPU heap share RAM and bandwidth. Large uncompressed textures and big render targets (shadow atlases, volumetric buffers) directly reduce performance headroom.

### Cited Findings
- Volumetric fog Screen Resolution Percentage values over 30 use a large amount of GPU memory. Gaussian denoising uses less memory than reprojection — [HDRP 14 Fog volume shader](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@14.0/manual/fog-volume-shader.html); [HDRP 17.4 Troubleshoot fog](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.4/manual/troubleshoot-fog.html)
- Mixed cached shadows use memory in both the cached and dynamic atlases — [HDRP 17 Shadows](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Shadows-in-HDRP.html)
- Apple Silicon is bandwidth-constrained — [Plasma GitHub issue](https://github.com/H-uru/Plasma/issues/1534)

### Inferences
- Use Mipmap Streaming (Quality settings > Texture Streaming / "Mipmap Streaming" in Unity 6) with a memory budget sized for 8 GB base-model Macs. Use BC7/DXT (supported on Apple Silicon macOS) or ASTC for textures, avoid 4K textures on props, and use Quality > Global Mipmap Limit for low tiers. Note that GPU Resident Drawer setup recommends disabling "Use Mipmap Limits" for lightmaps. These points are not verified against HDRP 17 docs in this research.

### Gaps
- No sourced confirmation of HDRP 17 mipmap streaming behaviour or recommended texture compression formats for macOS Apple Silicon builds.

## 7. Common causes of sudden frame drops and hitches

### Takeaway
Hitches (as opposed to low average FPS) usually come from: first-use shader variant/PSO compilation (on Metal, use Unity 6 PSO tracing with `GraphicsStateCollection`, not legacy warmup), GC spikes from per-frame allocations, physics catch-up after a slow frame, Instantiate/Destroy without pooling, and runtime MeshCollider baking.

### Cited Findings
- The first use of a shader variant in a build can stutter, because the driver compiles it and builds a PSO — [Unity 6 PSO intro](https://docs.unity3d.com/Manual/shader-pso-introduction.html); [Prevent shader stutter](https://docs.unity3d.com/Manual/shader-prevent-stutter.html)
- PSO tracing has been available from Unity 6 for **Metal**, Vulkan and D3D12:
  - Call `GraphicsStateCollection.BeginTrace()` and `EndTrace()`, then `SaveToFile`. Tracing only works in development builds.
  - Warm up with `WarmUp()` / `WarmUpProgressively()`, which return JobHandles, during loading.
  - Use `traceCacheMisses` to capture what warmup missed.
  - Compute and ray tracing shaders are not supported.
  - The API was experimental in the 6.0 and 6.3 docs.

  [Unity Discussions: PSO Tracing](https://discussions.unity.com/t/prevent-shader-compilation-stutters-with-pso-tracing-in-unity-6/951031); [Unity 6 PSO trace](https://docs.unity3d.com/6/Documentation/Manual/shader-pso-trace.html); [Unity 6.3 PSO trace warming](https://docs.unity3d.com/Manual/shader-pso-trace-warming.html)
- Legacy shader warmup methods (`ShaderVariantCollection.WarmUp`, `Shader.WarmupAllShaders`) are not recommended on Metal because they can create wrong PSOs. Unity 6.1 added a fallback to legacy warmup for DX11/GL/GLES — [Unity 6 Shader prewarm](https://docs.unity3d.com/6/Documentation/Manual/shader-prewarm.html); [Other prewarm methods](https://docs.unity3d.com/Manual/shader-prewarm-other.html)
- A user saw a long first-display delay in `GPUProgramMetal::GetCachedPipeline` that legacy warmup didn't fix, and was pointed to GraphicsStateCollection — [Unity Discussions](https://discussions.unity.com/t/the-process-of-getting-graphics-pipeline-gpuprogrammetal-getcachedpipeline-on-ios-takes-a-lot-of-time-when-displaying-for-the-first-time/937332)
- Bug: GraphicsState for depth-only passes was not recorded by GraphicsStateCollection. Check that your 6000.x version has the fix — [Issue Tracker](https://issuetracker.unity.com/issues/22655/graphicsstate-for-depth-only-passes-is-not-recorded-when-using-graphicsstatecollection)
- GPU Resident Drawer requires keeping all BatchRendererGroup variants, which means more variants and longer builds — [HDRP 17 GPU Resident Drawer](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/gpu-resident-drawer.html)
- Use NonAlloc physics queries and Reuse Collision Callbacks to cut GC. Runtime MeshCollider creation bakes on the main thread — [Unity: Enhanced physics performance](https://unity.com/how-to/enhanced-physics-performance-smooth-gameplay)
- Large VFX effects can cause performance drops (Unity issue) — [Issue Tracker](https://issuetracker.unity.com/issues/21883/performance-drops-when-large-vfx-effects-are-rendered)
- Stuttering was reported even in minimal URP projects on macOS in 2023.2/6000.0, which suggests some frame-pacing hitches are engine/OS-level — [Unity Discussions](https://discussions.unity.com/t/stuttering-in-2023-2-and-6000-0-in-a-minimal-urp-project-on-macos/1525359?page=3)
- Use Animator hashes rather than strings — [Unity Mecanim performance](https://docs.unity.com/en-us/engine/current/manual/animation-section/animation-mecanim/mecanim-peformanceand-optimization)

### Inferences
- `FindObjectsByType` / `FindObjectOfType` / `GetComponent` every frame, LINQ, string concatenation in Update, and Instantiate/Destroy of bullets, casings, decals, blood VFX and ragdolls are classic CPU spikes and GC sources. Cache references, use `UnityEngine.Pool.ObjectPool<T>`, and enable Incremental GC (Player Settings). These are standard Unity guidance, not fetched in this session.
- Turning lights on and off (flashlights, muzzle flashes with shadows) can add shadow maps and new shader keyword combinations. Muzzle-flash lights should be shadowless and pooled.
- Physics "spiral of death": a slow frame makes FixedUpdate run several times, which makes the next frame slower. Lowering Maximum Allowed Timestep caps this.

### Gaps
- No measured data on PSO warmup effectiveness on Metal in shipped HDRP games.

## 8. Unity 6 HDRP quality presets and exposing graphics settings to players

### Takeaway
HDRP quality is driven by per-Quality-level HDRP Assets (shadow atlas, filtering, fog budget, upscaler, GPU Resident Drawer) plus Volume overrides and Frame Settings. Player-facing options are usually implemented by switching `QualitySettings.SetQualityLevel` (each level mapped to an HDRP Asset) and toggling per-camera Frame Settings or Volume overrides at runtime.

### Cited Findings
- Frame Settings for realtime reflection and other features are configured in Project Settings > HDRP Default Settings and can be reduced per camera/probe — [Unity: high-end graphics](https://unity.com/how-to/performance-optimization-high-end-graphics)
- Shadow atlas size, Max Shadows on Screen, Filtering Quality and Dynamic Rescale live on the HDRP Asset. Cascade count lives on the HD Shadow Settings Volume override — [HDRP 17 Shadows](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Shadows-in-HDRP.html)
- Fog quality (Balance budget vs Manual resolution/slices) is a Volume (Fog override) setting — [HDRP 16 Fog override reference](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@16.0/manual/fog-volume-override-reference.html)
- The dynamic resolution and upscale filter are set in the HDRP Asset and must be enabled on the camera. HDRP doesn't change the scale automatically, so drive it via script or the HD Dynamic Resolution component — [HDRP 17.2 Dynamic Resolution](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.2/manual/Dynamic-Resolution.html)
- The GPU Resident Drawer mode is on the HDRP Asset (Rendering section) — [HDRP 17 GPU Resident Drawer](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/gpu-resident-drawer.html)

### Inferences
- Recommended player-facing settings: Preset (Low/Medium/High mapped to HDRP Assets), Render Scale (DRS percentage, with STP/TAAU), Shadow Quality (asset swap), Volumetric Fog (Off/Low/High via the Fog override quality or the `volumetricFogBudget` setting), Ambient Occlusion (Off/On), Screen Space Reflections (Off/On), Motion Blur (Off/On), Anti-aliasing (TAA/SMAA/FXAA), Frame-rate cap and VSync. Turning a feature off via Frame Settings or the HDRP Asset avoids the pass entirely, while a Volume override intensity of 0 may still run the pass. Verify this in the Rendering Debugger.
- Ship a "Mac default" that auto-selects Medium on base M1/M2 and High on Pro/Max chips. This could detect `SystemInfo.graphicsDeviceName` (e.g. "Apple M1") and core counts.

### Gaps
- The HDRP 17 default quality-level contents (exact per-tier values in the HDRP template's Low/Medium/High assets) were not retrieved.
- No official Unity sample for a runtime HDRP graphics settings menu was retrieved in this session.
