using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

public sealed class MyWeaponRepository
{
    private readonly IDatabaseProvider _databaseProvider;

    private List<SerializedItem> _items;
    private Dictionary<string, SerializedItem> _itemsMap;
    private Dictionary<string, List<string>> _weaponTypeToWeaponIds;
    private Dictionary<string, string> _weaponIdToWeaponType;
    private Dictionary<string, List<string>> _weaponTypeToWeaponPresets;
    private Dictionary<string, SerializedPreset> _weaponPresetsById;

    public string[] WeaponTypes { get; private set; } = Array.Empty<string>();
    public int WeaponCount { get; private set; }
    public int WeaponPresetCount { get; private set; }

    public MyWeaponRepository(IDatabaseProvider provider)
    {
        _databaseProvider = provider;
    }

    public bool TryGetItem(string staticId, out SerializedItem item)
    {
        return _itemsMap.TryGetValue(staticId, out item);
    }

    public SerializedItem GetItemById(string staticId)
    {
        return _itemsMap[staticId];
    }

    public void Create()
    {
        _items = _databaseProvider.GetItems();

        _itemsMap = _items.ToDictionary((x) => x._id);

        PopulateWeapons();

        var presets = _databaseProvider.GetPresets();

        _weaponTypeToWeaponPresets = new();
        _weaponPresetsById = new();

        for (int i = 0; i < WeaponTypes.Length; i++)
        {
            _weaponTypeToWeaponPresets.Add(WeaponTypes[i], new());
        }

        for (int i = 0; i < presets.Count; i++)
        {
            var preset = presets[i];

            var rootId = preset._items[0]._tpl;

            if (!_weaponIdToWeaponType.TryGetValue(rootId, out var weaponType))
            {
                continue;
            }

            var list = _weaponTypeToWeaponPresets[weaponType];
            list.Add(preset._id);

            _weaponPresetsById.Add(preset._id, preset);
        }

        WeaponPresetCount = _weaponTypeToWeaponPresets.Values.Aggregate(
            0,
            (accumulator, list) => accumulator + list.Count
        );
    }

    public IReadOnlyList<string> GetWeaponList(string weaponType)
    {
        if (_weaponTypeToWeaponIds.TryGetValue(weaponType, out var list))
        {
            return list;
        }

        return Array.Empty<string>();
    }

    public List<string> GetWeaponPresetList(string weaponType)
    {
        return _weaponTypeToWeaponPresets[weaponType];
    }

    public SerializedPreset GetWeaponPresetById(string id)
    {
        if (_weaponPresetsById != null && _weaponPresetsById.TryGetValue(id, out var preset))
        {
            return preset;
        }

        return null;
    }

    private void PopulateWeapons()
    {
        _weaponIdToWeaponType = new();

        var tempNamesOfTreeType = new List<string>();

        var weaponIds = new List<string>();

        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var id = item._id;
            TraverseTypeTreeNonAlloc(id, tempNamesOfTreeType);

            if (tempNamesOfTreeType.Count == 5 && tempNamesOfTreeType[2] == "Weapon")
            {
                weaponIds.Add(id);

                var weaponType = tempNamesOfTreeType[1];
                _weaponIdToWeaponType.Add(id, weaponType);
            }
        }

        _weaponTypeToWeaponIds = new();

        for (int i = 0; i < weaponIds.Count; i++)
        {
            var id = weaponIds[i];

            var weaponType = _weaponIdToWeaponType[id];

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

        WeaponTypes = _weaponTypeToWeaponIds.Keys.ToArray();
        WeaponCount = weaponIds.Count;
    }

    private void TraverseTypeTreeNonAlloc(string id, List<string> names)
    {
        names.Clear();

        var currentId = id;

        while (true)
        {
            if (!TryGetItem(currentId, out var obj))
            {
                break;
            }

            currentId = obj._parent;

            var name = obj._name;

            names.Add(name);

            if (currentId == string.Empty)
            {
                break;
            }
        }
    }

    public static MyWeapon ConvertPresetToWeapon(SerializedPreset preset)
    {
        var weapon = new MyWeapon();

        weapon.Id = preset._id;
        weapon.PresetName = preset._name;
        weapon.Items = preset._items.Select(ConvertPresetItemToWeaponPart).ToList();

        return weapon;
    }

    private static MyWeaponPart ConvertPresetItemToWeaponPart(SerializedPresetItem obj)
    {
        return new MyWeaponPart
        {
            Id = obj._id,
            StaticId = obj._tpl,
            ParentId = obj.parentId,
            SlotName = obj.slotId,
        };
    }
}
