using System.Collections.Generic;
using UnityEngine;

// Runtime assets belong to one generation, never to imported project assets.
public sealed class VoidMapGeneratedResources : MonoBehaviour
{
    [SerializeField, HideInInspector] List<Object> owned = new List<Object>();

    public T Own<T>(T asset) where T : Object
    {
        if (asset) owned.Add(asset);
        return asset;
    }

    void OnDestroy()
    {
        foreach (var asset in owned)
        {
            if (!asset) continue;
            if (Application.isPlaying) Destroy(asset); else DestroyImmediate(asset);
        }
        owned.Clear();
    }
}
