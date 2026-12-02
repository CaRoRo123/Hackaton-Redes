using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class NetworkLabLanSession : MonoBehaviour
{
    const ushort DefaultPort = 7777;
    NetworkManager network;
    UnityTransport transport;
    GameObject offlinePlayer;
    string address = "127.0.0.1";
    string status = "LAN: crea una partida o únete a una de la misma red.";
    string localAddress = "IP local no disponible";

    void Awake()
    {
        offlinePlayer = FindFirstObjectByType<NetworkLabPlayerController>()?.gameObject;
        try
        {
            foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                { localAddress = ip.ToString(); break; }
        }
        catch { }

        var managerObject = new GameObject("NetworkManager LAN");
        managerObject.transform.SetParent(transform, false);
        network = managerObject.AddComponent<NetworkManager>();
        transport = managerObject.AddComponent<UnityTransport>();
        network.NetworkConfig.NetworkTransport = transport;
        network.NetworkConfig.PlayerPrefab = Resources.Load<GameObject>("NetworkedLabPlayer");
        network.NetworkConfig.ConnectionApproval = true;
        network.ConnectionApprovalCallback = ApprovePlayer;
        if (!network.NetworkConfig.PlayerPrefab)
            status = "Falta Assets/Resources/NetworkedLabPlayer.prefab. Usa el menú Laboratorio de redes > Preparar jugador LAN.";
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ApprovePlayer(NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response)
    {
        response.Approved = network.NetworkConfig.PlayerPrefab != null;
        response.CreatePlayerObject = response.Approved;
        Vector3 origin = offlinePlayer ? offlinePlayer.transform.position : Vector3.zero;
        response.Position = origin + new Vector3((request.ClientNetworkId % 6) * 1.4f, 0f, 0f);
        response.Rotation = Quaternion.identity;
        response.Pending = false;
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(Screen.width - 330, Screen.height - 190, 315, 178), GUI.skin.box);
        GUILayout.Label("JUGADORES EN RED LOCAL");
        if (network != null && network.IsListening)
        {
            GUILayout.Label(network.IsHost ? $"Host · comparte esta IP: {localAddress}:{DefaultPort}" : "Conectado a la sesión LAN");
            if (GUILayout.Button("Desconectar"))
            {
                network.Shutdown();
                if (offlinePlayer) offlinePlayer.SetActive(true);
                status = "Desconectado.";
            }
        }
        else
        {
            GUILayout.Label($"IP de este equipo: {localAddress}:{DefaultPort}");
            if (GUILayout.Button("Crear partida LAN"))
            {
                transport.SetConnectionData(localAddress == "IP local no disponible" ? "127.0.0.1" : localAddress,
                    DefaultPort, "0.0.0.0");
                StartSession(network.StartHost(), "No se pudo crear la partida LAN.");
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("IP host", GUILayout.Width(52));
            address = GUILayout.TextField(address);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Unirse"))
            {
                transport.SetConnectionData(address.Trim(), DefaultPort);
                StartSession(network.StartClient(), "No se pudo conectar. Revisa IP, red local y firewall.");
            }
        }
        GUILayout.Label(status);
        GUILayout.EndArea();
    }

    void StartSession(bool started, string error)
    {
        if (!started) { status = error; return; }
        if (offlinePlayer) offlinePlayer.SetActive(false);
        status = "Conectando por LAN…";
    }
}
