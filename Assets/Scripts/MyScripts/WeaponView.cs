using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class WeaponView : MonoBehaviour
{
    private MyWeaponRepository _weaponRepository;
    private AssetBundleManager _assetBundleManager;
    private MaterialManager _materialManager;

    private MyWeapon _weapon;

    private Dictionary<string, GameObject> _dict2 = new();

    public void Inject(
        MyWeaponRepository weaponRepository,
        AssetBundleManager assetBundleManager,
        MaterialManager materialManager
    )
    {
        _weaponRepository = weaponRepository;
        _assetBundleManager = assetBundleManager;
        _materialManager = materialManager;
    }

    public GameObject Spawn(MyWeapon weapon)
    {
        _weapon = weapon;

        var dict = weapon.Items.ToDictionary(x => x.Id, x => x);

        var root = weapon.Items[0];
        var rootInstance = SpawnWeaponRoot(root.StaticId);

        _dict2.Add(root.Id, rootInstance);

        for (int i = 1; i < weapon.Items.Count; i++)
        {
            var part = weapon.Items[i];

            AttachWeaponPart(part);
        }

        return rootInstance;
    }

    public void Clear()
    {
        if (_weapon != null)
        {
            for (int i = _weapon.Items.Count - 1; i >= 0; i--)
            {
                var id = _weapon.Items[i].Id;

                if (_dict2.TryGetValue(id, out var instance))
                {
                    Destroy(instance.gameObject);
                }
                else
                {
                    Debug.LogWarning($"Not found - {id}");
                }
            }

            _weapon = null;
        }

        _dict2.Clear();
    }

    public GameObject GetRootInstance()
    {
        if (_weapon == null)
        {
            return null;
        }

        if (_weapon.Items.Count == 0)
        {
            return null;
        }

        var root = _weapon.Items[0];
        return GetBone(root.Id);
    }

    public GameObject GetBone(string id)
    {
        if (_dict2.TryGetValue(id, out var bone))
        {
            return bone;
        }

        return null;
    }

    public void AttachWeaponPart(MyWeaponPart part)
    {
        var parent = _dict2[part.ParentId];

        var slot = UnityTransformUtility.FindChildByNameRecursive(parent.transform, part.SlotName);

        if (slot == null)
        {
            Debug.LogWarning($"Slot '{part.SlotName}' not found", parent.transform);
            return;
        }

        var instance = SpawnWeaponPart(part.StaticId);

        _dict2.Add(part.Id, instance);

        instance.transform.SetParent(slot.transform);

        if (instance.TryGetComponent<ModPlacer>(out var component))
        {
            instance.transform.localPosition = component.ModPosition;
            instance.transform.localRotation = Quaternion.Euler(component.ModRotation);
            instance.transform.localScale = component.ModScale;
        }
        else
        {
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            instance.transform.localScale = Vector3.one;
        }
    }

    public void RemoveChildrens(HashSet<string> childrenIds)
    {
        foreach (var id in childrenIds)
        {
            var removed = _dict2.Remove(id, out var instance);
            Debug.Assert(removed);

            if (removed)
            {
                instance.transform.SetParent(null);
                Destroy(instance.gameObject);
            }
        }
    }

    private GameObject SpawnWeaponRoot(string staticId)
    {
        var instance = SpawnWeaponPart(staticId);

        if (instance.TryGetComponent<WeaponPrefab>(out var weapon))
        {
            var objectInstance = Instantiate(weapon.WeaponObject);

            _materialManager.TryFixMaterial(objectInstance);

            objectInstance.transform.SetParent(instance.transform);
            objectInstance.transform.ResetTransform();
        }
        else
        {
            Debug.LogError("Root is not a weapon");
            return null;
        }

        return instance;
    }

    private GameObject SpawnWeaponPart(string staticId)
    {
        if (!_weaponRepository.TryGetItem(staticId, out var obj))
        {
            Debug.LogError("id not found");
            return null;
        }

        var props = obj._props;

        var bundleName = props.Prefab.path;

        var bundle = _assetBundleManager.LoadAssetBundle(bundleName);

        var assetName = Path.GetFileNameWithoutExtension(bundle.name);

        var prefab = bundle.LoadAsset<GameObject>(assetName);

        if (prefab == null)
        {
            var fixedName = FixAssetName(bundle, assetName);
            if (fixedName != null)
            {
                prefab = bundle.LoadAsset<GameObject>(fixedName);
            }
        }

        if (prefab == null)
        {
            var names = bundle.GetAllAssetNames();

            Debug.LogError("Prefab not found in bundle");
            Debug.Log(assetName);
            Debug.Log(bundle.name);
            Debug.Log($"This bundle have {names.Length} assets");

            foreach (var str in names)
            {
                Debug.Log(str);
            }

            return null;
        }

        var instance = Instantiate(prefab);

        _materialManager.TryFixMaterial(instance);

        return instance;
    }

    private static string FixAssetName(AssetBundle bundle, string assetName)
    {
        var assetShortName = Path.GetFileNameWithoutExtension(assetName).ToLower();

        var names = bundle.GetAllAssetNames();

        foreach (var name in names)
        {
            var shortName = Path.GetFileNameWithoutExtension(name).ToLower();

            if (assetShortName == shortName)
            {
                return name;
            }
        }

        Debug.LogError($"'{assetName}' not found in AssetBundle '{bundle.name}' ");

        return null;
    }
}
