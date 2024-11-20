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
}
