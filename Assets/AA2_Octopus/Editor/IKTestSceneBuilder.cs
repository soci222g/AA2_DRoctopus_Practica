using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class IKTestSceneBuilder
{
    private const string SceneFolder = "Assets/AA2_Octopus/Scenes";
    private const string MaterialFolder = "Assets/AA2_Octopus/Materials";
    private const string ScenePath = SceneFolder + "/IKTestScene.unity";
    private const string RendererPath = "Assets/AA2_Octopus/Settings/IK3DRenderer.asset";


    [MenuItem("AA2_Octopus/Crear escena de prueba IK")]
    public static void CreateScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CreateFolders();

        Material floorMaterial = CreateMaterial("M_Blockout_Floor", new Color(0.6f, 0.6f, 0.6f));
        Material baseMaterial = CreateMaterial("M_Blockout_Base", new Color(0.3f, 0.3f, 0.35f));
        Material jointMaterial = CreateMaterial("M_Blockout_Joint", new Color(0.2f, 0.4f, 0.9f));
        Material tipMaterial = CreateMaterial("M_Blockout_Tip", new Color(0.9f, 0.2f, 0.2f));
        Material targetMaterial = CreateMaterial("M_Blockout_Target", Color.yellow);

        Material wallMaterial = CreateMaterial("M_Blockout_Wall", new Color(0.75f, 0.75f, 0.7f));
        Material propMaterial = CreateMaterial("M_Blockout_Prop", new Color(0.8f, 0.55f, 0.3f));

        int rendererIndex = SetupRenderer3D();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupCamera(rendererIndex);
        SetupLight();
        CreateFloor(floorMaterial);
        CreateEnvironment(wallMaterial, propMaterial);

        RobotArmIKController armA = CreateArm("Arm_A", new Vector3(-2.5f, 0f, 0f),
            new List<MyVector3> { MyVector3.UnitY, MyVector3.UnitZ, MyVector3.UnitZ, MyVector3.UnitX },
            1.0f, baseMaterial, jointMaterial, tipMaterial);

        RobotArmIKController armB = CreateArm("Arm_B", new Vector3(2.5f, 0f, 0f),
            new List<MyVector3> { MyVector3.UnitY, MyVector3.UnitZ, MyVector3.UnitX, MyVector3.UnitZ, MyVector3.UnitX, MyVector3.UnitZ },
            0.7f, baseMaterial, jointMaterial, tipMaterial);

        Transform targetA = CreateTarget("Target_A", new Vector3(-1.5f, 2f, 1.5f), targetMaterial);
        Transform targetB = CreateTarget("Target_B", new Vector3(3.5f, 1.5f, 1.5f), targetMaterial);

        armA.target = targetA;
        armB.target = targetB;

        GameObject controls = new GameObject("IKTestControls");
        IKTargetMover mover = controls.AddComponent<IKTargetMover>();
        mover._targets = new List<Transform> { targetA, targetB };
        mover._arms = new List<RobotArmIKController> { armA, armB };

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.in2DMode = false;

        Debug.Log("[IKTestSceneBuilder] Escena creada en " + ScenePath);
    }

    static void CreateFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/AA2_Octopus")) AssetDatabase.CreateFolder("Assets", "AA2_Octopus");
        if (!AssetDatabase.IsValidFolder(SceneFolder)) AssetDatabase.CreateFolder("Assets/AA2_Octopus", "Scenes");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/AA2_Octopus", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/AA2_Octopus/Settings")) AssetDatabase.CreateFolder("Assets/AA2_Octopus", "Settings");
    }

    static Material CreateMaterial(string materialName, Color color)
    {
        string path = MaterialFolder + "/" + materialName + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);

        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static int SetupRenderer3D()
    {
        UniversalRenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline == null) return -1;

        UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (rendererData == null)
        {
            rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, RendererPath);
        }

        SerializedObject serializedPipeline = new SerializedObject(pipeline);
        SerializedProperty list = serializedPipeline.FindProperty("m_RendererDataList");

        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == rendererData) return i;
        }

        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = rendererData;
        serializedPipeline.ApplyModifiedProperties();
        EditorUtility.SetDirty(pipeline);

        return list.arraySize - 1;
    }

    static void SetupCamera(int rendererIndex)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = false;
        camera.fieldOfView = 60f;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.transform.position = new Vector3(0f, 5f, -10f);
        camera.transform.rotation = Quaternion.Euler(22f, 0f, 0f);

        cameraObject.AddComponent<AudioListener>();

        UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
        if (rendererIndex >= 0) cameraData.SetRenderer(rendererIndex);
    }

    static void SetupLight()
    {
        GameObject lightObject = new GameObject("Directional Light");
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.7f, 0.75f, 0.85f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.25f, 0.25f, 0.25f);
    }

    static void CreateEnvironment(Material wallMaterial, Material propMaterial)
    {
        GameObject environment = new GameObject("Environment");

        CreateBlock(environment.transform, "Wall_Back", new Vector3(0f, 1.5f, 10f), new Vector3(20f, 3f, 0.5f), wallMaterial);
        CreateBlock(environment.transform, "Wall_Left", new Vector3(-10f, 1.5f, 0f), new Vector3(0.5f, 3f, 20f), wallMaterial);
        CreateBlock(environment.transform, "Wall_Right", new Vector3(10f, 1.5f, 0f), new Vector3(0.5f, 3f, 20f), wallMaterial);

        CreateBlock(environment.transform, "Platform_A", new Vector3(-2.5f, 0.1f, 3f), new Vector3(1.5f, 0.2f, 1.5f), propMaterial);
        CreateBlock(environment.transform, "Platform_B", new Vector3(2.5f, 0.1f, 3f), new Vector3(1.5f, 0.2f, 1.5f), propMaterial);
        CreateBlock(environment.transform, "Crate_1", new Vector3(-5f, 0.4f, 2f), new Vector3(0.8f, 0.8f, 0.8f), propMaterial);
        CreateBlock(environment.transform, "Crate_2", new Vector3(5f, 0.4f, 2f), new Vector3(0.8f, 0.8f, 0.8f), propMaterial);
        CreateBlock(environment.transform, "Column", new Vector3(0f, 1.5f, 5f), new Vector3(0.6f, 3f, 0.6f), wallMaterial);
    }

    static void CreateBlock(Transform parent, string blockName, Vector3 position, Vector3 scale, Material material)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = blockName;
        block.transform.SetParent(parent);
        block.transform.position = position;
        block.transform.localScale = scale;
        block.GetComponent<Renderer>().sharedMaterial = material;
    }

    static void CreateFloor(Material material)
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(2f, 1f, 2f);
        floor.isStatic = true;
        floor.GetComponent<Renderer>().sharedMaterial = material;
    }

    static RobotArmIKController CreateArm(string armName, Vector3 basePosition, List<MyVector3> axes, float linkLength,
                                          Material baseMaterial, Material jointMaterial, Material tipMaterial)
    {
        GameObject root = new GameObject(armName);
        root.transform.position = basePosition;

        GameObject armBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        armBase.name = "Base";
        armBase.transform.SetParent(root.transform);
        armBase.transform.position = basePosition + new Vector3(0f, 0.25f, 0f);
        armBase.transform.localScale = new Vector3(1f, 0.5f, 1f);
        armBase.GetComponent<Renderer>().sharedMaterial = baseMaterial;
        Object.DestroyImmediate(armBase.GetComponent<Collider>());

        List<Transform> joints = new List<Transform>();
        List<float> minDegrees = new List<float>();
        List<float> maxDegrees = new List<float>();

        for (int i = 0; i <= axes.Count; i++)
        {
            bool isTip = i == axes.Count;

            GameObject joint = GameObject.CreatePrimitive(isTip ? PrimitiveType.Cube : PrimitiveType.Sphere);
            joint.name = isTip ? "Tip" : "Joint_" + i;
            joint.transform.SetParent(root.transform);
            joint.transform.position = basePosition + new Vector3(0f, 0.5f + i * linkLength, 0f);
            joint.transform.localScale = isTip ? new Vector3(0.25f, 0.25f, 0.25f) : new Vector3(0.35f, 0.35f, 0.35f);
            joint.GetComponent<Renderer>().sharedMaterial = isTip ? tipMaterial : jointMaterial;
            Object.DestroyImmediate(joint.GetComponent<Collider>());

            joints.Add(joint.transform);

            if (!isTip)
            {
                bool isYaw = axes[i].y > 0.5f;
                minDegrees.Add(isYaw ? -180f : -120f);
                maxDegrees.Add(isYaw ? 180f : 120f);
            }
        }

        RobotArmIKController arm = root.AddComponent<RobotArmIKController>();
        arm._joints = joints;
        arm.localAxes = axes;
        arm.minDegrees = minDegrees;
        arm.maxDegrees = maxDegrees;

        return arm;
    }

    static Transform CreateTarget(string targetName, Vector3 position, Material material)
    {
        GameObject target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        target.name = targetName;
        target.transform.position = position;
        target.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
        target.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(target.GetComponent<Collider>());

        return target.transform;
    }
}
