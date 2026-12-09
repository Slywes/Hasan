using System.Collections.Generic;
using UnityEngine;

// Parçalanma: pompalı (yakın) / keskin / patlama, kol-bacak-kafaya tek isabette yeterli hasar verirse uzuv kopar (Balistik.Parcalar).
//  • Kopan parça: iskelet örgüsünün o kemiğe (ve alt kemiklerine) bağlı üçgenleri o anki pozla "pişirilip" ayrı nesne olur; fizikle savrulur, ~40 sn sonra silinir
//  • Gövdede: kemik sıfıra yakın ölçeklenir (deri o eklemde toplanır), kopma yerinde koyu kırmızı yara kesiti; kan fışkırması (birkaç sıçrama)
//  • Aynı uzuv bir kez kopar; kafa koparsa anında ölüm
public partial class Asker
{
    readonly HashSet<Transform> kopanlar = new HashSet<Transform>();
    static Material yaraMalzeme;

    /// <summary>Kopma sonrası 2 sn atardamar fışkırması (kalp atışıyla kesik kesik) + yerde büyüyen kan gölü.</summary>
    System.Collections.IEnumerator KanFiskir(Vector3 p, Transform ust)
    {
        for (int i = 0; i < 6; i++)
        {
            var nokta = ust ? ust.TransformPoint(ust.InverseTransformPoint(p)) : p;
            if (BodycamEfekt.Ornek) { BodycamEfekt.Ornek.Kan(nokta, (Vector3.up * 0.4f + Random.insideUnitSphere).normalized); BodycamEfekt.Ornek.Kan(nokta, Random.onUnitSphere); }
            yield return new WaitForSeconds(0.33f);
        }
        if (BodycamEfekt.Ornek && Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore)) BodycamEfekt.Ornek.KanGolu(h.point, 1.3f);
    }

    /// <summary>Uzvu kopar (kemik: vurulan kemik; üst kol/üst bacak vurulduysa tüm uzuv, alt kol/alt bacak vurulduysa dirsek/dizden aşağısı).</summary>
    public void Parcala(Transform kemik, Vector3 nokta, Vector3 yon)
    {
        if (!kemik || !an || kopanlar.Contains(kemik)) return;
        var kafaK = an.GetBoneTransform(HumanBodyBones.Head); var boyun = an.GetBoneTransform(HumanBodyBones.Neck);
        if (kemik == boyun) kemik = kafaK;
        if (kemik == kalca || kemik == omurga || kemik == gogus || kemik == transform) return;   // gövde kopmaz
        kopanlar.Add(kemik);
        Debug.Log($"PARCA kopuyor {name}: {kemik.name}");

        // alt kemik kümesi
        var kume = new HashSet<Transform>(kemik.GetComponentsInChildren<Transform>(true));
        foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.sharedMesh) continue;
            var kemikler = smr.bones; var secili = new bool[kemikler.Length]; bool var_ = false;
            for (int i = 0; i < kemikler.Length; i++) if (kemikler[i] && kume.Contains(kemikler[i])) { secili[i] = true; var_ = true; }
            if (!var_) continue;
            var pis = new Mesh(); smr.BakeMesh(pis, true);
            var agirlik = smr.sharedMesh.boneWeights;
            if (agirlik == null || agirlik.Length != pis.vertexCount) { Destroy(pis); continue; }
            var yeni = new Mesh { name = "KopanUzuv" }; yeni.vertices = pis.vertices; yeni.normals = pis.normals; yeni.uv = pis.uv;
            yeni.subMeshCount = pis.subMeshCount; int toplam = 0;
            for (int s = 0; s < pis.subMeshCount; s++)
            {
                var tri = pis.GetTriangles(s); var kal = new List<int>(tri.Length / 4);
                for (int t = 0; t < tri.Length; t += 3)
                {
                    int ok = 0; for (int k = 0; k < 3; k++) { var w = agirlik[tri[t + k]]; if (w.weight0 > 0.5f && secili[w.boneIndex0]) ok++; }
                    if (ok >= 2) { kal.Add(tri[t]); kal.Add(tri[t + 1]); kal.Add(tri[t + 2]); }
                }
                yeni.SetTriangles(kal, s); toplam += kal.Count;
            }
            Destroy(pis);
            if (toplam < 120) { Destroy(yeni); continue; }   // ayrık birkaç üçgen (kıyafet kenarı): parça sayma
            yeni.RecalculateBounds();
            var g = new GameObject("Kopan_" + kemik.name); g.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            g.transform.localScale = Vector3.one;   // BakeMesh(useScale=true): ölçek örgüye işlendi
            g.AddComponent<MeshFilter>().sharedMesh = yeni; g.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
            var bc = g.AddComponent<BoxCollider>(); bc.center = yeni.bounds.center; bc.size = Vector3.Max(yeni.bounds.size, Vector3.one * 0.08f);
            var rb = g.AddComponent<Rigidbody>(); rb.mass = kemik == kafaK ? 4.5f : 3f;
            rb.linearVelocity = (yon.normalized * Random.Range(4f, 7f) + Vector3.up * Random.Range(1.5f, 3f)); rb.angularVelocity = Random.insideUnitSphere * 9f;
            var oy = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.GetComponent<CharacterController>() : null; if (oy) Physics.IgnoreCollision(bc, oy, true);
            Destroy(g, 40f);
            Debug.Log($"PARCA parça {g.name} üçgen={toplam / 3} boyut={yeni.bounds.size}");
        }
        // gövdede: kemik çöker (deri eklemde toplanır), kemiğe bağlı fizik parçaları da etkisiz
        foreach (var rb in kemik.GetComponentsInChildren<Rigidbody>()) { rb.isKinematic = true; var c = rb.GetComponent<Collider>(); if (c) c.enabled = false; }
        kemik.localScale = Vector3.one * 0.001f;
        // yara kesiti: koyu kırmızı yassı küre, üst kemikte
        var ust = kemik.parent ? kemik.parent : transform;
        if (!yaraMalzeme)
        {
            yaraMalzeme = new Material(Shader.Find("HDRP/Lit")); yaraMalzeme.SetColor("_BaseColor", new Color(0.22f, 0.02f, 0.02f)); yaraMalzeme.SetFloat("_Smoothness", 0.75f);
            UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(yaraMalzeme);
        }
        var yara = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(yara.GetComponent<Collider>()); yara.name = "YaraKesiti";
        yara.transform.SetParent(ust, false); yara.transform.position = kemik.position;
        float r = kemik == kafaK ? 0.16f : 0.12f; yara.transform.localScale = new Vector3(r, r * 0.55f, r) / Mathf.Max(0.001f, ust.lossyScale.x);
        yara.GetComponent<Renderer>().sharedMaterial = yaraMalzeme;
        // kan: fışkırma (birkaç sıçrama, kesit yönünde)
        if (BodycamEfekt.Ornek) for (int i = 0; i < 7; i++) BodycamEfekt.Ornek.Kan(kemik.position, (yon + Random.insideUnitSphere * 0.7f).normalized);
        StartCoroutine(KanFiskir(kemik.position, ust));
        if (kemik == kafaK) can = Mathf.Min(can, 0f);
        var sagKol = an.GetBoneTransform(HumanBodyBones.RightUpperArm); if (sagKol && (kemik == sagKol || kemik.IsChildOf(sagKol)) && silah) SilahDusur(yon);   // tetik kolu koptu
    }
}
