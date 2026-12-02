using UnityEngine;
public enum NetworkDeviceType { Computer, PatchPanel, Switch, Router }
public class NetworkLabInteractable : MonoBehaviour
{
    public NetworkDeviceType deviceType;
    public string displayName = "Equipo de red";
    [TextArea] public string description = "Examina este equipo para continuar el experimento.";
    public Transform interactionPoint;
    public Vector3 InteractionPosition => interactionPoint ? interactionPoint.position : transform.position + transform.forward * 1.5f;

    public Vector3 FocusPoint
    {
        get
        {
            if (interactionPoint) return interactionPoint.position;
            var colliders = GetComponentsInChildren<Collider>();
            bool found = false;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            foreach (var item in colliders)
            {
                if (!item.enabled || item.isTrigger) continue;
                if (!found) { bounds = item.bounds; found = true; }
                else bounds.Encapsulate(item.bounds);
            }
            if (found) return bounds.center;
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return transform.position + Vector3.up * .5f;
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds.center;
        }
    }
}
