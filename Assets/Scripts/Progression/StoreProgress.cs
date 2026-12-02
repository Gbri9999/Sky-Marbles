using UnityEngine;

public static class StoreProgress
{
    public const string Pixie = "Store.Pixie";
    public const string Backpack = "Store.Backpack";
    public const string AmuletSlot3 = "Store.AmuletSlot3";
    public const string NewLockerItem = "Locker.NewPurchase";
    public const string Coins = "SaveCoins";
    public const string Bluey = "Bluey";
    public const string Breeze = "Store.Breeze";
    public const string Bouncy = "Store.Bouncy";
    public const string Bravy = "Store.Bravy";
    public const string Marinee = "Store.Marinee";
    public const string Candy = "Store.Candy";
    public const string Creator = "Store.Creator";
    public const string Sky = "Store.Sky";
    public const string Galaxy = "Store.Galaxy";
    public const string Goldy = "Store.Goldy";
    public const string Loki = "Store.Loki";
    public const string Hamburger = "Store.Hamburger";
    public const string MoneyBag = "Store.MoneyBag";
    public const string Volty = "Store.Volty";
    public const string DoubleJump = "Store.DoubleJump";
    public const string Magnet = "Store.Magnet";
    public const string Aspirator = "Store.Aspirator";
    public const string PatrickTotem = "Store.PatrickTotem";
    public const string Cheese = "Store.Cheese";
    public const string Cyclops = "Store.Cyclops";
    public const string Shadow = "Store.Shadow";
    public const string Dash = "Store.Dash";
    public const string SelectedCharacter = "Store.SelectedCharacter";
    public const string AmuletSlot1 = "Store.AmuletSlot1";
    public const string AmuletSlot2 = "Store.AmuletSlot2";

    public static int Price(string id) => id switch
    {
        Bluey => 0,
        DoubleJump => 6,
        Magnet => 12,
        Breeze => 20,
        PatrickTotem => 30,
        Bouncy => 35,
        Bravy => 70,
        Cheese => 90,
        Volty => 100,
        Dash => 100,
        Hamburger => 110,
        Cyclops => 120,
        Shadow => 150,
        MoneyBag => 180,
        Aspirator => 190,
        Marinee => 200,
        Pixie => 220,
        Backpack => 300,
        Loki => 350,
        Sky => 360,
        Goldy => 400,
        Galaxy => 450,
        Candy => 590,
        Creator => 2500,
        _ => throw new System.ArgumentException("Unknown store item: " + id)
    };

    private static readonly string[] Purchasable = { DoubleJump, Magnet, Breeze, PatrickTotem, Bouncy, Bravy, Cheese, Volty, Dash, Hamburger, Cyclops, Shadow, MoneyBag, Aspirator, Marinee, Pixie, Backpack, Loki, Sky, Goldy, Galaxy, Candy, Creator };

    public static bool CanBuySomething()
    {
        int coins = PlayerPrefs.GetInt(Coins);
        foreach (string item in Purchasable)
            if ((item != Creator || CreatorDiscovery.Complete) && !IsOwned(item) && coins >= Price(item)) return true;
        return false;
    }

    public static string Equipment(string key, string fallback = "")
    {
        if (SandboxSession.Active) return SandboxSession.Equipment.TryGetValue(key, out string value) ? value : fallback;
        return PlayerPrefs.GetString(key, fallback);
    }

    public static void Equip(string key, string value)
    {
        if (SandboxSession.Active) SandboxSession.Equipment[key] = value;
        else { PlayerPrefs.SetString(key, value); ProgressBackup.Save(); }
    }

    public static bool IsOwned(string id)
    {
        return (!string.IsNullOrEmpty(id) && SandboxSession.Active) || id == Bluey || PlayerPrefs.GetInt(id, 0) == 1;
    }

    public static bool IsEquipped(string id)
    {
        return IsOwned(id) &&
               (Equipment(AmuletSlot1) == id ||
                Equipment(AmuletSlot2) == id ||
                IsOwned(Backpack) && Equipment(AmuletSlot3) == id);
    }

    public static bool IsMarble(string id)
    {
        return id == Bluey || id == Breeze || id == Bouncy || id == Bravy || id == Volty || id == Marinee || id == Loki || id == Goldy || id == Candy || id == Sky || id == Galaxy || id == Creator;
    }

    public static void ConfigureShadowPlatform(Collider2D platform)
    {
        if (platform == null || !IsEquipped(Shadow)) return;
        PlatformEffector2D effector = platform.GetComponent<PlatformEffector2D>();
        if (effector == null) effector = platform.gameObject.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 120f;
        platform.usedByEffector = true;
    }

    public static bool IsActiveAmulet(string id)
    {
        return id == Pixie || id == Cheese || id == Dash || id == Hamburger;
    }

    public static readonly string[] SlotKeys = { AmuletSlot1, AmuletSlot2, AmuletSlot3 };

    public static int ActiveHudIndex(string id)
    {
        int index = 0;
        foreach (string key in SlotKeys)
        {
            string charm = Equipment(key);
            if (charm == id) return index;
            if (IsActiveAmulet(charm) && IsOwned(charm)) index++;
        }
        return 0;
    }
}
