using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class NetworkCableConnector : MonoBehaviour
{
    [SerializeField] string deviceName;
    [SerializeField] string portName;
    [SerializeField] string cableType = "RJ45";
    Vector3 normalScale;
    bool isPending;
    static Material faintGlowMaterial;

    public string DeviceName => deviceName;
    public string PortName => portName;
    public string CableType => cableType;
    public Transform Endpoint => transform;

    void Awake() { normalScale = transform.localScale; }

    void OnEnable()
    {
        EnsureGlowMaterial();
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            renderer.enabled = true;
            if (faintGlowMaterial) renderer.sharedMaterial = faintGlowMaterial;
        }

        foreach (var sphere in GetComponents< SphereCollider >())
        {
            Vector3 scale = transform.lossyScale;
            float smallestAxis = Mathf.Max(.001f, Mathf.Min(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            sphere.radius = .22f / smallestAxis;
        }
    }

    static void EnsureGlowMaterial()
    {
        if (faintGlowMaterial) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Sprites/Default");
        if (!shader) return;

        faintGlowMaterial = new Material(shader);
        Color glow = new Color(.18f, .78f, 1f, .28f);
        faintGlowMaterial.color = glow;
        if (faintGlowMaterial.HasProperty("_BaseColor"))
            faintGlowMaterial.SetColor("_BaseColor", glow);
        if (faintGlowMaterial.HasProperty("_Surface"))
        {
            faintGlowMaterial.SetFloat("_Surface", 1f);
            faintGlowMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            faintGlowMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            faintGlowMaterial.SetFloat("_ZWrite", 0f);
            faintGlowMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            faintGlowMaterial.renderQueue = 3000;
        }
        if (faintGlowMaterial.HasProperty("_EmissionColor"))
        {
            faintGlowMaterial.EnableKeyword("_EMISSION");
            faintGlowMaterial.SetColor("_EmissionColor", new Color(.03f, .16f, .24f, 1f));
        }
    }

    public void Configure(string device, string port, string type = "RJ45")
    {
        deviceName = device;
        portName = port;
        cableType = type;
        gameObject.name = $"Conector · {port}";
        normalScale = transform.localScale;
    }

    public void ConfigureEndpoint(string device, string port, string type = "RJ45")
    {
        deviceName = device;
        portName = port;
        cableType = type;
    }

    public void SetPending(bool pending)
    {
        if (isPending == pending) return;
        if (normalScale == Vector3.zero) normalScale = transform.localScale;
        isPending = pending;
        transform.localScale = pending ? normalScale * 1.6f : normalScale;
    }
}
