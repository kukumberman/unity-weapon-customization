using System.Collections.Generic;
using UnityEngine;

public class MaterialManager : MonoBehaviour
{
    [SerializeField]
    private bool _overrideMaterial;

    [SerializeField]
    private List<Material> _materials;

    private Dictionary<string, Material> _materialDict = new();

    private void Awake()
    {
        SetupMaterialCollection();
    }

    private void SetupMaterialCollection()
    {
        for (int i = 0; i < _materials.Count; i++)
        {
            var material = _materials[i];

            var anotherName = material.name.Replace("_", "/").Replace("Bullshit-", "");

            _materialDict.Add(anotherName, material);
        }
    }

    public void TryFixMaterial(GameObject root)
    {
        if (!_overrideMaterial)
        {
            return;
        }

        if (_materials.Count == 0)
        {
            return;
        }

        var renderers = root.GetComponentsInChildren<MeshRenderer>(true);

        var sharedMaterials = new List<Material>();

        foreach (var rend in renderers)
        {
            sharedMaterials.Clear();

            rend.GetSharedMaterials(sharedMaterials);

            foreach (var m in sharedMaterials)
            {
                if (_materialDict.TryGetValue(m.shader.name, out var customMaterial))
                {
                    m.shader = customMaterial.shader;
                }
            }
        }
    }
}
