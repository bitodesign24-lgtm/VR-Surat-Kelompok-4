using UnityEngine;

/// <summary>
/// Menyesuaikan TextMesh legacy agar teks dinamis Scene 9 tidak keluar dari panel.
/// Tidak mengganti teks/soal dari VRSuratQuizController.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(TextMesh))]
public sealed class VRSuratQuizTextSizer : MonoBehaviour
{
    [Min(0.01f)] public float maxWidth = 2.8f;
    [Min(0.01f)] public float maxHeight = 0.28f;
    [Min(0.01f)] public float minScale = 0.005f;
    [Min(0.01f)] public float maxScale = 1f;

    private TextMesh textMesh;
    private Renderer textRenderer;
    private string lastText;
    private Vector2 lastMaxSize;
    private bool fitted;

    private void OnEnable()
    {
        textMesh = GetComponent<TextMesh>();
        textRenderer = GetComponent<Renderer>();
        fitted = false;
    }

    private void LateUpdate()
    {
        if (textMesh == null) textMesh = GetComponent<TextMesh>();
        if (textRenderer == null) textRenderer = GetComponent<Renderer>();
        if (textMesh == null || textRenderer == null) return;

        Vector2 wanted = new Vector2(maxWidth, maxHeight);
        if (fitted && lastText == textMesh.text && lastMaxSize == wanted) return;
        FitNow();
    }

    public void FitNow()
    {
        if (textMesh == null) textMesh = GetComponent<TextMesh>();
        if (textRenderer == null) textRenderer = GetComponent<Renderer>();
        if (textMesh == null || textRenderer == null) return;

        // Bounds lokal tidak terpengaruh perputaran papan kuis / XR Origin.
        Bounds bounds = textRenderer.localBounds;
        float w = bounds.size.x;
        float h = bounds.size.y;
        if (w < 0.0001f || h < 0.0001f) return; // Coba lagi setelah mesh font dibuat.

        float scale = Mathf.Min(maxWidth / w, maxHeight / h);
        scale = Mathf.Clamp(scale, minScale, maxScale);
        transform.localScale = new Vector3(scale, scale, 1f);
        lastText = textMesh.text;
        lastMaxSize = new Vector2(maxWidth, maxHeight);
        fitted = true;
    }
}
