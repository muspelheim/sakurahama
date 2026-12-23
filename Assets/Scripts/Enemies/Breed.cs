using UnityEngine;

namespace Street
{
    /// One row per kind of zombie. To add a kind: a name in ZombieKind, a row here, and its gear in Zombie.Equip.
    public class Breed
    {
        public string name;
        /// Steps per second: every zombie gets its own between the two.
        public float slow = 1.1f, fast = 1.9f;
        /// Health, and how much every wave adds.
        public float hp = 90, more = 8;
        /// How much of a beating it stands before it is knocked off its feet.
        public float hold = 66;
        /// Share of its health a leg or an arm takes before it comes off.
        public float leg = 0.40f, arm = 0.44f;
        public float small = 0.96f, tall = 1.05f;
        public float claws = 12;
        public int price = 100;
        /// Null = anything from the wardrobe.
        public Color? coat;
        /// Chances: comes straight at her instead of around; sidesteps and dashes; throws things; climbs over covers.
        public float straight = 0.4f, quick = 0.25f, thrower = 0.2f, climber = 0.55f;
        /// Head, body, shoulders.
        public float helmet, armour, pads;
        /// From which wave it comes, how often against the others, how much more often with every wave, how many at once.
        public int from = 99, most = 3;
        public float often, oftener;
        /// How it is introduced.
        public string jp = "", title = "", about = "";

        static readonly Color Coat = new Color(0.92f, 0.94f, 0.98f);
        static readonly Breed[] all =
        {
            new Breed { name = "Walker", from = 1, often = 10, most = 99 },
            new Breed { name = "Runner", slow = 4.3f, fast = 5.1f, hp = 60, hold = 52, price = 130,
                coat = new Color(0.62f, 0.2f, 0.22f), straight = 0.2f, quick = 1, thrower = 0, climber = 1, from = 2, often = 2,
                oftener = 0.6f, most = 5 },
            new Breed { name = "Worker", slow = 1.2f, fast = 1.5f, hp = 175, hold = 125, leg = 0.36f, small = 1.1f, tall = 1.1f,
                claws = 20, price = 180, coat = new Color(0.95f, 0.82f, 0.2f), quick = 0, thrower = 1, climber = 1, from = 3,
                often = 2, oftener = 0.2f, most = 4 },
            new Breed { name = "Bomber", slow = 1.5f, fast = 1.5f, hp = 120, hold = 105, price = 200, coat = Coat, straight = 0.7f,
                quick = 0, thrower = 0, from = 3, often = 1.6f, oftener = 0.35f, jp = "食べ放題の佐藤", title = "САТО «ВСЁ ВКЛЮЧЕНО»",
                about = "Съел шведский стол. Со столом. Взрывается." },
            new Breed { name = "Spitter", slow = 1.7f, fast = 1.7f, hp = 85, hold = 60, price = 160, coat = Coat, quick = 0,
                thrower = 0, from = 2, often = 1.5f, oftener = 0.3f, jp = "二次会の田中", title = "ТАНАКА С ТРЕТЬЕЙ ВЕЧЕРИНКИ",
                about = "Держит дистанцию. Ужин не держит. Прячься за укрытие." },
            new Breed { name = "Samurai", slow = 2.2f, fast = 2.2f, hp = 130, hold = 95, small = 1.08f, tall = 1.08f, price = 300,
                coat = new Color(0.16f, 0.16f, 0.24f), quick = 1, thrower = 0, climber = 1, helmet = 90, armour = 150, pads = 50,
                from = 4, often = 1.4f, oftener = 0.4f, jp = "時給九百円の侍", title = "САМУРАЙ НА ПОЛСТАВКИ",
                about = "Отбивает пули. По ногам не отбивает." },
            new Breed { name = "Boss", slow = 1.9f, fast = 1.9f, hp = 3900, more = 158, leg = 0.13f, arm = 0.13f,
                small = Zombie.BossScale, tall = Zombie.BossScale, price = 5000, coat = new Color(0.12f, 0.36f, 0.24f), quick = 0,
                thrower = 0, helmet = 420, armour = 700, pads = 220 },
        };
        public static Breed Of(ZombieKind k) => all[(int)k];
        public static int Count => all.Length;
        public float Odds(int wave) => wave < from ? 0 : often + oftener * wave;
        public Color Coloured => coat ?? Color.HSVToRGB(Random.value, Random.Range(0.05f, 0.3f), Random.Range(0.45f, 0.85f));
    }
}
