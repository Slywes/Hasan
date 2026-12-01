"""Cilt mikro kabartması (videodaki cilt alfa damgalarının yordamsal karşılığı).
Gerçek cilt yüzeyi: 0,5–1 mm'lik çokgen hücrelerden oluşan ince oluk ağı (dermatoglif / çapraz tarama) ve hücre
köşelerine oturan gözenekler. Dudakta: dikey uzamış hücreler (dudak çizgileri). Hepsi nesne uzayında → çözünürlükten bağımsız.
height(nt, L) → yükseklik çıkışı (yaklaşık -1..0,3). Gözenek yoğunluğu 'gozenek', dudak maskesi 'dudak' köşe niteliğinden."""


def N(nt, t, **kw):
    n = nt.nodes.new(t)
    for k, v in kw.items():
        if k in n.inputs: n.inputs[k].default_value = v
        else: setattr(n, k, v)
    return n


def height(nt, L):
    tc = N(nt, "ShaderNodeTexCoord")
    att_g = N(nt, "ShaderNodeAttribute", attribute_name="gozenek")
    att_d = N(nt, "ShaderNodeAttribute", attribute_name="dudak")

    def mapped(sx, sy, sz, rot=(0, 0, 0)):
        m = N(nt, "ShaderNodeMapping"); m.inputs["Scale"].default_value = (sx, sy, sz); m.inputs["Rotation"].default_value = rot
        L(tc.outputs["Object"], m.inputs["Vector"]); return m.outputs[0]

    def groove(vec, scale, width):
        v = N(nt, "ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE"); v.inputs["Scale"].default_value = scale; v.inputs["Randomness"].default_value = 1.0
        L(vec, v.inputs["Vector"])
        r = N(nt, "ShaderNodeMapRange", interpolation_type="SMOOTHSTEP"); r.inputs["From Min"].default_value = 0.0; r.inputs["From Max"].default_value = width
        r.inputs["To Min"].default_value = 1.0; r.inputs["To Max"].default_value = 0.0
        L(v.outputs["Distance"], r.inputs["Value"]); return r.outputs["Result"]

    def mix(a, b, wa, wb):
        m1 = N(nt, "ShaderNodeMath", operation="MULTIPLY"); m1.inputs[1].default_value = wa; L(a, m1.inputs[0])
        m2 = N(nt, "ShaderNodeMath", operation="MULTIPLY_ADD"); m2.inputs[1].default_value = wb; L(b, m2.inputs[0]); L(m1.outputs[0], m2.inputs[2])
        return m2.outputs[0]

    # çapraz tarama: iki ölçek, ikincisi hafif yönlü uzamış
    g1 = groove(mapped(1, 1, 1), 1050.0, 0.045)
    g2 = groove(mapped(1.0, 1.0, 2.2, (0.3, 0.0, 0.6)), 2100.0, 0.06)
    hatch0 = mix(g1, g2, 1.0, 0.45)
    brk = N(nt, "ShaderNodeTexNoise"); brk.inputs["Scale"].default_value = 700.0; brk.inputs["Detail"].default_value = 2.0
    L(tc.outputs["Object"], brk.inputs["Vector"])
    brm = N(nt, "ShaderNodeMapRange"); brm.inputs["From Min"].default_value = 0.45; brm.inputs["From Max"].default_value = 0.65; L(brk.outputs["Fac"], brm.inputs["Value"])
    hb = N(nt, "ShaderNodeMath", operation="MULTIPLY"); L(hatch0, hb.inputs[0]); L(brm.outputs["Result"], hb.inputs[1])
    hatch = hb.outputs[0]
    # gözenekler: F1 küçük çukurlar
    vp = N(nt, "ShaderNodeTexVoronoi", feature="F1"); vp.inputs["Scale"].default_value = 1400.0; vp.inputs["Randomness"].default_value = 0.85
    L(tc.outputs["Object"], vp.inputs["Vector"])
    pr = N(nt, "ShaderNodeMapRange", interpolation_type="SMOOTHSTEP"); pr.inputs["From Min"].default_value = 0.0; pr.inputs["From Max"].default_value = 0.24
    pr.inputs["To Min"].default_value = 1.0; pr.inputs["To Max"].default_value = 0.0; L(vp.outputs["Distance"], pr.inputs["Value"])
    pores = N(nt, "ShaderNodeMath", operation="MULTIPLY"); L(pr.outputs["Result"], pores.inputs[0]); L(att_g.outputs["Fac"], pores.inputs[1])
    # yoğunluğa göre tarama ağırlığı (0,55 + 0,45·yoğunluk)
    hw = N(nt, "ShaderNodeMath", operation="MULTIPLY_ADD"); hw.inputs[1].default_value = 0.45; hw.inputs[2].default_value = 0.55; L(att_g.outputs["Fac"], hw.inputs[0])
    hatch_w = N(nt, "ShaderNodeMath", operation="MULTIPLY"); L(hatch, hatch_w.inputs[0]); L(hw.outputs[0], hatch_w.inputs[1])
    skin = mix(hatch_w.outputs[0], pores.outputs[0], 0.14, 1.0)
    # dudak çizgileri: X'te sık, Z'de seyrek hücre → dikey oluklar
    lip = groove(mapped(1.0, 0.35, 0.12), 900.0, 0.07)
    sel = N(nt, "ShaderNodeMix", data_type="FLOAT")
    fac = next(s for s in sel.inputs if s.name == "Factor" and s.enabled)
    a_ = next(s for s in sel.inputs if s.name == "A" and s.enabled); b_ = next(s for s in sel.inputs if s.name == "B" and s.enabled)
    L(att_d.outputs["Fac"], fac); L(skin, a_); L(lip, b_)
    # ince gürültü
    nz = N(nt, "ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 5000.0; nz.inputs["Detail"].default_value = 3.0
    L(tc.outputs["Object"], nz.inputs["Vector"])
    neg = N(nt, "ShaderNodeMath", operation="MULTIPLY"); neg.inputs[1].default_value = -1.0
    L(next(o for o in sel.outputs if o.name == "Result" and o.enabled), neg.inputs[0])
    out = N(nt, "ShaderNodeMath", operation="MULTIPLY_ADD"); out.inputs[1].default_value = 0.30
    L(nz.outputs["Fac"], out.inputs[0]); L(neg.outputs[0], out.inputs[2])
    return out.outputs[0]


def bump(nt, L, strength=1.0, distance=0.00018):
    h = height(nt, L)
    b = N(nt, "ShaderNodeBump"); b.inputs["Strength"].default_value = strength; b.inputs["Distance"].default_value = distance
    L(h, b.inputs["Height"]); return b
