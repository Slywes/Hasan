# 3D Art Crafts for a Photorealistic Tactical FPS: Environment, Character and Weapon Art, Blender to Unity 6 HDRP

Research date: 2 December 2026. Source dates are given where known. Many of the most-cited "standards" in this field come from forum posts and artist breakdowns, not engine vendors. Each finding below says which kind of source it is. Anything without a source is in **Inferences** (marked as practitioner knowledge or reasoning) or in **Gaps**.

---

## 1. Photogrammetry pipeline (RealityScan/RealityCapture, Metashape, Polycam): capture, cleanup, delighting, retopo, baking; is it worth it for a small team?

### Takeaway
The AAA reference pipeline (DICE, Star Wars Battlefront, GDC 2016) is: capture → reconstruct → clean up → retopo and UV → bake (color, tangent and object-space normals, height, AO, cavity) → delight using the object-space normal and AO maps as masks. Since June 2025, RealityScan 2.0 (the renamed RealityCapture) is free below US$1M annual revenue and has AI masking. That makes the software cheap for a small team. The real costs are capture time, cleanup and delighting labour. Scanning pays off for a few hero or unique local items (Tarkov scans "peculiar and unique items" itself and uses Megascans for the rest).

### Cited Findings
- DICE's GDC 2016 talk "Photogrammetry and Star Wars Battlefront" (Kenneth Brown, Andrew Hamilton) covered the pipeline from pre-production to launch — [GDC Vault](https://gdcvault.com/play/1022981/Photogrammetry-and-Star-Wars-Battlefront); [Game Developer, Feb 2016](https://www.gamedeveloper.com/art/gdc-see-how-dice-used-photogrammetry-to-bring-i-star-wars-battlefront-i-to-life)
- DICE slides: reconstruction in Agisoft PhotoScan (now Metashape). Some assets were cleaned up fully automatically in MeshLab, others by hand in TopoGun. "Mosaic" texture blending gave much sharper results than "Average" — [DICE slides via SlideShare](https://www.slideshare.net/slideshow/photogrammetry-and-star-wars-battlefront/60185500)
- DICE retopo and UVs were done in Maya and UVLayout. Because detail textures are applied later, UVs need very little stretching, and UV direction matters for consistent detail-texture alignment. A second UV set is sometimes needed just for detail tiling — [DICE slides via SlideShare](https://www.slideshare.net/slideshow/photogrammetry-and-star-wars-battlefront/60185500)
- DICE delighting: remove as much light as possible from the camera RAW data first. Then use **object-space normals as a mask to remove ambient (sky) lighting**, and **AO or cavity maps to fine-tune** the removal. xNormal was among the tools. Baked outputs: Color, Tangent Normals, Object Normals, Heightmap, AO, Cavity — [DICE slides via SlideShare](https://www.slideshare.net/slideshow/photogrammetry-and-star-wars-battlefront/60185500)
- An alternative delighting approach (Epic, "Imperfection for Perfection", Dec 2015) recreates the capture lighting in 3D from HDR and grey/chrome-ball data and removes it, or does the removal manually in Photoshop — [Unreal Engine blog](https://www.unrealengine.com/en-US/blog/imperfection-for-perfection-part-2)
- NVIDIA's GDC 2017 deck "Photogrammetry pipelines" is another primary reference on game photogrammetry pipelines — [NVIDIA PDF](https://developer.download.nvidia.com/assets/gameworks/downloads/regular/GDC17/gdc-photogrammetry-pipelines-2017-03-01.pdf) (not fetched in detail)
- **RealityScan 2.0 (June 2025)**: Epic renamed RealityCapture to RealityScan. New features: AI masking that separates the object from the background, mask editing without round-tripping to other editors, GPU-accelerated alignment, a quality-inspection tool that highlights incomplete areas, and support for airborne laser scans. Epic recommends a GPU with ≥10 GB VRAM for masking acceleration — [CG Channel, 18 Jun 2025](https://www.cgchannel.com/2025/06/epic-games-releases-realityscan-2-0-and-realityscan-mobile-1-7/); [RealityScan news](https://www.realityscan.com/news/realityscan-20-new-release-brings-powerful-new-features-to-a-rebranded-realitycapture)
- RealityScan desktop is **free for students, educators and companies with annual gross revenue under US$1M**. RealityScan Mobile 1.7 is free, including commercial use, but its default EULA lets Epic use scan data for training unless you opt out — [CG Channel, Jun 2025](https://www.cgchannel.com/2025/06/epic-games-releases-realityscan-2-0-and-realityscan-mobile-1-7/)
- Wikipedia lists RealityScan 2.1 as released in November 2025 (details not verified) — [Wikipedia](https://en.wikipedia.org/wiki/RealityCapture)
- Escape from Tarkov's practice: Quixel Megascans for scanned assets, plus in-house scans of "some peculiar and unique items" — [80.lv, Tarkov tech overview](https://80.lv/articles/escape-from-tarkov-game-tech-overview/)
- One 80.lv breakdown built an antique-shop scene from "dozens of props using photogrammetry" in UE5. It found that removing straight lines and adding subtle silhouette detail avoids the typical CG look — [80.lv](https://80.lv/articles/antique-shop-how-to-make-a-scene-with-dozens-of-props-using-photogrammetry-ue5)

### Inferences
- *Practitioner knowledge, not verified in this research:* the usual capture rules are overcast or shaded, even light (no hard shadows); 60–80% overlap between frames; fixed aperture around f/8–f/11, low ISO, RAW, and a colour checker or grey card in the first frame; no moving, transparent or shiny surfaces (or cross-polarised lighting for those); orbits at 2–3 heights. These match the "remove light at the RAW stage" advice from DICE, but no specific numbers were confirmed here.
- Doing the DICE delighting steps in a Blender pipeline: bake object-space normal, AO and cavity from the scan onto the retopo in Blender Cycles (or Marmoset or xNormal), then use them as masks in Substance Designer, Photoshop or Affinity. Agisoft Metashape also ships a "Texture De-Lighter" utility (unverified here).
- Small-team verdict: scan only (a) culturally specific items (local street furniture, signs, regional police gear, materials Megascans lacks) and (b) tiling ground and wall surfaces from your setting. Buy everything else on Fab. Phone apps (Polycam, RealityScan Mobile) are fine for reference and blockout scans. Hero assets need a DSLR or mirrorless camera with RAW and a desktop solver.
- Mac target note: RealityScan desktop is Windows-only, as RealityCapture was (unverified for 2.x). Metashape runs on macOS. A Mac-only team would use Metashape, or Apple Object Capture-based apps.

### Gaps
- No primary source with numeric capture rules (overlap %, photo counts per asset) was fetched. The DICE talk video and NVIDIA GDC17 deck have them but were not read in full.
- No 2026 source compares Metashape, RealityScan 2.x and Polycam quality or price.
- Not verified: macOS support status of RealityScan 2.x desktop.

---

## 2. Modular environment kits: grid metrics, pivots, snapping, trim sheets, decals, tiling vs unique; how AAA builds urban and underground (metro, construction site) spaces; reference gathering

### Takeaway
Base the grid on player metrics, not looks: about 1.8 m character, camera height, door and corridor clearances. Put pivots on corners or edges and snap to the module size, with a finer subgrid for trims and insets. Texture most surfaces with **tiling materials plus a trim sheet**, which is the single highest-leverage texturing decision. Break repetition with vertex-paint blends and decals. Tarkov's level pipeline (architect layout → physics-tested blockout → outsourced props from prop lists → about 10 LDs and env artists dressing each map) is a good model to copy.

### Cited Findings
- Base the modular grid on gameplay metrics, not aesthetics: start from the character capsule ("standard reference is ~180 cm tall"), camera and traversal heights. Use corner pivots and grid snapping set to the module size so pieces meet edge to edge — [StraySpark, modular kit workflow](https://www.strayspark.studio/blog/modular-kit-workflow-greybox-to-final-ue5)
- Trim sheet = one texture of strips that kit pieces map their detail geometry onto. Described as "the single highest-leverage texturing decision for a modular environment" — [StraySpark](https://www.strayspark.studio/blog/modular-kit-workflow-greybox-to-final-ue5)
- On repetition: "twelve pieces tiled two hundred times reads as twelve pieces tiled two hundred times" unless broken up with trims and vertex paint — [StraySpark](https://www.strayspark.studio/blog/modular-kit-workflow-greybox-to-final-ue5)
- An optional finer subgrid aligns trims, recesses and inset panels across pieces — [Ian London, Modular Level Kit Design Considerations](https://ianlondon.github.io/posts/modular-level-kit-geometry)
- Consistent pivot locations let assets connect at fixed increments with grid snapping. Roblox's sample kit uses a 7.5-stud move snap and 45° rotation snap — [Roblox Creator docs](https://create.roblox.com/docs/en-us/tutorials/use-case-tutorials/modeling/assemble-modular-environments)
- Classic references: Epic's UDN "Modular Environment Creation" and Intel's "Modularity for Games" PDF — [Epic UDN](https://udn.epicgames.com/Three/ModularEnvironmentCreation.html); [Intel PDF](https://www.intel.com/content/dam/develop/external/us/en/documents/modularityforgames.pdf)
- Tarkov level pipeline: rough sketch from the region map → an architect places buildings, roads and utilities → blockout of playable, physics-tested objects → outsourced artists build props from prop lists → about ten level designers and environment artists dress each map. A concept artist sets the mood and drafts part of the prop list. World Machine generated the terrain — [80.lv Tarkov tech overview](https://80.lv/articles/escape-from-tarkov-game-tech-overview/)
- Floor variety in a modular scene came from blending 3 texture sets (concrete, dirt, puddle water) — [80.lv, Concrete Evergreen](https://80.lv/articles/concrete-evergreen-making-a-modular-scene-less-repetitive/?amp=1)
- Subway surface suggestions (80.lv digest, Sept 2020): rough subway tiles for stairs and floors, with room left for dirt, scratches and dust; glossy dark granite tiles that need spots, scratches and footprints for realism; "Dirty Papers" decals (tickets, paper, graffiti) and torn posters for human presence — [80.lv](https://80.lv/articles/creating-a-subway-scene-with-megascans-assets)
- The Unity HDRP Lit shader's mask map Blue channel is a **detail mask**, used for tiling detail maps. This is the HDRP equivalent of DICE's "detail texture on a second UV" approach — [Unity HDRP docs, Mask and Detail maps](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Mask-Map-and-Detail-Map.html)

### Inferences
- *Practitioner knowledge, not verified here:* common metric grids are 0.5 m/1 m/2 m/4 m (or power-of-two cm: 50/100/200/400 for UE-style 100-unit modules). Typical wall height 3–4 m (urban floors are about 3 m floor-to-floor residential and about 4 m commercial); doors about 1 m × 2.1 m in the real world but often widened to 1.2–1.5 m in shooters for camera clearance; corridors ≥2 m. For a bodycam game, real proportions matter more than usual because the camera is at chest height and realism is the selling point. Test metrics with your actual controller capsule before kitting.
- Metro kit breakdown: platform edge with yellow tactile strip, platform floor tiles, track bed (ballast, sleepers, third rail), tunnel ring segments on a radius grid, pillars, ceiling panels with cable trays, stairs and escalators, signage on a trim or atlas. Construction kit: scaffolding tubes on a 2 m bay grid, formwork, rebar, concrete slabs with unique bakes, Heras fencing, site containers. Most of this is prop-heavy and kit-light, so Fab packs cover it well.
- Where to use what: **tiling + trim** for large architectural surfaces (walls, floors, ceilings, tunnel liners); **unique bakes** only for hero props and one-off shapes; **decals** (HDRP Decal Projector or mesh decals) for leaks, stains, cracks, posters, graffiti, road markings and signage. HDRP decals can affect albedo, normal and mask independently.
- Reference gathering: use PureRef boards per space, with real-world dimensions photographed against a tape measure. Google Street View and local metro operator photos help for signage typography. Shoot your own photos of local construction sites; site hoardings and safety signage are very region-specific.

### Gaps
- No primary AAA GDC talk on modular urban or underground kits was fetched (e.g., Metro Exodus, The Last of Us, Battlefield). No studio-documented grid numbers for a shipped shooter were found.
- No source documented decal density or decal-count budgets for HDRP.

---

## 3. Using Megascans/Fab assets well: scale, avoiding the "asset flip" look, mixing, set-dressing density, wear and dirt, vertex blending, decals; converting UE/URP assets to HDRP

### Takeaway
Since 2025 Megascans are sold through Fab (some free). No official Unity/HDRP bridge was found, so the HDRP pipeline is manual: re-pack textures into HDRP's **Mask Map (R = Metallic, G = AO, B = Detail mask, A = Smoothness, linear)**, which means inverting roughness to smoothness. The anti-asset-flip toolkit is: tune albedo and roughness per asset, place props with a story purpose, break silhouettes and straight lines, and blend floors with vertex-painted layers plus decals.

### Cited Findings
- All content once accessible through Quixel Bridge is now on Fab (Fab tab in the Epic Launcher, Fab window in UE) — [Epic docs, Quixel Bridge plugin](https://dev.epicgames.com/documentation/en-us/unreal-engine/quixel-bridge-plugin-for-unreal-engine)
- "Starting in 2025, Megascans will be available for purchase on Fab, though we will still offer some assets for free." Legacy claims moved to Fab libraries — [Epic forums, Access legacy Megascans](https://forums.unrealengine.com/t/access-legacy-megascans-on-bridge-and-quixel-com/2142664.md)
- Users report that getting Megascans into Unity HDRP is "tedious": you create and assign materials and convert textures into HDRP equivalents by hand — [Epic forums](https://forums.unrealengine.com/t/straightforward-way-to-get-megascans-into-hdrp-unity/2419430)
- Late-2025/2026 forum threads report login failures and assets missing from Fab/Bridge — [Epic forums megascans tag](https://forums.unrealengine.com/tag/megascans)
- HDRP Lit Mask Map: **Red = Metallic, Green = Ambient Occlusion, Blue = Detail Mask, Alpha = Smoothness**. The texture must be **linear (not sRGB)** — [Unity HDRP 17 docs](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Mask-Map-and-Detail-Map.html); [HDRP Lit Shader](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@15.0/manual/Lit-Shader.html)
- HDRP expects smoothness, not roughness. A community tip says Unity's Texture Channel Mixer has a mask-map preset that inverts roughness automatically (community-sourced) — [Unity Discussions](https://discussions.unity.com/t/hdrp-lit-shader-mask-map-how-to-create-this-mask/702225?page=3)
- "Almost every Megascans asset needs some changes in Albedo and Roughness" to sit in a scene — [80.lv, Dealing with pre-made assets](https://80.lv/articles/dealing-with-pre-made-assets-ue4-lighting-tips)
- Props as storytelling: placement should answer the "5 W's" and give a back story. Filler props such as bottles, cans, decals and chip packets add life — [80.lv, Japanese street set dressing](https://80.lv/articles/japanese-street-scene-details-and-set-dressing)
- Removing straight lines, adding subtle silhouette detail, and adding imperfections, dirt and damage to ground objects avoids the CG look — [80.lv antique shop](https://80.lv/articles/antique-shop-how-to-make-a-scene-with-dozens-of-props-using-photogrammetry-ue5)
- A Battlefield-scene recreation with Megascans recommends adding more damage to worn surfaces — [80.lv](https://80.lv/articles/recreating-a-battlefield-scene-with-megascans-assets)
- Blending 3 materials (concrete, dirt, puddle) made modular floors coherent — [80.lv Concrete Evergreen](https://80.lv/articles/concrete-evergreen-making-a-modular-scene-less-repetitive/?amp=1)
- Check the CURRENT Fab/Megascans licence for your use, because terms can change — [Studio Matrx, Aug 2026](https://www.studiomatrx.org/students/real-time-vr-for-architecture/megascans-and-quixel-assets)
- Tarkov optimisation lesson: reusing props and removing redundant ones is a major VRAM saving. A distant coffee machine with three 1K maps used about 10–15 MB of VRAM — [80.lv Tarkov](https://80.lv/articles/escape-from-tarkov-game-tech-overview/)

### Inferences
- **UE→HDRP texture mapping** (own reasoning, check on one asset first): UE "ORM" packs R = AO, G = Roughness, B = Metallic. HDRP mask = R ← UE.B (Metallic), G ← UE.R (AO), B ← detail mask (white or authored), A ← 1 − UE.G (Smoothness). Normal maps: UE uses DirectX (Y−) and Unity uses OpenGL (Y+), so **flip the green channel** of UE normals. Megascans raw downloads usually give separate Albedo, Roughness, Normal (often both GL and DX variants), AO, Displacement, so pick the GL normal for Unity.
- **URP→HDRP**: URP Lit uses a metallic map with smoothness in alpha plus a separate occlusion map. Re-pack into the HDRP mask map. Unity's Render Pipeline Converter is aimed at Built-in→URP, so URP→HDRP conversion is manual or scripted (not verified for Unity 6.x).
- Scale consistency: Megascans 3D assets are captured at real-world scale (cm-based in UE). When importing FBX into Unity, check that a known object (e.g., a door, a 1 m cube, a 1.8 m human reference mesh) matches before dressing. Keep one "scale reference" prefab in every scene.
- Set-dressing density: dress in layers. (1) Big structural props define the space, (2) mid props support gameplay cover and readability, (3) small clutter goes along edges and corners where people actually drop things, (4) decals tie it all to the floor and walls. Keep the combat floor relatively clean for readability. Clutter belongs at wall–floor junctions, not across lines of fire.
- Vertex blending in HDRP: use **LayeredLit** (up to 4 layers blended by vertex colour or mask) or a Shader Graph height-blend shader. Paint in Blender (vertex colours on dense-enough geometry) or with Polybrush in Unity.

### Gaps
- Fab's current (late-2026) licence terms and Unity-specific download formats were not verified.
- No official Unity tool for Megascans→HDRP import was found. Whether Quixel ever shipped a maintained Unity plugin for Bridge was not confirmed.

---

## 4. Realism checklist for environments: real-world scale, albedo values, roughness variation, edge wear, clutter, signage, lighting interplay

### Takeaway
Keep non-metal albedo inside about **30–50 to 240 sRGB** (charcoal about 0.02 and fresh snow about 0.81 linear). Unity says linear albedo below 0.2 or above 0.8 is too dark or too bright for a painted dielectric. Check assets at several distances. Roughness breakup, edge wear layered in "life order", and human-presence clutter and decals do most of the work.

### Cited Findings
- Dark albedo should not go below 30–50 sRGB, and bright albedo not above 240 sRGB. Coal is the darkest natural reference and fresh snow the brightest — [Adobe Substance PBR Guide part 2](https://www.adobe.com/learn/substance-3d-designer/web/the-pbr-guide-part-2)
- Unity: for a non-metal painted surface, linear albedo < 0.2 is too dark and > 0.8 is too bright — [Unity manual, Making believable visuals](https://docs.unity3d.com/es/current/Manual/BestPracticeMakingBelievableVisuals5.html)
- UE table (linear): charcoal 0.02, fresh snow 0.81 — [Unreal docs, Physically based materials](https://dev.epicgames.com/documentation/en-us/unreal-engine/physically-based-materials-in-unreal-engine)
- Measured sRGB table: fresh snow 216–243 — [Studio 397 docs](https://docs.studio-397.com/x/EgBDAg)
- Conflict note: Unity's 0.2-linear floor is much stricter than the Adobe 30–50 sRGB floor (0.02 linear ≈ 40 sRGB). The two sources use different scales and different scopes (painted surfaces vs all natural materials) — [Unity](https://docs.unity3d.com/es/current/Manual/BestPracticeMakingBelievableVisuals5.html); [Adobe](https://www.adobe.com/learn/substance-3d-designer/web/the-pbr-guide-part-2)
- Value-check distances used by a lead weapon artist: 3 m (large forms, material contrast) and 5 m (small noise should disappear). The same idea works for props — [80.lv, Stokaliuk, 30 Jul 2026](https://80.lv/articles/breakdown-how-to-make-a-weapon-look-realistic-and-eye-catching)
- Wear layering order, reflecting the object's life: clean base → paint → scratches → dust and oil → fingerprints → edge damage → dirt → markings — [80.lv, Stokaliuk 2026](https://80.lv/articles/breakdown-how-to-make-a-weapon-look-realistic-and-eye-catching)
- Library assets need albedo and roughness tweaks per scene — [80.lv](https://80.lv/articles/dealing-with-pre-made-assets-ue4-lighting-tips)
- Human-presence decals (tickets, paper, graffiti, torn posters) carry narrative in transit environments — [80.lv subway digest, 2020](https://80.lv/articles/creating-a-subway-scene-with-megascans-assets)
- Tarkov lighting for realism: outdoor ambient comes from sky spherical harmonics. Indoor stencil zones reduce ambient light, with portals letting outside light in, which avoids the "glowing interior" look — [80.lv Tarkov](https://80.lv/articles/escape-from-tarkov-game-tech-overview/)

### Inferences
- **Checklist** (synthesis of the above plus practitioner knowledge):
  1. Scale: drop a 1.8 m human mesh, a standard door and a stair step (about 17–18 cm riser) into every space.
  2. Albedo: validate with an HDRP debug view (Rendering Debugger → Material → albedo validation, if available in your HDRP version) or a Substance PBR-validate filter.
  3. Roughness: never flat. Add grunge breakup, wet or greasy patches near hands, wheels and feet, and polished paths on floors where people walk.
  4. Edges: bevel or weighted-normal edges catch highlights. No razor-sharp 90° edges on real objects.
  5. Dirt logic: dirt collects in crevices (AO or cavity), at the bottom of walls (height gradient), and under drips (vertical streak decals).
  6. Clutter and signage: local-language signs, fire-safety signage, cables, conduits, pipes, vents, CCTV. These sell "functioning building".
  7. Lighting: use physical light units in HDRP (lux for sun, lumens for lamps, real exposure), and check that materials hold up under both your darkest and brightest exposure.
- Bodycam-specific: the camera's wide-angle lens, low dynamic range and compression artifacts hide fine texture but exaggerate specular hot spots and noisy roughness. Watch roughness values on wet or glossy floors.

### Gaps
- Exact HDRP Rendering Debugger material-validation options in Unity 6.3+ were not verified.
- No research-grade roughness reference chart was fetched.

---

## 5. Characters for shooters: modular gear, scanned heads, LODs, skinning for Unity humanoid retargeting, faces (blurred in-game), cloth

### Takeaway
Shipped shooter references put a main character LOD0 at about **35–70k triangles** (Hunt: Showdown, per CryEngine docs) or **40k with 3 × 2K maps** (Rainbow Six Siege, per a Polycount post). Portfolio soldiers reach 200k+ triangles and 12 texture sets, which is too heavy for multiplayer. Build modular: body/uniform base plus swappable vest, helmet, pouches and gloves, sculpted from Marvelous Designer clothing. For Unity Humanoid you need ≥15 bones in a clean human hierarchy, T-pose, and 4 bones per vertex by default. Since faces are blurred in-game, head budgets can drop sharply.

### Cited Findings
- CryEngine docs: Hunt: Showdown main character LOD0 about **35,000–70,000 triangles**, LOD3 about **5,000–8,000** — [CryEngine character budgets](https://www.cryengine.com/docs/static/engines/cryengine-5/categories/23756816/pages/23307976)
- Polycount thread: Rainbow Six Siege character about **40,000 triangles + 3 × 2048² texture maps** (forum-reported) — [Polycount](https://polycount.com/discussion/comment/2176018/)
- Forum rules of thumb: about 100k triangles fine on high-end PC; about 40k for mid-range. A 70k character with 10 material slots was heavy, so material count matters as much as triangles. Example LOD chain: 40k → 20k → 8k (anecdotal) — [UE forums](https://forums.unrealengine.com/t/recommended-poly-count-for-player-models-and-weapons/7497); [Unity Discussions](https://discussions.unity.com/t/how-many-tris-should-i-plan-for-in-a-game-meant-for-a-typical-player/704510); [UE forum, 200k](https://forums.unrealengine.com/t/is-200k-triangles-per-character-too-much/122336)
- "2048x2048px textures are pretty standard for characters" (forum) — [UE forums](https://forums.unrealengine.com/t/texel-density-standards-for-aaa-first-person-shooter-games/1646118)
- Portfolio soldier (80.lv, 1 Apr 2024, Pingle Game Studio artist): low poly **>200k tris**, **12 texture sets at 2K–4K**, over 3 months of work. Clothing built in Marvelous Designer from simple fabric strips for straps, with pins to hold folds and pieces simulated separately. Hard-surface gear (helmet, vest prototypes) in 3ds Max, refined in ZBrush. Fabric texture built procedurally (separate warp and weft). Velcro sculpted as tileable geometry and baked. Baked in Marmoset — [80.lv](https://80.lv/articles/breakdown-creation-of-a-ghost-soldier-showcasing-exquisite-fabrics)
- New World Interactive (Insurgency): about **one month per character** from base mesh to final. Workflow: full-body base scaled to realistic proportions → uniforms in Marvelous Designer → high poly baked in Marmoset Toolbag — [Sketchfab studio spotlight](https://sketchfab.com/blogs/community/game-studio-spotlight-new-world-interactive)
- Insurgency: Sandstorm player characters are customisable down to hair, facial hair, outfits and tattoos. All character textures got a separate optional High-Res Texture Pack — [Green Man Gaming](https://www.greenmangaming.com/intel-feature/focus-home-interactive/insurgency-sandstorm-move-to-unreal/); [SteamDB patch notes](https://steamdb.info/patchnotes/6714993)
- **Unity Humanoid requirements (Unity 6.3 manual)**: at least 15 bones in a loosely human hierarchy. T-pose is the default and recommended pose. Descriptive bone names help automap, but Unity matches by bone connections. Rig tab: Animation Type = Humanoid, Avatar Definition = Create From This Model, or Copy From Other Avatar to share one avatar across files. Skin weights default to **4 bones per vertex**. Fix the pose with Enforce T-Pose. Use import-time animation masks to cut build size — [Unity 6.3 manual, configuring the Avatar](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/asset-types/models/importing/configuringthe-avatar)
- Unity FBX importer: **Import BlendShapes** needs smoothing groups in the FBX to import blend-shape normals. **Preserve Hierarchy** keeps hierarchies matching between rig files and animation-only files — [Unity 6.6 manual, FBX Model tab](https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/fbximporter-model)
- Blender "Apply Transform" (FBX exporter) is reported to wreck skinning on armatured characters and to break Unity Cloth weight painting — [Unity Discussions](https://discussions.unity.com/t/export-from-blender-without-extra-rotation-scale/850581); [DEV Community guide](https://dev.to/wilson_anibe_99986ba22102/stop-looks-right-in-blender-wrong-in-engine-a-practical-guide-to-units-scale-and-axes-with-a-14cf)

### Inferences
- **Budget proposal** for a small-team tactical FPS on Mac (Apple Silicon) with HDRP (own reasoning from the figures above): third-person soldier or police LOD0 about 40–60k tris total *including gear*; 3–4 materials (body/uniform, gear, head/hands, optional helmet/accessory); 2K maps with a 4K option for the uniform set; LOD1 about 50%, LOD2 about 25%, LOD3 about 8–10k. Count every gear piece toward the budget. Modular gear multiplies quickly.
- **Modular gear**: skin every gear piece to the *same* skeleton as the body (same bone names and bind pose). In Unity, swap SkinnedMeshRenderers sharing the root bone, or combine meshes at spawn to cut draw calls. Hide body geometry under vests and helmets (delete or mask faces) to save tris and prevent clipping.
- **Faces blurred in-game**: a scanned head from a commercial library (or MetaHuman-style sources, *where the licence allows non-Unreal use* — MetaHuman's licence historically restricted it to UE, verify) is overkill. A mid-poly head about 5–8k tris with a 1K–2K map is enough if the blur covers the face. Skip facial blend shapes beyond basic jaw and eyes. Spend the saved budget on gear silhouette, which reads at a distance. Hair and beards can be cards or caps under helmets.
- **Cloth**: bake cloth folds into the normal map from Marvelous Designer sims (standard practice above). Use runtime cloth only for loose elements (pouch flaps, slings), via Unity Cloth or bone-driven jiggle/spring. Avoid full-body cloth sim in multiplayer.
- **Retargeting**: build the deform skeleton with Unity Humanoid naming (Hips/Spine/Chest/UpperChest/Neck/Head, arms and legs, optional fingers). In Blender's FBX export, untick "Add Leaf Bones" and use "Only Deform Bones", so control and IK bones from Rigify do not enter Unity (practitioner knowledge; consistent with the blender-character-rigging guidance).

### Gaps
- No shipped-title documentation for modern tactical shooters (Ready or Not, Tarkov, Insurgency Sandstorm, Bodycam) character polycounts was found. Figures above are from Hunt: Showdown docs and forums.
- MetaHuman licence terms for non-UE engines in 2026 were not verified.

---

## 6. Weapons and arms for first person: polycount and texture budgets for viewmodels, 2K/4K, wear masks, scope rendering, hands/gloves, sleeves; how Tarkov and Insurgency weapon art is done

### Takeaway
A 2026 AAA reference (Team from Earth lead weapon artist): **120–170 px/cm texel density** on the viewmodel, split into many texture sets (12 for an AR-15) by material ID, mixing 4K and 2K and rectangular 4096×2048 sheets. Hidden or internal shells at 50% density, briefly seen parts at 30%. Model in CAD (Plasticity), tessellate, and bake bevels in Marmoset instead of a classic subD high poly. Indie-level viewmodel triangle counts range from about 15k (store pack) to about 32–40k (portfolio). Tarkov models internal mechanisms because animations show them.

### Cited Findings
- **Texel density 120–170 px/cm** ("the sweet spot for AAA FPS titles"). Example: 165 px/cm on 4096×2048 vs 234 px/cm when the same parts were packed onto a 4K square (wasteful) — [80.lv, Andrew Stokaliuk, Lead Weapon Artist at Team from Earth, 30 Jul 2026](https://80.lv/articles/breakdown-how-to-make-a-weapon-look-realistic-and-eye-catching)
- Same source: **12 texture sets** split by material ID (upper, lower, mag, stock…), mixed 4K/2K, square and rectangular. **Hidden or internal shells at 50%** density, parts **visible only briefly (e.g., during animations) at 30%**. Optional parts such as scopes and suppressors can be loaded and unloaded dynamically to save VRAM — [80.lv 2026](https://80.lv/articles/breakdown-how-to-make-a-weapon-look-realistic-and-eye-catching)
- Same source, tools and workflow: CAD in Plasticity (Fusion 360 and MoI as alternatives) → STEP → PiXYZ tessellation → strip threads, grip patterns and small screws into the normal map, and stitch parts (mag, suppressor) into single meshes → RizomUV (with Blender) → UVPackmaster (Custom Target Box for rectangular sheets) → **Marmoset Toolbag 5 Bevel-shader bake** (meshes named _high/_low, two HP materials: base and small_det) → Substance 3D Painter with Quixel base materials. ZBrush only when the high poly needs surface detail (chips, rust, welds). The bevel-shader method saved about 1 day on a pistol or knife and about 4 days on a complex rifle — [80.lv 2026](https://80.lv/articles/breakdown-how-to-make-a-weapon-look-realistic-and-eye-catching)
- Same source, reference checklist: images from every angle, plus oil and grease, wear per attachment, markings and stickers, dirt, dust and fingerprints, impact marks, and high-res close-ups of base materials. An alternative in-engine approach packs masks (Dirt, Wear, Metal Edges) into channels for a shared shader. The author prefers per-asset texturing for close-ups — [80.lv 2026](https://80.lv/articles/breakdown-how-to-make-a-weapon-look-realistic-and-eye-catching)
- First-person revolver capped at **35k tris** (final 32,668) — [80.lv revolver](https://80.lv/articles/revolver-redeemer-gun-modeling-texturing)
- Plasma AKM: planned about 100k tris, landed at about 40k. High-poly sculpt 1–4M polys — [80.lv plasma AKM](https://80.lv/articles/weapon-art-plasma-akm-production-breakdown)
- In first person, hide seams away from the upper surface nearest the camera — [80.lv WW2 weapon (EveGoPlayOn)](https://80.lv/articles/creating-an-alternative-ww2-weapon-in-zbrush-blender-substance-3d-painter)
- Players see guns at angles in FP, so geometry behind moving parts must be modeled and textured — [80.lv, production of 3D weapons](https://80.lv/articles/production-of-3d-weapons-for-video-games/)
- Polycount: a weapon "rarely needs 4K". Bake at 4K and downscale to 2K, though many modern FPS do ship 4K viewmodel textures — [Polycount](https://polycount.com/discussion/comment/2629338/)
- Commercial FPS gun pack benchmark: 15,119 tris including attachments, 4K main and 2K attachments (seller claim) — [Unity Asset Store](https://assetstore-fallback.unity.com/packages/3d/props/guns/fps-syntax-p40-model-textures-111831)
- Commercial rifle model: 95,000 tris with 4K/2K/1K texture sets (seller claim) — [CGTrader](https://www.cgtrader.com/3d-models/military/gun/tti-v7-harbinger-308-rifle)
- **Tarkov**: weapon handling, recoil and wear come from a procedural physics system. Animations cover inspection, stock folding, fire-mode switch, ammo check, jams and stovepipes, and animators shoot at a range regularly. Weapons, gear, items and props got high quality attention from the start. **Texture memory is the main problem** (no texture streaming in their Unity version at the time) — [80.lv Tarkov tech overview](https://80.lv/articles/escape-from-tarkov-game-tech-overview/)
- Tarkov weapons focus heavily on internal mechanisms, which implies more internal geometry than typical game weapons (artist comment) — [80.lv WW2 weapon](https://80.lv/articles/creating-an-alternative-ww2-weapon-in-zbrush-blender-substance-3d-painter); example Tarkov weapon portfolio: [Sig MCX Spear for EFT, ArtStation](https://digitalforms.artstation.com/projects/YGwry6)

### Inferences
- **Viewmodel budget proposal** for a small team on Mac HDRP (synthesis): rifle 25–45k tris for the base gun, plus attachments as separate meshes (optic 3–8k, suppressor 2–4k, grip or light 1–3k). Pistol 12–25k. Texel density about 100–150 px/cm (the low end of the AAA range, to save Apple-Silicon unified memory). 2–4 texture sets per weapon (receiver/upper, lower/furniture, magazine, small parts) at 2K, with 4K only on the receiver if needed. Third-person/world model: a separate LOD at about 5–10k tris with a 1K atlas.
- **Wear masks**: bake curvature, AO, thickness and position in Blender, Marmoset or Painter. Generate edge wear from curvature plus noise, dust from AO and world-up. To vary wear per weapon instance, pack a wear mask into a channel and drive it from a Shader Graph parameter (the "in-engine mask" approach above).
- **Scope rendering in HDRP**: two common approaches. (1) *Render-texture PiP*: a second camera at reduced FOV renders into a RenderTexture on the lens (expensive in HDRP, since each camera runs the full pipeline). (2) *Parallax/reticle shader*: a lens shader with a reticle at infinity via parallax, and the main camera FOV zoomed when ADS (cheap, used by many shooters). For a bodycam game, a simple FOV zoom with a reticle shader is probably enough.
- **Viewmodel rendering in HDRP**: HDRP has no URP-style "render objects" overlay. Common options are a **Custom Pass** (DrawRenderers with a depth override / custom FOV) or keeping the weapon in the world at real scale and avoiding clipping with a physics pullback. Bodycam-style games favour real-scale, world-space weapons (true FOV, true body), which simplifies art. Model the gun at 1:1 real dimensions from manufacturer specs.
- **Hands, gloves, sleeves**: a first-person arms mesh (hands to mid-upper-arm) about 8–15k tris with glove and sleeve variants as swappable meshes on the same skeleton; 2K maps. Model sleeve cuff folds (Marvelous) and bake. Glove knuckle and finger seams are seen constantly, so give them density. Match first-person arm outfits to the third-person character outfits for consistency.

### Gaps
- No primary Battlestate Games or New World Interactive source with exact viewmodel tri or texture budgets was found. Tarkov/Insurgency specifics beyond the above are unverified.
- HDRP Custom Pass FOV-override viewmodel technique: not checked against Unity 6.x docs in this research.

---

## 7. Blender → Unity export best practices (FBX scale, axes, smoothing, LODs, lightmap UVs, collision)

### Takeaway
Work in metres in Blender (1 BU = 1 m, which Unity expects: 1 unit = 1 m). Export FBX with Apply Scalings = "FBX Units Scale" (or "FBX All"), Forward −Z / Up Y, and use Unity's **Bake Axis Conversion** on import instead of Blender's experimental "Apply Transform" for skinned meshes. Export normals (Smoothing: Face or Normals Only, after Weighted Normal or Smooth by Angle). Keep Unity Normals = Import and Tangents = MikkTSpace. Name LODs `_LOD0.._LODn` to get an automatic LOD Group. Supply a clean UV2 or let Unity generate lightmap UVs. Read/Write stays off unless a MeshCollider in a build needs it.

### Cited Findings
- Unity expects 1 m in game = 1 unit in the file. **Scale Factor** applies a global scale. **Convert Units** converts file units to Unity scale — [Unity 6.6 manual, FBX Model tab](https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/fbximporter-model)
- **Bake Axis Conversion**: bakes axis conversion into vertex and animation data. If off, the root Transform is compensated at runtime (the familiar −90° X rotation on Blender imports) — [Unity 6.6 manual](https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/fbximporter-model); [ScriptReference bakeAxisConversion, 6.3](https://docs.unity3d.com/ScriptReference/ModelImporter-bakeAxisConversion.html)
- Blender FBX export: scale is normalised with "Apply Scalings" = "FBX Units Scale" (one report). Older advice: untick scale and use "FBX All". "Apply Transform" (experimental) fixes rotation but not scale, and can break skinning and Cloth weights — [Unity Discussions, axis setting](https://discussions.unity.com/t/bake-axis-conversion-import-setting/792937); [Unity Discussions, export without extra rotation/scale](https://discussions.unity.com/t/export-from-blender-without-extra-rotation-scale/850581); [Unity Discussions, Blender FBX settings](https://discussions.unity.com/t/blender-fbx-export-settings/661419)
- Community exporter that writes Unity-correct axes and scale from Blender — [GitHub EdyJ/blender-to-unity-fbx-exporter](https://www.github.com/EdyJ/blender-to-unity-fbx-exporter)
- Unity import geometry settings: **Weld Vertices** on by default. **Index Format** Auto (16-bit splits meshes over 64k verts, 32-bit for GPU-driven). **Keep Quads** keeps quads (n-gons always triangulated). **Optimize Mesh** default Everything. **Read/Write** default off, but required for Mesh Colliders in builds, the Particle Shape module and Terrain detail meshes — [Unity 6.6 manual](https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/fbximporter-model)
- **Normals**: default Import. Calculate uses Normals Mode (default Area and Angle Weighted), Smoothness Source and Smoothing Angle. Smoothing Angle is advised only for organic or high-poly models. **Tangents** default Calculate MikkTSpace when calculating — [Unity 6.6 manual](https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/fbximporter-model)
- **Generate Lightmap UVs** creates a second UV channel. **Swap UVs** exists for files with swapped channels. **Generate Colliders** adds mesh colliders on import, suitable for static environment geometry. There are pre-bake convex and triangle collision options — [Unity 6.6 manual](https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/fbximporter-model)
- Unity 6.x importer has **Generate Mesh LODs** (auto LOD generation, with Discard Odd Levels / Limit LODs / Maximum Levels) — [Unity 6.6 manual](https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/fbximporter-model)
- Meshes named `Name_LOD0`, `Name_LOD1`, `Name_LOD2` in one FBX produce a GameObject with an automatic LOD Group on import — [Unity 6 manual, Importing LOD meshes](https://docs.unity3d.com/6/Documentation/Manual/importing-lod-meshes.html)
- Caveat: nested parts each with `_LOD` children get ONE LOD Group on the parent, so everything switches together. A user fixed this with per-part groups via an AssetPostprocessor (user report) — [Unity Discussions](https://discussions.unity.com/t/lod-groups-for-objects-inside-a-fbx-blender-to-unity/831728)
- Unity support article on why imported FBX looks different from other apps (normals, smoothing, materials) — [Unity Support](https://support.unity.com/hc/en-us/articles/10706367652756-Why-does-the-imported-FBX-model-look-different-from-other-applications)
- Unity doc versions observed: Unity 6.3 LTS manual (6000.3) and the "current" manual is 6.6 (6000.6) as of this research — [Unity docs](https://docs.unity.com/en-us/engine/current/manual/assets-and-media/asset-types/models/importing/fbximporter-model)

### Inferences
- **Recommended Blender FBX preset (static props)** (practitioner synthesis): Units Metric, Unit Scale 1.0; apply rotation and scale in Blender (Ctrl+A) before export; FBX: Selected Objects, Mesh only (plus Empty for hierarchies); Apply Scalings = FBX Units Scale; Forward = −Z, Up = Y; Apply Transform ON only for static meshes if you want no root rotation, or leave it OFF and tick Unity's Bake Axis Conversion; Geometry: Smoothing = Face, Apply Modifiers ON, Tangent Space optional (Unity recomputes MikkTSpace, which matches Blender's bake if the triangulation matches, so **triangulate before baking and export the same triangulation**).
- **Skinned characters**: Armature → Add Leaf Bones OFF, Only Deform Bones ON, Primary/Secondary Bone Axis defaults; Apply Transform OFF; Bake Animation per action (NLA strips or All Actions); Unity: Bake Axis Conversion or accept the root rotation.
- **Lightmap UVs**: for static environment pieces using baked GI (Progressive GPU lightmapper / APV in HDRP), author UV2 in Blender (non-overlapping, about 2–4 px padding at target resolution) or tick Generate Lightmap UVs. Unity 6 HDRP's **Adaptive Probe Volumes** avoid lightmap UVs for many props: bake lightmaps for big static architecture and use probes for clutter.
- **Collision**: Unity has no UCX_ convention (that is Unreal). Options: (a) Generate Colliders on simple static meshes (expensive on dense meshes), (b) export a separate low-poly `_COL` mesh and assign it to a MeshCollider (convex if dynamic) via a custom AssetPostprocessor, (c) primitive Box/Capsule colliders placed in prefabs, which is the cheapest. For a tactical shooter, keep a **separate bullet/penetration collision layer** (material-tagged) from the player movement collision.
- **Pivot and naming conventions** to automate in an AssetPostprocessor: `SM_` static mesh, `SK_` skeletal mesh, `_LODn`, `_COL`. Texture suffixes `_BaseColor`, `_Normal`, `_MaskMap` (HDRP-packed), `_Detail`. Set the normal-map texture type and sRGB off for mask maps on import automatically.
- Mac target: HDRP on macOS runs on Metal on Apple Silicon. Texture memory (unified memory) and draw calls are the main pressure points, which matches Tarkov's "texture memory is the main problem" lesson. Plan BC7/BC5 compression on desktop formats and use texture streaming (Unity's Mipmap Streaming).

### Gaps
- Unity 6.x documentation for Generate Lightmap UVs parameters (Hard Angle, Pack Margin, Angle/Area Error, Margin Method) was not fetched. The Unity 6.6 FBX page links to a separate lightmapping-UV page.
- Not verified here: whether Unity 6.x's "Generate Mesh LODs" import option is production-quality compared with hand-made or Blender Decimate LODs.
- Not verified: HDRP macOS / Apple Silicon feature parity and performance in Unity 6.3+ (e.g., ray tracing unsupported on Metal for HDRP), which affects which HDRP features artists can rely on.
