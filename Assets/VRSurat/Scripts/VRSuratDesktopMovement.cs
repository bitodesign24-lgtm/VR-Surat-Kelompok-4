using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Kontrol desktop untuk menguji Scene 1 tanpa headset VR.
/// WASD bergerak, tahan KLIK KANAN + gerakkan mouse untuk melihat,
/// Shift mempercepat, panah kiri/kanan berputar, panah atas/bawah melihat.
/// Klik KIRI tanpa menahan tombol kanan untuk menekan tombol menu.
/// Script ini berada pada PLAYER (rig), bukan pada tombol UI.
/// Ini BUKAN controller Meta Quest; VR memakai XR Origin terpisah.
/// </summary>
[DisallowMultipleComponent]
public class VRSuratDesktopMovement : MonoBehaviour
{
    [Header("Kamera Anak dari Player")]
    public Camera playerCamera;

    [Header("Kecepatan Uji Desktop")]
    [Min(0.1f)] public float walkSpeed = 2.2f;
    [Min(0.1f)] public float runMultiplier = 1.8f;
    [Min(0.01f)] public float mouseSensitivity = 0.13f;
    [Min(1f)] public float keyboardTurnSpeed = 90f;

    [Header("Jaga Player Tetap di Dalam Kantor")]
    public bool limitToRoom = true;
    public Vector2 xLimits = new Vector2(-3.3f, 3.3f);
    public Vector2 zLimits = new Vector2(-3.85f, 3.2f);

    private float pitch;
    private bool rightMouseWasHeld;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera != null)
            pitch = NormalizeAngle(playerCamera.transform.localEulerAngles.x);
    }

    private void OnDisable() { ReleaseCursor(); }
    private void OnDestroy() { ReleaseCursor(); }

    private void Update()
    {
        if (playerCamera == null) return;

        bool w = false, s = false, a = false, d = false;
        bool shift = false, rightMouse = false;
        bool arrowLeft = false, arrowRight = false, arrowUp = false, arrowDown = false;
        float deltaX = 0f, deltaY = 0f;

#if ENABLE_LEGACY_INPUT_MANAGER
        w |= Input.GetKey(KeyCode.W);
        a |= Input.GetKey(KeyCode.A);
        s |= Input.GetKey(KeyCode.S);
        d |= Input.GetKey(KeyCode.D);
        shift |= Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        arrowLeft |= Input.GetKey(KeyCode.LeftArrow);
        arrowRight |= Input.GetKey(KeyCode.RightArrow);
        arrowUp |= Input.GetKey(KeyCode.UpArrow);
        arrowDown |= Input.GetKey(KeyCode.DownArrow);
        rightMouse |= Input.GetMouseButton(1);
        deltaX = Input.GetAxisRaw("Mouse X");
        deltaY = Input.GetAxisRaw("Mouse Y");
#endif

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            var kb = Keyboard.current;
            w |= kb.wKey.isPressed;
            a |= kb.aKey.isPressed;
            s |= kb.sKey.isPressed;
            d |= kb.dKey.isPressed;
            shift |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            arrowLeft |= kb.leftArrowKey.isPressed;
            arrowRight |= kb.rightArrowKey.isPressed;
            arrowUp |= kb.upArrowKey.isPressed;
            arrowDown |= kb.downArrowKey.isPressed;
        }
        if (Mouse.current != null)
        {
            rightMouse |= Mouse.current.rightButton.isPressed;
            Vector2 delta = Mouse.current.delta.ReadValue();
            // New Input System delta uses pixels/frame (legacy mouse axis has other units).
            deltaX = delta.x * mouseSensitivity;
            deltaY = delta.y * mouseSensitivity;
        }
#endif

        if (rightMouse && !rightMouseWasHeld)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else if (!rightMouse && rightMouseWasHeld)
        {
            ReleaseCursor();
        }
        rightMouseWasHeld = rightMouse;

        float turn = (arrowRight ? 1f : 0f) - (arrowLeft ? 1f : 0f);
        float upDown = (arrowUp ? 1f : 0f) - (arrowDown ? 1f : 0f);
        float yaw = turn * keyboardTurnSpeed * Time.deltaTime;
        float pitchDelta = upDown * keyboardTurnSpeed * Time.deltaTime;
        if (rightMouse)
        {
#if ENABLE_LEGACY_INPUT_MANAGER && !ENABLE_INPUT_SYSTEM
            yaw += deltaX * 2.0f;
            pitchDelta += deltaY * 2.0f;
#else
            yaw += deltaX;
            pitchDelta += deltaY;
#endif
        }
        transform.Rotate(0f, yaw, 0f, Space.World);
        pitch = Mathf.Clamp(pitch - pitchDelta, -78f, 78f);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        Vector3 dir = new Vector3((d ? 1 : 0) - (a ? 1 : 0), 0f, (w ? 1 : 0) - (s ? 1 : 0));
        dir = Vector3.ClampMagnitude(dir, 1f);
        float speed = walkSpeed * (shift ? runMultiplier : 1f);
        transform.position += transform.TransformDirection(dir) * speed * Time.deltaTime;
        if (limitToRoom)
        {
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, xLimits.x, xLimits.y);
            p.z = Mathf.Clamp(p.z, zLimits.x, zLimits.y);
            transform.position = p;
        }
    }

    private static float NormalizeAngle(float a)
    {
        if (a > 180f) a -= 360f;
        return a;
    }

    private static void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
