using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Test yardımcısı: oyun sırasında oluşan hata ve istisnaları ekranın üstünde kırmızı bir kutuda gösterir.
    /// Kutuya tıklayınca metin panoya kopyalanır: Claude'a yapıştırmak için. Aynı hata bir kez gösterilir.
    /// </summary>
    public class ErrorOverlay : MonoBehaviour
    {
        struct Entry { public string text; public int count; }
        static readonly List<Entry> entries = new List<Entry>();
        static bool hooked;
        bool hidden;
        GUIStyle st;

        void OnEnable()
        {
            if (!hooked) { Application.logMessageReceived += OnLog; hooked = true; }
        }

        void OnDestroy()
        {
            if (hooked) { Application.logMessageReceived -= OnLog; hooked = false; }
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            string first = stackTrace;
            if (!string.IsNullOrEmpty(first))
            {
                var lines = first.Split('\n');
                first = lines.Length > 0 ? lines[0] : "";
                if (lines.Length > 1) first += "\n" + lines[1];
            }
            string text = condition + (string.IsNullOrEmpty(first) ? "" : "\n" + first);
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].text == text) { var e = entries[i]; e.count++; entries[i] = e; return; }
            if (entries.Count >= 3) return;
            entries.Add(new Entry { text = text, count = 1 });
        }

        void OnGUI()
        {
            if (entries.Count == 0 || hidden) return;
            if (st == null) st = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = Color.white } };
            float w = Mathf.Min(760f, Screen.width - 20f);
            float y = 6f;
            for (int i = 0; i < entries.Count; i++)
            {
                string t = "HATA" + (entries[i].count > 1 ? " (×" + entries[i].count + ")" : "") + ": " + entries[i].text;
                float h = st.CalcHeight(new GUIContent(t), w - 16f) + 10f;
                Rect r = new Rect(Screen.width * 0.5f - w * 0.5f, y, w, h);
                GUI.color = new Color(0.55f, 0.08f, 0.08f, 0.92f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x + 8f, r.y + 5f, r.width - 16f, r.height - 10f), t, st);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { GUIUtility.systemCopyBuffer = t; }
                y += h + 4f;
            }
            if (GUI.Button(new Rect(Screen.width * 0.5f + w * 0.5f - 150f, y, 150f, 20f), "Kopyalandı? Gizle")) hidden = true;
            GUI.Label(new Rect(Screen.width * 0.5f - w * 0.5f, y, w - 160f, 20f), "Kutuya tıkla: metin kopyalanır, Claude'a yapıştır.", st);
        }
    }
}
