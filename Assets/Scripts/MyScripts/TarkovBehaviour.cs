using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EFT.InventoryLogic;
using EFT.UI.WeaponModding;
using Newtonsoft.Json;
using UnityEngine;

public class TarkovBehaviour : MonoBehaviour
{
    private enum SpawnType
    {
        None,
        RootId,
        PresetId,
        TextAsset,
    }

    public event Action OnDataLoaded;
    public event Action<MyWeapon> OnWeaponSpawned;
    public event Action<MyWeaponPart> OnWeaponPartSpawned;
    public event Action<HashSet<string>> OnWeaponPartRemoved;
    public event Action OnCleared;

    [SerializeField]
    private string _configFileInEditor;

    [SerializeField]
    private string _configFile;

    [SerializeField]
    private bool _spawnWeapon;

    [SerializeField]
    private SpawnType _spawnType;

    [SerializeField]
    private string _weaponPresetId;

    [SerializeField]
    private string _weaponRootId;

    [SerializeField]
    private TextAsset _textAsset;

    [SerializeField]
    private WeaponPreview _weaponPreview;

    [SerializeField]
    private float WeaponRotationSpeed = 3f;

    [SerializeField]
    private MaterialManager _materialManager;

    [SerializeField]
    private WeaponIconGenerator _iconGenerator;

    private AssetBundleManifest _manifest;
    private CustomManifest _customManifest;
    private Dictionary<string, AssetBundle> _bundleCache = new();

    private GameConfig _gameConfig;
    private MyWeaponRepository _weaponRepository;
    private WeaponHashService _hashService;
    private WeaponSizeService _sizeService;

    private Dictionary<string, GameObject> _dict2 = new();

    private MyWeapon _myWeapon;

    public MyWeaponRepository WeaponRepository => _weaponRepository;
    public GeneralSettings Settings { get; private set; }
    public ILocalizationProvider LocalizationProvider { get; private set; }
    public bool IsLoaded { get; private set; }
    public MyWeapon Weapon => _myWeapon;
    public string ConfigDirectory { get; private set; }

    private void Start()
    {
        LoadRequired();

        if (_weaponRepository == null)
        {
            return;
        }

        if (_spawnType == SpawnType.PresetId)
        {
            var preset = _weaponRepository.GetWeaponPresetById(_weaponPresetId);
            var weapon = MyWeaponRepository.ConvertPresetToWeapon(preset);
            CreateNewWeapon(weapon);
        }

        if (_spawnType == SpawnType.TextAsset)
        {
            var weapon = new MyWeapon();
            weapon.Items = JsonConvert.DeserializeObject<List<MyWeaponPart>>(_textAsset.text);
            CreateNewWeapon(weapon);
        }

        if (_spawnType == SpawnType.RootId)
        {
            CreateNewWeapon(_weaponRootId);
        }
    }

    private void OnDestroy()
    {
        UnloadAndClearBundleCache();
    }

    private void Update()
    {
        if (Input.GetKey(KeyCode.RightArrow))
        {
            this._weaponPreview.Rotate(WeaponRotationSpeed * Time.deltaTime, 0f, -30f, 30f);
        }
        else if (Input.GetKey(KeyCode.LeftArrow))
        {
            this._weaponPreview.Rotate(-WeaponRotationSpeed * Time.deltaTime, 0f, -30f, 30f);
        }
    }

    private void LoadRequired()
    {
        var stopwatch = new System.Diagnostics.Stopwatch();
        stopwatch.Start();

        try
        {
            LoadDatabaseJson();
            Debug.LogFormat("Database loaded in {0:F0} ms", stopwatch.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }

        stopwatch.Restart();
        Settings = LoadSettings();
        Debug.LogFormat("User settings loaded in {0:F0} ms", stopwatch.Elapsed.TotalMilliseconds);

        stopwatch.Stop();

        FinishLoading();
    }

    private void FinishLoading()
    {
        IsLoaded = true;

        OnDataLoaded?.Invoke();
    }

    private void LoadDatabaseJson()
    {
        ConfigDirectory = Application.streamingAssetsPath;

        var configFile = Application.isEditor ? _configFileInEditor : _configFile;
        var json = File.ReadAllText(Path.Combine(ConfigDirectory, configFile));
        _gameConfig = JsonConvert.DeserializeObject<GameConfig>(json);

        LoadBundleManifest();

        var provider = GetDatabaseProvider(_gameConfig);

        LocalizationProvider = provider.GetLocalizationProvider();
        LocalizationProvider.ReadSync();

        _weaponRepository = new MyWeaponRepository(provider);
        _weaponRepository.Create();

        _hashService = new WeaponHashService(_weaponRepository);
        _sizeService = new WeaponSizeService(_weaponRepository);
    }

    private void LoadBundleManifest()
    {
        // csharpier-ignore
        string[] fileNames = new string[]
        {
            "Windows",
            "Windows.json",
        };

        string GetManifestPath(int index)
        {
            return Path.Combine(_gameConfig.AssetsDirectory, fileNames[index]);
        }

        var manifestPath = GetManifestPath(0);

        if (File.Exists(manifestPath))
        {
            var manifestBundle = AssetBundle.LoadFromFile(manifestPath);
            _manifest = manifestBundle.LoadAsset<AssetBundleManifest>("AssetBundleManifest");
            return;
        }

        manifestPath = GetManifestPath(1);

        if (File.Exists(manifestPath))
        {
            var json = File.ReadAllText(manifestPath);

            _customManifest = new CustomManifest();
            _customManifest.FromJson(json);

            return;
        }

        throw new FileNotFoundException("Manifest not found");
    }

    private void SpawnWeapon(MyWeapon weapon)
    {
        var dict = weapon.Items.ToDictionary(x => x.Id, x => x);

        var root = weapon.Items[0];
        var rootInstance = SpawnWeaponRoot(root.StaticId);

        _dict2.Add(root.Id, rootInstance);

        for (int i = 1; i < weapon.Items.Count; i++)
        {
            var part = weapon.Items[i];

            AttachWeaponPart(part);
        }

        UpdateIcon();
    }

    public void UpdateIcon()
    {
        if (_myWeapon == null || _myWeapon.Items.Count == 0)
        {
            _iconGenerator.HideIcon();
            return;
        }

        var root = _myWeapon.Items[0];

        if (!_dict2.TryGetValue(root.Id, out var rootInstance))
        {
            _iconGenerator.HideIcon();
            return;
        }

        var hash = _hashService.ComputeHash(_myWeapon);
        var isMissingVitalParts = _hashService.WeaponHasMissingVitalParts(_myWeapon);

        var gridSize = _sizeService.CalculateSize(_myWeapon);

        var stopwatch = new System.Diagnostics.Stopwatch();
        stopwatch.Start();

        _iconGenerator.ApplyIcon(rootInstance, gridSize, hash, isMissingVitalParts);

        stopwatch.Stop();

        var ms = stopwatch.Elapsed.TotalMilliseconds;
        Debug.LogFormat("Generated weapon icon in {0} ms", ms);
    }

    private GameObject SpawnWeaponRoot(string staticId)
    {
        var instance = SpawnWeaponPart(staticId);

        _weaponPreview.method_5(instance, new Vector3(0f, -90f, 0f));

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

    private void AttachWeaponPart(MyWeaponPart part)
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

    private GameObject SpawnWeaponPart(string staticId)
    {
        if (!_weaponRepository.TryGetItem(staticId, out var obj))
        {
            Debug.LogError("id not found");
            return null;
        }

        var props = obj._props;

        var bundleName = props.Prefab.path;

        var path = Path.Combine(_gameConfig.AssetsDirectory, bundleName);

        if (_bundleCache.TryGetValue(bundleName, out var bundle))
        {
            // loaded from cache
        }
        else
        {
            bundle = AssetBundle.LoadFromFile(path);
            _bundleCache.Add(bundle.name, bundle);

            TryLoadDependencies(bundle.name);
        }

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

    private void TryLoadDependencies(string assetBundleName)
    {
        string[] deps = null;

        if (_manifest != null)
        {
            deps = _manifest.GetAllDependencies(assetBundleName);
        }
        else if (_customManifest != null)
        {
            deps = _customManifest.GetAllDependencies(assetBundleName);
        }

        foreach (var name in deps)
        {
            if (_bundleCache.ContainsKey(name))
            {
                continue;
            }

            var path = Path.Combine(_gameConfig.AssetsDirectory, name);
            var bundle = AssetBundle.LoadFromFile(path);
            _bundleCache.Add(bundle.name, bundle);
        }
    }

    private MyWeapon GenerateEmptyWeaponWithRoot(string weaponId)
    {
        var root = new MyWeaponPart
        {
            Id = GenerateId(),
            ParentId = "",
            SlotName = "",
            StaticId = weaponId,
        };

        var weapon = new MyWeapon();

        weapon.Items.Add(root);

        return weapon;
    }

    public GameObject GetBone(string id)
    {
        if (_dict2.TryGetValue(id, out var bone))
        {
            return bone;
        }

        return null;
    }

    public void CreateNewWeapon(string weaponId)
    {
        var weapon = GenerateEmptyWeaponWithRoot(weaponId);

        CreateNewWeapon(weapon);
    }

    public void CreateNewWeapon(MyWeapon weapon)
    {
        ClearWeapon();

        if (!Settings.KeepBundleCacheInMemory)
        {
            UnloadAndClearBundleCache();
        }

        _myWeapon = new MyWeapon
        {
            Id = weapon.Id,
            PresetName = weapon.PresetName,
            Items = new List<MyWeaponPart>(weapon.Items),
        };

        // todo: temporary solution for preset "5ddbbeac582ed30a6134e577"
        for (int i = _myWeapon.Items.Count - 1; i >= 0; i--)
        {
            if (_myWeapon.Items[i].SlotName == "cartridges")
            {
                _myWeapon.Items.RemoveAt(i);
            }
        }

        if (_spawnWeapon)
        {
            SpawnWeapon(_myWeapon);
        }

        OnWeaponSpawned?.Invoke(_myWeapon);
    }

    public void ClearWeaponAndCache()
    {
        ClearWeapon();

        UnloadAndClearBundleCache();
    }

    public void ClearWeapon()
    {
        if (_myWeapon != null)
        {
            for (int i = _myWeapon.Items.Count - 1; i >= 0; i--)
            {
                var id = _myWeapon.Items[i].Id;

                if (_dict2.TryGetValue(id, out var instance))
                {
                    Destroy(instance.gameObject);
                }
                else
                {
                    Debug.LogWarning($"Not found - {id}");
                }
            }

            _myWeapon = null;
        }

        _dict2.Clear();

        UpdateIcon();

        OnCleared?.Invoke();
    }

    private List<MyWeaponPart> GetChildsOf(MyWeaponPart part)
    {
        // todo: use dict instead of list

        var children = new List<MyWeaponPart>();

        var queue = new Queue<MyWeaponPart>();

        foreach (var node in _myWeapon.Items)
        {
            if (node.ParentId == part.Id)
            {
                queue.Enqueue(node);
                children.Add(node);
            }
        }

        while (queue.Count > 0)
        {
            var currentNode = queue.Dequeue();

            foreach (var node in _myWeapon.Items)
            {
                if (node.ParentId == currentNode.Id)
                {
                    queue.Enqueue(node);
                    children.Add(node);
                }
            }
        }

        return children;
    }

    public void RemoveModuleFromSlot(SlotView slot)
    {
        if (slot.SelectedId == null)
        {
            return;
        }

        var part = _myWeapon.Items.Find(x =>
            x.ParentId == slot.ParentId
            && x.StaticId == slot.SelectedId
            && x.SlotName == slot.SlotName
        );

        var children = GetChildsOf(part);

        children.Add(part);

        var childrenIds = children.Select(x => x.Id).ToHashSet();

        _myWeapon.Items.RemoveAll(x => childrenIds.Contains(x.Id));

        OnWeaponPartRemoved?.Invoke(childrenIds);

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

        slot.SelectedId = null;
    }

    public void AttachModuleToSlot(SlotView slot, string moduleStaticId)
    {
        if (slot.SelectedId != null)
        {
            RemoveModuleFromSlot(slot);
        }

        slot.SelectedId = moduleStaticId;

        var part = new MyWeaponPart
        {
            Id = GenerateId(),
            ParentId = slot.ParentId,
            SlotName = slot.SlotName,
            StaticId = moduleStaticId,
        };

        _myWeapon.Items.Add(part);

        AttachWeaponPart(part);

        OnWeaponPartSpawned?.Invoke(part);
    }

    private static string GenerateId()
    {
        return Guid.NewGuid().ToString();
    }

    private IDatabaseProvider GetDatabaseProvider(GameConfig config)
    {
        return config.DatabaseType switch
        {
            "JET" => new JetDatabaseProvider(config),
            "SPT" => new SptDatabaseProvider(config),
            _ => null,
        };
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

    private void UnloadAndClearBundleCache()
    {
        foreach (var bundle in _bundleCache.Values)
        {
            bundle.Unload(true);
        }

        _bundleCache.Clear();
    }

    private static readonly string UsetSettingsFileName = "UserSettings.json";

    private string GetUserSettingsFilePath()
    {
        return Path.Combine(Application.persistentDataPath, UsetSettingsFileName);
    }

    private GeneralSettings LoadSettings()
    {
        try
        {
            var path = GetUserSettingsFilePath();

            if (!File.Exists(path))
            {
                return new GeneralSettings();
            }

            var json = File.ReadAllText(path);

            return JsonConvert.DeserializeObject<GeneralSettings>(json);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }

        return new GeneralSettings();
    }

    public void SaveSettings()
    {
        var path = GetUserSettingsFilePath();

        var json = JsonConvert.SerializeObject(Settings, Formatting.Indented);

        File.WriteAllText(path, json);
    }

    [ContextMenu(nameof(Debug_PrintHashes))]
    private void Debug_PrintHashes()
    {
        if (_myWeapon == null)
        {
            return;
        }

        var random = new System.Random(0);

        var hashSet = Enumerable
            .Range(0, 100)
            .Select(x =>
            {
                CollectionUtility.ShuffleNonAlloc(_myWeapon.Items, random);
                return _hashService.ComputeHash(_myWeapon);
            })
            .ToHashSet();

        Debug.Log(hashSet.Count);
        Debug.Assert(hashSet.Count == 1);

        var hash = hashSet.ElementAt(0);
        Debug.Log(hash);
    }

    public IReadOnlyList<string> GetChildrensOf(string weaponPartId, bool nested)
    {
        var dictOfChildrens = _myWeapon.BuildDictOfDynamicChildrens();

        if (!dictOfChildrens.ContainsKey(weaponPartId))
        {
            throw new Exception();
        }

        var output = new List<string>();

        if (!nested)
        {
            var list = dictOfChildrens[weaponPartId];
            output.AddRange(list);
        }
        else
        {
            var queue = new Queue<string>();
            queue.Enqueue(weaponPartId);

            while (queue.TryDequeue(out var id))
            {
                var list = dictOfChildrens[id];
                output.AddRange(list);

                foreach (var childId in list)
                {
                    queue.Enqueue(childId);
                }
            }
        }

        return output;
    }
}

public class SlotJson
{
    public class Props
    {
        public ItemFilterJson[] filters;
    }

    public string _name;
    public string _id;
    public string _parent;
    public Props _props;
    public bool _required;
    public bool _mergeSlotWithChildren;
    public string _proto;
}

public class ItemFilterJson
{
    public string[] Filter;
}

public class MyWeapon
{
    public string Id;
    public string PresetName;
    public List<MyWeaponPart> Items = new();

    public Dictionary<string, MyWeaponPart> BuildDict()
    {
        var dict = new Dictionary<string, MyWeaponPart>();

        var length = Items.Count;

        for (int i = 0; i < length; i++)
        {
            var item = Items[i];

            dict.Add(item.Id, item);
        }

        return dict;
    }

    public Dictionary<string, List<string>> BuildDictOfDynamicChildrens()
    {
        var dict = new Dictionary<string, List<string>>();

        var length = Items.Count;

        for (int i = 0; i < length; i++)
        {
            var item = Items[i];

            dict.Add(item.Id, new List<string>());
        }

        for (int i = 0; i < length; i++)
        {
            var item = Items[i];

            if (item.ParentId == null)
            {
                continue;
            }

            if (dict.TryGetValue(item.ParentId, out var list))
            {
                list.Add(item.Id);
            }
        }

        return dict;
    }
}

public class MyWeaponPart
{
    public string Id;
    public string ParentId;
    public string StaticId;
    public string SlotName;
}

public sealed class SlotView
{
    public string Id;
    public string ParentId;
    public bool IsVisible;
    public bool IsOpened;
    public string SlotName;
    public string LocalizedSlotName;
    public bool Required;
    public Transform Bone;
    public Vector2 BoneScreenPosition;
    public Vector2 SlotScreenPosition;
    public EModClass ModClass;
    public EWeaponModType ModType;
    public List<MyEntry> Modules;

    public string DisplayId;

    public string SelectedId
    {
        get => _selectedId;
        set
        {
            _selectedId = value;

            if (_selectedId != null)
            {
                SelectedModule = Modules.Find(x => x.Id == _selectedId);
            }
            else
            {
                SelectedModule = null;
            }
        }
    }

    public bool IsEmpty => _selectedId == null;

    public MyEntry SelectedModule { get; private set; }
    private string _selectedId;
}

public sealed class GeneralSettings
{
    public bool KeepBundleCacheInMemory;
    public string PreferredLanguage;
    public string PreferredFont;
    public string ModClassBinaryFlags;
    public Vector2Int ScreenResolution;
    public FullScreenMode ScreenMode;
    public bool VSync;
    public bool DisplayAdvancedStats;
}

public class SerializedItem
{
    public string _id;
    public string _name;
    public string _parent;
    public string _type;
    public ItemProps _props;
}

public class ItemProps
{
    public ResourceKey Prefab;
    public ResourceKey UsePrefab;
    public int Width;
    public int Height;
    public int ExtraSizeLeft;
    public int ExtraSizeRight;
    public int ExtraSizeUp;
    public int ExtraSizeDown;
    public bool ExtraSizeForceAdd;
    public bool MergesWithChildren;

    // may be null
    public SlotJson[] Slots;
}

public class ResourceKey
{
    public string path;
    public string rcid;
}
