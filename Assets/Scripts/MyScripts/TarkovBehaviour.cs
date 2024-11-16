using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EFT.InventoryLogic;
using EFT.UI.WeaponModding;
using ImGuiNET;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class TarkovBehaviour : MonoBehaviour
{
    [SerializeField]
    private string _directoryOfDbJson;

    [SerializeField]
    private string _streamingAssetsBasePath;

    [SerializeField]
    private Material _material;

    [SerializeField]
    private string _weaponRootId;

    [SerializeField]
    private TextAsset _textAsset;

    [SerializeField]
    private RectTransform _ellipseTransform;

    [SerializeField]
    private WeaponPreview _weaponPreview;

    [SerializeField]
    private bool _updatePositionsLikeEft;

    [SerializeField]
    private float magicNumber110f = 110f;

    [SerializeField]
    private float WeaponRotationSpeed = 3f;

    private AssetBundleManifest _manifest;
    private Dictionary<string, AssetBundle> _bundleCache = new();

    private List<JObject> _items;
    private Dictionary<string, JObject> _itemsMap;
    private Dictionary<string, List<string>> _weaponTypeToWeaponIds;
    private Dictionary<string, string> _localeInterface;

    private Dictionary<string, GameObject> _dict2 = new();
    private List<MyWeaponPart> _myWeapon;

    private List<SlotView> _uiSlots = new();

    private bool _showDemoWindow = false;

    private Queue<Action> _actionQueue = new();

    private Ellipse _ellipse = new Ellipse();

    private Canvas _canvas = null;

    private float _iconRadius = 10f;

    private bool _vitalParts = true;
    private bool _funcMods = true;
    private bool _gearParts = true;

    private EModClass _modVisibility = EModClass.All;

    private readonly GClass368 gclass368_0 = new GClass368();
    private Vector2 vector2_0 = new Vector2(0, 0);

    private void OnEnable()
    {
        UImGui.UImGuiUtility.Layout += OnLayout;
    }

    private void OnDisable()
    {
        UImGui.UImGuiUtility.Layout -= OnLayout;
    }

    private void Awake()
    {
        _canvas = _ellipseTransform.GetComponentInParent<Canvas>();

        _vitalParts = ModClassIsActive(EModClass.Master);
        _funcMods = ModClassIsActive(EModClass.Functional);
        _gearParts = ModClassIsActive(EModClass.Gear);

        LoadDatabaseJson();

        PopulateWeapons();

        LoadBundleManifest();

        if (_textAsset != null)
        {
            _myWeapon = JsonConvert.DeserializeObject<List<MyWeaponPart>>(_textAsset.text);
            SpawnWeapon(_myWeapon);
        }
        else if (!string.IsNullOrEmpty(_weaponRootId))
        {
            CreateNewWeapon(_weaponRootId);
        }
    }

    private void Update()
    {
        while (_actionQueue.TryDequeue(out var action))
        {
            action.Invoke();
        }

        if (Input.GetKey(KeyCode.RightArrow))
        {
            this._weaponPreview.Rotate(WeaponRotationSpeed, 0f, -30f, 30f);
        }
        else if (Input.GetKey(KeyCode.LeftArrow))
        {
            this._weaponPreview.Rotate(-WeaponRotationSpeed, 0f, -30f, 30f);
        }
    }

    private void LoadDatabaseJson()
    {
        var itemFiles = Directory.GetFiles(Path.Combine(_directoryOfDbJson, "items"));

        _items = new List<JObject>();

        foreach (var absFilePath in itemFiles)
        {
            var json = File.ReadAllText(absFilePath);
            var arrayOfItems = JsonConvert.DeserializeObject<JObject[]>(json);
            _items.AddRange(arrayOfItems);
        }

        _itemsMap = _items.ToDictionary((x) => x["_id"].ToString());

        var pathToJson = Path.Combine(_directoryOfDbJson, "locales", "en", "interface.json");
        var localeInterfaceJson = File.ReadAllText(pathToJson);

        _localeInterface = JsonConvert.DeserializeObject<Dictionary<string, string>>(
            localeInterfaceJson
        );
    }

    private void PopulateWeapons()
    {
        var tempNamesOfTreeType = new List<string>();

        var weaponIds = new List<string>();

        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var id = item["_id"].ToString();
            TraverseTypeTreeNonAlloc(id, tempNamesOfTreeType);

            if (tempNamesOfTreeType.Count == 5 && tempNamesOfTreeType[2] == "Weapon")
            {
                weaponIds.Add(id);
            }
        }

        Debug.Log(weaponIds.Count);

        _weaponTypeToWeaponIds = new();

        for (int i = 0; i < weaponIds.Count; i++)
        {
            var id = weaponIds[i];
            TraverseTypeTreeNonAlloc(id, tempNamesOfTreeType);

            var weaponType = tempNamesOfTreeType[1];

            if (_weaponTypeToWeaponIds.TryGetValue(weaponType, out var list))
            {
                list.Add(id);
            }
            else
            {
                var newList = new List<string> { id };
                _weaponTypeToWeaponIds.Add(weaponType, newList);
            }
        }
    }

    private void TraverseTypeTreeNonAlloc(string id, List<string> names)
    {
        names.Clear();

        var currentId = id;

        while (true)
        {
            if (!_itemsMap.TryGetValue(currentId, out var obj))
            {
                break;
            }

            currentId = obj["_parent"].ToObject<string>();

            var name = obj["_name"].ToObject<string>();

            names.Add(name);

            if (currentId == string.Empty)
            {
                break;
            }
        }
    }

    private void LoadBundleManifest()
    {
        var manifestPath = Path.Combine(_streamingAssetsBasePath, "Windows");
        var manifestBundle = AssetBundle.LoadFromFile(manifestPath);
        _manifest = manifestBundle.LoadAsset<AssetBundleManifest>("AssetBundleManifest");
    }

    private void SpawnWeapon(List<MyWeaponPart> parts)
    {
        var dict = parts.ToDictionary(x => x.Id, x => x);

        var root = parts[0];
        var rootInstance = SpawnWeaponRoot(root.StaticId);

        _dict2.Add(root.Id, rootInstance);

        for (int i = 1; i < parts.Count; i++)
        {
            var part = parts[i];

            AttachWeaponPart(part);
        }

        RebuildViewSlots();
    }

    private GameObject SpawnWeaponRoot(string staticId)
    {
        var instance = SpawnWeaponPart(staticId);

        _weaponPreview.method_5(instance, new Vector3(0f, -90f, 0f));

        if (instance.TryGetComponent<WeaponPrefab>(out var weapon))
        {
            var objectInstance = Instantiate(weapon.WeaponObject);

            TryFixMaterial(objectInstance);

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
        var instance = SpawnWeaponPart(part.StaticId);

        _dict2.Add(part.Id, instance);

        var parent = _dict2[part.ParentId];

        var slot = UnityTransformUtility.FindChildByNameRecursive(parent.transform, part.SlotName);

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

    private void RebuildViewSlots()
    {
        _uiSlots.Clear();

        for (int i = 0; i < _myWeapon.Count; i++)
        {
            AddViewSlots(_myWeapon[i]);
        }

        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];

            var part = _myWeapon.Find(x =>
                x.ParentId == slot.ParentId && x.SlotName == slot.SlotName
            );

            if (part != null)
            {
                slot.SelectedId = part.StaticId;
            }
            else
            {
                slot.SelectedId = null;
            }
        }

        UpdateSlotsVisibility();
    }

    private void AddViewSlots(MyWeaponPart part)
    {
        if (!_itemsMap.TryGetValue(part.StaticId, out var item))
        {
            return;
        }

        var slots = item["_props"]["Slots"].ToObject<SlotJson[]>();

        if (slots == null)
        {
            return;
        }

        if (slots.Length == 0)
        {
            return;
        }

        var instance = _dict2[part.Id];

        _uiSlots.AddRange(
            slots.Select(x =>
            {
                var modType = EWeaponModType.mod_tactical;

                try
                {
                    modType = (EWeaponModType)Enum.Parse(typeof(EWeaponModType), x._name);
                }
                catch { }

                var slotView = new SlotView
                {
                    Id = x._id,
                    ParentId = part.Id,
                    Bone = UnityTransformUtility.FindChildByNameRecursive(
                        instance.transform,
                        x._name
                    ),
                    IsVisible = true,
                    IsOpened = false,
                    SlotName = x._name,
                    Required = x._required,
                    LocalizedSlotName = GetLocalizedText(x._name.ToUpper()),
                    ModClass = x._required
                        ? EModClass.Master
                        : TarkovUtility.GetSlotModClass(modType),
                    SelectedId = null,
                    Modules = new List<string>(),
                };

                var modules = x._props.filters[0].Filter;
                slotView.Modules.AddRange(modules);

                return slotView;
            })
        );
    }

    private GameObject SpawnWeaponPart(string staticId)
    {
        if (!_itemsMap.TryGetValue(staticId, out var obj))
        {
            Debug.LogError("id not found");
            return null;
        }

        var props = obj["_props"];

        var bundleName = props["Prefab"]["path"].ToString();

        var path = Path.Combine(_streamingAssetsBasePath, bundleName);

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
            Debug.LogWarning("Prefab not found in bundle");
            Debug.Log(assetName);
            Debug.Log(bundle.name);
            Debug.Log("##");

            foreach (var str in bundle.GetAllAssetNames())
            {
                Debug.Log(str);
            }

            return null;
        }

        var instance = Instantiate(prefab);

        TryFixMaterial(instance);

        return instance;
    }

    private void TryLoadDependencies(string assetBundleName)
    {
        var deps = _manifest.GetAllDependencies(assetBundleName);

        foreach (var name in deps)
        {
            if (_bundleCache.ContainsKey(name))
            {
                continue;
            }

            var path = Path.Combine(_streamingAssetsBasePath, name);
            var bundle = AssetBundle.LoadFromFile(path);
            _bundleCache.Add(bundle.name, bundle);
        }
    }

    private void TryFixMaterial(GameObject root)
    {
        if (_material == null)
        {
            return;
        }

        var renderers = root.GetComponentsInChildren<MeshRenderer>();

        var sharedMaterials = new List<Material>();

        foreach (var rend in renderers)
        {
            sharedMaterials.Clear();

            rend.GetSharedMaterials(sharedMaterials);

            foreach (var m in sharedMaterials)
            {
                m.shader = _material.shader;
            }
        }
    }

    private void OnLayout(UImGui.UImGui uImGui)
    {
        DrawMainWindow();

        if (_showDemoWindow)
        {
            ImGui.ShowDemoWindow();
        }

        DrawWeaponSlots();
    }

    private void UpdatePositions()
    {
        float num = _ellipse.SemiMajor;
        float num2 = _ellipse.SemiMinor;

        var list = new List<KeyValuePair<float, SlotView>>();

        var GClass494_True = true;

        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];

            if (!slot.IsVisible)
            {
                continue;
            }

            var vector = slot.BoneScreenPosition;

            float angle = smethod_1(
                (
                    GClass494_True
                        ? smethod_0(new Vector2[] { vector }, this.vector2_0, num, num2)
                        : smethod_3(new Vector2[] { vector }, this.vector2_0, num, num2)
                )[0],
                this.vector2_0,
                num,
                num2
            );
            float key = this.method_9(angle, num, num2);
            list.Add(new KeyValuePair<float, SlotView>(key, slot));
        }

        if (list.Count == 0)
        {
            return;
        }

        list.Sort((a, b) => a.Key.CompareTo(b.Key));

        float length = this.gclass368_0.GetLength((double)num2, (double)num);
        GClass563.SpaceOut(list, magicNumber110f, length);

        foreach (var kvp in list)
        {
            kvp.Value.SlotScreenPosition = smethod_2(
                method_10(kvp.Key, num, num2),
                this.vector2_0,
                num,
                num2
            );
        }
    }

    private static Vector2[] smethod_0(Vector2[] points, Vector2 center, float a, float b)
    {
        if (a <= 0f || b <= 0f)
        {
            throw new ArgumentException("Axes of the ellipse must be positive");
        }
        if (a < b)
        {
            throw new ArgumentException(
                "Major axis of the ellipse cannot be smaller than its minor axis"
            );
        }
        int num = points.Length;
        Vector2[] array = new Vector2[num];
        float num2 = a * a;
        float num3 = b * b;
        float num4 = a * b;
        for (int i = 0; i < num; i++)
        {
            float f = Mathf.Atan2(points[i].y - center.y, points[i].x - center.x);
            float num5 = Mathf.Sin(f);
            float num6 = Mathf.Cos(f);
            float num7 = 1f / Mathf.Sqrt(num3 * num6 * num6 + num2 * num5 * num5) * num4;
            array[i].x = num7 * num6;
            array[i].y = num7 * num5;
        }
        for (int j = 0; j < array.Length; j++)
        {
            array[j] += center;
        }
        return array;
    }

    private static Vector2[] smethod_3(Vector2[] points, Vector2 center, float a, float b)
    {
        Class2032 @class = new Class2032();
        @class.center = center;
        if (a <= 0f || b <= 0f)
        {
            throw new ArgumentException("Axes of the ellipse must be positive");
        }
        if (a < b)
        {
            throw new ArgumentException(
                "Major axis of the ellipse cannot be smaller than its minor axis"
            );
        }
        int num = points.Length;
        Vector2[] array = new Vector2[num];
        float num2 = a * a;
        float num3 = b * b;
        float num4 = (a - b) * (a + b);
        float num5 = 1f / num4;
        Vector2[] array2 = points
            .Select(new Func<Vector2, Vector2>(@class.method_0))
            .ToArray<Vector2>();
        for (int i = 0; i < num; i++)
        {
            float num6 = Mathf.Abs(array2[i].x);
            float num7 = Mathf.Abs(array2[i].y);
            float num8 = Mathf.Max(a * num6 - num4, b * num7);
            if (num8 <= 0f && num4 <= 0f)
            {
                array[i].x = 0f;
                array[i].y = b;
            }
            else if (num8 <= 0f)
            {
                array[i].x = num2 * array2[i].x * num5;
                float num9 = a * num6 * num5;
                float num10 = 1f - num9 * num9;
                array[i].y = ((num10 > 0f) ? (b * Mathf.Sqrt(num10)) : 0f);
            }
            else
            {
                for (int j = 1; j < 100; j++)
                {
                    float num11 = 1f / num8;
                    float num12 = 1f / (num8 + num4);
                    float num13 = a * num6 * num12;
                    num13 *= num13;
                    float num14 = b * num7 * num11;
                    num14 *= num14;
                    float num15 = num13 + num14 - 1f;
                    if (num15 <= 0f)
                    {
                        break;
                    }
                    float num16 = -2f * (num13 * num12 + num14 * num11);
                    float num17 = num15 / num16;
                    if (Math.Abs(num8 - (num8 - num17)) < Mathf.Epsilon)
                    {
                        break;
                    }
                    num8 -= num17;
                }
                float num18 = num2 * num6 / (num8 + num4);
                float num19 = num18 / a;
                float num20 = 1f - num19 * num19;
                float num21 = (num20 > 0f) ? (b * Mathf.Sqrt(num20)) : 0f;
                float num22 = num3 * num7 / num8;
                float num23 = num22 / b;
                float num24 = 1f - num23 * num23;
                float num25 = (num24 > 0f) ? (a * Mathf.Sqrt(num24)) : 0f;
                float num26 = (num18 - num6) * (num18 - num6) + (num21 - num7) * (num21 - num7);
                float num27 = (num25 - num6) * (num25 - num6) + (num22 - num7) * (num22 - num7);
                if (num26 < num27)
                {
                    array[i].x = num18;
                    array[i].y = num21;
                }
                else
                {
                    array[i].x = num25;
                    array[i].y = num22;
                }
                if (array2[i].x < 0f)
                {
                    array[i].x = -array[i].x;
                }
                if (array2[i].y < 0f)
                {
                    array[i].y = -array[i].y;
                }
            }
        }
        for (int k = 0; k < array.Length; k++)
        {
            array[k] += @class.center;
        }
        return array;
    }

    private static float smethod_1(Vector2 point, Vector2 center, float a, float b)
    {
        Vector2 vector = point - center;
        return Mathf.Atan2(vector.y * a, vector.x * b);
    }

    private static Vector2 smethod_2(float angle, Vector2 center, float a, float b)
    {
        return new Vector2(Mathf.Cos(angle) * a, Mathf.Sin(angle) * b) + center;
    }

    private float method_9(float angle, float a, float b)
    {
        return this.gclass368_0.LengthFromAngle((double)b, (double)a, angle * 57.29578f);
    }

    private float method_10(float pos, float a, float b)
    {
        return this.gclass368_0.AngleFromLength(b, a, pos) * 0.017453292f;
    }

    private void DrawMainWindow()
    {
        if (ImGui.Begin("My Window"))
        {
            ImGui.Checkbox("Show demo window", ref _showDemoWindow);

            ImGui.Dummy(new Vector2(0, 20));
            ImGui.Text("WEAPON BUILDS");

            if (_myWeapon != null && _myWeapon.Count > 0)
            {
                var item = _itemsMap[_myWeapon[0].StaticId];
                ImGui.Text(GetItemDisplayName(item));
            }

            if (ImGui.Checkbox(GetLocalizedText("Vital parts"), ref _vitalParts))
            {
                ToggleModClass(EModClass.Master);
            }

            if (ImGui.Checkbox(GetLocalizedText("Func mods"), ref _funcMods))
            {
                ToggleModClass(EModClass.Functional);
            }

            if (ImGui.Checkbox(GetLocalizedText("Gear parts"), ref _gearParts))
            {
                ToggleModClass(EModClass.Gear);
            }

            ImGui.Dummy(new Vector2(0, 20));

            DrawWeaponRoots();

            ImGui.End();
        }
    }

    private void DrawWeaponRoots()
    {
        foreach (var key in _weaponTypeToWeaponIds.Keys)
        {
            var list = _weaponTypeToWeaponIds[key];

            if (ImGui.TreeNode(key))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var weaponId = list[i];
                    var item = _itemsMap[weaponId];
                    var displayName = GetItemDisplayName(item);

                    ImGui.AlignTextToFramePadding();
                    ImGui.Text(displayName);

                    if (ImGui.IsItemHovered())
                    {
                        ImGui.SetTooltip(weaponId);
                    }

                    if (ImGui.IsItemClicked())
                    {
                        GUIUtility.systemCopyBuffer = weaponId;
                        Debug.Log(weaponId);
                    }

                    ImGui.SameLine();

                    if (ImGui.Button($"Click me##{weaponId}"))
                    {
                        ExecuteInNextFrame(() =>
                        {
                            CreateNewWeapon(weaponId);
                        });
                    }
                }

                ImGui.TreePop();
            }
        }
    }

    private void DrawWeaponSlots()
    {
        var drawList = ImGui.GetBackgroundDrawList();

        var thickness = 2f;
        var circleNumSegments = 18;

        var colorRed = ImGui.GetColorU32(new Vector4(255f, 0f, 0f, 255f));
        var colorGreen = ImGui.GetColorU32(new Vector4(0f, 255f, 0f, 255f));
        var colorBlue = ImGui.GetColorU32(new Vector4(0f, 0f, 255f, 255f));
        var colorWhite = ImGui.GetColorU32(new Vector4(255f, 255f, 255f, 255f));

        var screenSize = new Vector2(Screen.width, Screen.height);
        var screenCenter = screenSize * 0.5f;

        var canvasSize = _canvas.pixelRect.size / _canvas.scaleFactor;

        var ellipseSize = _ellipseTransform.sizeDelta * 0.5f;

        var major = screenSize.x * ellipseSize.x / canvasSize.x;
        var minor = screenSize.y * ellipseSize.y / canvasSize.y;

        ellipseSize.x = major;
        ellipseSize.y = minor;

        _ellipse.Center = screenCenter;
        _ellipse.SemiMajor = ellipseSize.x;
        _ellipse.SemiMinor = ellipseSize.y;
        _ellipse.CalculatePoints();

        this.vector2_0 = screenCenter;

        /*
        for (int i = 0, length = _ellipse.Points.Length; i < length; i++)
        {
            var a = _ellipse.Points[i];
            var b = _ellipse.Points[(i + 1) % length];
            drawList.AddLine(a, b, colorWhite, 1f);
        }
        */

        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];

            if (!slot.IsVisible)
            {
                continue;
            }

            Vector2 position = Camera.main.WorldToScreenPoint(slot.Bone.position);
            position.y = Screen.height - position.y;

            slot.BoneScreenPosition = position;
            slot.SlotScreenPosition = _ellipse.NearestPointTo(position);
        }

        if (_updatePositionsLikeEft)
        {
            UpdatePositions();
        }

        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];

            if (!slot.IsVisible)
            {
                continue;
            }

            var slotIsEmpty = slot.SelectedId == null;

            var position = slot.BoneScreenPosition;

            uint lineColor = colorWhite;

            if (slot.ModClass == EModClass.Master)
            {
                var color = slotIsEmpty ? colorRed : colorBlue;
                lineColor = color;

                drawList.AddCircleFilled(position, _iconRadius, color, circleNumSegments);

                var outerRadius = _iconRadius + 5f;
                drawList.AddCircle(position, outerRadius, colorBlue, circleNumSegments, thickness);
            }
            else if (slot.ModClass == EModClass.Gear)
            {
                lineColor = colorGreen;

                var size = Vector2.one * _iconRadius;

                var rect = new Rect();
                rect.position = position - size;
                rect.size = size * 2f;

                if (slotIsEmpty)
                {
                    drawList.AddRect(
                        rect.min,
                        rect.max,
                        colorGreen,
                        0,
                        ImDrawFlags.Closed,
                        thickness
                    );
                }
                else
                {
                    drawList.AddRectFilled(rect.min, rect.max, colorGreen, 0);
                }
            }
            else if (slot.ModClass == EModClass.Functional)
            {
                lineColor = colorWhite;

                if (slotIsEmpty)
                {
                    drawList.AddCircle(
                        position,
                        _iconRadius,
                        colorWhite,
                        circleNumSegments,
                        thickness
                    );
                }
                else
                {
                    drawList.AddCircleFilled(position, _iconRadius, colorWhite, circleNumSegments);
                }
            }

            drawList.AddLine(slot.BoneScreenPosition, slot.SlotScreenPosition, lineColor, 1f);

            DrawSlotWindow(slot);
        }
    }

    private void DrawSlotWindow(SlotView slot)
    {
        var windowFlags =
            ImGuiWindowFlags.NoDecoration
            | ImGuiWindowFlags.AlwaysAutoResize
            | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoDocking;

        ImGui.SetNextWindowPos(slot.SlotScreenPosition, ImGuiCond.Always);

        var isEmpty = slot.SelectedId == null;

        if (ImGui.Begin($"{slot.Id}##SLOT", windowFlags))
        {
            ImGui.TextDisabled($"{slot.SlotName} ({slot.ModClass})");

            ImGui.AlignTextToFramePadding();

            if (ImGui.ArrowButton(slot.Id, slot.IsOpened ? ImGuiDir.Up : ImGuiDir.Down))
            {
                if (!slot.IsOpened)
                {
                    CloseAllSlots();
                }

                slot.IsOpened = !slot.IsOpened;
            }

            ImGui.SameLine();

            if (isEmpty)
            {
                ImGui.Text("None");
            }
            else
            {
                var item = _itemsMap[slot.SelectedId];
                var displayName = GetItemDisplayName(item);
                ImGui.Text(displayName);
            }

            if (!isEmpty)
            {
                ImGui.SameLine();

                if (ImGui.Button($"None##{slot.Id}"))
                {
                    ExecuteInNextFrame(() =>
                    {
                        RemoveModuleFromSlot(slot);
                    });
                }
            }

            if (slot.IsOpened)
            {
                DrawSlotWindowModules(slot);
            }

            ImGui.End();
        }

        if (slot.ModClass == EModClass.Functional)
        {
            return;
        }

        windowFlags |= ImGuiWindowFlags.NoMouseInputs;

        var position = slot.BoneScreenPosition;
        position.x += _iconRadius * 2f;

        ImGui.SetNextWindowPos(position, ImGuiCond.Always, new Vector2(0f, 0.5f));
        ImGui.SetNextWindowBgAlpha(0.5f);

        if (ImGui.Begin($"{slot.Id}##BONE", windowFlags))
        {
            ImGui.Text(slot.LocalizedSlotName);
        }
    }

    private void DrawSlotWindowModules(SlotView slot)
    {
        var isEmpty = slot.SelectedId == null;

        var moduleCount = slot.Modules.Count;

        if (moduleCount == 0)
        {
            return;
        }

        if (moduleCount == 1 && !isEmpty)
        {
            return;
        }

        var maxLineHeight = 200f;
        var lineHeight = ImGui.GetTextLineHeightWithSpacing();

        var scrollOffset = ImGui.GetStyle().ScrollbarSize;

        var height = Mathf.Min(maxLineHeight, lineHeight * 6);
        height = Mathf.Min(height, lineHeight * moduleCount);
        height += scrollOffset;

        ImGui.BeginChild(
            $"##Scroll-{slot.Id}",
            new Vector2(0f, height),
            ImGuiChildFlags.AutoResizeX,
            ImGuiWindowFlags.HorizontalScrollbar
        );

        for (int i = 0; i < moduleCount; i++)
        {
            var moduleId = slot.Modules[i];

            var isSelected = moduleId == slot.SelectedId;

            if (isSelected)
            {
                ImGui.BeginDisabled();
            }

            var item = _itemsMap[moduleId];
            var displayName = GetItemDisplayName(item);

            if (ImGui.Button($"{displayName}##{moduleId}"))
            {
                ExecuteInNextFrame(() =>
                {
                    AttachModuleToSlot(slot, moduleId);
                });
            }

            if (isSelected)
            {
                ImGui.EndDisabled();
            }
        }

        ImGui.EndChild();
    }

    private void CreateNewWeapon(string weaponId)
    {
        if (_myWeapon != null)
        {
            for (int i = _myWeapon.Count - 1; i >= 0; i--)
            {
                var id = _myWeapon[i].Id;
                var instance = _dict2[id];

                Destroy(instance.gameObject);
            }

            _myWeapon.Clear();
        }

        _dict2.Clear();
        _uiSlots.Clear();

        foreach (var bundle in _bundleCache.Values)
        {
            bundle.Unload(true);
        }

        _bundleCache.Clear();

        var root = new MyWeaponPart
        {
            Id = GenerateId(),
            ParentId = "",
            SlotName = "",
            StaticId = weaponId,
        };

        _myWeapon.Add(root);

        SpawnWeapon(_myWeapon);
    }

    private List<MyWeaponPart> GetChildsOf(MyWeaponPart part)
    {
        // todo: use dict instead of list

        var children = new List<MyWeaponPart>();

        var queue = new Queue<MyWeaponPart>();

        foreach (var node in _myWeapon)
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

            foreach (var node in _myWeapon)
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

    private void RemoveModuleFromSlot(SlotView slot)
    {
        if (slot.SelectedId == null)
        {
            return;
        }

        var part = _myWeapon.Find(x =>
            x.ParentId == slot.ParentId
            && x.StaticId == slot.SelectedId
            && x.SlotName == slot.SlotName
        );

        var children = GetChildsOf(part);

        children.Add(part);

        var childrenIds = children.Select(x => x.Id).ToHashSet();

        _myWeapon.RemoveAll(x => childrenIds.Contains(x.Id));
        _uiSlots.RemoveAll(x => childrenIds.Contains(x.ParentId));

        foreach (var id in childrenIds)
        {
            var removed = _dict2.Remove(id, out var instance);
            Debug.Assert(removed);

            if (removed)
            {
                Destroy(instance.gameObject);
            }
        }

        slot.SelectedId = null;
    }

    private void AttachModuleToSlot(SlotView slot, string moduleStaticId)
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

        _myWeapon.Add(part);

        AttachWeaponPart(part);

        AddViewSlots(part);

        UpdateSlotsVisibility();
    }

    private string GetLocalizedText(string key)
    {
        if (_localeInterface == null)
        {
            return key;
        }

        if (_localeInterface.TryGetValue(key, out var text))
        {
            return text;
        }

        return key;
    }

    private string GetItemDisplayName(JObject item)
    {
        return item["_name"].ToObject<string>();
    }

    private void ToggleModClass(EModClass value)
    {
        _modVisibility ^= value;

        UpdateSlotsVisibility();
    }

    private bool ModClassIsActive(EModClass modClass)
    {
        return (_modVisibility & modClass) > EModClass.None;
    }

    private void CloseAllSlots()
    {
        for (int i = 0; i < _uiSlots.Count; i++)
        {
            _uiSlots[i].IsOpened = false;
        }
    }

    private void UpdateSlotsVisibility()
    {
        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];
            slot.IsVisible = ModClassIsActive(slot.ModClass);
        }
    }

    private void ExecuteInNextFrame(Action action)
    {
        _actionQueue.Enqueue(action);
    }

    private static string GenerateId()
    {
        return Guid.NewGuid().ToString();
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
    public string SelectedId;
    public List<string> Modules;
}

public sealed class Class2032
{
    public Vector2 center;

    public Class2032() { }

    internal Vector2 method_0(Vector2 point)
    {
        return point - this.center;
    }
}
