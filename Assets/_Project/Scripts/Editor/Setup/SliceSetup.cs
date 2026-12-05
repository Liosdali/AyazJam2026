using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IstenmeyenMiras.EditorSetup
{
    /// <summary>
    /// One-shot setup for the first playable slice: data assets (via <see cref="IstenmeyenMiras.Editor.DefaultDataGenerator"/>),
    /// all dialogue from design/narrative/story.md, Resources/GameDatabase.asset and Scenes/Game.unity.
    /// Safe to run again: assets are never overwritten; dialogue is written only into empty sets / empty lines.
    /// Batch: Unity.exe -batchmode -quit -executeMethod IstenmeyenMiras.EditorSetup.SliceSetup.Run
    /// </summary>
    public static class SliceSetup
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string DialogueRoot = DataRoot + "/Dialogue";
        private const string DatabasePath = "Assets/_Project/Resources/GameDatabase.asset";
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";

        /// <summary>Runs the whole setup.</summary>
        [MenuItem("Tools/İstenmeyen Miras/Dilim kurulumu (veri + diyalog + sahne)")]
        public static void Run()
        {
            EnsureFolder("Assets/_Project/Data/Dialogue");
            EnsureFolder("Assets/_Project/Data/Enemies");
            EnsureFolder("Assets/_Project/Data/Floors");
            EnsureFolder("Assets/_Project/Data/Heirlooms");
            EnsureFolder("Assets/_Project/Resources");
            EnsureFolder("Assets/_Project/Scenes");

            IstenmeyenMiras.Editor.DefaultDataGenerator.CreateAll();
            FillDialogue();
            SetupArt();
            var db = CreateDatabase();
            TowerContent.Run(db); // floors 2-5 and their enemies, hazards and bosses
            EnsureHubFloorInDatabase(db);
            CreateScene(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[İstenmeyen Miras] SliceSetup tamam.");
        }

        // ------------------------------------------------------------------ dialogue

        private static DialogueLine L(Speaker s, string text, string stage = "") =>
            new DialogueLine(s, text) { stageDirection = stage };

        private static DialogueLine N(string narration) => L(Speaker.Anlatici, narration);

        private static void FillDialogue()
        {
            const Speaker D = Speaker.Dede, T = Speaker.Torun, C = Speaker.Cadi;

            // Açılış sahnesi (story.md). The last line plays at the hearth (design §9), the UI handles that.
            FillSet("opening", new[]
            {
                N("Gece yarısı, köyün kıyısındaki eski mezarlık. Elindeki ucuz metal dedektörü çılgınca öterken Dede, elindeki paslı kazmayı toprağa indirir. KÜT! Tahta bir şeye çarpma sesi duyulur."),
                L(D, "Aha! Buldum evladım, vallahi buldum! Osmanlı altını değilse ben de bu köyün muhtarına selam vermem!"),
                L(T, "Dede, bu mezar taşına benziyor, üstünde de 'Uykumu bölenin ocağı sönsün' yazıyor. Gel gidelim, başımıza iş alacağız."),
                L(D, "Aman, eskilerin kuru gürültüsü. Altın yokmuş ama şu muska fena değil, antikacıda iki çuval gübre parası eder.", "Toprağı eşeleyip parlayan beş taşlı bir muska çıkarır"),
                N("Toprak birden sarsılır. Mezarın kapağı mor dumanlar eşliğinde havaya uçar. İçinden pijamalı, başında bigudilerle, gözleri uykusuzluktan kan çanağına dönmüş Cadı fırlar."),
                L(C, "GECE YARISI SAAT ÜÇTE KİM KAZIYOR BENİM ÇATIMI?!"),
                L(D, "Vay anam, mezarın sahibi evdeymiş...", "Hiç istifini bozmadan"),
                L(C, "Sen bir de benim beş taşlı yadigarımı mı yürüttün?! Yüz yıldır ilk defa deliksiz uyuyacaktım!", "Dedenin elindeki muskayı görür"),
                L(D, "Ayy! Belim tutuldu, romatizmam azdı! Evladım, ablanın emanetini sen tut, benim tansiyonum düştü!", "Aniden belini tutar ve muskayı Torun'un avucuna sıkıştırır"),
                N("Dede, belini tutmasına rağmen şaşırtıcı bir hızla birkaç metre geriye kaçar."),
                L(T, "Dede nereye?! Benim ne suçum var?!"),
                L(C, "Madem mirasa bu kadar meraklısınız, al sana miras! Bu muskadaki beş taş kırılana kadar lanetim seninle. Her öldüğünde yeni bir ucubelikle dirileceksin!", "Parmağını Torun'a doğrultur, etrafta mor şimşekler çakar"),
                N("Cadı asasını yere vurur. Tam o anda, köyün ortasındaki tarladan korkunç bir gürültüyle yamuk, devasa, beş katlı bir kule göğe doğru yükselir."),
                L(C, "Lanetini kaldırtmak istiyorsan dilekçeni ve muskamı şahsen çatı katına getir! Şimdi gidip kahvemi içeceğim!", "Kulenin en tepesine ışınlanırken bağırır"),
                N("Sessizlik çöker. Torun elindeki parlayan muskaya ve dev kuleye dehşetle bakar. Arkadan bir kamp sandalyesinin açılma sesi gelir."),
                L(D, "Vay be, tam da tarlanın ortasına dikti kuleyi... Neyse evladım, sen çık hallet şu işi. Ben burada çayı demliyorum, ölürsen soğutmadan gel.", "Kulenin dibine sandalyesini kurmuş, semaveri yakmaktadır"),
            });

            FillSet("floorDeath1", new[]
            {
                L(D, "Oğlum, lahana turşusuna da yenilmezsin be! Benim zamanımda biz o turşuyu kuru fasulyenin yanına katık ederdik, şimdiki gençlik turşudan dayak yiyor.", "Çayından bir yudum alır"),
                L(T, "Dede, boyu üç metreydi, üstüme sarımsak buharı sıktı!"),
                L(D, "İyi işte, doğal antibiyotik! Bak burnun açılmıştır. Hadi git şunun suyundan bir kavanoz da bana getir, akşam yemeğe lazım."),
            });
            FillSet("floorDeath2", new[]
            {
                L(D, "Yine mi geldin? Ne oldu, iskelet memur mu hırpaladı?"),
                L(T, "Sürekli 'eksik evrak' diye kafama dev mühür bastı dede!"),
                L(D, "E ben sana demedim mi çıkarken yanına iki vesikalık, bir de ikametgah al diye? Devlet dairesi gibidir orası evladım, rüşveti... şey, yani evrakı tam götüreceksin."),
            });
            FillSet("floorDeath3", new[]
            {
                L(D, "Oğlum bu ne hal, her yerin sümük olmuş... Kurbağa mı öptün sen yukarıda?", "Torunu baştan aşağı süzüp yüzünü buruşturur"),
                L(T, "Öpmedim dede, zorla diliyle yakaladı!"),
                L(D, "Valla ben bilmem, köyde adın 'kurbağa öpen'e çıkarsa kız vermezler sana. Çabuk yıkan da şu cadının işini bitir, elalem duymasın."),
            });
            FillSet("floorDeath4", new[]
            {
                L(D, "Kokusu buraya kadar geldi, maşallah güzel de kaynıyormuş. Ne pişiriyordu cadı, tarhana mı?"),
                L(T, "Beni pişiriyordu dede! Kazan canlıydı, üstüme mor çorba fırlattı!"),
                L(D, "Aman abartma, biraz salçası fazla kaçmıştır. Sen de elin boş dönmüşsün, insan bir kepçe tadımlık getirir. Benim romatizmalarım olmasa çıkıp ben karıştırırdım o kazanı."),
            });
            FillSet("floorDeath5", new[]
            {
                L(D, "Eee? Verdik mi muskayı? Bitti mi lanet?"),
                L(T, "Bitmedi dede! Kahve içti, gözleri döndü, kafama terlik fırlattı!"),
                L(D, "Ah be evladım, sabah kahvesini içmeden kadının karşısına çıkılır mı? Biraz bekleseydin, afyonu patlasaydı... Neyse, çay taze, bir bardak iç de tekrar çık. Bu sefer sessiz ol.", "Başını iki yana sallar"),
            });
            FillSet("lastStone", new[]
            {
                L(D, "Bak evladım, taşların dördü gitti, elimizde tek kurşun kaldı. Eğer bu sefer de ölürsen, o kulede kadrolu iskelet olursun. Bana da tarlayı sürecek kimse kalmaz."),
                L(T, "Dede, ölürsem bana üzülmeyecek misin?!"),
                L(D, "Üzülürüm tabii aslanım, traktörün kredisini tek başıma nasıl ödeyeceğim? Hadi göreyim seni, al şu muskayı da bitir bu işi!"),
            });
            FillSet("stackLine", new[]
            {
                L(D, "Oğlum sana ne olmuş böyle? Hem sarımsak kokuyorsun, hem gözün yanıyor, hem dilin sarkıyor... Köye bu halde dönersen muhtar seni insan diye nüfusa almaz. Çabuk çık şu kuleye de düzel!", "Gözlüğünü düzeltip torunu süzer"),
            });
            FillSet("closing", new[]
            {
                N("Cadı'nın yatak odası. Havada uçuşan yastık tüyleri yavaşça yere inerken, Cadı nefes nefese devasa yatağının kenarına yığılır. Kahve fincanı devrilmiş, bigudilerinden biri çözülmüştür. Torun ise üzerinde birikmiş tüm o absürt mirasların yorgunluğuyla, elindeki çatlak taşlı muskayı ona uzatır."),
                L(T, "Al... al muskanı! İstemiyoruz mirasını falan! Kaldır şu laneti artık!", "Soluk soluğa"),
                L(C, "İyi be, tamam! Sizin sülaleyle uğraşacağıma yüz yıl daha uykusuz kalırım daha iyi. Şu hale bak, bütün odam sarımsak ve turşu koktu.", "Muskayı kapıp inceler, derin bir of çeker"),
                N("Cadı asasını isteksizce sallar. Mor bir ışık patlar; Torun'un üzerindeki tüm tuhaf yan etkiler buharlaşıp kaybolur. Torun nihayet eski normal haline döner."),
                L(C, "Lanet kalktı, dilekçen onaylandı. Şimdi çıkarken ışığı kapat, kapıyı da yavaş çek. Bir daha o ihtiyarı mezarımın etrafında görürsem ikinizi de bahçe cücesi yaparım.", "Yorganı kafasına çekerken"),
                N("Bir anda tüm kule sarsılmaya başlar. Torun kendini dışarı zor atar. Devasa beş katlı kule, dev bir elektrik süpürgesi çekmiş gibi şıp diye toprağın altına gömülüp yok olur. Geriye sadece köyün tarlasında koca bir çukur ve kenarında kamp sandalyesinde oturan Dede kalır."),
                L(T, "Bitti dede... Başardım. Cadıyı yendim, muskayı verdim, lanet kalktı!", "Kendini çimenlere sırtüstü bırakır"),
                L(D, "Aferin aslanıma, ben sana güveniyordum zaten. Yalnız... o kadar çıktın indin, yukarının mutfağından bir kepçe çorba getirmedin mi?", "Çayından keyifle bir yudum alır, kulenin bıraktığı koca çukura bakar"),
                L(T, "Dede, canımı zor kurtardım diyorum!"),
                L(D, "Aman iyi, nazlanma hemen. Gel bir bardak taze çay iç, nefesin yerine gelsin. Hem bak, kule gidince tarlayı da güzel kazmış oldu, bana iş kalmadı."),
                N("Torun tam rahatlayıp çay bardağını eline alırken, Dede'nin yanındaki ucuz metal dedektörü aniden çukurun kenarına doğru BİP-BİP-BİP diye çılgınca ötmeye başlar."),
                L(D, "Ooo! Evladım, kulenin altından bir şey çıktı galiba! Bu sefer kesin Osmanlı altını!", "Gözleri parlar, paslı kazmayı yavaşça yerden kaldırır"),
                L(T, "DEDE, SAKIN O KAZMAYI İNDİRME! DEDE!", "Dehşetle yerinden fırlar"),
                N("KÜT! Tahta bir şeye çarpma sesi duyulur ve ekran kararır."),
            });

            // Witch notes (story.md "Ölüm ekranı: cadının notları").
            var notes = AssetDatabase.LoadAssetAtPath<WitchNotes>(DialogueRoot + "/WitchNotes.asset");
            if (notes != null)
            {
                notes.firstDeath = FillLine(notes.firstDeath, "İlk hakkın gitti. Dedenin paslı kazması bile bu kulede senden uzun dayanırdı.");
                var floorTexts = new[]
                {
                    "Turşu kavanozuna yenilmek de büyük yetenek. Bari suyundan içseydin, mideye iyi gelir.",
                    "Evrakların eksik, ömrün kısa. Bir dahaki sefere iki vesikalık ve ikametgahla gel.",
                    "Kurbağayı öpüp kaçsaydın daha az rezil olurdun. Şu sümüklü haline bak.",
                    "Kazanıma düştün ama ne tadın var ne tuzun. Senden çorba bile olmaz.",
                    "Sabah kahvemi içmeden uykumu bölmenin bedeli: 42 numara ev terliği.",
                };
                if (notes.floorNotes == null || notes.floorNotes.Length < 5)
                {
                    var arr = new DialogueLine[5];
                    if (notes.floorNotes != null) for (int i = 0; i < notes.floorNotes.Length && i < 5; i++) arr[i] = notes.floorNotes[i];
                    notes.floorNotes = arr;
                }
                for (int i = 0; i < 5; i++) notes.floorNotes[i] = FillLine(notes.floorNotes[i], floorTexts[i]);
                notes.newHeirloom = FillLine(notes.newHeirloom, "Yeni 'aile yadigarın' hayırlı olsun. Madem mirasa bu kadar meraklısınız, tepe tepe kullan.");
                notes.dedeRef = FillLine(notes.dedeRef, "Aşağıda çay içip sana boş akıl veren o ihtiyara söyle; sıradaki lanet onun beline inecek.");
                notes.lastStone = FillLine(notes.lastStone, "Dört taş çatladı, tek canın kaldı. Bence sen bu işi bırak, köyde patates ek.");
                notes.gameOver = FillLine(notes.gameOver, "Tebrikler! Artık kulenin kadrolu iskeletisin. Mesai sabah sekizde başlıyor, süpürgeni al.");
                EditorUtility.SetDirty(notes);
            }

            // Heirloom barks come from HeirloomPresets (already word for word); fill any that are empty.
            foreach (var p in HeirloomPresets.All)
            {
                var h = AssetDatabase.LoadAssetAtPath<HeirloomDefinition>($"{DataRoot}/Heirlooms/{p.Id}.asset");
                if (h == null) continue;
                if (h.dedeBark == null || h.dedeBark.IsEmpty) { h.dedeBark = L(Speaker.Dede, p.Bark); EditorUtility.SetDirty(h); }
            }

            // Library references.
            var lib = AssetDatabase.LoadAssetAtPath<DialogueLibrary>(DialogueRoot + "/DialogueLibrary.asset");
            if (lib != null)
            {
                if (lib.opening == null) lib.opening = Set("opening");
                if (lib.lastStone == null) lib.lastStone = Set("lastStone");
                if (lib.stackLine == null) lib.stackLine = Set("stackLine");
                if (lib.closing == null) lib.closing = Set("closing");
                EditorUtility.SetDirty(lib);
            }
            var floor1 = AssetDatabase.LoadAssetAtPath<FloorDefinition>(DataRoot + "/Floors/floor1_kiler.asset");
            if (floor1 != null && floor1.dedeDialogue == null) { floor1.dedeDialogue = Set("floorDeath1"); EditorUtility.SetDirty(floor1); }
        }

        private static DialogueSet Set(string id) => AssetDatabase.LoadAssetAtPath<DialogueSet>($"{DialogueRoot}/{id}.asset");

        /// <summary>Creates the set if missing; writes lines only when it has none.</summary>
        private static void FillSet(string id, DialogueLine[] lines)
        {
            string path = $"{DialogueRoot}/{id}.asset";
            var set = AssetDatabase.LoadAssetAtPath<DialogueSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<DialogueSet>();
                set.id = id;
                AssetDatabase.CreateAsset(set, path);
            }
            if (set.lines != null && set.lines.Length > 0) return;
            set.lines = lines;
            EditorUtility.SetDirty(set);
        }

        private static DialogueLine FillLine(DialogueLine existing, string text)
        {
            if (existing != null && !existing.IsEmpty) return existing;
            return L(Speaker.Cadi, text);
        }

        // ------------------------------------------------------------------ database

        private static GameDatabase CreateDatabase()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<GameDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }
            if (db.playerTuning == null) db.playerTuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>(DataRoot + "/PlayerTuning.asset");
            if (db.runRules == null) db.runRules = AssetDatabase.LoadAssetAtPath<RunRules>(DataRoot + "/RunRules.asset");
            if (db.wheelTuning == null) db.wheelTuning = AssetDatabase.LoadAssetAtPath<WheelTuning>(DataRoot + "/WheelTuning.asset");
            if (db.flowTuning == null) db.flowTuning = AssetDatabase.LoadAssetAtPath<FlowTuning>(DataRoot + "/FlowTuning.asset");
            if (db.witchNotes == null) db.witchNotes = AssetDatabase.LoadAssetAtPath<WitchNotes>(DialogueRoot + "/WitchNotes.asset");
            if (db.dialogue == null) db.dialogue = AssetDatabase.LoadAssetAtPath<DialogueLibrary>(DialogueRoot + "/DialogueLibrary.asset");
            if (db.uiWoodButton == null) db.uiWoodButton = MakeBlankWoodButton();
            db.titleBadgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteRoot + "/UI/Portraits/portrait_fok.png");
            if (db.uiWoodPanel == null) db.uiWoodPanel = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteRoot + "/UI/Cut/ui_frame_wood.png");
            if (db.introVideo == null) // first video in Art/Video, so a renamed or replaced file is still picked up
            {
                var vids = AssetDatabase.FindAssets("t:VideoClip", new[] { "Assets/_Project/Art/Video" });
                if (vids.Length > 0) db.introVideo = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(AssetDatabase.GUIDToAssetPath(vids[0]));
            }
            if (IsEmpty(db.floors)) db.floors = FindAll<FloorDefinition>();
            if (IsEmpty(db.enemies)) db.enemies = FindAll<EnemyDefinition>(e => !(e is BossDefinition));
            if (IsEmpty(db.bosses)) db.bosses = FindAll<BossDefinition>();
            if (IsEmpty(db.hazards)) db.hazards = FindAll<HazardDefinition>();
            if (IsEmpty(db.microEffects)) db.microEffects = FindAll<MicroEffectDefinition>();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        private static bool IsEmpty<T>(T[] a) where T : Object
        {
            if (a == null || a.Length == 0) return true;
            foreach (var x in a) if (x != null) return false;
            return true;
        }

        private static T[] FindAll<T>(System.Predicate<T> filter = null) where T : Object
        {
            var list = new List<T>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { DataRoot }))
            {
                var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (a != null && (filter == null || filter(a)) && !list.Contains(a)) list.Add(a);
            }
            list.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            return list.ToArray();
        }

        // ------------------------------------------------------------------ scene

        private static void CreateScene(GameDatabase db)
        {
            Scene scene;
            if (File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var go = new GameObject("Game");
                var boot = go.AddComponent<GameBootstrap>();
                boot.database = db;
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            // Make sure the bootstrap has the database even on an existing scene.
            foreach (var root in scene.GetRootGameObjects())
            {
                var boot = root.GetComponent<GameBootstrap>();
                if (boot != null && boot.database == null)
                {
                    boot.database = db;
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            // Play from the editor always starts in Game.unity (not persisted across editor restarts).
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        }

        // ------------------------------------------------------------------ art (cut sprites -> import, clips, data)

        private const string SpriteRoot = "Assets/_Project/Art/Sprites";
        private const string AnimRoot = "Assets/_Project/Art/Animations";
        /// <summary>Drawn body height = this × the entity's collision-box height.</summary>
        private const float BodyToBox = 1.15f;
        /// <summary>Extra visual scale for Torun, Dede and the small enemies (sprite only; collision boxes unchanged).</summary>
        internal const float CharacterVisualScale = 1.8f;
        /// <summary>
        /// Filter for the cut art. The sheets are high-res AI pixel art shown ~3-4× downscaled, so Bilinear + mipmaps
        /// (checked against Point on a 1280×720 capture) avoids the shimmer and dropped outlines Point gives.
        /// </summary>
        private const FilterMode CutFilter = FilterMode.Bilinear;
        private const bool CutMipmaps = true;
        private const float GamePxPerUnit = 16f;

        /// <summary>Imports the cut sprites, builds AnimationClips and assigns them to the data assets. Re-runnable.</summary>
        public static void SetupArt()
        {
            if (!AssetDatabase.IsValidFolder(SpriteRoot + "/Player/Cut")) { Debug.LogWarning("[İstenmeyen Miras] Cut sprites not found; art setup skipped."); return; }
            EnsureFolder(AnimRoot);
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>(DataRoot + "/PlayerTuning.asset");
            var pickle = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DataRoot + "/Enemies/pickle_bomber.asset");
            var rat = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DataRoot + "/Enemies/potion_rat.asset");
            var slime = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DataRoot + "/Enemies/jam_slime.asset");
            var blob = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DataRoot + "/Enemies/jam_blob.asset");
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(DataRoot + "/Enemies/big_ferment.asset");

            // ---- import settings: PPU from each subject's reference frame so the body is BodyToBox × its box height ----
            // Characters and small enemies are drawn CharacterVisualScale × larger than their box (user decision
            // 2026-12-05: bigger look, collision and map unchanged). Boss and props keep box scale.
            const float S = CharacterVisualScale;
            float playerPpu = Ppu("Player/Cut/player_idle_01", S * (tuning != null ? tuning.hitboxSize.y : 14f));
            ImportSet("Player/Cut", "player_", playerPpu);
            ImportSet("Player/Cut", "dede_", playerPpu); // same art scale as Torun
            ImportSet("Enemies/Cut", "pickle_", Ppu("Enemies/Cut/pickle_walk_01", S * (pickle != null ? pickle.size.y : 14f)));
            ImportSet("Enemies/Cut", "fare_", Ppu("Enemies/Cut/fare_run_01", S * (rat != null ? rat.size.y : 6f)));
            float slimePpu = Ppu("Enemies/Cut/slime_idle_01", S * (slime != null ? slime.size.y : 12f));
            ImportSet("Enemies/Cut", "slime_", slimePpu);
            ImportOne("Enemies/Cut/slime_split_03", Ppu("Enemies/Cut/slime_split_03", S * (blob != null ? blob.size.y : 6f)), BottomCentre); // Reçel Parçası
            ImportSet("Bosses/Cut", "boss_", Ppu("Bosses/Cut/boss_ferment_idle_01", boss != null ? boss.size.y : 48f));
            ImportOne("Props/Cut/prop_samovar", playerPpu, BottomCentre);
            ImportOne("Props/Cut/prop_fireplace", Ppu("Props/Cut/prop_fireplace", 48f / BodyToBox), BottomCentre); // 3 tiles tall
            foreach (var n in new[] { "bg_kiler_far_arches", "bg_kiler_midground", "bg_kiler_layer1_wall", "bg_kiler_floor_strip",
                "bg_burokrasi_wall", "bg_burokrasi_mid", "bg_teraryum_wall", "bg_teraryum_far", "bg_teraryum_mid", "bg_mutfak_wall", "bg_mutfak_mid" })
                ImportOne("Tiles/Cut/" + n, GamePxPerUnit, BottomCentre);
            // Floor dressing props (floors 2-5): name → height in game px, scaled to sit beside Torun (32 px tall).
            foreach (var kv in new Dictionary<string, float> {
                { "prop_archive_shelves", 40f }, { "prop_bookcase", 60f }, { "prop_paperwork_desk", 26f }, { "prop_bureaucracy_canteen", 30f },
                { "prop_frog_course_barrier", 28f }, { "prop_pots_broken", 14f }, { "prop_broken_jars", 14f }, { "prop_cauldron", 36f },
                { "prop_chest_closed", 16f }, { "prop_grave_pit", 12f } })
                ImportOne("Props/Cut/" + kv.Key, Ppu("Props/Cut/" + kv.Key, kv.Value / BodyToBox), BottomCentre);
            ImportSet("Heirlooms/Cut", "heirloom_", GamePxPerUnit, new Vector2(0.5f, 0.5f));

            // ---- clips ----
            if (tuning != null)
            {
                tuning.idleClip = Clip("Player/idle", 6f, true, P("player_idle_01"), P("player_idle_02"), P("player_idle_03"));
                tuning.runClip = Clip("Player/run", 10f, true, P("player_run_01"), P("player_run_02"), P("player_run_03"));
                tuning.jumpClip = Clip("Player/jump", 10f, true, P("player_run_02"));
                tuning.fallClip = Clip("Player/fall", 10f, true, P("player_run_02"));
                tuning.wallSlideClip = Clip("Player/wall_slide", 10f, true, P("player_hurt_01"));
                tuning.meleeClip = Clip("Player/melee", 14f, false, P("player_attack_01"), P("player_attack_02"), P("player_attack_03"), P("player_attack_04"));
                tuning.castClip = Clip("Player/cast", 14f, true, P("player_attack_04"));
                tuning.hurtClip = Clip("Player/hurt", 10f, false, P("player_hurt_01"), P("player_hurt_02"));
                tuning.deathClip = Clip("Player/death", 8f, false, P("player_death_01"), P("player_death_02"), P("player_death_03"));
                tuning.rollClip = Clip("Player/roll", 14f, true, P("player_dodge_roll_01"), P("player_dodge_roll_02"), P("player_dodge_roll_03"));
                EditorUtility.SetDirty(tuning);
            }
            if (pickle != null)
            {
                pickle.idleClip = Clip("Pickle/idle", 6f, true, E("pickle_walk_01"));
                pickle.moveClip = Clip("Pickle/walk", 6f, true, E("pickle_walk_01"), E("pickle_walk_02"));
                // warn → red → primed spread over the fuse.
                float fuse = GameplayFuse(pickle);
                pickle.windupClip = Clip("Pickle/windup", 3f / fuse, false, E("pickle_warn_01"), E("pickle_red_01"), E("pickle_primed_01"));
                pickle.deathClip = Clip("Pickle/explode", 8f, false, E("pickle_explode_01"));
                EditorUtility.SetDirty(pickle);
            }
            if (rat != null)
            {
                rat.idleClip = Clip("Rat/idle", 6f, true, E("fare_run_01"));
                rat.moveClip = Clip("Rat/run", 10f, true, E("fare_run_01"), E("fare_run_02"), E("fare_run_03"), E("fare_run_04"));
                rat.windupClip = Clip("Rat/windup", 10f, true, E("fare_run_03"));
                rat.attackClip = Clip("Rat/dash", 14f, true, E("fare_run_01"), E("fare_run_02"), E("fare_run_03"), E("fare_run_04"));
                EditorUtility.SetDirty(rat);
            }
            if (slime != null)
            {
                slime.idleClip = Clip("Slime/idle", 6f, true, E("slime_idle_01"), E("slime_idle_02"));
                slime.moveClip = slime.idleClip;
                slime.windupClip = Clip("Slime/windup", 6f, true, E("slime_angry_01"));
                slime.attackClip = slime.windupClip;
                slime.deathClip = Clip("Slime/split", 8f, false, E("slime_split_01"), E("slime_split_02"));
                EditorUtility.SetDirty(slime);
            }
            if (blob != null)
            {
                blob.idleClip = Clip("Blob/idle", 6f, true, E("slime_split_03"));
                blob.moveClip = blob.idleClip;
                EditorUtility.SetDirty(blob);
            }
            if (boss != null)
            {
                Sprite B(string n) => LoadSprite("Bosses/Cut/" + n);
                boss.armoredClip = Clip("Boss/armored", 6f, true, B("boss_ferment_idle_01"));
                boss.idleClip = boss.armoredClip; boss.moveClip = boss.armoredClip;
                boss.brokenClip = Clip("Boss/cracked", 6f, true, B("boss_ferment_cracking_01"));
                boss.lidOpenClip = boss.brokenClip;
                boss.defeatClip = Clip("Boss/defeat", 8f, false, B("boss_ferment_gush_fx_01"));
                boss.deathClip = boss.defeatClip;
                var slam = Clip("Boss/vine_slam", 14f, true, B("boss_ferment_vine_slam_01"));
                foreach (var a in boss.attacks)
                {
                    if (a == null) continue;
                    if (a.id != "garlic_vapour") a.attackClip = slam;
                    a.vfxClip = boss.defeatClip;
                    EditorUtility.SetDirty(a);
                }
                EditorUtility.SetDirty(boss);
            }

            // ---- heirlooms, muska stones ----
            var iconFor = new Dictionary<string, string>
            {
                { "sirkeli_kan", "sirkeli_kan" }, { "yapiskan_dil", "yapiskan_dil" }, { "burokratik_sabir", "burokratik_sabir" },
                { "alevli_nefes", "mide_yanmasi" }, { "dedenin_inadi", "dedenin_inadi" }, { "parlayan_gozler", "parlayan_gozler" },
                { "kambur", "egik_durus" }, { "altin_miknatisi", "altin_miknatisi" }, { "titreme", "kahve_carpintisi" },
            };
            foreach (var kv in iconFor)
            {
                var h = AssetDatabase.LoadAssetAtPath<HeirloomDefinition>($"{DataRoot}/Heirlooms/{kv.Key}.asset");
                var icon = LoadSprite("Heirlooms/Cut/heirloom_icon_" + kv.Value);
                if (h == null || icon == null) continue;
                h.iconSprite = icon; h.cardArt = icon;
                EditorUtility.SetDirty(h);
            }
            var rules = AssetDatabase.LoadAssetAtPath<RunRules>(DataRoot + "/RunRules.asset");
            if (rules != null)
            {
                rules.stoneIntactSprite = LoadSprite("Heirlooms/Cut/heirloom_muska_01");
                rules.stoneCrackedSprite = LoadSprite("Heirlooms/Cut/heirloom_muska_06");
                rules.healOrbSprite = LoadSprite("Pickups/orb_heal");
                rules.manaOrbSprite = LoadSprite("Pickups/orb_mana");
                EditorUtility.SetDirty(rules);
            }

            // ---- speaker portraits on every Dede/Torun/Cadı line that has none (lines keep a hand-set portrait) ----
            var portraits = new Dictionary<Speaker, Sprite>
            {
                { Speaker.Dede, LoadSprite("UI/Portraits/portrait_dede") },
                { Speaker.Torun, LoadSprite("UI/Portraits/portrait_torun") },
                { Speaker.Cadi, LoadSprite("UI/Portraits/portrait_cadi") },
            };
            foreach (var guid in AssetDatabase.FindAssets("t:DialogueSet", new[] { DialogueRoot }))
            {
                var set = AssetDatabase.LoadAssetAtPath<DialogueSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (set == null || set.lines == null) continue;
                bool changed = false;
                foreach (var line in set.lines)
                    if (line != null && line.portraitSprite == null && portraits.TryGetValue(line.speaker, out var pic)) { line.portraitSprite = pic; changed = true; }
                if (changed) EditorUtility.SetDirty(set);
            }

            // ---- floors: Kat 1 backdrop layers, hub (floor 0) art ----
            var far = LoadSprite("Tiles/Cut/bg_kiler_far_arches");
            var mid = LoadSprite("Tiles/Cut/bg_kiler_midground");
            var wall = LoadSprite("Tiles/Cut/bg_kiler_layer1_wall");
            var floor1 = AssetDatabase.LoadAssetAtPath<FloorDefinition>(DataRoot + "/Floors/floor1_kiler.asset");
            if (floor1 != null)
            {
                floor1.backgroundSprite = far;
                // Kiler storeys (149×40): lower cellar floor at y = 48 px (row 36), upper store floor at y = 368 px (row 16).
                // The far arches tile the whole height; the wall strip and floor props sit on each storey's floor.
                floor1.parallaxLayers = new[]
                {
                    new ParallaxLayer { sprite = far, scroll = 0.8f, heightPx = 128f, yOffsetPx = 48f, repeatYPx = 128f, tint = new Color(0.75f, 0.75f, 0.8f) },
                    new ParallaxLayer { sprite = wall, scroll = 0.6f, heightPx = 40f, yOffsetPx = 120f, repeatYPx = 320f, tint = new Color(0.8f, 0.8f, 0.85f) },
                    new ParallaxLayer { sprite = mid, scroll = 0.35f, heightPx = 56f, yOffsetPx = 48f, repeatYPx = 320f, tint = new Color(0.7f, 0.68f, 0.68f), grounded = true },
                };
                floor1.wallTileArt = LoadSprite("Tiles/Cut/tile_kiler_wall");
                floor1.floorTileArt = LoadSprite("Tiles/Floors/floor_kiler");   // mossy cobble strip (prototypes/tile-sprites)
                floor1.tileTint = Color.white;   // the tile art carries its own colour
                floor1.windowBackdropSprite = LoadSprite("Tiles/Windows/window_kiler");   // barred basement window
                floor1.foundationSprite = LoadSprite("Tiles/Foundations/foundation_kiler");
                floor1.stepSprite = LoadSprite("Tiles/Stairs/step_kiler"); floor1.stepTopSprite = LoadSprite("Tiles/Stairs/steptop_kiler");
                floor1.exitSprite = LoadSprite("Tiles/Stairs/exit_kiler");
                floor1.bossViewHeightTiles = 17f;  // boss room is 16 tiles tall (layouts.py boss_room)
                EditorUtility.SetDirty(floor1);
            }
            var hub = AssetDatabase.LoadAssetAtPath<FloorDefinition>(DataRoot + "/Floors/floor0_hub.asset");
            if (hub == null)
            {
                hub = ScriptableObject.CreateInstance<FloorDefinition>();
                hub.floorIndex = 0; hub.displayName = "Diriliş Ocağı"; hub.sizeTiles = new Vector2Int(40, 12);
                AssetDatabase.CreateAsset(hub, DataRoot + "/Floors/floor0_hub.asset");
            }
            hub.backgroundSprite = wall;
            // Hub (40 × 12): room floor top at y = 32 px, 9 open tiles.
            hub.parallaxLayers = new[]
            {
                new ParallaxLayer { sprite = wall, scroll = 0.3f, heightPx = 144f, yOffsetPx = 32f, repeatYPx = 0f, tint = new Color(0.85f, 0.8f, 0.8f) },
                new ParallaxLayer { sprite = mid, scroll = 0.15f, heightPx = 56f, yOffsetPx = 32f, repeatYPx = 0f, tint = new Color(0.75f, 0.72f, 0.72f), grounded = true },
            };
            hub.wallTileArt = LoadSprite("Tiles/Cut/tile_kiler_wall");
            hub.floorTileArt = LoadSprite("Tiles/Floors/floor_hub");          // floorboards + rug (prototypes/tile-sprites)
            hub.tileTint = Color.white;
            hub.windowBackdropSprite = LoadSprite("Tiles/Windows/window_hub");   // cottage window, curtains (no longer drawn)
            hub.wallPortraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteRoot + "/UI/Portraits/portrait_fok.png");   // seal over the hearth, captioned AYAZJAM
            hub.foundationSprite = LoadSprite("Tiles/Foundations/foundation_hub");
            hub.npcIdleClip = Clip("Dede/sit_idle", 2f, true, P("dede_sit_idle_01"), P("dede_sit_idle_02"));
            Clip("Dede/make_tea", 4f, true, P("dede_make_tea_01"), P("dede_make_tea_02"));
            Clip("Dede/cheer_wave", 6f, true, P("dede_cheer_wave_01"), P("dede_cheer_wave_02"), P("dede_cheer_wave_03"));
            hub.hearthSprite = LoadSprite("Props/Cut/prop_fireplace");
            hub.samovarSprite = LoadSprite("Props/Cut/prop_samovar");
            EditorUtility.SetDirty(hub);
            AssetDatabase.SaveAssets();
            Debug.Log($"[İstenmeyen Miras] Art setup done (player PPU {playerPpu:0.#}, slime PPU {slimePpu:0.#}, filter {CutFilter}).");
        }

        internal static readonly Vector2 BottomCentre = new Vector2(0.5f, 0f);

        private static Sprite P(string n) => LoadSprite("Player/Cut/" + n);
        private static Sprite E(string n) => LoadSprite("Enemies/Cut/" + n);
        private static Sprite LoadSprite(string rel) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteRoot}/{rel}.png");

        private static float GameplayFuse(EnemyDefinition e)
        {
            var s = e.GetState("Fuse");
            return s != null && s.duration > 0f ? s.duration : 0.6f;
        }

        /// <summary>PPU that makes the opaque height of <paramref name="rel"/> equal BodyToBox × boxHeightPx game px.</summary>
        internal static float Ppu(string rel, float boxHeightPx)
        {
            string path = $"{SpriteRoot}/{rel}.png";
            if (!File.Exists(path) || boxHeightPx <= 0f) return GamePxPerUnit;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path))) return GamePxPerUnit;
                var px = tex.GetPixels32();
                int w = tex.width, h = tex.height, top = -1, bottom = -1;
                for (int y = 0; y < h && bottom < 0; y++) for (int x = 0; x < w; x++) if (px[y * w + x].a > 128) { bottom = y; break; }
                for (int y = h - 1; y >= 0 && top < 0; y--) for (int x = 0; x < w; x++) if (px[y * w + x].a > 128) { top = y; break; }
                float bodyTexPx = top >= bottom && bottom >= 0 ? top - bottom + 1 : h;
                float drawnGamePx = BodyToBox * boxHeightPx;
                return bodyTexPx / (drawnGamePx / GamePxPerUnit);
            }
            finally { Object.DestroyImmediate(tex); }
        }

        private static void ImportSet(string folder, string prefix, float ppu, Vector2? pivot = null)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { $"{SpriteRoot}/{folder}" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(path).StartsWith(prefix)) continue;
                if (prefix == "slime_" && path.EndsWith("slime_split_03.png")) continue; // the blob piece has its own scale
                ImportPath(path, ppu, pivot ?? BottomCentre);
            }
        }

        internal static void ImportOne(string rel, float ppu, Vector2 pivot) => ImportPath($"{SpriteRoot}/{rel}.png", ppu, pivot);

        /// <summary>
        /// The user's wood buttons have English words baked in ("Play"). Builds a text-free copy of ui_btn_wood_play by
        /// repeating a plain plank column (at <c>SampleX</c>) across the lettered middle; the planks are horizontal, so
        /// the copy reads as the same board. Written to UI/Generated so a re-cut of UI/Cut does not delete it.
        /// </summary>
        private static Sprite MakeBlankWoodButton()
        {
            const float SampleX = 0.12f, FromX = 0.15f, ToX = 0.85f;
            string src = $"{SpriteRoot}/UI/Cut/ui_btn_wood_play.png";
            if (!System.IO.File.Exists(src)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(System.IO.File.ReadAllBytes(src));
            int w = tex.width, h = tex.height, sx = Mathf.RoundToInt(w * SampleX);
            var col = tex.GetPixels(sx, 0, 1, h);
            for (int x = Mathf.RoundToInt(w * FromX); x < Mathf.RoundToInt(w * ToX); x++) tex.SetPixels(x, 0, 1, h, col);
            tex.Apply();
            EnsureFolder(SpriteRoot + "/UI/Generated");
            string dst = $"{SpriteRoot}/UI/Generated/ui_btn_wood_blank.png";
            System.IO.File.WriteAllBytes(dst, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
            ImportPath(dst, 100f, new Vector2(0.5f, 0.5f));
            return AssetDatabase.LoadAssetAtPath<Sprite>(dst);
        }

        private static void ImportPath(string path, float ppu, Vector2 pivot)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            bool changed = imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(st.spritePixelsPerUnit, ppu) || st.spriteAlignment != (int)SpriteAlignment.Custom || st.spritePivot != pivot
                || st.spriteMeshType != SpriteMeshType.FullRect || imp.filterMode != CutFilter || imp.mipmapEnabled != CutMipmaps;
            if (!changed) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.ReadTextureSettings(st);
            st.spritePixelsPerUnit = ppu;
            st.spriteAlignment = (int)SpriteAlignment.Custom;
            st.spritePivot = pivot;
            st.spriteMeshType = SpriteMeshType.FullRect; // tiled backgrounds need it; cheap for the rest
            imp.SetTextureSettings(st);
            imp.filterMode = CutFilter;
            imp.mipmapEnabled = CutMipmaps;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }

        /// <summary>Creates or rewrites (same GUID) a sprite clip at Art/Animations/&lt;name&gt;.anim. Null frames are skipped.</summary>
        internal static AnimationClip Clip(string name, float fps, bool loop, params Sprite[] frames)
        {
            var list = new List<Sprite>();
            foreach (var f in frames) if (f != null) list.Add(f);
            if (list.Count == 0) { Debug.LogWarning("[İstenmeyen Miras] No frames for clip " + name); return null; }
            string path = $"{AnimRoot}/{name}.anim";
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool create = clip == null;
            if (create) clip = new AnimationClip();
            clip.ClearCurves();
            clip.frameRate = Mathf.Max(1f, fps);
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[list.Count + 1];
            for (int i = 0; i < list.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = list[i] };
            keys[list.Count] = new ObjectReferenceKeyframe { time = list.Count / fps, value = list[list.Count - 1] }; // length = n / fps
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            if (create) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>Adds the hub floor (index 0) to the database so the hub level can find its art.</summary>
        private static void EnsureHubFloorInDatabase(GameDatabase db)
        {
            var hub = AssetDatabase.LoadAssetAtPath<FloorDefinition>(DataRoot + "/Floors/floor0_hub.asset");
            if (db == null || hub == null) return;
            var list = new List<FloorDefinition>(db.floors ?? new FloorDefinition[0]);
            if (list.Contains(hub)) return;
            list.Add(hub);
            db.floors = list.ToArray();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
