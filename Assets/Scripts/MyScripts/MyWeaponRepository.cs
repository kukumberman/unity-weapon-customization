using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

public sealed class MyWeaponRepository
{
    private List<JObject> _items;
    private Dictionary<string, JObject> _itemsMap;
    private Dictionary<string, List<string>> _weaponTypeToWeaponIds;

    public Dictionary<string, List<string>> WeaponTypeToWeaponIds => _weaponTypeToWeaponIds;

    public bool TryGetItem(string staticId, out JObject item)
    {
        return _itemsMap.TryGetValue(staticId, out item);
    }

    public JObject GetItemById(string staticId)
    {
        return _itemsMap[staticId];
    }

    public void Create(List<JObject> items)
    {
        _items = items;

        _itemsMap = items.ToDictionary((x) => x["_id"].ToString());

        PopulateWeapons();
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
            if (!TryGetItem(currentId, out var obj))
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
}
