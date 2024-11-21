using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class WeaponHashService
{
    private readonly MyWeaponRepository _weaponRepository;

    public WeaponHashService(MyWeaponRepository weaponRepository)
    {
        _weaponRepository = weaponRepository;
    }

    public string ComputeHash(MyWeapon weapon)
    {
        var list = GetSortedFlatList(weapon);

        var hash = new Hash128();

        foreach (var id in list)
        {
            hash.Append(id);
        }

        return hash.ToString();
    }

    public bool WeaponHasMissingVitalParts(MyWeapon weapon)
    {
        var missingSlots = GetListOfMissingVitalParts(weapon);

        return missingSlots.Count > 0;
    }

    private List<string> GetListOfMissingVitalParts(MyWeapon weapon)
    {
        var missingSlots = new List<string>();

        var dict = weapon.BuildDict();
        var dict2 = weapon.BuildDictOfDynamicChildrens();
        var dict3 = BuildSlotDict(weapon);

        var queue = new Queue<string>();

        queue.Enqueue(weapon.Items[0].Id);

        while (queue.TryDequeue(out var id))
        {
            var part = dict[id];
            var staticItem = _weaponRepository.GetItemById(part.StaticId);

            Debug.Assert(staticItem != null);
            Debug.Assert(staticItem._props.Slots != null);

            var slots = staticItem._props.Slots;

            var hashSet = dict3[id];

            foreach (var slot in slots)
            {
                if (slot._required && !hashSet.Contains(slot._name))
                {
                    missingSlots.Add(slot._name);
                }
            }

            var children = dict2[id];

            foreach (var childrenId in children)
            {
                queue.Enqueue(childrenId);
            }
        }

        return missingSlots;
    }

    private List<string> GetSortedFlatList(MyWeapon weapon)
    {
        EnsureWeaponRootIsFirst(weapon);

        var dict = BuildSortedDict(weapon);

        var sortedList = new List<string>();

        var queue = new Queue<string>();

        queue.Enqueue(weapon.Items[0].Id);

        // todo: avoid this call, it was made before
        var dict2 = weapon.BuildDict();

        while (queue.TryDequeue(out var id))
        {
            var staticId = dict2[id].StaticId;
            sortedList.Add(staticId);

            var children = dict[id];

            foreach (var childrenId in children)
            {
                queue.Enqueue(childrenId);
            }
        }

        return sortedList;
    }

    private Dictionary<string, List<string>> BuildSortedDict(MyWeapon weapon)
    {
        var dict = weapon.BuildDict();

        var dictOfChildrens = weapon.BuildDictOfDynamicChildrens();

        foreach (var (id, list) in dictOfChildrens)
        {
            if (list.Count == 0)
            {
                continue;
            }

            var part = dict[id];
            var staticItem = _weaponRepository.GetItemById(part.StaticId);

            Debug.Assert(staticItem != null);
            Debug.Assert(staticItem._props.Slots != null);

            var slots = staticItem._props.Slots;

            var slotsOrder = slots
                .Select((x, idx) => new KeyValuePair<string, int>(x._name, idx))
                .ToDictionary(x => x.Key, x => x.Value);

            list.Sort(
                (a, b) =>
                {
                    var partA = dict[a];
                    var partB = dict[b];
                    var orderA = slotsOrder[partA.SlotName];
                    var orderB = slotsOrder[partB.SlotName];

                    return orderA.CompareTo(orderB);
                }
            );
        }

        return dictOfChildrens;
    }

    private static void EnsureWeaponRootIsFirst(MyWeapon weapon)
    {
        if (weapon.Items.Count <= 1)
        {
            return;
        }

        var firstItem = weapon.Items[0];

        if (IsRoot(firstItem))
        {
            return;
        }

        var index = weapon.Items.FindIndex(IsRoot);

        Debug.Assert(index != -1);

        var rootItem = weapon.Items[index];
        weapon.Items[0] = rootItem;
        weapon.Items[index] = firstItem;
    }

    private static bool IsRoot(MyWeaponPart part)
    {
        return string.IsNullOrEmpty(part.ParentId);
    }

    private static Dictionary<string, HashSet<string>> BuildSlotDict(MyWeapon weapon)
    {
        var dict = new Dictionary<string, HashSet<string>>();

        var length = weapon.Items.Count;

        for (var i = 0; i < length; i++)
        {
            var item = weapon.Items[i];

            dict.Add(item.Id, new HashSet<string>());
        }

        for (int i = 0; i < length; i++)
        {
            var item = weapon.Items[i];

            if (item.ParentId == null)
            {
                continue;
            }

            if (dict.TryGetValue(item.ParentId, out var hashSet))
            {
                hashSet.Add(item.SlotName);
            }
        }

        return dict;
    }
}
