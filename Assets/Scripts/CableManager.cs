using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class CableManager : MonoBehaviour
{
    [Header("Cabeza del cable")]
    [SerializeField] GameObject connectorHeadPrefab;
    [SerializeField, Min(.01f)] float connectorLength = .14f;
    [SerializeField] Vector3 connectorAxis = Vector3.forward;
    [SerializeField] Vector3 connectorRotationOffset;
    [Header("Cable")]
    [SerializeField] Color cableColor = new Color(1f, .58f, .08f, 1f);
    [SerializeField, Min(.02f)] float cableWidth = .065f;

    readonly HashSet<string> connections = new HashSet<string>();
    Material cableMaterial;
    Transform cableRoot;

    void Awake()
    {
        if (!connectorHeadPrefab) connectorHeadPrefab = Resources.Load<GameObject>("NetworkCableHead");
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        if (!shader) shader = Shader.Find("Sprites/Default");
        if (shader) cableMaterial = new Material(shader);
        else Debug.LogError("CableManager: no hay un shader Unlit disponible para renderizar los cables.", this);
        if (cableMaterial)
        {
            cableMaterial.color = cableColor;
            cableMaterial.renderQueue = 3000;
        }
        var root = new GameObject("Conexiones verificadas");
        root.transform.SetParent(transform, false);
        cableRoot = root.transform;
        if (!connectorHeadPrefab) Debug.LogWarning("CableManager: falta Assets/Resources/NetworkCableHead.blend; se dibujarán los cables sin cabezales.", this);
    }

    public bool HasConnection(string a, string b) => connections.Contains(Key(a, b));

    public bool CreateConnection(string from, string to, Vector3 start, Vector3 end, Vector3? passThrough = null)
    {
        string key = Key(from, to);
        if (connections.Contains(key)) return false;

        var cableObject = new GameObject($"Cable: {from} — {to}");
        cableObject.transform.SetParent(cableRoot, true);
        var line = cableObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.startWidth = cableWidth;
        line.endWidth = cableWidth;
        line.alignment = LineAlignment.View;
        line.enabled = true;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.allowOcclusionWhenDynamic = false;
        line.sortingOrder = 50;
        line.numCornerVertices = 6;
        line.numCapVertices = 6;
        line.material = cableMaterial;
        line.startColor = cableColor;
        line.endColor = cableColor;
        line.textureMode = LineTextureMode.Stretch;

        Vector3 startDirection = (end - start).normalized;
        Vector3 endDirection = -startDirection;
        if (passThrough.HasValue)
        {
            Vector3 mid = passThrough.Value;
            line.positionCount = 5;
            line.SetPositions(new[]
            {
                start,
                Vector3.Lerp(start, mid, .30f) + Vector3.up * .12f,
                mid + Vector3.up * .12f,
                Vector3.Lerp(mid, end, .70f) + Vector3.up * .12f,
                end
            });
        }
        else
        {
            Vector3 middle = (start + end) * .5f;
            float lift = Mathf.Clamp(Vector3.Distance(start, end) * .08f, .14f, .48f);
            line.positionCount = 5;
            line.SetPositions(new[]
            {
                start,
                Vector3.Lerp(start, middle, .35f) + Vector3.up * lift,
                middle + Vector3.up * lift,
                Vector3.Lerp(middle, end, .65f) + Vector3.up * lift,
                end
            });
        }

        MakeConnector(from, start, startDirection, cableObject.transform);
        MakeConnector(to, end, endDirection, cableObject.transform);
        connections.Add(key);
        return true;
    }

    void MakeConnector(string label, Vector3 position, Vector3 direction, Transform parent)
    {
        if (!connectorHeadPrefab) return;
        Vector3 axis = connectorAxis.sqrMagnitude > .001f ? connectorAxis.normalized : Vector3.forward;
        Quaternion rotation = Quaternion.FromToRotation(axis, direction) * Quaternion.Euler(connectorRotationOffset);
        var head = Instantiate(connectorHeadPrefab, position, rotation, parent);
        head.name = $"Cabeza de cable · {label}";
        head.transform.localScale = Vector3.one;
        var renderers = head.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        float longestDimension = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (longestDimension > .0001f)
            head.transform.localScale *= connectorLength / longestDimension;
        Vector3 centerOffset = bounds.center - position;
        head.transform.position -= centerOffset * (connectorLength / Mathf.Max(longestDimension, .0001f));
    }

    static string Key(string a, string b) => string.CompareOrdinal(a, b) < 0 ? $"{a}|{b}" : $"{b}|{a}";
}
