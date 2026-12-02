using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NetworkCableConnectorSetup
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    static readonly (string device, string port, Vector3 localPosition)[] Ports =
    {
        ("Puesto A", "Fa0", new Vector3(0f, .05f, -.42f)),
        ("SW0", "Fa0/1", new Vector3(-.22f, .10f, -.42f)),
        ("SW0", "Gi0/1", new Vector3(.22f, .10f, -.42f)),
        ("R2", "G0/0", new Vector3(-.18f, .08f, -.38f)),
        ("R2", "G0/1", new Vector3(.18f, .08f, -.38f)),
        ("R1", "G0/0", new Vector3(-.18f, .08f, -.38f)),
        ("R1", "G0/1", new Vector3(.18f, .08f, -.38f)),
        ("R3", "G0/0", new Vector3(-.18f, .08f, -.38f)),
        ("R3", "G0/1", new Vector3(.18f, .08f, -.38f)),
        ("SW1", "Gi0/1", new Vector3(-.22f, .10f, -.42f)),
        ("SW1", "Fa0/1", new Vector3(.22f, .10f, -.42f)),
        ("Puesto B", "Fa0", new Vector3(0f, .05f, -.42f)),
    };

    [MenuItem("Laboratorio de redes/Crear conectores de puertos")]
    public static void CreateForCurrentScene()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var devices = UnityEngine.Object.FindObjectsByType<NetworkLabInteractable>(FindObjectsSortMode.None);
        Material markerMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/LabSafety.mat");
        int created = 0;
        foreach (var port in Ports)
        {
            var device = Array.Find(devices, item => item.displayName == port.device);
            if (!device)
            {
                Debug.LogWarning($"No se encontró el equipo {port.device}; no se creó su conector.");
                continue;
            }
            bool exists = false;
            foreach (var existing in device.GetComponentsInChildren<NetworkCableConnector>(true))
                if (existing.PortName == port.port) { exists = true; break; }
            if (exists) continue;

            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = $"Conector · {port.port}";
            marker.transform.SetParent(device.transform, false);
            marker.transform.localPosition = port.localPosition;
            marker.transform.localScale = Vector3.one * .14f;
            var renderer = marker.GetComponent<Renderer>();
            if (markerMaterial) renderer.sharedMaterial = markerMaterial;
            marker.AddComponent<NetworkCableConnector>().Configure(port.device, port.port, "RJ45");
            created++;
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log($"Conectores de red listos. Agregados: {created}. Puedes mover cada objeto 'Conector · …' en la jerarquía.");
    }
}
