using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Yüksek açılı izometrik kamera: kaydırma (WASD / orta tuş sürükle / ekran kenarı), döndürme (Z/X),
    /// yakınlaştırma (tekerlek), odaklanma (F). Plan Modu'nda da çalışır (zaman durduğu için ölçeksiz zaman kullanır).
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
        public float edgePan = 0f; // 0 = kapalı (ekran kenarıyla kaydırma isteyen açabilir: 12 gibi)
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
            if (GameInput.Held(GKey.W)) move += fwd;
            if (GameInput.Held(GKey.S)) move -= fwd;
            if (GameInput.Held(GKey.D)) move += right;
            if (GameInput.Held(GKey.A)) move -= right;
            if (edgePan > 0f)
            {
                Vector2 m = GameInput.MousePosition;
                if (m.x < edgePan) move -= right; else if (m.x > Screen.width - edgePan) move += right;
                if (m.y < edgePan) move -= fwd; else if (m.y > Screen.height - edgePan) move += fwd;
            }
            float zoomK = distance / 26f;
            pivot += move.normalized * panSpeed * zoomK * dt;

            Vector2 md = GameInput.MouseDelta;
            if (GameInput.MiddleHeld) pivot += (-right * md.x - fwd * md.y) * 0.035f * zoomK;

            if (GameInput.Down(GKey.F) && focusTarget != null) pivot = focusTarget.position;

            Apply();
        }

        public void RotateRight() { targetYaw += 45f; }
        public void RotateLeft() { targetYaw -= 45f; }
        public void FocusOn(Vector3 p) { pivot = p; }

        void Apply()
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = pivot - rot * Vector3.forward * distance;
            transform.rotation = rot;
        }
    }
}
