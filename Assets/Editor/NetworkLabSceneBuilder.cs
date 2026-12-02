using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NetworkLabSceneBuilder
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    static Material metal, cageMesh, desk, darkDevice, blueDevice, floorMaterial, wallMaterial, accent, screen;

    [MenuItem("Laboratorio de redes/Construir escena del laboratorio")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        metal=Mat("LabMetal",new Color(.22f,.27f,.3f)); cageMesh=Mat("LabCageMesh",new Color(.12f,.16f,.18f));
        desk=Mat("LabDesk",new Color(.34f,.25f,.18f)); darkDevice=Mat("LabDevice",new Color(.08f,.11f,.14f));
        blueDevice=Mat("LabAccent",new Color(.1f,.55f,.82f)); floorMaterial=Mat("LabFloor",new Color(.19f,.25f,.29f));
        wallMaterial=Mat("LabWall",new Color(.78f,.82f,.83f)); accent=Mat("LabSafety",new Color(.95f,.65f,.12f));
        screen=Mat("LabScreen",new Color(.1f,.55f,.72f));
        BuildRoom();
        MakeWorldLabel("COLUMNA DE ROUTERS",new Vector3(-3.55f,3.78f,2.45f),.12f);
        MakeWorldLabel("COLUMNA DE SWITCHES",new Vector3(0,3.78f,2.45f),.12f);
        MakeWorldLabel("COLUMNA DE PANELES PASIVOS",new Vector3(3.55f,3.78f,2.45f),.12f);

        Device("PC Puesto A",NetworkDeviceType.Computer,"Puesto A","PC0 · 192.168.1.10/24\nGateway 192.168.1.1",null,new Vector3(-7.1f,.98f,-4.25f),screen);
        Device("PC Puesto B",NetworkDeviceType.Computer,"Puesto B","PC2 · 192.168.2.10/24\nGateway 192.168.2.1",null,new Vector3(7.1f,.98f,-4.25f),screen);
        Device("R2",NetworkDeviceType.Router,"R2","G0/0 · 10.0.12.2\nG0/1 · 192.168.1.1","Assets/Models/router.blend",new Vector3(-3.55f,.95f,3.2f),blueDevice);
        Device("R1",NetworkDeviceType.Router,"R1","G0/0 · 10.0.12.1\nG0/1 · 10.0.13.1","Assets/Models/router.blend",new Vector3(-3.55f,2.03f,3.2f),blueDevice);
        Device("R3",NetworkDeviceType.Router,"R3","G0/0 · 10.0.13.3\nG0/1 · 192.168.2.1","Assets/Models/router.blend",new Vector3(-3.55f,3.1f,3.2f),blueDevice);
        Device("SW0",NetworkDeviceType.Switch,"SW0","2960 · Fa0/1 ↔ Puesto A","Assets/Models/switche.blend",new Vector3(0,1.15f,3.2f),blueDevice);
        Device("SW1",NetworkDeviceType.Switch,"SW1","2960 · Fa0/1 ↔ Puesto B","Assets/Models/switche.blend",new Vector3(0,2.55f,3.2f),blueDevice);
        Device("PP-A",NetworkDeviceType.PatchPanel,"PP-A","Panel de parcheo pasivo. Lleva el cable del puesto A a la jaula; no conmuta ni configura tráfico.","Assets/Models/parchadero.blend",new Vector3(3.55f,2.55f,3.2f),darkDevice);
        Device("PP-B",NetworkDeviceType.PatchPanel,"PP-B","Panel de parcheo pasivo. Lleva el cable de la jaula al puesto B; no conmuta ni configura tráfico.","Assets/Models/parchadero.blend",new Vector3(3.55f,1.15f,3.2f),darkDevice);
        MakeWorldLabel("R2 · G0/0 / G0/1",new Vector3(-3.55f,1.35f,2.58f),.075f);
        MakeWorldLabel("R1 · G0/0 / G0/1",new Vector3(-3.55f,2.43f,2.58f),.075f);
        MakeWorldLabel("R3 · G0/0 / G0/1",new Vector3(-3.55f,3.5f,2.58f),.075f);
        MakeWorldLabel("PP-A · PASSIVE",new Vector3(3.55f,2.92f,2.58f),.075f);
        MakeWorldLabel("PP-B · PASSIVE",new Vector3(3.55f,1.52f,2.58f),.075f);

        var player=new GameObject("Jugador"); player.transform.position=new Vector3(0,0,-8.6f);
        var controller=player.AddComponent<CharacterController>(); controller.height=1.8f; controller.radius=.32f;
        var pivot=new GameObject("Camara (ojos)"); pivot.transform.SetParent(player.transform,false); pivot.transform.localPosition=new Vector3(0,1.62f,0);
        var cam=pivot.AddComponent<Camera>(); cam.tag="MainCamera"; cam.fieldOfView=72; pivot.AddComponent<AudioListener>();
        var mover=player.AddComponent<NetworkLabPlayerController>(); var moveData=new SerializedObject(mover); moveData.FindProperty("cameraPivot").objectReferenceValue=pivot.transform; moveData.ApplyModifiedProperties();
        var interact=player.AddComponent<NetworkLabInteraction>(); var interactData=new SerializedObject(interact); interactData.FindProperty("viewCamera").objectReferenceValue=cam; interactData.FindProperty("player").objectReferenceValue=mover; interactData.ApplyModifiedProperties();
        new GameObject("Topología física y cables").AddComponent<NetworkLabTopology>();
        new GameObject("Gestor del experimento").AddComponent<NetworkExperimentManager>();
        var light=new GameObject("Iluminación del laboratorio").AddComponent<Light>(); light.type=LightType.Directional; light.intensity=1.3f; light.transform.rotation=Quaternion.Euler(48,-28,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight=new Color(.52f,.56f,.61f); RenderSettings.fog=false;
        EditorSceneManager.SaveScene(scene,ScenePath); AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        Debug.Log("Laboratorio creado: jaula, tres columnas de equipo, seis enlaces configurables y ejercicios RIPv1/OSPF.");
    }

    static void BuildRoom()
    {
        var ground=GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name="Piso del laboratorio · 24 x 20 m"; ground.transform.position=new Vector3(0,-.05f,0); ground.transform.localScale=new Vector3(2.4f,1,2f); ground.GetComponent<Renderer>().sharedMaterial=floorMaterial;
        Wall("Pared posterior",new Vector3(0,2.2f,10.2f),new Vector3(24,.2f,4.4f),wallMaterial);
        Wall("Pared izquierda",new Vector3(-12.1f,2.2f,0),new Vector3(.2f,4.4f,20),wallMaterial);
        Wall("Pared derecha",new Vector3(12.1f,2.2f,0),new Vector3(.2f,4.4f,20),wallMaterial);
        for(int side=-1;side<=1;side+=2)
        {
            var table=GameObject.CreatePrimitive(PrimitiveType.Cube); table.name=side<0?"Mesa · Puesto A":"Mesa · Puesto B";
            table.transform.position=new Vector3(side*7.1f,.78f,-4.25f); table.transform.localScale=new Vector3(3.15f,.16f,1.45f); table.GetComponent<Renderer>().sharedMaterial=desk;
            for(int leg=-1;leg<=1;leg+=2) Part("Pata de mesa",table.transform,new Vector3(leg*1.38f,-.43f,leg*.42f),new Vector3(.12f,.78f,.12f),metal);
        }
        BuildCageFrame();
        BuildRack("Bastidor · routers",-3.55f);
        BuildRack("Bastidor · switches",0f);
        BuildRack("Bastidor · paneles",3.55f);
    }

    static void BuildCageFrame()
    {
        float[] frontPosts={-5.55f,-1.35f,1.35f,5.55f};
        foreach(float x in frontPosts) Part("Jaula · poste frontal",null,new Vector3(x,1.8f,.48f),new Vector3(.09f,3.6f,.09f),metal);
        foreach(float z in new[]{.48f,5.35f})
        {
            Part("Jaula · dintel",null,new Vector3(0,3.58f,z),new Vector3(11.1f,.1f,.1f),metal);
            Part("Jaula · zócalo",null,new Vector3(0,.08f,z),new Vector3(11.1f,.1f,.1f),metal);
            bool front=Mathf.Approximately(z,.48f);
            for(float x=-5.35f;x<=5.35f;x+=.34f)
            {
                if(front && Mathf.Abs(x)<1.5f) continue;
                Part("Malla metálica",null,new Vector3(x,1.82f,z),new Vector3(.018f,3.35f,.018f),cageMesh);
            }
            for(float y=.3f;y<=3.4f;y+=.42f)
            {
                if(front)
                {
                    Part("Malla metálica",null,new Vector3(-3.45f,y,z),new Vector3(3.8f,.018f,.018f),cageMesh);
                    Part("Malla metálica",null,new Vector3(3.45f,y,z),new Vector3(3.8f,.018f,.018f),cageMesh);
                }
                else Part("Malla metálica",null,new Vector3(0,y,z),new Vector3(11f,.018f,.018f),cageMesh);
            }
        }
        foreach(float x in new[]{-5.55f,5.55f})
        {
            for(float z=.65f;z<=5.2f;z+=.34f) Part("Malla lateral",null,new Vector3(x,1.82f,z),new Vector3(.018f,3.35f,.018f),cageMesh);
            for(float y=.3f;y<=3.4f;y+=.42f) Part("Malla lateral",null,new Vector3(x,y,2.9f),new Vector3(.018f,.018f,4.85f),cageMesh);
        }
        for(float x=-5.35f;x<=5.35f;x+=.34f) Part("Malla posterior",null,new Vector3(x,1.82f,5.35f),new Vector3(.018f,3.35f,.018f),cageMesh);
        HazardMarking();
    }
    static void HazardMarking()
    {
        for(int i=0;i<28;i++)
        {
            float x=-5.45f+i*.4f; Material stripe=i%2==0?accent:darkDevice;
            Part("Señal de seguridad · frente",null,new Vector3(x,.012f,-.12f),new Vector3(.38f,.02f,.16f),stripe);
            Part("Señal de seguridad · fondo",null,new Vector3(x,.012f,5.95f),new Vector3(.38f,.02f,.16f),stripe);
        }
        for(int i=0;i<15;i++)
        {
            float z=.15f+i*.4f; Material stripe=i%2==0?accent:darkDevice;
            Part("Señal de seguridad · lateral",null,new Vector3(-5.7f,.012f,z),new Vector3(.16f,.02f,.38f),stripe);
            Part("Señal de seguridad · lateral",null,new Vector3(5.7f,.012f,z),new Vector3(.16f,.02f,.38f),stripe);
        }
    }
    static void BuildRack(string name,float x)
    {
        var rack=new GameObject(name); rack.transform.position=new Vector3(x,0,3.2f);
        foreach(float localX in new[]{-.78f,.78f}) foreach(float localZ in new[]{-.52f,.52f})
            Part("Rack · montante",rack.transform,new Vector3(localX,1.8f,localZ),new Vector3(.065f,3.55f,.065f),metal);
        foreach(float y in new[]{.18f,.48f,1.55f,2.55f,3.4f}) foreach(float localZ in new[]{-.52f,.52f})
            Part("Rack · travesaño",rack.transform,new Vector3(0,y,localZ),new Vector3(1.58f,.065f,.065f),metal);
        for(float y=.5f;y<3.35f;y+=.27f)
        {
            Part("Rack · guía de montaje",rack.transform,new Vector3(-.68f,y,-.49f),new Vector3(.03f,.025f,.025f),accent);
            Part("Rack · guía de montaje",rack.transform,new Vector3(.68f,y,-.49f),new Vector3(.03f,.025f,.025f),accent);
        }
    }
    static void Device(string objectName,NetworkDeviceType type,string label,string description,string asset,Vector3 position,Material fallback)
    {
        var root=new GameObject(objectName); root.transform.position=position;
        var source=string.IsNullOrEmpty(asset)?null:AssetDatabase.LoadAssetAtPath<GameObject>(asset);
        if(source)
        {
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);
            model.transform.localPosition=Vector3.zero; model.transform.localRotation=Quaternion.Euler(0,180,0);
            float modelScale=type==NetworkDeviceType.Router ? .42f : type==NetworkDeviceType.PatchPanel ? .8f : .65f;
            model.transform.localScale=Vector3.one*modelScale;
        }
        else if(type==NetworkDeviceType.Computer)
        {
            Part("Monitor",root.transform,new Vector3(0,.28f,0),new Vector3(.82f,.52f,.1f),fallback);
            Part("Pantalla",root.transform,new Vector3(0,.29f,-.055f),new Vector3(.68f,.38f,.012f),screen);
            Part("Base monitor",root.transform,new Vector3(0,-.08f,0),new Vector3(.38f,.08f,.22f),fallback);
            Part("Teclado",root.transform,new Vector3(0,-.37f,-.3f),new Vector3(.65f,.035f,.22f),fallback);
        }
        var collider=root.AddComponent<BoxCollider>(); collider.center=new Vector3(0,.03f,0);
        collider.size=type==NetworkDeviceType.Router ? new Vector3(.95f,.5f,.62f) : new Vector3(1.35f,.7f,.8f);
        var interact=root.AddComponent<NetworkLabInteractable>(); interact.deviceType=type; interact.displayName=label; interact.description=description;
        var point=new GameObject("Punto de interacción"); point.transform.SetParent(root.transform,false); point.transform.localPosition=new Vector3(0,0,-1.25f); interact.interactionPoint=point.transform;
        if(type==NetworkDeviceType.Computer) MakeWorldLabel(label=="Puesto A"?"PC0 · PUESTO A":"PC2 · PUESTO B",position+new Vector3(0,.58f,-.2f),.1f);
    }
    static void MakeWorldLabel(string text,Vector3 position,float size)
    {
        var label=new GameObject("Rótulo · "+text); label.transform.position=position; label.transform.rotation=Quaternion.Euler(0,180,0);
        var mesh=label.AddComponent<TextMesh>(); mesh.text=text; mesh.anchor=TextAnchor.MiddleCenter; mesh.alignment=TextAlignment.Center;
        mesh.characterSize=size; mesh.fontSize=72; mesh.fontStyle=FontStyle.Bold; mesh.color=Color.white;
        Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if(font) mesh.font=font;
    }
    static void Wall(string name,Vector3 position,Vector3 size,Material material)
    { var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.position=position;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=material; }
    static void Part(string name,Transform parent,Vector3 position,Vector3 scale,Material material)
    {
        var p=GameObject.CreatePrimitive(PrimitiveType.Cube); p.name=name;
        if(parent) { p.transform.SetParent(parent,false); p.transform.localPosition=position; } else p.transform.position=position;
        p.transform.localScale=scale; var collider=p.GetComponent<Collider>(); if(collider) Object.DestroyImmediate(collider);
        var renderer=p.GetComponent<Renderer>(); if(renderer&&material) renderer.sharedMaterial=material;
    }
    static Material Mat(string name,Color color)
    {
        string path=$"Assets/Materials/{name}.mat"; var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material) { material=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); material.name=name; AssetDatabase.CreateAsset(material,path); }
        material.color=color; EditorUtility.SetDirty(material); return material;
    }
}

