using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class NetworkLabPlayerController : MonoBehaviour
{
    [SerializeField] float moveSpeed = 4.5f;
    [SerializeField] float lookSensitivity = 0.12f;
    [SerializeField] float gravity = -18f;
    [SerializeField] Transform cameraPivot;
    [SerializeField] float standingHeight = 1.8f;
    [SerializeField] float crouchingHeight = 1.0f;
    [SerializeField] float crouchedCameraDrop = .45f;
    CharacterController controller;
    Vector3 standingCameraPosition;
    float pitch;
    float verticalVelocity;
    bool lookEnabled = true;
    bool networkInputAllowed = true;
    Transform blobBody;

    public bool LookEnabled { get => lookEnabled; set { lookEnabled = value; SetCursor(); } }
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!cameraPivot && Camera.main) cameraPivot = Camera.main.transform;
        if (controller) standingHeight = controller.height;
        if (cameraPivot) standingCameraPosition = cameraPivot.localPosition;
        CreateBlobBody();
        if (!GetComponent<NetworkLabNetworkAvatar>()) SetCursor();
    }

    public void SetNetworkInputAllowed(bool allowed)
    {
        networkInputAllowed = allowed;
        if (allowed) SetCursor();
    }

    void CreateBlobBody()
    {
        if (GetComponent<NetworkLabNetworkAvatar>()) return;
        if (transform.Find("Cuerpo Blob")) return;
        blobBody = new GameObject("Cuerpo Blob").transform;
        blobBody.SetParent(transform, false);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        Material skin = new Material(shader);
        skin.color = new Color(.12f, .62f, .78f);
        Material eyes = new Material(shader);
        eyes.color = new Color(.025f, .045f, .07f);

        CreateBlobPart("Cuerpo", PrimitiveType.Sphere, new Vector3(0f, .66f, 0f),
            new Vector3(.48f, .70f, .36f), skin);
        CreateBlobPart("Cabeza", PrimitiveType.Sphere, new Vector3(0f, 1.25f, .015f),
            new Vector3(.38f, .38f, .36f), skin);
        CreateBlobPart("Ojo izquierdo", PrimitiveType.Sphere, new Vector3(-.13f, 1.29f, .32f),
            new Vector3(.055f, .075f, .035f), eyes);
        CreateBlobPart("Ojo derecho", PrimitiveType.Sphere, new Vector3(.13f, 1.29f, .32f),
            new Vector3(.055f, .075f, .035f), eyes);
        CreateBlobPart("Brazo izquierdo", PrimitiveType.Sphere, new Vector3(-.43f, .70f, 0f),
            new Vector3(.22f, .42f, .22f), skin);
        CreateBlobPart("Brazo derecho", PrimitiveType.Sphere, new Vector3(.43f, .70f, 0f),
            new Vector3(.22f, .42f, .22f), skin);
    }

    void CreateBlobPart(string partName, PrimitiveType shape, Vector3 localPosition,
        Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        part.transform.SetParent(blobBody, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Destroy(part.GetComponent<Collider>());
    }

    public void FocusOn(Vector3 worldPoint)
    {
        if (!cameraPivot) return;
        Vector3 direction = worldPoint - cameraPivot.position;
        if (direction.sqrMagnitude < .001f) return;
        direction.Normalize();
        Vector3 flat = new Vector3(direction.x, 0f, direction.z);
        if (flat.sqrMagnitude > .001f)
            transform.rotation = Quaternion.LookRotation(flat, Vector3.up);
        pitch = Mathf.Clamp(-Mathf.Atan2(direction.y, flat.magnitude) * Mathf.Rad2Deg, -80f, 80f);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Update()
    {
        if (!networkInputAllowed || Keyboard.current == null || controller == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (NetworkExperimentManager.Instance != null && NetworkExperimentManager.Instance.DeviceOpen)
                NetworkExperimentManager.Instance.CloseDevice();
            else LookEnabled = !LookEnabled;
        }
        // While an equipment panel is open, both movement and camera input stay frozen.
        if (!lookEnabled) return;
        bool crouch = Keyboard.current.cKey.isPressed ||
                      Keyboard.current.leftCtrlKey.isPressed ||
                      Keyboard.current.rightCtrlKey.isPressed;
        ApplyCrouch(crouch);
        Vector2 move = Vector2.zero;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y++;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y--;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x++;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x--;
        Vector3 direction = transform.right * move.x + transform.forward * move.y;
        if (direction.sqrMagnitude > 1) direction.Normalize();
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
        verticalVelocity += gravity * Time.deltaTime;
        controller.Move((direction * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
        if (Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue() * lookSensitivity;
            transform.Rotate(Vector3.up * delta.x);
            pitch = Mathf.Clamp(pitch - delta.y, -80, 80);
            if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0, 0);
        }
    }

    void ApplyCrouch(bool crouch)
    {
        if (!controller) return;
        float height = crouch ? crouchingHeight : standingHeight;
        controller.height = height;
        controller.center = new Vector3(0f, height * .5f, 0f);
        if (cameraPivot)
        {
            Vector3 position = standingCameraPosition;
            if (crouch) position.y -= crouchedCameraDrop;
            cameraPivot.localPosition = position;
        }
    }
    void SetCursor() { Cursor.lockState = lookEnabled ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !lookEnabled; }
}
