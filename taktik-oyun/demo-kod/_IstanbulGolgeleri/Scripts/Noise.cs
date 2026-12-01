using UnityEngine;

namespace IstanbulGolgeleri
{
    public enum NoiseKind { Footstep, Shout, Scuffle, Kill, Crash, Gunshot, Rifle, Clock, Glance }

    /// <summary>Tek ses olayı: her şey bunu kullanır. Duyan muhafızlar tepki verir, ses görünür halka olarak çizilir.</summary>
    public static class Noise
    {
        /// <summary>Her ses olayı aynı zamanda duyulur (v1.3). Ses halkası ne kadar büyükse o kadar yüksek.</summary>
        static void PlaySound(Vector3 pos, float radius, NoiseKind kind)
        {
            var am = AudioManager.Instance;
            if (am == null) return;
            float vol = Mathf.Clamp(0.35f + radius / 14f, 0.3f, 1.2f);
            switch (kind)
            {
                case NoiseKind.Shout: am.Play("nara", pos, vol, 0.05f); break;
                case NoiseKind.Gunshot: am.Play(radius > 15f ? "shotgun" : "gunshot", pos, 1.1f, 0.06f, 80f); GameManager.Instance?.Shake(radius > 15f ? 0.5f : 0.25f); break;
                case NoiseKind.Rifle: am.Play("rifle", pos, 1f, 0.05f, 70f); GameManager.Instance?.Shake(0.2f); break;
                case NoiseKind.Kill: am.Play("stab", pos, vol); break;
                case NoiseKind.Scuffle: am.Play("choke", pos, vol * 0.8f); break;
                case NoiseKind.Crash: am.Play("crash", pos, vol, 0.1f, 60f); GameManager.Instance?.Shake(0.3f); break;
                case NoiseKind.Clock: am.Play("clock", pos, 1f, 0f, 50f); break;
                case NoiseKind.Glance: am.Play("pebble", pos, 0.8f, 0.15f); break;
            }
        }

        public static void Emit(Vector3 pos, float radius, NoiseKind kind, bool visible = true)
        {
            if (visible) NoiseRing.Spawn(pos, radius, kind);
            PlaySound(pos, radius, kind);
            Sivil.SesDuydu(pos, radius, kind);       // v2.0: siviller de duyar (kaçar, bazısı haber verir)
            GuvercinSurusu.Ses(pos, radius, kind);   // v2.0: güvercinler ürker
            var gm = GameManager.Instance;
            if (gm == null) return;
            for (int i = 0; i < gm.Enemies.Count; i++)
            {
                Enemy e = gm.Enemies[i];
                if (e == null || e.IsDown) continue;
                Vector3 d = e.transform.position - pos; d.y = 0f;
                if (d.magnitude <= radius * Traits.HearingMul(e.trait)) e.OnNoise(pos, kind);
            }
        }
    }

    /// <summary>Genişleyip sönen ses halkası.</summary>
    public class NoiseRing : MonoBehaviour
    {
        const int Segments = 48;
        LineRenderer lr;
        float radius, t;
        const float Duration = 0.9f;

        public static void Spawn(Vector3 pos, float radius, NoiseKind kind)
        {
            Color c = kind == NoiseKind.Gunshot || kind == NoiseKind.Kill || kind == NoiseKind.Rifle ? new Color(1f, 0.55f, 0.45f) : new Color(0.45f, 0.7f, 1f);
            Spawn(pos, radius, kind, c);
        }

        public static void Spawn(Vector3 pos, float radius, NoiseKind kind, Color c)
        {
            var go = new GameObject("SesHalkasi");
            go.transform.position = new Vector3(pos.x, pos.y + 0.08f, pos.z);
            var ring = go.AddComponent<NoiseRing>();
            ring.radius = radius;
            ring.lr = go.AddComponent<LineRenderer>();
            ring.lr.useWorldSpace = false;
            ring.lr.loop = true;
            ring.lr.positionCount = Segments;
            ring.lr.widthMultiplier = 0.08f;
            ring.lr.material = GameManager.LineMaterial;
            ring.lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.lr.startColor = c; ring.lr.endColor = c;
            ring.UpdateRing(0f);
        }

        void UpdateRing(float k)
        {
            float r = radius * Mathf.Lerp(0.25f, 1f, k);
            for (int i = 0; i < Segments; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            Color c = lr.startColor; c.a = 1f - k;
            lr.startColor = c; lr.endColor = c;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / Duration);
            UpdateRing(k);
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
