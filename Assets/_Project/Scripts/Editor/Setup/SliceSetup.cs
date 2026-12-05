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
            var db = CreateDatabase();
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
