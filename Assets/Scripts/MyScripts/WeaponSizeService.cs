using System.Collections.Generic;
using EFT.InventoryLogic;
using UnityEngine;

public sealed class WeaponSizeService
{
    private readonly MyWeaponRepository _weaponRepository;

    public WeaponSizeService(MyWeaponRepository weaponRepository)
    {
        _weaponRepository = weaponRepository;
    }

    public Vector2Int CalculateSize(MyWeapon weapon)
    {
        var dict = weapon.BuildDict();

        var dictOfChildrens = weapon.BuildDictOfDynamicChildrens();

        var root = weapon.Items[0];
        var rootItem = _weaponRepository.GetItemById(root.StaticId);

        var stack = new Stack<string>();
        stack.Push(root.Id);

        var op1 = new ExtraSize();

        while (stack.TryPop(out var dynamicId))
        {
            var part = dict[dynamicId];
            var list = dictOfChildrens[dynamicId];
            var item = _weaponRepository.GetItemById(part.StaticId);

            if (list.Count > 0 && item._props.MergesWithChildren)
            {
                foreach (var childId in list)
                {
                    stack.Push(childId);
                }
            }

            var op2 = FromTemplate(item);
            op1 = ExtraSize.Merge(op1, op2);
        }

        return op1.Apply(rootItem._props.Width, rootItem._props.Height);
    }

    private static ExtraSize FromTemplate(SerializedItem item)
    {
        var props = item._props;

        return new ExtraSize
        {
            Left = props.ExtraSizeForceAdd ? 0 : props.ExtraSizeLeft,
            Right = props.ExtraSizeForceAdd ? 0 : props.ExtraSizeRight,
            Up = props.ExtraSizeForceAdd ? 0 : props.ExtraSizeUp,
            Down = props.ExtraSizeForceAdd ? 0 : props.ExtraSizeDown,
            ForcedLeft = props.ExtraSizeForceAdd ? props.ExtraSizeLeft : 0,
            ForcedRight = props.ExtraSizeForceAdd ? props.ExtraSizeRight : 0,
            ForcedUp = props.ExtraSizeForceAdd ? props.ExtraSizeUp : 0,
            ForcedDown = props.ExtraSizeForceAdd ? props.ExtraSizeDown : 0
        };
    }
}
