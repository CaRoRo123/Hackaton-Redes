using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Netcode;

public static class NetworkLabLanPlayerSetup
{
    const string PlayerPrefabPath = "Assets/Resources/NetworkedLabPlayer.prefab";
    const string GenericModelPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerArmature.prefab";

    [MenuItem("Laboratorio de redes/Preparar jugador LAN")]
    public static void BuildPrefab()
    {
        var controller = Object.FindFirstObjectByType<NetworkLabPlayerController>();
        if (!controller)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            controller = Object.FindFirstObjectByType<NetworkLabPlayerController>();
        }
        if (!controller) { Debug.LogError("No se encontró Jugador con NetworkLabPlayerController."); return; }

        var source = controller.gameObject;
        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GenericModelPath);
        if (modelAsset && !source.transform.Find("PlayerArmature"))
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "PlayerArmature";
            model.transform.SetParent(source.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
        }

        var networkObject = source.GetComponent<NetworkObject>() ?? source.AddComponent<NetworkObject>();
        if (!source.GetComponent<NetworkLabOwnerTransform>()) source.AddComponent<NetworkLabOwnerTransform>();
        if (!source.GetComponent<NetworkLabNetworkAvatar>()) source.AddComponent<NetworkLabNetworkAvatar>();
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

        var prefab = PrefabUtility.SaveAsPrefabAsset(source, PlayerPrefabPath);
        if (!prefab)
        {
            Debug.LogError("No se pudo crear el prefab de jugador LAN.");
            return;
        }

        // Keep the editor scene as the offline spawn reference; the LAN prefab
        // owns its own copy of the generic body and networking components.
        var modelInstance = source.transform.Find("PlayerArmature");
        if (modelInstance) Object.DestroyImmediate(modelInstance.gameObject);
        Object.DestroyImmediate(source.GetComponent<NetworkLabNetworkAvatar>());
        Object.DestroyImmediate(source.GetComponent<NetworkLabOwnerTransform>());
        Object.DestroyImmediate(networkObject);
        EditorSceneManager.MarkSceneDirty(source.scene);
        EditorSceneManager.SaveScene(source.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Prefab de jugador LAN preparado con PlayerArmature y NetworkTransform propietario.");
    }
}
