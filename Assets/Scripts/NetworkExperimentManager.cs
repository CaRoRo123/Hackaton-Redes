using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;

public class NetworkExperimentManager : MonoBehaviour
{
    [Serializable]
    class CableStep
    {
        public string title, detail, requiredDevice;
        public string from, fromPort, to, toPort;
        public bool patchPanelStart;
        public bool done;
    }

    public static NetworkExperimentManager Instance { get; private set; }
    readonly List<CableStep> steps = new List<CableStep>();
    NetworkLabInteractable current;
    NetworkCableConnector pendingConnector;
    int stepIndex;
    string feedback = "Acércate al equipo indicado y pulsa E para empezar.";
    public bool DeviceOpen { get; private set; }
    CableStep CurrentStep => stepIndex < steps.Count ? steps[stepIndex] : null;

    void Awake()
    {
        Instance = this;
        BuildSteps();
        if (!FindFirstObjectByType<NetworkLabLanSession>())
            new GameObject("Partida en red local").AddComponent<NetworkLabLanSession>();
    }

    void Update()
    {
        if (DeviceOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            CloseDevice();
    }

    void BuildSteps()
    {
        steps.Clear();
        // Cableado de mesa hacia la jaula, y después la topología del diagrama.
        Add("PC A → parchadero de mesa", "Une el puerto Ethernet del computador A con el puerto A del parchadero de la mesa.",
            "Puesto A", "Puesto A", "Ethernet", "Parchadero mesa", "A");
        Add("Parchadero de jaula → SW0", "Desde el puerto A del parchadero de jaula, conecta al puerto 1 de SW0.",
            "Parchadero jaula", "Parchadero jaula", "A", "SW0", "1", true);
        Add("SW0 → R2", "Conecta el puerto 2 de SW0 con G0/1 de R2.",
            "SW0", "SW0", "2", "R2", "G0/1");
        Add("R2 → R1", "Conecta G0/0 de R2 con G0/0 de R1.",
            "R2", "R2", "G0/0", "R1", "G0/0");
        Add("R1 → R3", "Conecta G0/1 de R1 con G0/0 de R3.",
            "R1", "R1", "G0/1", "R3", "G0/0");
        Add("R3 → SW1", "Conecta G0/1 de R3 con el puerto 1 de SW1.",
            "R3", "R3", "G0/1", "SW1", "1");
        Add("SW1 → parchadero de jaula", "Desde el puerto 2 de SW1, conecta al puerto F del parchadero de jaula.",
            "SW1", "SW1", "2", "Parchadero jaula", "F");
        Add("Parchadero de mesa → PC B", "Une el puerto F del parchadero de la mesa con Ethernet del computador B.",
            "Parchadero mesa", "Parchadero mesa", "F", "Puesto B", "Ethernet", true);
    }

    void Add(string title, string detail, string required, string from, string fromPort,
        string to, string toPort, bool patchPanelStart = false)
    {
        steps.Add(new CableStep
        {
            title = title,
            detail = detail,
            requiredDevice = required,
            from = from,
            fromPort = fromPort,
            to = to,
            toPort = toPort,
            patchPanelStart = patchPanelStart
        });
    }

    public void OpenDevice(NetworkLabInteractable device)
    {
        current = device;
        DeviceOpen = true;
        var step = CurrentStep;
        feedback = step == null ? "Los ocho tramos están conectados." :
            pendingConnector != null
                ? $"Extremo guardado: {pendingConnector.DeviceName} · {pendingConnector.PortName}. Selecciona {step.to} · {step.toPort}."
                : IsRequiredContext(step, device)
                    ? $"Haz clic en {step.from} · {step.fromPort}. Luego podrás ir al otro extremo."
                    : $"Para iniciar este paso, interactúa con {ContextLabel(step)}.";
    }

    public void CloseDevice()
    {
        DeviceOpen = false;
        current = null;
        var player = FindFirstObjectByType<NetworkLabPlayerController>();
        if (player) player.LookEnabled = true;
    }

    public void SelectConnector(NetworkCableConnector connector)
    {
        if (!DeviceOpen || !connector) return;
        CableStep step = CurrentStep;
        if (step == null)
        {
            feedback = "Cableado verificado: 8 de 8 tramos creados.";
            return;
        }

        if (pendingConnector == null)
        {
            if (!IsRequiredContext(step, current))
            {
                feedback = $"Interactúa con {ContextLabel(step)} para iniciar este tramo.";
                return;
            }
            if (!IsExpectedPort(connector, step.fromPort) ||
                (!step.patchPanelStart && current.displayName != step.from))
            {
                feedback = $"Selecciona {step.from} · {step.fromPort} como primer extremo.";
                return;
            }
            pendingConnector = connector;
            pendingConnector.SetPending(true);
            feedback = $"Primer extremo listo: {step.from} · {step.fromPort}. Ahora selecciona {step.to} · {step.toPort}.";
            return;
        }

        if (connector == pendingConnector)
        {
            pendingConnector.SetPending(false);
            pendingConnector = null;
            feedback = "Selección cancelada. Vuelve a elegir el primer conector.";
            return;
        }
        if (!string.Equals(connector.CableType, pendingConnector.CableType, StringComparison.OrdinalIgnoreCase))
        {
            feedback = $"Tipo incompatible. Se requiere un cable {pendingConnector.CableType} en ambos extremos.";
            return;
        }
        if (!IsExpectedPort(connector, step.toPort) ||
            (!IsPatchEndpoint(step.to) && (current == null || current.displayName != step.to)))
        {
            feedback = $"Ese no es el extremo de este paso; selecciona {step.to} · {step.toPort}.";
            return;
        }

        if (NetworkLabTopology.Instance == null ||
            !NetworkLabTopology.Instance.Connect(step.from, step.fromPort, pendingConnector,
                step.to, step.toPort, connector))
        {
            feedback = "No se dibujó el cable. Comprueba que los dos conectores sean distintos y que no estén conectados ya.";
            return;
        }

        pendingConnector.SetPending(false);
        step.done = true;
        stepIndex++;
        pendingConnector = null;
        feedback = stepIndex == steps.Count
            ? "¡Los ocho tramos físicos están conectados y visibles!"
            : $"Tramo verificado: {step.title}. Siguiente: {CurrentStep.title}.";
    }

    public void ReportNoConnectorAtCursor()
    {
        var step = CurrentStep;
        if (step == null) feedback = "No hay puertos pendientes por seleccionar.";
        else feedback = pendingConnector == null
            ? $"No detecté el conector {step.from} · {step.fromPort} bajo el cursor."
            : $"No detecté el conector {step.to} · {step.toPort} bajo el cursor.";
    }

    public bool IsExpectedConnectorForClick(NetworkCableConnector connector)
    {
        var step = CurrentStep;
        if (!connector || step == null) return false;
        string device = pendingConnector == null ? step.from : step.to;
        string port = pendingConnector == null ? step.fromPort : step.toPort;
        if (!IsExpectedPort(connector, port)) return false;
        if (device == "Parchadero jaula")
            return connector.gameObject.name.ToLowerInvariant().Contains("jaula");
        if (device == "Parchadero mesa")
            return connector.gameObject.name.ToLowerInvariant().Contains("mesa");
        // Several positioned markers share port labels such as G0/0. Use the
        // equipment root that owns the marker to distinguish R1, R2 and R3.
        var owner = connector.GetComponentInParent<NetworkLabInteractable>();
        return owner && owner.displayName == device;
    }

    static bool IsExpectedPort(NetworkCableConnector connector, string port)
        => connector && string.Equals(connector.PortName.Trim(), port, StringComparison.OrdinalIgnoreCase);

    static bool IsPatchEndpoint(string device)
        => device == "Parchadero jaula" || device == "Parchadero mesa";

    bool IsRequiredContext(CableStep step, NetworkLabInteractable device)
    {
        if (!device) return false;
        return step.patchPanelStart
            // The positioned table/cage jacks are grouped under the PC B
            // hierarchy, so the E prompt can identify that parent instead.
            // The endpoint check below still enforces the exact patch jack.
            ? true
            : device.displayName == step.requiredDevice;
    }

    static string ContextLabel(CableStep step)
        => step.patchPanelStart ? "el conector de parchadero indicado en el paso" : step.requiredDevice;

    static bool IsEndpoint(NetworkCableConnector connector, string device, string port)
        => connector && connector.DeviceName == device &&
           string.Equals(connector.PortName.Trim(), port, StringComparison.OrdinalIgnoreCase);

    public bool IsPointerOverDeviceCard(Vector2 screenPosition)
    {
        if (!DeviceOpen) return false;
        Rect rect = DeviceCardRect();
        return rect.Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y));
    }

    void OnGUI()
    {
        DrawProgress();
        if (!DeviceOpen)
            GUI.Label(new Rect(16, Screen.height - 32, 760, 24),
                "WASD mover · Mouse mirar · E interactuar · Esc liberar el mouse");
        if (DeviceOpen && current) DrawDeviceCard();
    }

    void DrawProgress()
    {
        float width = Mathf.Min(470, Screen.width * .42f);
        GUI.Box(new Rect(14, 14, width, 274), "GESTOR DE CABLEADO FÍSICO");
        GUI.Label(new Rect(30, 43, width - 32, 26), "PC A → mesa → jaula → SW0 → R2 → R1 → R3 → SW1 → jaula → mesa → PC B");
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            string marker = step.done ? "✓" : (i == stepIndex ? "▶" : "○");
            GUI.Label(new Rect(30, 76 + i * 24, width - 38, 22), $"{marker}  {i + 1}. {step.title}");
        }
        GUI.Label(new Rect(30, 254, width - 38, 26), $"Tramos verificados: {stepIndex}/{steps.Count}");
        float right = Screen.width - 265;
        GUI.Box(new Rect(right, 14, 250, 84), "Paneles pasivos");
        GUI.Label(new Rect(right + 14, 42, 225, 50), "El parchadero solo lleva cada enlace de la mesa hasta la jaula.");
    }

    Rect DeviceCardRect()
    {
        float width = Mathf.Min(380, Screen.width - 28);
        const float height = 136;
        return new Rect(14, Screen.height - height - 14, width, height);
    }

    void DrawDeviceCard()
    {
        Rect rect = DeviceCardRect();
        GUI.Box(rect, current.displayName);
        CableStep step = CurrentStep;
        GUI.Label(new Rect(rect.x + 12, rect.y + 28, rect.width - 24, 38),
            step == null ? "Todos los cables están conectados." : step.detail);
        GUI.Label(new Rect(rect.x + 12, rect.y + 68, rect.width - 24, 38), feedback);
        if (GUI.Button(new Rect(rect.x + rect.width - 104, rect.y + rect.height - 29, 92, 22), "Cerrar · Esc"))
            CloseDevice();
    }
}
