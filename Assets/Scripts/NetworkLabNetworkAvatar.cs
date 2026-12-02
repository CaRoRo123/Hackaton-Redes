using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkObject))]
public class NetworkLabNetworkAvatar : NetworkBehaviour
{
    void Awake()
    {
        var modelPrefab = Resources.Load<GameObject>("PlayerArmature");
        if (modelPrefab && !transform.Find("PlayerArmature"))
        {
            var model = Instantiate(modelPrefab, transform);
            model.name = "PlayerArmature";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
        }
    }

    public override void OnNetworkSpawn()
    {
        bool isLocal = IsOwner;
        foreach (var controller in GetComponents<NetworkLabPlayerController>())
            controller.SetNetworkInputAllowed(isLocal);
        foreach (var interaction in GetComponents<NetworkLabInteraction>())
            interaction.enabled = isLocal;
        foreach (var camera in GetComponentsInChildren<Camera>(true))
            camera.enabled = isLocal;
        foreach (var listener in GetComponentsInChildren<AudioListener>(true))
            listener.enabled = isLocal;
    }
}
