namespace IstenmeyenMiras.UI
{
    /// <summary>
    /// Every UI chrome string in one place (buttons, hints, labels). There is no localization system yet;
    /// when one arrives, these become keys. Story text never lives here, it comes from data assets.
    /// </summary>
    public static class UIStrings
    {
        public const string GameTitle = "İstenmeyen Miras";
        public const string GameSubtitle = "bir köy masalı";
        /// <summary>Caption under the title badge.</summary>
        public const string JamName = "AYAZJAM";
        public const string Start = "Başla";
        public const string Quit = "Çıkış";
        public const string Restart = "Yeniden başla";
        public const string ToTitle = "Başlık";
        public const string BackToTitle = "Başlığa dön";

        public const string HintNext = "E / tık: devam    Esc: atla";
        public const string HintContinue = "E: devam";
        public const string HintAccept = "E: kabul";
        public const string HintSpin = "Tıkla: hızlandır";
        public const string HintEnterTower = "Kule kapısında E: Kuleye gir";
        public const string HintInventory = "Tab: envanter";

        public const string WheelTitle = "Vasiyet Ruleti";
        public const string WheelSkipped = "Çarkta dönecek yadigar kalmadı.";
        public const string NewHeirloomTitle = "Zoraki Aile Yadigarı";
        public const string StartingHeirloomTitle = "Dededen kalma yadigar";
        public const string Buff = "Artı: ";
        public const string Debuff = "Eksi: ";
        public const string InventoryTitle = "Yadigarlar";
        public const string InventoryEmpty = "Henüz yadigar yok.";
        public const string Hp = "Can";
        public const string Mana = "Mana";
        public const string Armor = "Zırh";

        public const string SliceEndTitle = "Cadı uyudu. Kule artık Torun'un.";
        /// <summary>{0} = attempt number.</summary>
        public const string SliceEndAttempt = "Torun {0}. denemede çatı katına çıktı ve mirası kurtardı.";
        /// <summary>{0} = stones left, {1} = max stones.</summary>
        public const string SliceEndStones = "Muskada kalan taş: {0} / {1}";
        public const string SliceEndHeirlooms = "Toplanan yadigarlar:";
        public const string GameOverTitle = "Kulenin kadrolu iskeleti";

        public const string SpeakerDede = "Dede";
        public const string SpeakerTorun = "Torun";
        public const string SpeakerCadi = "Cadı";
        public const string SpeakerAnlatici = "Anlatıcı";

        /// <summary>Display name of a speaker.</summary>
        public static string SpeakerName(Speaker s) => s switch
        {
            Speaker.Dede => SpeakerDede,
            Speaker.Torun => SpeakerTorun,
            Speaker.Cadi => SpeakerCadi,
            _ => SpeakerAnlatici,
        };
    }
}
