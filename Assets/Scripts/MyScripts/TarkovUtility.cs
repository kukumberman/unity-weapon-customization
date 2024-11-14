using EFT.InventoryLogic;

public static class TarkovUtility
{
    public static string GetModSlotName(EWeaponModType modType)
    {
        if (modType <= EWeaponModType.mod_foregrip)
        {
            if (modType <= EWeaponModType.mod_magazine)
            {
                if (modType == EWeaponModType.mod_stock)
                {
                    return "Stock";
                }
                if (modType == EWeaponModType.mod_magazine)
                {
                    return "Magazine";
                }
            }
            else
            {
                if (modType == EWeaponModType.mod_barrel)
                {
                    return "Barrel";
                }
                if (modType == EWeaponModType.mod_foregrip)
                {
                    return "Foregrip";
                }
            }
        }
        else if (modType <= EWeaponModType.mod_charge)
        {
            if (modType == EWeaponModType.mod_reciever)
            {
                return "Receiver";
            }
            if (modType == EWeaponModType.mod_charge)
            {
                return "Charge";
            }
        }
        else
        {
            if (modType == EWeaponModType.mod_pistol_grip)
            {
                return "PGrip";
            }
            if (modType == EWeaponModType.mod_mag_shaft)
            {
                return "Shaft";
            }
        }
        return modType.ToString();
    }

    public static EModClass GetSlotModClass(EWeaponModType modType)
    {
        if (modType <= EWeaponModType.mod_handguard)
        {
            if (modType <= EWeaponModType.mod_stock)
            {
                if (modType == EWeaponModType.mod_mount || modType == EWeaponModType.mod_stock)
                {
                    return EModClass.Gear;
                }
            }
            else if (
                modType == EWeaponModType.mod_magazine
                || modType == EWeaponModType.mod_barrel
                || modType == EWeaponModType.mod_handguard
            )
            {
                return EModClass.Gear;
            }
        }
        else if (modType <= EWeaponModType.mod_charge)
        {
            if (modType == EWeaponModType.mod_reciever || modType == EWeaponModType.mod_charge)
            {
                return EModClass.Gear;
            }
        }
        else
        {
            if (modType == EWeaponModType.mod_pistol_grip || modType == EWeaponModType.mod_launcher)
            {
                return EModClass.Gear;
            }
            if (modType == EWeaponModType.mod_mag_shaft)
            {
                return EModClass.Gear;
            }
        }
        return EModClass.Functional;
    }
}
