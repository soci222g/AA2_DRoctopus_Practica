using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SpidermanSceneBuilder
{
    private const string MenuPath = "AA2_Octopus/Añadir Spider-Man";
    private const string MaterialFolder = "Assets/AA2_Octopus/Materials";

    private static readonly Vector3 PointAPosition = new Vector3(-4f, 1f, 1.5f);
    private static readonly Vector3 PointBPosition = new Vector3(4f, 1f, 1.5f);


    [MenuItem(MenuPath, true)]
    static bool CanAddSpiderman()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem(MenuPath)]
    public static void AddSpiderman()
    {
        if (!CanAddSpiderman()) return;

        SpidermanController existing = Object.FindFirstObjectByType<SpidermanController>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            Debug.Log("[SpidermanSceneBuilder] La escena ya tiene un Spider-Man: " + existing.name, existing);
            return;
        }

        CreateFolders();
        Material material = CreateMaterial("M_Blockout_Spiderman", new Color(0.8f, 0.05f, 0.05f));

        // todo en un solo grupo para deshacerlo con un unico Ctrl+Z
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Añadir Spider-Man");
        int undoGroup = Undo.GetCurrentGroup();

        // los puntos van en la raiz: si fueran hijos se moverian con la capsula
        Transform pointA = CreatePoint("Spiderman_PointA", PointAPosition);
        Transform pointB = CreatePoint("Spiderman_PointB", PointBPosition);
        GameObject spiderman = CreateCapsule(material, pointA, pointB);

        Selection.activeGameObject = spiderman;
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(spiderman.scene);

        Debug.Log("[SpidermanSceneBuilder] Spider-Man añadido a la escena. Guarda la escena para conservarlo.", spiderman);
    }

    static void CreateFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/AA2_Octopus")) AssetDatabase.CreateFolder("Assets", "AA2_Octopus");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/AA2_Octopus", "Materials");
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

    static Transform CreatePoint(string pointName, Vector3 position)
    {
        GameObject point = new GameObject(pointName);
        point.transform.position = position;
        Undo.RegisterCreatedObjectUndo(point, "Crear " + pointName);

        return point.transform;
    }

    static GameObject CreateCapsule(Material material, Transform pointA, Transform pointB)
    {
        GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        capsule.name = "Spiderman";
        capsule.transform.position = pointA.position;
        capsule.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(capsule.GetComponent<Collider>());

        SpidermanController controller = capsule.AddComponent<SpidermanController>();
        controller.pointA = pointA;
        controller.pointB = pointB;

        Undo.RegisterCreatedObjectUndo(capsule, "Crear Spiderman");

        return capsule;
    }
}
