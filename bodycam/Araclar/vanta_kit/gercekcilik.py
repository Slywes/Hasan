# Pier 9 sahne betiklerinde (odalar, lobi, operasyon merkezi) render/dışa aktarmadan hemen önce exec edilir.
# ------------------------------------------------------------------ gerçekçilik: fotoğraf PBR dokular + kir/aşınma (yere yakın kir, leke, pürüz kırılımı)
exec(open(KOK + "Araclar/vanta_kit/doku_pisir.py").read().split("def hepsini_pisir")[0])
def kirlet(m, kir=0.35, dip=0.45):
    """Taban rengine dünya konumlu leke gürültüsü + zemine yakın koyulaşma (süpürgelik kiri), pürüzlülüğe kırılım."""
    if not (m and m.use_nodes) or m.get("kirli"): return
    nt = m.node_tree; n = nt.nodes; L = nt.links; p = next((x for x in n if x.type == "BSDF_PRINCIPLED"), None)
    if not p: return
    geo = n.new("ShaderNodeNewGeometry"); sep = n.new("ShaderNodeSeparateXYZ"); L.new(geo.outputs["Position"], sep.inputs[0])
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 1.6; nz.inputs["Detail"].default_value = 8; nz.inputs["Roughness"].default_value = 0.65; L.new(geo.outputs["Position"], nz.inputs[0])
    cr = n.new("ShaderNodeMapRange"); cr.inputs["From Min"].default_value = 0.45; cr.inputs["From Max"].default_value = 0.75; L.new(nz.outputs[0], cr.inputs[0])
    zr = n.new("ShaderNodeMapRange"); zr.inputs["From Min"].default_value = 0.5; zr.inputs["From Max"].default_value = 0.0; L.new(sep.outputs["Z"], zr.inputs[0])   # yerden yükseldikçe azalır
    zg = n.new("ShaderNodeMath"); zg.operation = "MULTIPLY"; zg.inputs[1].default_value = dip; L.new(zr.outputs[0], zg.inputs[0])
    lk = n.new("ShaderNodeMath"); lk.operation = "MULTIPLY"; lk.inputs[1].default_value = kir; L.new(cr.outputs[0], lk.inputs[0])
    top = n.new("ShaderNodeMath"); top.operation = "ADD"; top.use_clamp = True; L.new(zg.outputs[0], top.inputs[0]); L.new(lk.outputs[0], top.inputs[1])
    mix = n.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; L.new(top.outputs[0], mix.inputs["Factor"])
    mix.inputs[7].default_value = (0.32, 0.29, 0.25, 1)   # kir rengi (B)
    bc = p.inputs["Base Color"]
    if bc.links: L.new(bc.links[0].from_socket, mix.inputs[6])
    else: mix.inputs[6].default_value = bc.default_value
    L.new(mix.outputs[2], bc)
    rg = p.inputs["Roughness"]; ra = n.new("ShaderNodeMath"); ra.operation = "ADD"; ra.use_clamp = True
    if rg.links: L.new(rg.links[0].from_socket, ra.inputs[0])
    else: ra.inputs[0].default_value = rg.default_value
    rb = n.new("ShaderNodeMath"); rb.operation = "MULTIPLY"; rb.inputs[1].default_value = 0.25; L.new(top.outputs[0], rb.inputs[0]); L.new(rb.outputs[0], ra.inputs[1]); L.new(ra.outputs[0], rg)
    m["kirli"] = True; m["pisir"] = True; m["cozunurluk"] = m.get("cozunurluk", 1024)
for m_ in list(bpy.data.materials):
    if m_.users == 0: continue
    gercekci(m_) or ahsap_gercek(m_)
    if any(m_.name.startswith(k) for k in ("Karola", "DuvarKaro", "DolapDuvar", "DolapYesil", "Dinlenme", "Laminat", "Garaj", "Kepenk", "Mutfak", "Tezgah", "Cati", "Pist", "Parapet", "CanakBeyaz", "Radom",
                                             "BetonIc", "Epoksi", "Duvar", "Celik", "Kanepe", "Canta", "Buzdolabi", "Kademe", "Kerpic", "TasDuvar", "EskiAhsap", "PasliDemir")):
        kirlet(m_, 0.3 if m_.name.startswith(("Celik", "Mutfak", "Tezgah")) else 0.4, 0.5 if "Zemin" in m_.name or m_.name.startswith(("Karola", "Garaj", "Laminat", "Pist", "Cati")) else 0.4)
