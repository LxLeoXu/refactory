using UnityEngine;

// Research is permanent; issued weapons are scoped to a single expedition.
public static class FactoryPrototypeResearch
{
    public static string ItemId(FactoryWeapons.WeaponType type) => type == FactoryWeapons.WeaponType.ScrapShotgun ? "factory_scrap_shotgun" : type == FactoryWeapons.WeaponType.CrystalRifle ? "factory_crystal_rifle" : type == FactoryWeapons.WeaponType.FurnaceCannon ? "factory_furnace_cannon" : "";
    public static bool TryType(string id, out FactoryWeapons.WeaponType type)
    {
        for (int i = 1; i <= 3; i++)
            if (id == ItemId((FactoryWeapons.WeaponType)i)) { type = (FactoryWeapons.WeaponType)i; return true; }
        type = FactoryWeapons.WeaponType.Starter; return false;
    }
    public static bool IsUnlocked(FactoryWeapons.WeaponType type) => type != FactoryWeapons.WeaponType.Starter && PlayerPrefs.GetInt("FactoryPrototype.v1." + ItemId(type), 0) == 1;
    public static void Unlock(FactoryWeapons.WeaponType type)
    {
        if (type == FactoryWeapons.WeaponType.Starter) return;
        PlayerPrefs.SetInt("FactoryPrototype.v1." + ItemId(type), 1); PlayerPrefs.Save();
    }
}
