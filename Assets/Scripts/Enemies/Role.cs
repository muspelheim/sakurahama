using UnityEngine;

namespace Street
{
    public enum Lord { Manager, Singer, Director }

    /// One row per boss: who he is and what he shouts. How he fights: Boss.cs (the manager), Singer.cs, Director.cs.
    public class Role
    {
        public string jp, name, voice;
        public float hp = 1;
        public Color coat;
        /// Plates: head, chest, shoulders; the robot wears one on every part.
        public float helmet, armour, pads, shell;
        public string hello, call, crawlCall, moreCall, hurl, kneel, legOff, legsOff, rightOff, leftOff, armsOff, bye, end;
        /// Said when a third, then two thirds of him are gone.
        public string[] phase;
        /// What he calls himself on his card; null = the list of the manager.
        public string[] titles;

        static readonly Role[] all =
        {
            new Role { jp = "店長", name = "УПРАВЛЯЮЩИЙ САДАМИЦУ", voice = "УПРАВЛЯЮЩИЙ", coat = new Color(0.12f, 0.36f, 0.24f),
                helmet = 420, armour = 700, pads = 220, hello = "ДОБРО! ПОЖАЛОВАТЬ! В НАШ! МАГАЗИН!",
                call = "ПЕРСОНАЛ! К НАМ ПОКУПАТЕЛЬ!", moreCall = "ВТОРАЯ КАССА! СРОЧНО! ВТОРАЯ КАССА!",
                crawlCall = "КТО-НИБУДЬ! ПОДАЙТЕ МНЕ СТРЕМЯНКУ! И НОГУ!", hurl = "ДОСТАВКА! РАСПИШИТЕСЬ ЛИЦОМ!",
                kneel = "ПРОИЗВОДСТВЕННАЯ ТРАВМА! ГДЕ ЖУРНАЛ УЧЁТА?!", legOff = "НОГА НЕ ВХОДИТ В ГАРАНТИЮ!!!",
                legsOff = "ПРЕДЛАГАЮ НИЧЬЮ!", rightOff = "ЭТО БЫЛА МОЯ РАБОЧАЯ РУКА! Я ЕЮ ПОДПИСЫВАЛ ОТКАЗЫ!",
                leftOff = "ЛЕВАЯ БЫЛА ДЛЯ КОФЕ!", armsOff = "ХОРОШО. БУДУ ОБСЛУЖИВАТЬ ГОЛОВОЙ!", bye = "Приходите... к нам... ещё...",
                phase = new[] { "", "ВАМ ЧЕК НУЖЕН?! ЧЕК НУЖЕН?! Я СПРАШИВАЮ: ЧЕК?!", "ЭТО ДАЖЕ НЕ МОЯ ВТОРАЯ ФОРМА! НО БЮДЖЕТ СЕРИИ КОНЧИЛСЯ!" } },
            new Role { jp = "カラオケ課長", name = "НАЧАЛЬНИК ХАМАДА, ЛЕГЕНДА КАРАОКЕ", voice = "ХАМАДА", hp = 0.72f,
                coat = new Color(0.86f, 0.16f, 0.52f), pads = 170, hello = "РАЗ-РАЗ! ПРОВЕРКА! НИКТО НЕ УЙДЁТ, ПОКА Я НЕ СПОЮ!",
                call = "ПОДТАНЦОВКА, НА СЦЕНУ! ОТГУЛЫ ОТМЕНЯЮТСЯ!", moreCall = "ПРИПЕВ ПОЮТ ВСЕ! ДАЖЕ МЁРТВЫЕ!",
                crawlCall = "Я ПОЮ И ЛЁЖА! ЭТО НАЗЫВАЕТСЯ БАЛЛАДА!", hurl = "ЭТО ВАМ НА БИС!",
                kneel = "НИЧЕГО! ЭТО Я ТАК КЛАНЯЮСЬ ПУБЛИКЕ!", legOff = "НОГА УШЛА В СОЛЬНУЮ КАРЬЕРУ!",
                legsOff = "ТЕПЕРЬ ТОЛЬКО АКУСТИКА!", rightOff = "МИКРОФОН! КТО УНЁС МИКРОФОН?! ВМЕСТЕ С РУКОЙ!",
                leftOff = "ЭТОЙ РУКОЙ Я ДЕРЖАЛ НОТУ!", armsOff = "А КАПЕЛЛА! БЕЗ РУК! КАК НАСТОЯЩИЙ АРТИСТ!",
                bye = "Продлите... ещё... на полчаса...", end = "Время вышло. Комната 7 просит освободить микрофон.",
                titles = new[] { "Тот, Кто Держит Микрофон С 1983 Года",
                "Сёгун Комнаты Номер Семь", "Обладатель Грамоты «Спасибо За Участие»",
                "Гроза Бокалов И Соседей", "Единственный, Кто Поёт Проигрыш",
                "...и по совместительству начальник логистики" }, phase = new[] { "",
                "ПОВЫШАЕМ ТОНАЛЬНОСТЬ! НА ДВА! НЕТ! НА ПЯТЬ!", "ПОСЛЕДНЯЯ ПЕСНЯ! ДЛИТСЯ ОДИННАДЦАТЬ МИНУТ!" } },
            new Role { jp = "社長ロボ", name = "ДИРЕКТОР ТОКУГАВА В РОБОТЕ «ДЖИХАН-9000»", voice = "ДИРЕКТОР", hp = 0.6f,
                coat = new Color(0.10f, 0.10f, 0.14f), helmet = 230, armour = 620, pads = 170, shell = 190,
                hello = "РОБОТ ЭКОЛОГИЧНЫЙ! РАБОТАЕТ НА СТАЖЁРАХ!", call = "ОТДЕЛ КАДРОВ! ПРИШЛИТЕ КАДРЫ!",
                moreCall = "ВСЕ НА СОВЕЩАНИЕ! СТОЯ! ЗУБАМИ!", crawlCall = "ЭТО НЕ ПАДЕНИЕ! ЭТО КОРРЕКЦИЯ РЫНКА!", hurl = "ВАША СДАЧА!",
                kneel = "ПЕРЕГРЕВ! ВЫТАЩИТЕ СТАЖЁРА ИЗ РЕДУКТОРА!", legOff = "НОГУ СПИСАТЬ! ПО СТАТЬЕ «ПРОЧЕЕ»!",
                legsOff = "АКТИВЫ НА ПОЛУ! ПОКУПАЙТЕ АКТИВЫ!", rightOff = "МОНЕТОПРИЁМНИК! ТАМ БЫЛИ МОИ ПЯТЬСОТ ИЕН!",
                leftOff = "ЭТО БЫЛА РУКА ПОМОЩИ МАЛОМУ БИЗНЕСУ!", armsOff = "УПРАВЛЯЮ БЕЗ РУК! КАК И ВСЕГДА!", bye = "ЗОЛОТОЙ! ПАРАШЮТ!",
                end = "Акции «Токугава Холдинг» упали. Вместе с директором.",
                titles = new[] { "Генеральный Директор «Токугава Холдинг»", "Отец Трёх Реструктуризаций",
                "Победитель Конкурса Имени Себя", "Пилот Категории Б (Скутер)",
                "Тот, Кто Оптимизировал Обед", "...и по совместительству свой собственный аудитор" }, phase = new[] { "", "СОВЕТ ДИРЕКТОРОВ РАЗРЕШИЛ ВТОРОЙ РЕЖИМ!", "БОНУСЫ СЕБЕ! УБЫТКИ ВАМ! РЕЖИМ «КВАРТАЛЬНЫЙ ОТЧЁТ»!" } }
        };
        public static Role Of(Lord l) => all[(int)l];
        public static int Count => all.Length;
        /// Whoever is speaking now.
        public static Role Now { get; private set; } = all[0];
        public static void Enter(Lord l) => Now = Of(l);
    }
}
