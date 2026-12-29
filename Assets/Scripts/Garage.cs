using System.Globalization;
using UnityEngine;

// Coins, bought skins and exhausts, and the chosen ones (all kept between games). Prices and race prizes are here.
public static class Garage
{
    public enum Tier { Free, Common, Rare, Epic, Legendary }

    public class Skin
    {
        public string id, en, tr;   // id = picture name: Assets/Resources/Skins/Skin<id>
        public int price;
        public Tier tier;
        public bool exhaust;        // an exhaust trail, not a car
        public bool fresh;          // new in this version: NEW tag in the shop and a place on the main menu
        public string Key { get { return (exhaust ? "Trail_" : "Skin_") + id; } }
        public string ChosenKey { get { return exhaust ? "SelectedTrail" : "SelectedSkin"; } }
        public Skin(string id, string en, string tr, int price, Tier tier)
        { this.id = id; this.en = en; this.tr = tr; this.price = price; this.tier = tier; }
    }

    public static readonly Skin[] Skins =
    {
        new Skin("Red", "RED", "KIRMIZI", 0, Tier.Free),
        new Skin("Candy", "CANDY", "ŞEKER", 800, Tier.Common),
        new Skin("Panda", "PANDA", "PANDA", 900, Tier.Common) { fresh = true },
        new Skin("Army", "ARMY", "ASKER", 1000, Tier.Common),
        new Skin("Bee", "BEE", "ARI", 1000, Tier.Common),
        new Skin("Melon", "MELON", "KARPUZ", 1100, Tier.Common) { fresh = true },
        new Skin("Flame", "FLAME", "ALEV", 1200, Tier.Common),
        new Skin("Race", "RACE FLAG", "DAMALI", 1400, Tier.Rare) { fresh = true },
        new Skin("Ice", "ICE", "BUZ", 1500, Tier.Rare),
        new Skin("Police", "POLICE", "POLİS", 1500, Tier.Rare),
        new Skin("Sakura", "SAKURA", "SAKURA", 1600, Tier.Rare) { fresh = true },
        new Skin("Shark", "SHARK", "KÖPEKBALIĞI", 1650, Tier.Rare),
        new Skin("Tiger", "TIGER", "KAPLAN", 1700, Tier.Rare),
        new Skin("Pirate", "PIRATE", "KORSAN", 1800, Tier.Rare),
        new Skin("Mermaid", "MERMAID", "DENİZ KIZI", 1900, Tier.Rare) { fresh = true },
        new Skin("Toxic", "TOXIC", "TOKSİK", 2000, Tier.Epic),
        new Skin("Cyber", "CYBER", "SİBER", 2500, Tier.Epic),
        new Skin("Lava", "LAVA", "LAV", 2500, Tier.Epic),
        new Skin("Retro", "RETRO", "RETRO", 2600, Tier.Epic) { fresh = true },
        new Skin("Unicorn", "UNICORN", "UNICORN", 2800, Tier.Epic) { fresh = true },
        new Skin("Galaxy", "GALAXY", "GALAKSİ", 3000, Tier.Legendary),
        new Skin("Dragon", "DRAGON", "EJDERHA", 4000, Tier.Legendary),
        new Skin("Phoenix", "PHOENIX", "ANKA", 4500, Tier.Legendary) { fresh = true },
        new Skin("King", "KING", "KRAL", 5000, Tier.Legendary),
    };

    // What comes out of the exhaust. Picture for the shop: Assets/Resources/Trails/Trail<id>, looks: CarSmoke
    public static readonly Skin[] Exhausts =
    {
        new Skin("Smoke", "SMOKE", "DUMAN", 0, Tier.Free) { exhaust = true },
        new Skin("Bubble", "BUBBLES", "BALONCUK", 400, Tier.Common) { exhaust = true },
        new Skin("Pink", "PINK SMOKE", "PEMBE DUMAN", 500, Tier.Common) { exhaust = true, fresh = true },
        new Skin("Blue", "BLUE SMOKE", "MAVİ DUMAN", 500, Tier.Common) { exhaust = true, fresh = true },
        new Skin("Fire", "FIRE", "ALEV", 600, Tier.Common) { exhaust = true },
        new Skin("Toxic", "TOXIC SMOKE", "ZEHİRLİ DUMAN", 700, Tier.Common) { exhaust = true, fresh = true },
        new Skin("Heart", "HEARTS", "KALP", 800, Tier.Rare) { exhaust = true },
        new Skin("Snow", "SNOW", "KAR TANESİ", 900, Tier.Rare) { exhaust = true, fresh = true },
        new Skin("Star", "STARS", "YILDIZ", 1000, Tier.Rare) { exhaust = true },
        new Skin("Music", "MUSIC", "MÜZİK", 1100, Tier.Rare) { exhaust = true, fresh = true },
        new Skin("Petal", "BLOSSOMS", "ÇİÇEK", 1200, Tier.Rare) { exhaust = true, fresh = true },
        new Skin("Neon", "NEON", "NEON", 1500, Tier.Epic) { exhaust = true },
        new Skin("Bolt", "LIGHTNING", "ŞİMŞEK", 1700, Tier.Epic) { exhaust = true, fresh = true },
        new Skin("Gold", "GOLD DUST", "ALTIN TOZU", 2000, Tier.Epic) { exhaust = true },
        new Skin("Magic", "MAGIC SMOKE", "RENKLİ DUMAN", 2500, Tier.Legendary) { exhaust = true, fresh = true },
        new Skin("Rainbow", "RAINBOW", "GÖKKUŞAĞI", 3000, Tier.Legendary) { exhaust = true },
    };

    // Coins for 1st, 2nd and 3rd place
    static readonly int[] Prizes = { 100, 70, 50 };

    // place: 1 = winner
    public static int PrizeFor(int place) { return place >= 1 && place <= Prizes.Length ? Prizes[place - 1] : 0; }

    public static int Coins
    {
        get { return PlayerPrefs.GetInt("Coins", 0); }
        private set { PlayerPrefs.SetInt("Coins", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static void AddCoins(int amount) { Coins += amount; }

    public static bool Owns(Skin s) { return s.price == 0 || PlayerPrefs.GetInt(s.Key, 0) == 1; }

    public static Skin Selected { get { return ChosenFrom(Skins); } }
    public static Skin SelectedExhaust { get { return ChosenFrom(Exhausts); } }

    public static Skin ChosenFrom(Skin[] list)
    {
        string id = PlayerPrefs.GetString(list[0].ChosenKey, list[0].id);
        foreach (Skin s in list) if (s.id == id && Owns(s)) return s;
        return list[0];
    }

    public static void Select(Skin s)
    {
        if (!Owns(s)) return;
        PlayerPrefs.SetString(s.ChosenKey, s.id);
        PlayerPrefs.Save();
    }

    // Pays for the skin; false when there are not enough coins
    public static bool Buy(Skin s)
    {
        if (Owns(s)) return true;
        if (Coins < s.price) return false;
        PlayerPrefs.SetInt(s.Key, 1);
        Coins -= s.price;   // also saves
        return true;
    }

    public static Sprite Picture(Skin s) { return Resources.Load<Sprite>((s.exhaust ? "Trails/Trail" : "Skins/Skin") + s.id); }

    // 1200 -> "1,200" (English) or "1.200" (Turkish)
    public static string Number(int n)
    {
        string t = n.ToString("#,0", CultureInfo.InvariantCulture);
        return Loc.TR ? t.Replace(',', '.') : t;
    }
}
