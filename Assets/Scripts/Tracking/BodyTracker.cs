using UnityEngine;

public class BodyTracker : MonoBehaviour
{
    [SerializeField] private string targetLayer = "RenderOnly";

    private int layer;

    void Awake()
    {
        layer = LayerMask.NameToLayer(targetLayer);
    }

    void OnTransformChildrenChanged()
    {
        foreach (Transform child in transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;

        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}