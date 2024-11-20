using System.Collections.Generic;
using UnityEngine;

public class MaterialManager : MonoBehaviour
{
    [SerializeField]
    private bool _overrideMaterial;

    [SerializeField]
    private List<Material> _materials;

    [SerializeField]
    private Material _fallbackMaterial;

    private Dictionary<string, Material> _materialDict = new();

    private string _customMaterialPrefix = "Bullshit-";

    private void Awake()
    {
        SetupMaterialCollection();
    }

    private void SetupMaterialCollection()
    {
        for (int i = 0; i < _materials.Count; i++)
        {
            var material = _materials[i];

            var anotherName = material.name.Replace("_", "/").Replace(_customMaterialPrefix, "");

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
                var shaderName = m.shader.name;

                if (_materialDict.TryGetValue(shaderName, out var customMaterial))
                {
                    m.shader = customMaterial.shader;

                    continue;
                }

                if (_fallbackMaterial != null && !shaderName.Contains(_customMaterialPrefix))
                {
                    m.shader = _fallbackMaterial.shader;
                }
            }
        }
    }
}
