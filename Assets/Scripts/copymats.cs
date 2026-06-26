using UnityEditor;
using UnityEngine;

public class CopyMaterials : EditorWindow
{
    private Transform sourceRoot;
    private Transform targetRoot;

    [MenuItem("Tools/Copy Materials Between Hierarchies")]
    public static void ShowWindow()
    {
        GetWindow<CopyMaterials>("Copy Materials");
    }

    private void OnGUI()
    {
        GUILayout.Label("Copy Materials", EditorStyles.boldLabel);

        sourceRoot = (Transform)EditorGUILayout.ObjectField(
            "Source (Original OBJ)",
            sourceRoot,
            typeof(Transform),
            true);

        targetRoot = (Transform)EditorGUILayout.ObjectField(
            "Target (Optimized FBX)",
            targetRoot,
            typeof(Transform),
            true);

        if (GUILayout.Button("Copy Materials"))
        {
            if (sourceRoot != null && targetRoot != null)
            {
                CopyRecursive(sourceRoot, targetRoot);
                Debug.Log("Finished copying materials.");
            }
        }
    }

    private void CopyRecursive(Transform source, Transform target)
    {
        MeshRenderer sourceRenderer = source.GetComponent<MeshRenderer>();
        MeshRenderer targetRenderer = target.GetComponent<MeshRenderer>();

        if (sourceRenderer != null && targetRenderer != null)
        {
            Undo.RecordObject(targetRenderer, "Copy Materials");
            targetRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
            EditorUtility.SetDirty(targetRenderer);
        }

        if (source.childCount != target.childCount)
        {
            Debug.LogWarning($"Child count mismatch: {source.name}");
            return;
        }

        for (int i = 0; i < source.childCount; i++)
        {
            CopyRecursive(source.GetChild(i), target.GetChild(i));
        }
    }
}