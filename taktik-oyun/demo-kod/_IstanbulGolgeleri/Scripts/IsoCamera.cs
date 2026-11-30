using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Yüksek açılı izometrik kamera: kaydırma (ok tuşları / orta tuş sürükle / ekran kenarı), döndürme (Z/X),
    /// yakınlaştırma (tekerlek), odaklanma (G ya da portreye çift tıklama). Plan Modu'nda da çalışır (zaman durduğu için ölçeksiz zaman kullanır).
    /// </summary>
    public class IsoCamera : MonoBehaviour
    {
        public Camera cam;
        public Transform focusTarget;
        public float pitch = 55f;
        public float yaw = 45f;
        public float distance = 26f;
        public float minDistance = 12f;
        public float maxDistance = 45f;
        public float panSpeed = 18f;
        public float edgePan = 10f; // ekran kenarına bu kadar piksel yaklaşınca kaydırır (0 = kapalı)
        public float fieldOfView = 30f;

        Vector3 pivot;
        float targetYaw;
        float targetDistance;

        void Start()
        {
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (cam == null) cam = Camera.main;
            pivot = focusTarget != null ? focusTarget.position : transform.position;
            targetYaw = yaw;
            targetDistance = distance;
            if (cam != null) cam.fieldOfView = fieldOfView;
            Apply();
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            // döndürme
            if (GameInput.Down(GKey.Z)) targetYaw -= 45f;
            if (GameInput.Down(GKey.X)) targetYaw += 45f;
            yaw = Mathf.LerpAngle(yaw, targetYaw, 1f - Mathf.Exp(-10f * dt));

            // yakınlaştırma
            float sc = GameInput.Scroll;
            if (sc != 0f) targetDistance = Mathf.Clamp(targetDistance - sc * 3f, minDistance, maxDistance);
            distance = Mathf.Lerp(distance, targetDistance, 1f - Mathf.Exp(-10f * dt));

            // kaydırma
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 fwd = yawRot * Vector3.forward, right = yawRot * Vector3.right;
            Vector3 move = Vector3.zero;
            if (GameInput.Held(GKey.Up)) move += fwd;
            if (GameInput.Held(GKey.Down)) move -= fwd;
            if (GameInput.Held(GKey.Right)) move += right;
            if (GameInput.Held(GKey.Left)) move -= right;
            if (edgePan > 0f && GameSettings.EdgePan && Application.isFocused)
            {
                Vector2 m = GameInput.MousePosition;
                if (m.x < 0f || m.y < 0f || m.x > Screen.width || m.y > Screen.height) m = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                if (m.x < edgePan) move -= right; else if (m.x > Screen.width - edgePan) move += right;
                if (m.y < edgePan) move -= fwd; else if (m.y > Screen.height - edgePan) move += fwd;
            }
            float zoomK = distance / 26f;
            pivot += move.normalized * panSpeed * GameSettings.CameraSpeed * zoomK * dt;

            Vector2 md = GameInput.MouseDelta;
            if (GameInput.MiddleHeld) pivot += (-right * md.x - fwd * md.y) * 0.035f * zoomK;

            if (GameInput.Down(GKey.G) && focusTarget != null) pivot = focusTarget.position;

            Apply();
        }

        public void RotateRight() { targetYaw += 45f; }
        public void RotateLeft() { targetYaw -= 45f; }
        public void FocusOn(Vector3 p) { pivot = p; }
        /// <summary>Oyun kamerasının şu anki odağına göre olması gereken konum ve yön (sahne dönüşü için).</summary>
        public void GetPose(out Vector3 pos, out Quaternion rot) { rot = Quaternion.Euler(pitch, yaw, 0f); pos = pivot - rot * Vector3.forward * distance; }

        float trauma;
        /// <summary>Sarsıntı: kare kökü ile sönen "travma" (game-feel kuralı).</summary>
        public void AddTrauma(float a) { trauma = Mathf.Clamp01(trauma + a); }

        void Apply()
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 shake = Vector3.zero;
            if (trauma > 0f)
            {
                float s = trauma * trauma * 0.6f, t = Time.unscaledTime * 30f;
                shake = new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, t) - 0.5f, Mathf.PerlinNoise(t, t) - 0.5f) * s;
                trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.6f);
            }
            transform.position = pivot - rot * Vector3.forward * distance + shake;
            transform.rotation = rot;
        }
    }
}
