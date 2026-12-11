using System;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Satu potongan surat untuk Scene 08.
/// Berfungsi dengan mouse dan XR Grab Interactable 3.x tanpa merujuk langsung ke namespace XRI,
/// agar script juga tetap bisa dikompilasi bila proyek sedang memperbaiki paket XR.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratPuzzlePiece : MonoBehaviour
{
    public VRSuratPuzzleController puzzle;
    public int pieceId;
    public Renderer imageRenderer;
    public MeshFilter imageMesh;
    [NonSerialized] public Vector3 homePosition;
    [NonSerialized] public Quaternion homeRotation;
    [NonSerialized] public bool placed;

    private Component xrGrab;
    private PropertyInfo xrSelectedProperty;
    private bool previouslySelected;
    private bool runtimeConfigured;

    void Awake()
    {
        xrGrab = FindXRGrab();
        if (xrGrab != null)
            xrSelectedProperty = xrGrab.GetType().GetProperty("isSelected", BindingFlags.Public | BindingFlags.Instance);
    }

    private Component FindXRGrab()
    {
        foreach (Component c in GetComponents<Component>())
            if (c != null && c.GetType().Name == "XRGrabInteractable") return c;
        return null;
    }

    public bool XRIsHolding
    {
        get
        {
            if (xrGrab == null || xrSelectedProperty == null) return false;
            try { return (bool)xrSelectedProperty.GetValue(xrGrab, null); }
            catch { return false; }
        }
    }

    public void Setup(int id, VRSuratPuzzleController owner, Texture2D texture, int cols, int rows,
                      Vector3 trayPosition, Vector3 tileScale)
    {
        pieceId = id;
        puzzle = owner;
        transform.position = trayPosition;
        transform.rotation = Quaternion.identity;
        transform.localScale = tileScale;
        homePosition = trayPosition;
        homeRotation = transform.rotation;
        placed = false;
        gameObject.SetActive(true);

        if (imageRenderer == null) imageRenderer = GetComponent<Renderer>();
        if (imageMesh == null) imageMesh = GetComponent<MeshFilter>();
        if (imageRenderer != null)
        {
            Material materialInstance = imageRenderer.material;
            if (materialInstance.HasProperty("_BaseMap")) materialInstance.SetTexture("_BaseMap", texture);
            if (materialInstance.HasProperty("_MainTex")) materialInstance.SetTexture("_MainTex", texture);
        }
        if (imageMesh != null)
        {
            Mesh mesh = imageMesh.mesh; // instance, tidak mengubah mesh aset di Project
            int col = id % cols;
            int row = id / cols;
            Vector2[] uv = mesh.uv;
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < uv.Length; i++)
            {
                float u = Mathf.Clamp01(vertices[i].x + .5f);
                float v = Mathf.Clamp01(vertices[i].y + .5f);
                uv[i] = new Vector2((col + u) / cols, 1f - (row + 1f - v) / rows);
            }
            mesh.uv = uv;

        }
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.useGravity = false; rb.isKinematic = true; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        previouslySelected = false;
        runtimeConfigured = true;
    }

    void Update()
    {
        if (!runtimeConfigured || placed || puzzle == null) return;
        bool held = XRIsHolding;
        if (previouslySelected && !held)
            puzzle.OnVRPieceReleased(this);
        previouslySelected = held;
    }

    public void ReturnToTray()
    {
        if (placed) return;
        transform.position = homePosition;
        transform.rotation = homeRotation;
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
    }

    public void LockToSlot(Transform slot)
    {
        placed = true;
        transform.position = slot.position + Vector3.back * .045f;
        transform.rotation = Quaternion.identity;
        // Collider / XR-Grab dibiarkan ada untuk kemudahan edit, tetapi dinonaktifkan setelah cocok.
        if (xrGrab != null) ((Behaviour)xrGrab).enabled = false;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    public void EnableForNewPuzzle()
    {
        if (xrGrab == null) xrGrab = FindXRGrab();
        if (xrGrab != null) ((Behaviour)xrGrab).enabled = true;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = true;
    }
}
