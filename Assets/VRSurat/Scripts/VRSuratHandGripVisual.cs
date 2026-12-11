using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Animasi sederhana jari model tangan saat tombol grip controller ditekan.
/// Objek tangan ini adalah visual saja. Grab surat tetap membutuhkan XR Grab Interactable.
/// </summary>
public class VRSuratHandGripVisual : MonoBehaviour
{
    [SerializeField] private bool isLeftHand = true;
    [SerializeField] private Transform[] fingerRoots;
    [SerializeField] private Transform[] fingerTips;
    [Range(0.1f, 20f)] [SerializeField] private float animationSpeed = 12f;

    private Quaternion[] restRoots;
    private Quaternion[] restTips;
    private float currentGrip;

#if ENABLE_INPUT_SYSTEM
    private InputAction gripAction;
#endif

    public void Configure(bool leftHand, Transform[] roots, Transform[] tips)
    {
        isLeftHand = leftHand;
        fingerRoots = roots;
        fingerTips = tips;
        StoreRestPose();
    }

    private void Awake() { StoreRestPose(); }

    private void StoreRestPose()
    {
        if (fingerRoots == null || fingerTips == null) return;
        restRoots = new Quaternion[fingerRoots.Length];
        restTips = new Quaternion[fingerTips.Length];
        for (int i = 0; i < fingerRoots.Length; i++)
            restRoots[i] = fingerRoots[i] != null ? fingerRoots[i].localRotation : Quaternion.identity;
        for (int i = 0; i < fingerTips.Length; i++)
            restTips[i] = fingerTips[i] != null ? fingerTips[i].localRotation : Quaternion.identity;
    }

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
#if ENABLE_INPUT_SYSTEM
        string hand = isLeftHand ? "LeftHand" : "RightHand";
        gripAction = new InputAction("VR Surat Grip Visual", InputActionType.Value,
            "<XRController>{" + hand + "}/grip");
        gripAction.Enable();
#endif
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        if (restRoots == null || restTips == null) StoreRestPose();
        float target = 0f;
#if ENABLE_INPUT_SYSTEM
        if (gripAction != null)
            target = Mathf.Clamp01(gripAction.ReadValue<float>());
#endif
        currentGrip = Mathf.MoveTowards(currentGrip, target, Time.deltaTime * animationSpeed);

        if (fingerRoots != null && restRoots != null)
        {
            for (int i = 0; i < fingerRoots.Length && i < restRoots.Length; i++)
            {
                if (fingerRoots[i] == null) continue;
                float bend = i == 4 ? 40f : 66f; // ibu jari sedikit berbeda
                fingerRoots[i].localRotation = restRoots[i] * Quaternion.Euler(bend * currentGrip, 0, 0);
            }
        }
        if (fingerTips != null && restTips != null)
        {
            for (int i = 0; i < fingerTips.Length && i < restTips.Length; i++)
            {
                if (fingerTips[i] == null) continue;
                float bend = i == 4 ? 27f : 73f;
                fingerTips[i].localRotation = restTips[i] * Quaternion.Euler(bend * currentGrip, 0, 0);
            }
        }
    }

    private void OnDisable()
    {
#if ENABLE_INPUT_SYSTEM
        if (gripAction != null)
        {
            gripAction.Disable();
            gripAction.Dispose();
            gripAction = null;
        }
#endif
    }
}
