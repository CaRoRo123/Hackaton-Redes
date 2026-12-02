using UnityEngine;
using UnityEngine.InputSystem;

public class NetworkLabInteraction : MonoBehaviour
{
    [SerializeField] Camera viewCamera;
    [SerializeField] float reach = 3.2f;
    [SerializeField] NetworkLabPlayerController player;
    NetworkLabInteractable focused;

    void Awake()
    {
        if (!viewCamera) viewCamera = GetComponentInChildren<Camera>();
        if (!player) player = GetComponent<NetworkLabPlayerController>();
    }

    void Update()
    {
        var manager = NetworkExperimentManager.Instance;
        if (manager != null && manager.DeviceOpen)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                !manager.IsPointerOverDeviceCard(Mouse.current.position.ReadValue()))
                TrySelectConnector(Mouse.current.position.ReadValue(), manager);
            return;
        }

        focused = null;
        if (viewCamera && Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out RaycastHit hit, reach))
            focused = hit.collider.GetComponentInParent<NetworkLabInteractable>();

        if (focused && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            // E is only an interaction lock: preserve the exact view used to
            // target this equipment so its ports remain in front of the player.
            if (player) player.LookEnabled = false;
            manager?.OpenDevice(focused);
        }
    }

    void TrySelectConnector(Vector2 pointer, NetworkExperimentManager manager)
    {
        if (!viewCamera) return;
        NetworkCableConnector closest = null;
        // Port marker transforms may be offset from the visible jack. Search
        // the full displayed rack area, then keep the closest matching R/port.
        float closestDistance = Mathf.Max(Screen.width, Screen.height);
        foreach (var connector in FindObjectsByType<NetworkCableConnector>(FindObjectsSortMode.None))
        {
            if (!connector || !connector.isActiveAndEnabled ||
                !manager.IsExpectedConnectorForClick(connector)) continue;
            Vector3 screen = viewCamera.WorldToScreenPoint(connector.Endpoint.position);
            if (screen.z <= 0f) continue;
            float distance = Vector2.Distance(pointer, new Vector2(screen.x, screen.y));
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = connector;
            }
        }
        if (closest) manager.SelectConnector(closest);
        else manager.ReportNoConnectorAtCursor();
    }

    void OnGUI()
    {
        if (focused && (NetworkExperimentManager.Instance == null ||
                        !NetworkExperimentManager.Instance.DeviceOpen))
            GUI.Box(new Rect(Screen.width / 2 - 150, Screen.height / 2 + 35, 300, 38),
                $"E · Interactuar: {focused.displayName}");
    }
}
