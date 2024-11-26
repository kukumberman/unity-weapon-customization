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
    private AssetBundleManager _assetBundleManager;

    [SerializeField]
    private WeaponIconGenerator _iconGenerator;

    [SerializeField]
    private WeaponView _weaponView;

    private GameConfig _gameConfig;
    private MyWeaponRepository _weaponRepository;
    private WeaponHashService _hashService;
    private WeaponSizeService _sizeService;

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

        _assetBundleManager.LoadBundleManifest(_gameConfig);

        var provider = GetDatabaseProvider(_gameConfig);

        LocalizationProvider = provider.GetLocalizationProvider();
        LocalizationProvider.ReadSync();

        _weaponRepository = new MyWeaponRepository(provider);
        _weaponRepository.Create();

        _hashService = new WeaponHashService(_weaponRepository);
        _sizeService = new WeaponSizeService(_weaponRepository);

        SetupDependencies(_weaponView);
    }

    public void UpdateIcon()
    {
        if (_myWeapon == null || _myWeapon.Items.Count == 0)
        {
            _iconGenerator.HideIcon();
            return;
        }

        var rootInstance = _weaponView.GetRootInstance();
        if (rootInstance == null)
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

    public void SetupDependencies(WeaponView weaponView)
    {
        weaponView.Inject(_weaponRepository, _assetBundleManager, _materialManager);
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
        return _weaponView.GetBone(id);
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
            var rootInstance = _weaponView.Spawn(weapon);
            UpdateIcon();

            _weaponPreview.ResetPitchAndYaw();
            _weaponPreview.method_5(rootInstance, new Vector3(0f, -90f, 0f));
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
        _weaponView.Clear();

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

        _weaponView.RemoveChildrens(childrenIds);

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

        _weaponView.AttachWeaponPart(part);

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

    private void UnloadAndClearBundleCache()
    {
        _assetBundleManager.UnloadAndClearBundleCache();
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
