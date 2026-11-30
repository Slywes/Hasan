using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Muhafızın görüş konisini yere çizer:
    /// düz bölge (her durumda görülürsün), çizgili bölge (çömelirsen görünmezsin),
    /// sarı dolum (fark edilme ilerlemesi). Engeller ve alçak siperler koniyi keser.
    /// Meshler sahnenin köküne konur ki muhafızın renk ve görünürlük işlemlerinden etkilenmesin.
    /// </summary>
    public class VisionCone : MonoBehaviour
    {
        public Enemy enemy;
        public static bool ShowAll = true;
        public static Enemy Highlighted;

        const int Rays = 40;
        const float Lift = 0.04f;

        Mesh brightMesh, stripeMesh, fillMesh;
        MeshRenderer brightR, stripeR, fillR;
        static Texture2D stripeTex;
        static Material brightMat, stripeMat, fillMat;
        Material bMat, sMat, fMat; // her koninin kendi malzemesi (renk muhafızın durumunu gösterir)

        readonly Vector3[] brightV = new Vector3[Rays + 2];
        readonly int[] brightT = new int[Rays * 3];
        readonly Vector3[] stripeV = new Vector3[(Rays + 1) * 2];
        readonly Vector2[] stripeUV = new Vector2[(Rays + 1) * 2];
        readonly int[] stripeT = new int[Rays * 6];
        readonly Vector3[] fillV = new Vector3[Rays + 2];
        readonly float[] brightD = new float[Rays + 1];
        readonly float[] farD = new float[Rays + 1];

        void Awake()
        {
            if (enemy == null) enemy = GetComponent<Enemy>();
            EnsureMaterials();
            bMat = new Material(brightMat); sMat = new Material(stripeMat); fMat = new Material(fillMat);
            brightMesh = MakeMeshObject("Koni_Duz", bMat, out brightR);
            stripeMesh = MakeMeshObject("Koni_Cizgili", sMat, out stripeR);
            fillMesh = MakeMeshObject("Koni_Dolum", fMat, out fillR);
            for (int i = 0; i < Rays; i++)
            {
                brightT[i * 3] = 0; brightT[i * 3 + 1] = i + 1; brightT[i * 3 + 2] = i + 2;
                int a = i * 2;
                stripeT[i * 6] = a; stripeT[i * 6 + 1] = a + 2; stripeT[i * 6 + 2] = a + 1;
                stripeT[i * 6 + 3] = a + 1; stripeT[i * 6 + 4] = a + 2; stripeT[i * 6 + 5] = a + 3;
            }
        }

        static void EnsureMaterials()
        {
            if (brightMat != null) return;
            Shader s = Shader.Find("Sprites/Default");
            stripeTex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            stripeTex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    bool on = ((x + y) % 16) < 6;
                    stripeTex.SetPixel(x, y, on ? new Color(1f, 1f, 1f, 0.75f) : new Color(1f, 1f, 1f, 0.12f));
                }
            stripeTex.Apply();
            brightMat = new Material(s);
            stripeMat = new Material(s) { mainTexture = stripeTex };
            fillMat = new Material(s);
        }

        Mesh MakeMeshObject(string n, Material m, out MeshRenderer r)
        {
            var go = new GameObject(n + "_" + (enemy != null ? enemy.id : name));
            var mf = go.AddComponent<MeshFilter>();
            r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var mesh = new Mesh { name = n };
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
            return mesh;
        }

        void OnDestroy()
        {
            if (brightR != null) Destroy(brightR.gameObject);
            if (stripeR != null) Destroy(stripeR.gameObject);
            if (fillR != null) Destroy(fillR.gameObject);
        }

        void OnDisable() { SetVisible(false); }

        void SetVisible(bool v)
        {
            if (brightR != null) brightR.enabled = v;
            if (stripeR != null) stripeR.enabled = v;
            if (fillR != null) fillR.enabled = v;
        }

        void LateUpdate()
        {
            bool show = enemy != null && !enemy.IsDown &&
                        (ShowAll || Highlighted == enemy || enemy.DetectProgress > 0.01f || enemy.InCombat);
            SetVisible(show);
            if (!show) return;

            Vector3 origin = enemy.transform.position;
            float yaw = enemy.transform.eulerAngles.y;
            float range = Vision.RangeOf(enemy);
            fov = Vision.FovOf(enemy);
            // Kör ya da sersem muhafızın konisi küçülür (görmüyor)
            if (enemy.IsVulnerable) range = 1.5f;
            for (int i = 0; i <= Rays; i++)
            {
                float a = (yaw - fov * 0.5f + fov * i / Rays) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float high = Vision.CastFlat(origin, Vision.EyeHeight - 0.1f, dir, range);
                float low = Vision.CastFlat(origin, Vision.LowRayHeight, dir, range);
                farD[i] = high;
                brightD[i] = Mathf.Min(Vision.Near, low, high);
            }

            // Koni rengi = durum: yeşil sakin · pembe sohbette · gri kör/sersem · sarı-turuncu araştırıyor · kırmızı alarm
            Color baseC = enemy.InCombat ? new Color(0.95f, 0.3f, 0.25f)
                        : enemy.IsVulnerable ? new Color(0.6f, 0.6f, 0.62f)
                        : enemy.EngagedBy != null ? new Color(0.9f, 0.5f, 0.85f)
                        : enemy.State == EnemyState.Investigate ? new Color(1f, 0.7f, 0.25f)
                        : enemy.DetectProgress > 0.01f ? new Color(1f, 0.85f, 0.3f)
                        : new Color(0.35f, 0.85f, 0.6f);
            bool strong = Highlighted == enemy || !ShowAll;
            float k = strong ? 1f : 0.75f;

            // düz bölge
            brightV[0] = new Vector3(origin.x, origin.y + Lift, origin.z);
            for (int i = 0; i <= Rays; i++) brightV[i + 1] = Point(origin, yaw, i, brightD[i], Lift);
            brightMesh.Clear();
            brightMesh.vertices = brightV;
            brightMesh.triangles = brightT;
            brightMesh.RecalculateBounds();
            bMat.color = new Color(baseC.r, baseC.g, baseC.b, 0.33f * k);

            // çizgili bölge
            for (int i = 0; i <= Rays; i++)
            {
                Vector3 inner = Point(origin, yaw, i, brightD[i], Lift);
                Vector3 outer = Point(origin, yaw, i, Mathf.Max(farD[i], brightD[i]), Lift);
                stripeV[i * 2] = inner; stripeV[i * 2 + 1] = outer;
                stripeUV[i * 2] = new Vector2((inner.x + inner.z) * 0.35f, (inner.x - inner.z) * 0.35f);
                stripeUV[i * 2 + 1] = new Vector2((outer.x + outer.z) * 0.35f, (outer.x - outer.z) * 0.35f);
            }
            stripeMesh.Clear();
            stripeMesh.vertices = stripeV;
            stripeMesh.uv = stripeUV;
            stripeMesh.triangles = stripeT;
            stripeMesh.RecalculateBounds();
            sMat.color = new Color(baseC.r, baseC.g, baseC.b, 0.6f * k);

            // sarı dolum
            float prog = enemy.InCombat ? 0f : enemy.DetectProgress;
            fillR.enabled = prog > 0.01f;
            if (prog > 0.01f)
            {
                fillV[0] = new Vector3(origin.x, origin.y + Lift * 2f, origin.z);
                for (int i = 0; i <= Rays; i++) fillV[i + 1] = Point(origin, yaw, i, Mathf.Min(prog, farD[i]), Lift * 2f);
                fillMesh.Clear();
                fillMesh.vertices = fillV;
                fillMesh.triangles = brightT;
                fillMesh.RecalculateBounds();
                fMat.color = new Color(1f, 0.84f, 0.15f, 0.55f);
            }
        }

        float fov = Vision.Fov;

        Vector3 Point(Vector3 origin, float yaw, int i, float d, float lift)
        {
            float a = (yaw - fov * 0.5f + fov * i / Rays) * Mathf.Deg2Rad;
            return new Vector3(origin.x + Mathf.Sin(a) * d, origin.y + lift, origin.z + Mathf.Cos(a) * d);
        }
    }
}
