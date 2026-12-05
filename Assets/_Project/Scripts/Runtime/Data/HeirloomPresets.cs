using System;
using System.Collections.Generic;

namespace IstenmeyenMiras
{
    /// <summary>
    /// Design §5 values for the nine slice heirlooms. Used once to seed assets (editor menu) and by tests.
    /// At runtime the game reads the HeirloomDefinition assets, never this class.
    /// </summary>
    public static class HeirloomPresets
    {
        /// <summary>A preset entry.</summary>
        public sealed class Preset
        {
            public string Id, Name, Buff, Debuff, Tooltip, Bark;
            public DeathCause[] Causes;
            public HeirloomModifiers Mods = HeirloomModifiers.Identity;
            public HeirloomBehaviour Flags;
        }

        /// <summary>Id of the starting heirloom.</summary>
        public const string StartingHeirloomId = "dedenin_inadi";

        /// <summary>All nine presets in design table order.</summary>
        public static IReadOnlyList<Preset> All => s_all;

        private static readonly Preset[] s_all =
        {
            new Preset
            {
                Id = "sirkeli_kan", Name = "Sirkeli Kan (Sarımsak Kokusu)",
                Buff = "Poison hasarı 0; zehir bulutunun ve buharın içinden geçilir. İçindeyken Ters C +%30 hasar.",
                Debuff = "Küreler Torun'dan 30 px/s ile uzaklaşır (koku iter).",
                Causes = new[] { DeathCause.Poison, DeathCause.Splash },
                Flags = HeirloomBehaviour.PoisonImmune | HeirloomBehaviour.OrbRepel,
                Bark = "Öf be oğlum, sarımsak kokusundan semaverin ateşi sönecek! İki adım ötede dur da çayımın tadı kaçmasın.",
                Tooltip = "Zehir işlemez, bulutta daha sert vurursun. Ama küreler kokundan kaçar.",
            },
            new Preset
            {
                Id = "yapiskan_dil", Name = "Yapışkan Dil",
                Buff = "Büyü mermisi yerine dil: 112 px, 10 mana. Duvara/tavana değerse Torun 300 px/s ile oraya çekilir; küçük düşmana değerse düşman Torun'a çekilir (4 hasar).",
                Debuff = "Uzak menzilli hasar yok (dil 4 hasar); dil 0.5 s cooldown.",
                Causes = new[] { DeathCause.Sticky, DeathCause.Bite },
                Flags = HeirloomBehaviour.TongueBolt,
                Bark = "Sakın o dille benim şekerliğe uzanayım deme! Zaten kurbağa gibi bakıyorsun, sinirlerim bozuluyor.",
                Tooltip = "Sağ tık dil: duvara yapışıp çekil ya da düşmanı çek. Büyün yok.",
            },
            new Preset
            {
                Id = "burokratik_sabir", Name = "Bürokratik Sabır",
                Buff = "1.0 s hareketsiz durunca \"mühür\" dolar: sonraki Ters C ×2.5 hasar, zırha ×2.",
                Debuff = "Duraktan kalkışta 0.15 s gecikme; accelGround ×0.6.",
                Causes = new[] { DeathCause.Crush, DeathCause.Sticky },
                Mods = With(accelGround: 0.6f),
                Flags = HeirloomBehaviour.StillCharge | HeirloomBehaviour.StartDelay,
                Bark = "Adım atmadan önce niye dilekçe yazar gibi bekliyorsun evladım? Hızlan biraz, devlet memuru mu oldun başımıza!",
                Tooltip = "1 sn dur, mühürle: sonraki vuruş 2.5 kat. Harekete geç kalkarsın.",
            },
            new Preset
            {
                Id = "alevli_nefes", Name = "Mide Yanması (Alevli Nefes)",
                Buff = "Büyü mermisi 48 px alev konisine döner (±25°, 0.3 s, 18 hasar), yapışkan zemini ve sirke birikintisini yakıp siler.",
                Debuff = "Her 8 s istemsiz hıçkırık: 0.2 s öne alev, Torun durur, −10 mana.",
                Causes = new[] { DeathCause.Poison, DeathCause.Explosion },
                Flags = HeirloomBehaviour.FlameCone | HeirloomBehaviour.Hiccup,
                Bark = "Ağzından kıvılcım çıkıyor aslanım, gel şu semaverin altını bir üfle de közler canlansın. Bari bir işe yarasın.",
                Tooltip = "Büyün alev konisi, reçel ve sirkeyi yakar. 8 sn'de bir hıçkırırsın.",
            },
            new Preset
            {
                Id = "dedenin_inadi", Name = "Dedenin İnadı (İksir İçmeme)",
                Buff = "Can < %10 iken hasar ×1.6.",
                Debuff = "Heal küresi alınamaz (üstünden geçer).",
                Causes = new[] { DeathCause.Crush },
                Flags = HeirloomBehaviour.LowHpRage | HeirloomBehaviour.NoHealPickup,
                Bark = "Hah, işte benim kanım! İksirmiş, şurupmuş boş işler... Bizim sülalede doktora gideni ayıplarlar.",
                Tooltip = "Canın %10 altındayken çok sert vurursun. Can küresi almazsın.",
            },
            new Preset
            {
                Id = "parlayan_gozler", Name = "Parlayan Gözler",
                Buff = "Işık yarıçapı ×2 (96 → 192 px); şişe gölgesi 0.4 s erken; düşman can çubukları görünür.",
                Debuff = "Düşman görüş menzili ×1.5; fareler hiç boşta kalmaz, hep saldırır.",
                Causes = new[] { DeathCause.Bite, DeathCause.Explosion },
                Flags = HeirloomBehaviour.WideLight | HeirloomBehaviour.EnemiesAlert,
                Bark = "Maşallah traktör farı gibi parlıyorsun; akşam köyde elektrikler kesilirse seni bahçeye dikeriz.",
                Tooltip = "Karanlıkta iki kat görürsün, tuzakları erken fark edersin. Herkes de seni.",
            },
            new Preset
            {
                Id = "kambur", Name = "Eğik Duruş / Kambur",
                Buff = "Hitbox 10×10; 12 px yüksek \"kambur geçitlerinden\" geçilir. Yukarıdan gelen hasar ×0.3 (şişe sekip düşer).",
                Debuff = "jumpHeight ×0.8 (tabana tabi).",
                Causes = new[] { DeathCause.Crush, DeathCause.Splash },
                Mods = With(jump: 0.8f),
                Flags = HeirloomBehaviour.Hunch,
                Bark = "Şimdiden belin bükülmüş evladım, senin yaşında ben sırtımda iki çuval buğdayla bayır çıkardım. Gençlik bitmiş.",
                Tooltip = "Alçak geçitlerden geçer, tepeden gelene dayanırsın. Daha az zıplarsın.",
            },
            new Preset
            {
                Id = "altin_miknatisi", Name = "Altın Mıknatısı (Ganimet Çekme)",
                Buff = "Heal/mana küreleri 96 px içinden 180 px/s ile çekilir; küre düşme şansı %30 → %45.",
                Debuff = "Düşman mermileri (sirke, cam) Torun'a 25°/s döner (hafif güdümlü).",
                Causes = new[] { DeathCause.Explosion, DeathCause.Splash },
                Flags = HeirloomBehaviour.OrbMagnet | HeirloomBehaviour.HomingEnemyProjectiles,
                Bark = "Bak cebin şıngırdamaya başlamış, yukarıda hazine bulursan yarısı benim. Fikir babası benim sonuçta.",
                Tooltip = "Küreler sana koşar ve daha sık düşer. Düşman mermileri de sana kayar.",
            },
            new Preset
            {
                Id = "titreme", Name = "Aşırı Hız / Titreme (Kahve Etkisi)",
                Buff = "speed ×1.25, meleeCooldown ×0.7.",
                Debuff = "Nişan sapması ±12° (Ters C ve mermi); 1.5 s boşta kalınca istemsiz 24 px zıplama.",
                Causes = new[] { DeathCause.Bite, DeathCause.Poison },
                Mods = With(spd: 1.25f, meleeCooldown: 0.7f),
                Flags = HeirloomBehaviour.Tremor | HeirloomBehaviour.AimJitter | HeirloomBehaviour.IdleHop,
                Bark = "Yerinde duramıyorsun oğlum, başım döndü! Çay içsen bu kadar çarpıntı yapmazdı, ne içirdiler sana yukarıda?",
                Tooltip = "Hızlı koşar, hızlı vurursun. Elin titrer, durunca zıplarsın.",
            },
        };

        private static HeirloomModifiers With(float spd = 1f, float jump = 1f, float meleeCooldown = 1f, float accelGround = 1f)
        {
            var m = HeirloomModifiers.Identity;
            m.spd = spd;
            m.jump = jump;
            m.meleeCooldown = meleeCooldown;
            m.accelGround = accelGround;
            return m;
        }

        /// <summary>Returns the preset with the given id, or null.</summary>
        public static Preset Find(string id)
        {
            foreach (var p in s_all)
                if (p.Id == id) return p;
            return null;
        }

        /// <summary>Copies a preset's design values into a definition (sprites untouched).</summary>
        public static void Apply(HeirloomDefinition def, Preset p)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (p == null) throw new ArgumentNullException(nameof(p));
            def.id = p.Id;
            def.displayName = p.Name;
            def.buffText = p.Buff;
            def.debuffText = p.Debuff;
            def.tooltip = p.Tooltip;
            def.linkedCauses = (DeathCause[])p.Causes.Clone();
            def.modifiers = p.Mods;
            def.behaviourFlags = p.Flags;
            def.parameters = new HeirloomParams();
            def.dedeBark = new DialogueLine(Speaker.Dede, p.Bark);
            def.unique = true;
        }
    }
}
