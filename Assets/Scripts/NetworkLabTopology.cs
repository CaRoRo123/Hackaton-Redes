using UnityEngine;
using System.Collections.Generic;

public class NetworkLabTopology : MonoBehaviour
{
    public static NetworkLabTopology Instance { get; private set; }
    readonly Dictionary<string, NetworkLabInteractable> devices = new Dictionary<string, NetworkLabInteractable>();
    CableManager cableManager;

    void Awake()
    {
        Instance = this;
        cableManager = GetComponent<CableManager>();
        if (!cableManager) cableManager = gameObject.AddComponent<CableManager>();
        var sceneDevices = FindObjectsByType<NetworkLabInteractable>(FindObjectsSortMode.None);
        foreach (var device in sceneDevices)
        {
            if (device.deviceType == NetworkDeviceType.Router &&
                (device.gameObject.name == "R1" || device.gameObject.name == "R2" || device.gameObject.name == "R3"))
                device.displayName = device.gameObject.name;
            devices[device.displayName] = device;
        }
        NormalizePositionedConnectors();
    }

    void NormalizePositionedConnectors()
    {
        foreach (var connector in FindObjectsByType<NetworkCableConnector>(FindObjectsSortMode.None))
        {
            string objectName = connector.gameObject.name;
            string lowerName = objectName.ToLowerInvariant();

            // These are the user's already-positioned RJ45 jacks on each side
            // of the passive patch panels. Keep their transforms untouched.
            if (lowerName.Contains("mesa") && IsAlphabeticJack(connector.PortName))
            {
                connector.ConfigureEndpoint("Parchadero mesa", connector.PortName.Trim());
                continue;
            }
            if (lowerName.Contains("jaula") && IsAlphabeticJack(connector.PortName))
            {
                connector.ConfigureEndpoint("Parchadero jaula", connector.PortName.Trim());
                continue;
            }

            var device = connector.GetComponentInParent<NetworkLabInteractable>();
            if (!device) continue;

            if (device.deviceType == NetworkDeviceType.Computer)
            {
                if (connector.gameObject.name.ToLowerInvariant().Contains("usb"))
                    connector.ConfigureEndpoint("ComputadorB", "Usb", "Adaptador");
                else connector.ConfigureEndpoint(device.displayName, "Ethernet");
                continue;
            }

            if (device.deviceType == NetworkDeviceType.Router)
            {
                // Keep the endpoint identity stored on the connector. Some
                // positioned markers are parented under another rack object.
                continue;
            }

            // Keep switch identity from its marker; some port objects have
            // been grouped under a different hierarchy object.
            if (device.deviceType == NetworkDeviceType.Router ||
                device.deviceType == NetworkDeviceType.Switch)
            {
                if (!devices.ContainsKey(connector.DeviceName))
                    connector.ConfigureEndpoint(device.displayName, connector.PortName.Trim());
            }
        }
    }

    static bool IsAlphabeticJack(string port)
        => !string.IsNullOrEmpty(port) && port.Trim().Length == 1 &&
           port.Trim()[0] >= 'A' && port.Trim()[0] <= 'F';

    public bool Connect(string from, string to, string through = null)
    {
        if (!cableManager || cableManager.HasConnection(from, to)) return false;
        if (!devices.TryGetValue(from, out var a) || !devices.TryGetValue(to, out var b)) return false;
        Vector3 start = Port(a.transform, a.deviceType);
        Vector3 end = Port(b.transform, b.deviceType);
        if (!string.IsNullOrEmpty(through) && devices.TryGetValue(through, out var panel))
        {
            Vector3 passThrough = panel.transform.TransformPoint(new Vector3(0, .05f, -.56f));
            return cableManager.CreateConnection(from, to, start, end, passThrough);
        }
        return cableManager.CreateConnection(from, to, start, end);
    }

    public bool Connect(NetworkCableConnector first, NetworkCableConnector second, string through = null)
    {
        if (!first || !second || first == second || first.DeviceName == second.DeviceName) return false;
        if (!string.Equals(first.CableType, second.CableType, System.StringComparison.OrdinalIgnoreCase))
            return false;
        if (!cableManager || cableManager.HasConnection(first.DeviceName, second.DeviceName)) return false;
        Vector3? passThrough = null;
        if (!string.IsNullOrEmpty(through) && devices.TryGetValue(through, out var panel))
            passThrough = panel.transform.TransformPoint(new Vector3(0, .05f, -.56f));
        return cableManager.CreateConnection(first.DeviceName, second.DeviceName,
            first.Endpoint.position, second.Endpoint.position, passThrough);
    }

    public bool Connect(string from, string fromPort, NetworkCableConnector first,
        string to, string toPort, NetworkCableConnector second)
    {
        if (!first || !second || first == second ||
            !string.Equals(first.PortName.Trim(), fromPort, System.StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(second.PortName.Trim(), toPort, System.StringComparison.OrdinalIgnoreCase) ||
            !cableManager || cableManager.HasConnection(from, to))
            return false;
        return cableManager.CreateConnection(from, to, first.Endpoint.position, second.Endpoint.position);
    }

    static Vector3 Port(Transform root, NetworkDeviceType type)
        => root.TransformPoint(type == NetworkDeviceType.Computer ? new Vector3(0, .48f, 0) : new Vector3(0, .08f, -.5f));
    public bool HasLink(string a, string b) => cableManager && cableManager.HasConnection(a, b);
    public bool HasCompleteTopology =>
        HasLink("Puesto A", "Parchadero mesa") && HasLink("Parchadero jaula", "SW0") &&
        HasLink("SW0", "R2") && HasLink("R2", "R1") && HasLink("R1", "R3") &&
        HasLink("R3", "SW1") && HasLink("SW1", "Parchadero jaula") &&
        HasLink("Parchadero mesa", "Puesto B");
    public bool IsLinkConnected(string a, string b) => HasLink(a, b);
}
