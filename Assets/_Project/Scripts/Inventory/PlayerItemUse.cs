using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Inventory))]
[RequireComponent(typeof(PlayerStats))]
[RequireComponent(typeof(PlayerController))]
public class PlayerItemUse : MonoBehaviour
{
    [Header("Health Potion")]
    public float potionHeal = 30f;

    [Header("Weapon Upgrade")]
    public float weaponDamageBonus = 3f;

    [Header("Armor Upgrade")]
    public float armorBonus = 0.10f;

    [Range(0f, 0.8f)]
    public float maxArmorReduction = 0.5f;

    [Min(1)] public int maxWeaponUpgrades = 5;
    public int WeaponUpgradeLevel { get; private set; }
    private Inventory inventory;
    private PlayerStats stats;
    private PlayerController controller;

    void Awake()
    {
        inventory = GetComponent<Inventory>();
        stats = GetComponent<PlayerStats>();
        controller = GetComponent<PlayerController>();
    }

    void Update()
    {
        if (!RefactoryUILayout.CanDraw(this) || stats.IsDead || Keyboard.current == null)
            return;

        // 1 - Health Potion
        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            UseHealthPotion();
        }

        // 2 - Weapon Upgrade
        if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            UseWeaponUpgrade();
        }

        // 3 - Armor Upgrade
        if (Keyboard.current.digit3Key.wasPressedThisFrame)
        {
            UseArmorUpgrade();
        }
    }

    public bool TryEatFood(string id)
    {
        if (stats == null || stats.IsDead || !RefactoryUILayout.CanDraw(this)) return false;
        var food = ItemDatabase.Find(id);
        if (food == null || !food.IsFood) return false;
        float hunger = Mathf.Min(food.hungerRestore, stats.maxHunger - stats.Hunger);
        float health = Mathf.Min(food.healthRestore, stats.maxHealth - stats.Health);
        if (hunger <= 0f && health <= 0f)
        {
            GameplayFeedback.Show(Loc.T("Jedlo teraz nepotrebujes"));
            return false;
        }
        if (!inventory.RemoveItem(id, 1)) return false;
        if (hunger > 0f) stats.Eat(hunger);
        if (health > 0f) stats.Heal(health);
        GameplayFeedback.Show(Loc.T(food.name) + (hunger > 0 ? $" +{hunger:0.#} {Loc.T("jedla")}" : "") +
            (health > 0 ? $" +{health:0.#} HP" : ""));
        return true;
    }

    public bool UseHealthPotion()
    {
        if(stats.IsDead || !RefactoryUILayout.CanDraw(this))return false;
        if(stats.Health>=stats.maxHealth){GameplayFeedback.Show(Loc.T("Zdravie je plne"));return false;}
        if(!inventory.RemoveItem("health_potion",1)){GameplayFeedback.Show(Loc.T("Nemas liecivy elixir"));return false;}
        stats.Heal(potionHeal);GameplayFeedback.Show(Loc.T("Obnovene zdravie: +")+potionHeal);return true;
    }
    public bool UseWeaponUpgrade()
    {
        if(stats.IsDead || !RefactoryUILayout.CanDraw(this))return false;
        if(WeaponUpgradeLevel>=maxWeaponUpgrades){GameplayFeedback.Show(Loc.T("Zbran je maximalne vylepsena"));return false;}
        if(!inventory.RemoveItem("weapon_upgrade",1)){GameplayFeedback.Show(Loc.T("Chyba vylepsenie zbrane"));return false;}
        WeaponUpgradeLevel++;controller.projectileDamage+=weaponDamageBonus;
        GameplayFeedback.Show(Loc.T("Zbran +")+weaponDamageBonus+" DMG ("+WeaponUpgradeLevel+"/"+maxWeaponUpgrades+")");return true;
    }
    public bool UseArmorUpgrade()
    {
        if(stats.IsDead || !RefactoryUILayout.CanDraw(this))return false;
        var buffs=GetComponent<PlayerBuffs>();
        float temporary=buffs!=null ? buffs.ShieldContribution : 0f;
        float baseArmor=Mathf.Max(0,stats.armorReduction-temporary);
        if(baseArmor>=maxArmorReduction-.0001f){GameplayFeedback.Show(Loc.T("Pancier je maximalne vylepseny"));return false;}
        if(!inventory.RemoveItem("armor_upgrade",1)){GameplayFeedback.Show(Loc.T("Chyba vylepsenie panciera"));return false;}
        stats.armorReduction+=Mathf.Min(armorBonus,maxArmorReduction-baseArmor);
        GameplayFeedback.Show(Loc.T("Pancier: ")+Mathf.RoundToInt((stats.armorReduction-temporary)*100)+" %");return true;
    }

    void OnGUI()
    {
        if (!RefactoryUILayout.CanDraw(this)) return;
        using (RefactoryUILayout.Begin(this))
        {
            if (inventory == null || stats == null || controller == null)
                return;

            float width = Mathf.Min(340f, RefactoryUILayout.Width - 20f);

            Rect box = new Rect(
                10,
                Mathf.Max(10, RefactoryUILayout.Height - 125),
                width,
                115
            );

            string info =
                "ITEMS / UPGRADES\n" +
                "1 - Potion: " +
                inventory.GetItemCount("health_potion") + "\n" +
                "2 - Weapon: " +
                inventory.GetItemCount("weapon_upgrade") +
                " | DMG: " + controller.projectileDamage + "\n" +
                "3 - Armor: " +
                inventory.GetItemCount("armor_upgrade") +
                " | Protection: " +
                Mathf.RoundToInt(stats.armorReduction * 100f) + "%";

            GUI.Box(box, info);
        }
    }
}
