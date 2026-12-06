using System;
using System.Collections.Generic;
using System.IO;
using TanamCepat.Services;
using TanamCepat.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.Video;

namespace TanamCepat.Editor
{
    public static class TanamCepatSceneBuilder
    {
        private const float RefWidth = 603f;
        private const float RefHeight = 1311f;

        private const string VerifyDir =
            @"C:\Users\Maulana\.gemini\antigravity\brain\5c350ecc-149f-488f-8265-382738891963\scratch\verify";

        // Design tokens
        private static readonly Color ColGreenPrimary = Hex("#3f9e43");
        private static readonly Color ColHeaderGreen = Hex("#44a348");
        private static readonly Color ColCanvasCream = Hex("#f7f5f0");
        private static readonly Color ColOuterBackdrop = Hex("#eae6dc");
        private static readonly Color ColTextPrimary = Hex("#1f1e1a");
        private static readonly Color ColTextSecondary = Hex("#666258");
        private static readonly Color ColTextMuted = Hex("#948f84");
        private static readonly Color ColBadgeNeutralText = Hex("#3e3b34");
        private static readonly Color ColTerracotta = Hex("#c05a2b");
        private static readonly Color ColWarningText = Hex("#a63d1f");
        private static readonly Color ColWaterAccent = Hex("#2d7f8e");
        private static readonly Color ColDivider = Hex("#e5e0d5");
        private static readonly Color ColVideoControls = Hex("#232521");
        private static readonly Color ColVideoMiniThumb = Hex("#1f2420");
        private static readonly Color ColScrubberGreen = Hex("#57b85b");
        private static readonly Color ColSunBg = Hex("#fff7e6");
        private static readonly Color ColMoonBg = Hex("#f1f5f9");

        private class AssetsBundle
        {
            public TMP_FontAsset PixelSemiBold;
            public TMP_FontAsset PixelBold;
            public TMP_FontAsset MontRegular;
            public TMP_FontAsset MontMedium;
            public TMP_FontAsset MontSemiBold;
            public TMP_FontAsset MontBold;
        }

        [MenuItem("Tanam Cepat/Build Project Scene & Prefabs")]
        public static void BuildAll()
        {
            EnsureTmpEssentials();
            ConfigureAllSprites();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            var assets = GenerateTmpFonts();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            assets = LoadTmpFonts();

            GameObject plantCardPrefab = BuildPlantCardPrefab(assets);
            GameObject seedCardPrefab = BuildSeedCardPrefab(assets);
            GameObject scheduleCardPrefab = BuildScheduleCardPrefab(assets);

            BuildMainScene(assets, plantCardPrefab, seedCardPrefab, scheduleCardPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TanamCepatSceneBuilder] BuildAll completed cleanly!");
        }

        [MenuItem("Tanam Cepat/Capture Verification Screenshots")]
        public static void CaptureVerificationScreenshots()
        {
            Directory.CreateDirectory(VerifyDir);
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);

            var canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
            var cam = Camera.main;
            var app = UnityEngine.Object.FindObjectOfType<TanamCepatAppController>();
            if (canvas == null || cam == null || app == null)
                throw new Exception("Missing Canvas, Main Camera, or TanamCepatAppController in Main.unity");

            var prevMode = canvas.renderMode;
            var prevCam = canvas.worldCamera;
            var prevPlaneDist = canvas.planeDistance;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 100f;

            var rt = new RenderTexture(603, 1311, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;

            // Use isolated temporary save data so screenshots always show clean Figma initial state
            string realSave = Path.Combine(Application.persistentDataPath, "tanam_cepat_data.json");
            string backupSave = realSave + ".verifybak";
            bool hadSave = File.Exists(realSave);
            if (hadSave) File.Copy(realSave, backupSave, true);
            if (File.Exists(realSave)) File.Delete(realSave);

            try
            {
                app.InitializeApp();

                // 01 - Tanam
                app.SelectTab(0);
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "01_tanam.png"));

                // 02 - Video (Initial Figma state)
                app.SelectTab(1);
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "02_video.png"));

                // 02 - Video (Switched via Up Next click!)
                app.videoScreen.SelectUpNextVideo();
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "02_video_switched.png"));

                // 03 - Benih
                app.SelectTab(2);
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "03_benih.png"));

                // 04 - Reminder (Default)
                app.SelectTab(3);
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "04_reminder.png"));

                // 04 - Reminder (Watering Done)
                app.reminderScreen.OnWateringActionClicked();
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "04_reminder_done.png"));

                // Modal - Tambah Tanaman Baru (over Tab 0)
                app.SelectTab(0);
                app.modalController.OpenAddPlant();
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "modal_tanam.png"));
                app.modalController.CloseAll();

                // Modal - Tambah Benih (over Tab 2)
                app.SelectTab(2);
                app.modalController.OpenAddSeed();
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "modal_benih.png"));
                app.modalController.CloseAll();

                // Modal - Tambah Jadwal (over Tab 3)
                app.SelectTab(3);
                app.modalController.OpenAddSchedule();
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "modal_jadwal.png"));
                app.modalController.CloseAll();

                // Modal - Detail Item (Plant, Seed, Schedule)
                var storeField = typeof(TanamCepatAppController).GetField("_store", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var store = (AppDataStore)storeField.GetValue(app);

                app.SelectTab(0);
                app.modalController.OpenPlantDetail(store.Data.plants[0]);
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "modal_detail_tanam.png"));
                app.modalController.CloseAll();

                app.SelectTab(2);
                app.modalController.OpenSeedDetail(store.Data.seeds[1]);
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "modal_detail_benih.png"));
                app.modalController.CloseAll();

                app.SelectTab(3);
                app.modalController.OpenScheduleDetail(store.Data.schedules[0]);
                RenderToPng(cam, rt, canvas, Path.Combine(VerifyDir, "modal_detail_jadwal.png"));
                app.modalController.CloseAll();

                RunFunctionalAssertions(app, store);
            }
            finally
            {
                cam.targetTexture = null;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);

                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlaneDist;

                if (File.Exists(realSave)) File.Delete(realSave);
                if (hadSave && File.Exists(backupSave))
                {
                    File.Copy(backupSave, realSave, true);
                    File.Delete(backupSave);
                }

                // Re-open clean saved scene without saving temporary render-time objects
                EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            }

            Debug.Log("[TanamCepatSceneBuilder] Verification screenshots captured to " + VerifyDir);
        }

        private static void RunFunctionalAssertions(TanamCepatAppController app, AppDataStore store)
        {
            var m = app.modalController;

            // 1. Plant: Add with description -> Edit date & description -> Delete
            app.SelectTab(0);
            m.OpenAddPlant();
            m.plantNameInput.text = "Tomat";
            m.plantDateInput.text = DateTime.Today.ToString("dd / MM / yyyy");
            m.plantDescriptionInput.text = "Pupuk organik mingguan";
            m.SubmitPlant();
            if (store.Data.plants.Count != 3 || app.plantScreen.countBadgeText.text != "3 Tanaman")
                throw new Exception("Plant Add assertion failed");
            if (store.Data.plants[2].description != "Pupuk organik mingguan")
                throw new Exception("Plant Description assertion failed");

            m.OpenPlantDetail(store.Data.plants[2]);
            m.detailDescriptionInput.text = "Sudah dipindah ke pot besar";
            m.detailDateInput.text = DateTime.Today.AddDays(-4).ToString("dd / MM / yyyy");
            m.SaveDetailChanges();
            if (store.Data.plants[2].GetDayNumber() != 5 || store.Data.plants[2].description != "Sudah dipindah ke pot besar")
                throw new Exception("Plant Edit Detail assertion failed");

            m.OpenPlantDetail(store.Data.plants[2]);
            m.DeleteCurrentDetailItem();
            if (store.Data.plants.Count != 2 || app.plantScreen.countBadgeText.text != "2 Tanaman")
                throw new Exception("Plant Delete assertion failed");

            // 2. Seed: Add with description -> Edit qty & description -> Delete
            app.SelectTab(2);
            m.OpenAddSeed();
            m.seedNameInput.text = "Benih Tomat";
            m.seedQtyInput.text = "50";
            m.seedDescriptionInput.text = "Kemasan baru";
            m.SubmitSeed();
            if (store.Data.seeds.Count != 4 || app.seedScreen.summaryBadgeText.text != "4 Jenis • 350 Butir")
                throw new Exception("Seed Add assertion failed");

            m.OpenSeedDetail(store.Data.seeds[3]);
            m.detailExtraInput.text = "15 Butir";
            m.detailDescriptionInput.text = "Dipakai sebagian";
            m.SaveDetailChanges();
            if (store.Data.seeds[3].quantity != 15 || !store.Data.seeds[3].IsLowStock || store.Data.seeds[3].description != "Dipakai sebagian")
                throw new Exception("Seed Edit Detail assertion failed");

            m.OpenSeedDetail(store.Data.seeds[3]);
            m.DeleteCurrentDetailItem();
            if (store.Data.seeds.Count != 3 || app.seedScreen.summaryBadgeText.text != "3 Jenis • 300 Butir")
                throw new Exception("Seed Delete assertion failed");

            // 3. Schedule: Add with description -> Edit time & description -> Delete
            app.SelectTab(3);
            m.OpenAddSchedule();
            m.scheduleNameInput.text = "Sore";
            m.scheduleTimeInput.text = "16:30 WIB";
            m.scheduleDescriptionInput.text = "Siram secukupnya";
            m.SubmitSchedule();
            if (store.Data.schedules.Count != 3 || app.reminderScreen.activeCountBadgeText.text != "2 Aktif")
                throw new Exception("Schedule Add assertion failed");

            m.OpenScheduleDetail(store.Data.schedules[2]);
            m.detailExtraInput.text = "18:15 WIB";
            m.detailDescriptionInput.text = "Siram pupuk cair";
            m.SaveDetailChanges();
            if (store.Data.schedules[2].timeLabel != "18:15 WIB" || !store.Data.schedules[2].isNight || store.Data.schedules[2].description != "Siram pupuk cair")
                throw new Exception("Schedule Edit Detail assertion failed");

            m.OpenScheduleDetail(store.Data.schedules[2]);
            m.DeleteCurrentDetailItem();
            if (store.Data.schedules.Count != 2 || app.reminderScreen.activeCountBadgeText.text != "1 Aktif")
                throw new Exception("Schedule Delete assertion failed");

            Debug.Log("[TanamCepatSceneBuilder] All Add/Edit/Delete functional assertions passed!");
        }

        private static void RenderToPng(Camera cam, RenderTexture rt, Canvas canvas, string outPath)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var lg in canvas.GetComponentsInChildren<LayoutGroup>(false))
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(lg.GetComponent<RectTransform>());
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(canvas.GetComponent<RectTransform>());
            Canvas.ForceUpdateCanvases();

            cam.Render();
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;

            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void EnsureTmpEssentials()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
                return;

            string pkgFull = Path.GetFullPath("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage");
            if (!File.Exists(pkgFull))
            {
                string[] found = Directory.GetFiles(Path.GetFullPath("Library/PackageCache"), "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
                if (found.Length > 0)
                    pkgFull = found[0];
            }

            if (File.Exists(pkgFull))
            {
                AssetDatabase.ImportPackage(pkgFull, false);
                AssetDatabase.Refresh();
                Debug.Log("[TanamCepatSceneBuilder] Imported TMP Essential Resources from " + pkgFull);
            }
            else
            {
                Debug.LogWarning("[TanamCepatSceneBuilder] Could not find TMP Essential Resources.unitypackage");
            }
        }

        private static void ConfigureAllSprites()
        {
            // Brand pixel-art sprites (Point filtering)
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Brand" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                ConfigureTextureImporter(p, FilterMode.Point, 100f, Vector4.zero);
            }

            // Icon sprites (Bilinear)
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Icons" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                ConfigureTextureImporter(p, FilterMode.Bilinear, 100f, Vector4.zero);
            }

            // 2x UI surfaces & shadows (PPU = 200, border = L, B, R, T in 2x pixels)
            var borders = new Dictionary<string, Vector4>
            {
                { "surface_app_frame_40.png", new Vector4(84, 84, 84, 84) },
                { "surface_content_sheet_44.png", new Vector4(96, 4, 96, 96) },
                { "surface_card_24.png", new Vector4(56, 56, 56, 56) },
                { "surface_card_24_border.png", new Vector4(56, 56, 56, 56) },
                { "surface_modal_32.png", new Vector4(72, 72, 72, 72) },
                { "surface_input_16.png", new Vector4(40, 40, 40, 40) },
                { "surface_input_error_16.png", new Vector4(40, 40, 40, 40) },
                { "surface_badge_neutral_10.png", new Vector4(24, 24, 24, 24) },
                { "surface_badge_aktif_10.png", new Vector4(24, 24, 24, 24) },
                { "surface_badge_warning_10.png", new Vector4(24, 24, 24, 24) },
                { "surface_chip_unselected_12.png", new Vector4(28, 28, 28, 28) },
                { "surface_rounded_20.png", new Vector4(44, 44, 44, 44) },
                { "surface_rounded_16.png", new Vector4(36, 36, 36, 36) },
                { "surface_rounded_14.png", new Vector4(32, 32, 32, 32) },
                { "surface_rounded_12.png", new Vector4(28, 28, 28, 28) },
                { "surface_rounded_10.png", new Vector4(24, 24, 24, 24) },
                { "surface_pill.png", new Vector4(96, 0, 96, 0) },
                { "surface_scrubber_track.png", new Vector4(8, 0, 8, 0) },
                { "surface_circle.png", Vector4.zero },
                { "surface_dashed_slot_104.png", Vector4.zero },
                { "surface_dashed_dropzone_439x114.png", Vector4.zero },
                { "surface_video_viewport.png", Vector4.zero },
                { "surface_video_center_play.png", Vector4.zero },
                { "surface_video_info_bottom.png", new Vector4(48, 48, 48, 4) },
                { "shadow_card.png", new Vector4(126, 118, 126, 134) },
                { "shadow_button.png", new Vector4(79, 71, 79, 87) },
                { "shadow_nav.png", new Vector4(156, 100, 156, 100) },
                { "shadow_modal.png", new Vector4(302, 266, 302, 338) },
            };

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/UI" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileName(p);
                Vector4 border = borders.TryGetValue(fileName, out var b) ? b : Vector4.zero;
                ConfigureTextureImporter(p, FilterMode.Bilinear, 200f, border);
            }
        }

        private static void ConfigureTextureImporter(string assetPath, FilterMode filterMode, float ppu, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (importer.filterMode != filterMode)
            {
                importer.filterMode = filterMode;
                dirty = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, ppu))
            {
                importer.spritePixelsPerUnit = ppu;
                dirty = true;
            }
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                dirty = true;
            }

            if (dirty)
                importer.SaveAndReimport();
        }

        private static AssetsBundle GenerateTmpFonts()
        {
            return new AssetsBundle
            {
                PixelSemiBold = CreateOrLoadTmpFont("Assets/Fonts/PixelifySans-SemiBold.ttf", "Assets/Fonts/TMP/PixelifySans-SemiBold SDF.asset"),
                PixelBold = CreateOrLoadTmpFont("Assets/Fonts/PixelifySans-Bold.ttf", "Assets/Fonts/TMP/PixelifySans-Bold SDF.asset"),
                MontRegular = CreateOrLoadTmpFont("Assets/Fonts/Montserrat-Regular.ttf", "Assets/Fonts/TMP/Montserrat-Regular SDF.asset"),
                MontMedium = CreateOrLoadTmpFont("Assets/Fonts/Montserrat-Medium.ttf", "Assets/Fonts/TMP/Montserrat-Medium SDF.asset"),
                MontSemiBold = CreateOrLoadTmpFont("Assets/Fonts/Montserrat-SemiBold.ttf", "Assets/Fonts/TMP/Montserrat-SemiBold SDF.asset"),
                MontBold = CreateOrLoadTmpFont("Assets/Fonts/Montserrat-Bold.ttf", "Assets/Fonts/TMP/Montserrat-Bold SDF.asset"),
            };
        }

        private static AssetsBundle LoadTmpFonts()
        {
            var b = new AssetsBundle
            {
                PixelSemiBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP/PixelifySans-SemiBold SDF.asset"),
                PixelBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP/PixelifySans-Bold SDF.asset"),
                MontRegular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP/Montserrat-Regular SDF.asset"),
                MontMedium = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP/Montserrat-Medium SDF.asset"),
                MontSemiBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP/Montserrat-SemiBold SDF.asset"),
                MontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP/Montserrat-Bold SDF.asset"),
            };
            if (b.PixelSemiBold == null || b.PixelSemiBold.material == null ||
                b.PixelBold == null || b.PixelBold.material == null ||
                b.MontRegular == null || b.MontRegular.material == null ||
                b.MontMedium == null || b.MontMedium.material == null ||
                b.MontSemiBold == null || b.MontSemiBold.material == null ||
                b.MontBold == null || b.MontBold.material == null)
            {
                throw new Exception("One or more TMP_FontAsset files failed to load cleanly after SaveAssets/Refresh");
            }
            return b;
        }

        private static TMP_FontAsset CreateOrLoadTmpFont(string ttfPath, string assetPath)
        {
            if (File.Exists(assetPath))
                AssetDatabase.DeleteAsset(assetPath);

            Font srcFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (srcFont == null)
                throw new Exception($"Font not found at {ttfPath}");

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                srcFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic);

            if (fontAsset == null)
                throw new Exception($"Failed creating TMP_FontAsset for {ttfPath}");

            // Pre-populate ASCII + Indonesian punctuation + bullet + checkmark
            var chars = new System.Text.StringBuilder();
            for (int c = 32; c <= 126; c++)
                chars.Append((char)c);
            chars.Append("\u2022\u2713\u2013\u2014\u00B0\u00D7");

            fontAsset.TryAddCharacters(chars.ToString(), out string missing);
            if (!string.IsNullOrEmpty(missing))
                Debug.LogWarning($"[TMPFont] Missing chars in {ttfPath}: {missing}");

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);
            fontAsset.ReadFontAssetDefinition();

            AssetDatabase.CreateAsset(fontAsset, assetPath);

            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        // =====================================================================
        // PREFABS
        // =====================================================================

        private static void ConfigureEllipsisSubtext(TMP_Text tmp, float preferredHeight = -1f)
        {
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            var le = tmp.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 0f;
            le.preferredWidth = 0f;
            le.flexibleWidth = 1f;
            if (preferredHeight > 0f)
                le.preferredHeight = preferredHeight;
        }

        private static GameObject BuildPlantCardPrefab(AssetsBundle a)
        {
            var root = CreateRect("PlantCard", null, 539, 172);
            var le = root.AddComponent<LayoutElement>();
            le.preferredWidth = 539;
            le.preferredHeight = 172;
            le.flexibleWidth = 1;

            AddShadowSibling(root.transform, "shadow_card.png", 35, 35, 35, 35);

            var bg = root.AddComponent<Image>();
            bg.sprite = LoadUi("surface_card_24.png");
            bg.type = Image.Type.Sliced;

            var cardBtn = root.AddComponent<Button>();
            cardBtn.targetGraphic = bg;
            cardBtn.transition = Selectable.Transition.None;

            var hlg = root.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(22, 22, 22, 22);
            hlg.spacing = 22;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Photo Upload Slot (104x104)
            var slot = CreatePhotoUploadSlot(root.transform, out Button slotBtn, out GameObject plusObj, out GameObject maskObj, out Image previewImg, out AspectRatioFitter aspect);

            // Plant Info (flex 1, vertical gap 8)
            var info = CreateRect("Plant Info", root.transform, 366, 125);
            var infoLe = info.AddComponent<LayoutElement>();
            infoLe.flexibleWidth = 1;
            infoLe.preferredHeight = 125;
            var infoVlg = info.AddComponent<VerticalLayoutGroup>();
            infoVlg.spacing = 8;
            infoVlg.childAlignment = TextAnchor.UpperLeft;
            infoVlg.childControlWidth = true;
            infoVlg.childControlHeight = true;
            infoVlg.childForceExpandWidth = true;
            infoVlg.childForceExpandHeight = false;

            // Title Row (height 41)
            var titleRow = CreateRect("Title Row", info.transform, 366, 41);
            var trLe = titleRow.AddComponent<LayoutElement>();
            trLe.preferredHeight = 41;
            var trHlg = titleRow.AddComponent<HorizontalLayoutGroup>();
            trHlg.childAlignment = TextAnchor.MiddleLeft;
            trHlg.childControlWidth = true;
            trHlg.childControlHeight = true;
            trHlg.childForceExpandWidth = false;
            trHlg.childForceExpandHeight = false;

            var nameTxt = CreateTmp("Plant Name", titleRow.transform, "Jagung", a.PixelBold, 34, ColTextPrimary, TextAlignmentOptions.Left);
            var nameLe = nameTxt.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1;

            // Badge / Aktif
            var badge = CreateRect("Badge / Aktif", titleRow.transform, 79, 34);
            var badgeBg = badge.AddComponent<Image>();
            badgeBg.sprite = LoadUi("surface_badge_aktif_10.png");
            badgeBg.type = Image.Type.Sliced;
            var badgeBtn = badge.AddComponent<Button>();
            badgeBtn.targetGraphic = badgeBg;
            var badgeHlg = badge.AddComponent<HorizontalLayoutGroup>();
            badgeHlg.padding = new RectOffset(10, 12, 6, 6);
            badgeHlg.spacing = 7;
            badgeHlg.childAlignment = TextAnchor.MiddleCenter;
            badgeHlg.childControlWidth = true;
            badgeHlg.childControlHeight = true;
            badgeHlg.childForceExpandWidth = false;
            badgeHlg.childForceExpandHeight = false;
            var badgeCsf = badge.AddComponent<ContentSizeFitter>();
            badgeCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            badgeCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var dotGo = CreateRect("Status Dot", badge.transform, 8, 8);
            var dotLe = dotGo.AddComponent<LayoutElement>();
            dotLe.preferredWidth = 8;
            dotLe.preferredHeight = 8;
            var dotImg = dotGo.AddComponent<Image>();
            dotImg.sprite = LoadIcon("icon_status_dot.png");
            dotImg.preserveAspect = true;

            var badgeTxt = CreateTmp("Status Text", badge.transform, "Aktif", a.MontSemiBold, 16, ColBadgeNeutralText, TextAlignmentOptions.Left);

            // Day Count ("Hari ke-3")
            var dayTxt = CreateTmp("Day Count", info.transform, "Hari ke-3", a.PixelBold, 46, ColTerracotta, TextAlignmentOptions.Left);
            var dayLe = dayTxt.gameObject.AddComponent<LayoutElement>();
            dayLe.preferredHeight = 48;

            // Subtitle (Description)
            var subTxt = CreateTmp("Subtitle", info.transform, "Tanam perdana di pot teras", a.MontMedium, 16, ColTextSecondary, TextAlignmentOptions.Left);
            ConfigureEllipsisSubtext(subTxt, 20f);

            var view = root.AddComponent<PlantCardView>();
            view.cardButton = cardBtn;
            view.photoSlotButton = slotBtn;
            view.plusIconObj = plusObj;
            view.photoMaskObj = maskObj;
            view.photoPreviewImage = previewImg;
            view.photoAspectFitter = aspect;
            view.plantNameText = nameTxt;
            view.statusBadgeButton = badgeBtn;
            view.statusDotImage = dotImg;
            view.statusBadgeText = badgeTxt;
            view.dayCountText = dayTxt;
            view.subtitleText = subTxt;

            return SaveAsPrefab(root, "Assets/Prefabs/PlantCard.prefab");
        }

        private static GameObject BuildSeedCardPrefab(AssetsBundle a)
        {
            var root = CreateRect("SeedCard", null, 539, 147);
            var le = root.AddComponent<LayoutElement>();
            le.preferredWidth = 539;
            le.preferredHeight = 147;
            le.flexibleWidth = 1;

            AddShadowSibling(root.transform, "shadow_card.png", 35, 35, 35, 35);

            var bg = root.AddComponent<Image>();
            bg.sprite = LoadUi("surface_card_24.png");
            bg.type = Image.Type.Sliced;

            var cardBtn = root.AddComponent<Button>();
            cardBtn.targetGraphic = bg;
            cardBtn.transition = Selectable.Transition.None;

            var hlg = root.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 20, 20);
            hlg.spacing = 22;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            CreatePhotoUploadSlot(root.transform, out Button slotBtn, out GameObject plusObj, out GameObject maskObj, out Image previewImg, out AspectRatioFitter aspect);

            var info = CreateRect("Seed Info", root.transform, 370, 82);
            var infoLe = info.AddComponent<LayoutElement>();
            infoLe.flexibleWidth = 1;
            var infoVlg = info.AddComponent<VerticalLayoutGroup>();
            infoVlg.spacing = 10;
            infoVlg.childAlignment = TextAnchor.MiddleLeft;
            infoVlg.childControlWidth = true;
            infoVlg.childControlHeight = true;
            infoVlg.childForceExpandWidth = true;
            infoVlg.childForceExpandHeight = false;

            var nameTxt = CreateTmp("Seed Name", info.transform, "Benih Jagung", a.PixelBold, 34, ColTextPrimary, TextAlignmentOptions.Left);
            var nameLe = nameTxt.gameObject.AddComponent<LayoutElement>();
            nameLe.preferredHeight = 38;

            var qtyRow = CreateRect("Quantity Row", info.transform, 220, 34);
            var qrHlg = qtyRow.AddComponent<HorizontalLayoutGroup>();
            qrHlg.spacing = 10;
            qrHlg.childAlignment = TextAnchor.MiddleLeft;
            qrHlg.childControlWidth = true;
            qrHlg.childControlHeight = true;
            qrHlg.childForceExpandWidth = false;
            qrHlg.childForceExpandHeight = false;

            var badge = CreateRect("Quantity Badge", qtyRow.transform, 98, 34);
            var badgeBg = badge.AddComponent<Image>();
            badgeBg.sprite = LoadUi("surface_badge_neutral_10.png");
            badgeBg.type = Image.Type.Sliced;
            var badgeHlg = badge.AddComponent<HorizontalLayoutGroup>();
            badgeHlg.padding = new RectOffset(12, 12, 6, 6);
            badgeHlg.childAlignment = TextAnchor.MiddleCenter;
            badgeHlg.childControlWidth = true;
            badgeHlg.childControlHeight = true;
            badgeHlg.childForceExpandWidth = false;
            badgeHlg.childForceExpandHeight = false;
            var badgeCsf = badge.AddComponent<ContentSizeFitter>();
            badgeCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            badgeCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var qtyTxt = CreateTmp("Quantity Text", badge.transform, "150 Butir", a.MontSemiBold, 16, ColBadgeNeutralText, TextAlignmentOptions.Left);
            var statusTxt = CreateTmp("Stock Status", qtyRow.transform, "Benih jagung manis siap semai", a.MontMedium, 15, ColTextSecondary, TextAlignmentOptions.Left);
            ConfigureEllipsisSubtext(statusTxt);

            var view = root.AddComponent<SeedCardView>();
            view.cardButton = cardBtn;
            view.photoSlotButton = slotBtn;
            view.plusIconObj = plusObj;
            view.photoMaskObj = maskObj;
            view.photoPreviewImage = previewImg;
            view.photoAspectFitter = aspect;
            view.seedNameText = nameTxt;
            view.quantityBadgeBg = badgeBg;
            view.quantityBadgeText = qtyTxt;
            view.stockStatusText = statusTxt;
            view.neutralBadgeSprite = LoadUi("surface_badge_neutral_10.png");
            view.warningBadgeSprite = LoadUi("surface_badge_warning_10.png");

            return SaveAsPrefab(root, "Assets/Prefabs/SeedCard.prefab");
        }

        private static GameObject BuildScheduleCardPrefab(AssetsBundle a)
        {
            var root = CreateRect("ScheduleCard", null, 539, 107);
            var le = root.AddComponent<LayoutElement>();
            le.preferredWidth = 539;
            le.preferredHeight = 107;
            le.flexibleWidth = 1;

            AddShadowSibling(root.transform, "shadow_card.png", 35, 35, 35, 35);

            var bg = root.AddComponent<Image>();
            bg.sprite = LoadUi("surface_card_24.png");
            bg.type = Image.Type.Sliced;

            var cardBtn = root.AddComponent<Button>();
            cardBtn.targetGraphic = bg;
            cardBtn.transition = Selectable.Transition.None;

            var hlg = root.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 20, 20);
            hlg.spacing = 18;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Time Icon (64x64)
            var iconBox = CreateRect("Time Icon", root.transform, 64, 64);
            var ibLe = iconBox.AddComponent<LayoutElement>();
            ibLe.preferredWidth = 64;
            ibLe.preferredHeight = 64;
            var ibBg = iconBox.AddComponent<Image>();
            ibBg.sprite = LoadUi("surface_rounded_16.png");
            ibBg.type = Image.Type.Sliced;
            ibBg.color = ColSunBg;

            var innerIcon = CreateRect("Icon", iconBox.transform, 28, 28);
            CenterRect(innerIcon, 28, 28);
            var innerImg = innerIcon.AddComponent<Image>();
            innerImg.sprite = LoadIcon("icon_sun.png");
            innerImg.preserveAspect = true;

            // Schedule Info
            var info = CreateRect("Schedule Info", root.transform, 312, 58);
            var infoLe = info.AddComponent<LayoutElement>();
            infoLe.flexibleWidth = 1;
            var infoVlg = info.AddComponent<VerticalLayoutGroup>();
            infoVlg.spacing = 4;
            infoVlg.childAlignment = TextAnchor.MiddleLeft;
            infoVlg.childControlWidth = true;
            infoVlg.childControlHeight = true;
            infoVlg.childForceExpandWidth = true;
            infoVlg.childForceExpandHeight = false;

            var titleTxt = CreateTmp("Schedule Title", info.transform, "Pagi  •  07:00 WIB", a.PixelBold, 28, ColTextPrimary, TextAlignmentOptions.Left);
            var subTxt = CreateTmp("Schedule Subtitle", info.transform, "Siram pagi sebelum matahari terik", a.MontMedium, 16, ColTextSecondary, TextAlignmentOptions.Left);
            ConfigureEllipsisSubtext(subTxt);

            // Toggle (84x46)
            var toggleGo = CreateRect("Toggle", root.transform, 84, 46);
            var tLe = toggleGo.AddComponent<LayoutElement>();
            tLe.preferredWidth = 84;
            tLe.preferredHeight = 46;
            var tImg = toggleGo.AddComponent<Image>();
            tImg.sprite = LoadIcon("toggle_on.png");
            tImg.preserveAspect = true;
            var tBtn = toggleGo.AddComponent<Button>();
            tBtn.targetGraphic = tImg;
            tBtn.transition = Selectable.Transition.None;

            var view = root.AddComponent<ScheduleCardView>();
            view.cardButton = cardBtn;
            view.timeIconBox = ibBg;
            view.timeIconImage = innerImg;
            view.titleText = titleTxt;
            view.subtitleText = subTxt;
            view.toggleButton = tBtn;
            view.toggleImage = tImg;
            view.sunSprite = LoadIcon("icon_sun.png");
            view.moonSprite = LoadIcon("icon_moon.png");
            view.toggleOnSprite = LoadIcon("toggle_on.png");
            view.toggleOffSprite = LoadIcon("toggle_off.png");

            return SaveAsPrefab(root, "Assets/Prefabs/ScheduleCard.prefab");
        }

        // =====================================================================
        // MAIN SCENE
        // =====================================================================

        private static void BuildMainScene(
            AssetsBundle a,
            GameObject plantCardPrefab,
            GameObject seedCardPrefab,
            GameObject scheduleCardPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            a = LoadTmpFonts();

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColOuterBackdrop;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // Canvas
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Centered AppFrame (603 x 1311, rounded 40px Mask)
            var appFrame = CreateRect("AppFrame", canvasGo.transform, RefWidth, RefHeight);
            CenterRect(appFrame, RefWidth, RefHeight);
            var appFrameImg = appFrame.AddComponent<Image>();
            appFrameImg.sprite = LoadUi("surface_app_frame_40.png");
            appFrameImg.type = Image.Type.Sliced;
            appFrameImg.color = ColHeaderGreen;
            var appMask = appFrame.AddComponent<Mask>();
            appMask.showMaskGraphic = true;

            // AppHeader (603 x 168, top-anchored)
            var appHeader = CreateRect("AppHeader", appFrame.transform, RefWidth, 168);
            var ahRt = appHeader.GetComponent<RectTransform>();
            ahRt.anchorMin = new Vector2(0, 1);
            ahRt.anchorMax = new Vector2(1, 1);
            ahRt.pivot = new Vector2(0.5f, 1);
            ahRt.anchoredPosition = Vector2.zero;
            ahRt.sizeDelta = new Vector2(0, 168);
            var ahImg = appHeader.AddComponent<Image>();
            ahImg.color = ColHeaderGreen;
            var ahHlg = appHeader.AddComponent<HorizontalLayoutGroup>();
            ahHlg.padding = new RectOffset(32, 32, 52, 28);
            ahHlg.spacing = 18;
            ahHlg.childAlignment = TextAnchor.MiddleLeft;
            ahHlg.childControlWidth = true;
            ahHlg.childControlHeight = true;
            ahHlg.childForceExpandWidth = false;
            ahHlg.childForceExpandHeight = false;

            var logoGo = CreateRect("Brand Logo", appHeader.transform, 76, 76);
            var logoLe = logoGo.AddComponent<LayoutElement>();
            logoLe.preferredWidth = 76;
            logoLe.preferredHeight = 76;
            var logoImg = logoGo.AddComponent<Image>();
            logoImg.sprite = LoadBrand("logo_tanam_cepat.png");
            logoImg.preserveAspect = true;
            var logoBtn = logoGo.AddComponent<Button>();
            logoBtn.targetGraphic = logoImg;
            logoBtn.transition = Selectable.Transition.None;

            var titleGroup = CreateRect("Title Group", appHeader.transform, 400, 88);
            var tgLe = titleGroup.AddComponent<LayoutElement>();
            tgLe.flexibleWidth = 1;
            var tgVlg = titleGroup.AddComponent<VerticalLayoutGroup>();
            tgVlg.spacing = 2;
            tgVlg.childAlignment = TextAnchor.MiddleLeft;
            tgVlg.childControlWidth = true;
            tgVlg.childControlHeight = true;
            tgVlg.childForceExpandWidth = true;
            tgVlg.childForceExpandHeight = false;

            CreateTmp("App Title", titleGroup.transform, "Tanam Cepat", a.PixelBold, 40, Color.white, TextAlignmentOptions.Left);
            var subtitleTxt = CreateTmp("App Subtitle", titleGroup.transform, "Catat Waktu Tanam", a.MontMedium, 18, new Color(1f, 1f, 1f, 0.90f), TextAlignmentOptions.Left);

            // Content Sheet (below header: 603 x 1143)
            var contentSheet = CreateRect("Content Sheet", appFrame.transform, RefWidth, 1143);
            var csRt = contentSheet.GetComponent<RectTransform>();
            csRt.anchorMin = new Vector2(0, 0);
            csRt.anchorMax = new Vector2(1, 1);
            csRt.offsetMin = Vector2.zero;
            csRt.offsetMax = new Vector2(0, -168);
            var csImg = contentSheet.AddComponent<Image>();
            csImg.sprite = LoadUi("surface_content_sheet_44.png");
            csImg.type = Image.Type.Sliced;

            // Build the 4 Screens
            var screen01 = BuildScreen01Tanam(contentSheet.transform, a, plantCardPrefab);
            var screen02 = BuildScreen02Video(contentSheet.transform, a);
            var screen03 = BuildScreen03Benih(contentSheet.transform, a, seedCardPrefab);
            var screen04 = BuildScreen04Reminder(contentSheet.transform, a, scheduleCardPrefab);

            // Bottom Navigation (539 x 96, bottom 36px, horizontally centered)
            var navTabs = BuildBottomNavigation(appFrame.transform, a);

            // Modals Overlay
            var modalCtrl = BuildModalsOverlay(appFrame.transform, a);

            // Wire App Controller
            var appCtrl = canvasGo.AddComponent<TanamCepatAppController>();
            appCtrl.headerLogoButton = logoBtn;
            appCtrl.headerSubtitleText = subtitleTxt;
            appCtrl.screenPanels = new[]
            {
                screen01.gameObject,
                screen02.gameObject,
                screen03.gameObject,
                screen04.gameObject
            };
            appCtrl.navTabs = navTabs;
            appCtrl.plantScreen = screen01;
            appCtrl.videoScreen = screen02;
            appCtrl.seedScreen = screen03;
            appCtrl.reminderScreen = screen04;
            appCtrl.modalController = modalCtrl;

            // Populate initial preview in Editor so Scene view also matches immediately
            appCtrl.InitializeApp();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true)
            };
        }

        private static PlantScreenController BuildScreen01Tanam(Transform parent, AssetsBundle a, GameObject plantCardPrefab)
        {
            var screen = CreateRect("Screen01_Tanam", parent, RefWidth, 1143);
            StretchFull(screen);

            var content = CreateScrollableContent(screen.transform, 22, 32, 32, 32, 152);

            // Section Header / Tanaman Aktif
            var header = CreateSectionHeader(content, "Tanaman Aktif", "2 Tanaman", a, out TMP_Text countBadgeTxt);

            // Primary Button / Tambah Tanaman Baru
            var addBtn = CreatePrimaryButton(content, "Button / Tambah Tanaman Baru", "Tambah Tanaman Baru", true, a, 80);

            var ctrl = screen.AddComponent<PlantScreenController>();
            ctrl.countBadgeText = countBadgeTxt;
            ctrl.listContainer = content;
            ctrl.plantCardPrefab = plantCardPrefab;
            ctrl.addPlantButton = addBtn;
            ctrl.ctaButtonTransform = addBtn.transform;
            return ctrl;
        }

        private static VideoPlayerController BuildScreen02Video(Transform parent, AssetsBundle a)
        {
            var screen = CreateRect("Screen02_Video", parent, RefWidth, 1143);
            StretchFull(screen);

            // Fixed non-scrolling sheet matching Figma & user request
            var vlg = screen.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 32, 152);
            vlg.spacing = 22;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Section Header / Video Tutorial
            CreateSectionHeader(screen.transform, "Video Tutorial", "HD • 01:39", a, out TMP_Text headerBadgeTxt);

            // Video Player Card (539 x 641)
            var playerCard = CreateRect("Video Player Card", screen.transform, 539, 641);
            var pcLe = playerCard.AddComponent<LayoutElement>();
            pcLe.preferredWidth = 539;
            pcLe.preferredHeight = 641;
            AddShadowSibling(playerCard.transform, "shadow_card.png", 35, 35, 35, 35);

            // Inner 536px stack inset 1.5px inside card border
            var innerStack = CreateRect("Inner Stack", playerCard.transform, 536, 638);
            var isRt = innerStack.GetComponent<RectTransform>();
            isRt.anchorMin = Vector2.zero;
            isRt.anchorMax = Vector2.one;
            isRt.offsetMin = new Vector2(1.5f, 1.5f);
            isRt.offsetMax = new Vector2(-1.5f, -1.5f);
            var isVlg = innerStack.AddComponent<VerticalLayoutGroup>();
            isVlg.spacing = 0;
            isVlg.childAlignment = TextAnchor.UpperLeft;
            isVlg.childControlWidth = true;
            isVlg.childControlHeight = true;
            isVlg.childForceExpandWidth = true;
            isVlg.childForceExpandHeight = false;

            // 1. Video Viewport (536 x 304)
            var viewport = CreateRect("Video Viewport", innerStack.transform, 536, 304);
            var vpLe = viewport.AddComponent<LayoutElement>();
            vpLe.preferredHeight = 304;
            var vpImg = viewport.AddComponent<Image>();
            vpImg.sprite = LoadUi("surface_video_viewport.png");
            var vpMask = viewport.AddComponent<Mask>();
            vpMask.showMaskGraphic = true;
            var vpBtn = viewport.AddComponent<Button>();
            vpBtn.targetGraphic = vpImg;
            vpBtn.transition = Selectable.Transition.None;

            // Center Play Button (88x88)
            var centerPlay = CreateRect("Center Play Button", viewport.transform, 88, 88);
            CenterRect(centerPlay, 88, 88);
            var cpImg = centerPlay.AddComponent<Image>();
            cpImg.sprite = LoadUi("surface_video_center_play.png");
            var cpBtn = centerPlay.AddComponent<Button>();
            cpBtn.targetGraphic = cpImg;

            var cpIcon = CreateRect("Play Icon", centerPlay.transform, 36, 36);
            CenterRect(cpIcon, 36, 36);
            cpIcon.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            var cpIconImg = cpIcon.AddComponent<Image>();
            cpIconImg.sprite = LoadIcon("icon_play_center.png");
            cpIconImg.preserveAspect = true;

            // Duration Badge (bottom-right: R 15, B 16)
            var durBadge = CreateRect("Duration Badge", viewport.transform, 66, 30);
            var dbRt = durBadge.GetComponent<RectTransform>();
            dbRt.anchorMin = new Vector2(1, 0);
            dbRt.anchorMax = new Vector2(1, 0);
            dbRt.pivot = new Vector2(1, 0);
            dbRt.anchoredPosition = new Vector2(-15, 16);
            var dbBg = durBadge.AddComponent<Image>();
            dbBg.sprite = LoadUi("surface_rounded_10.png");
            dbBg.type = Image.Type.Sliced;
            dbBg.color = new Color(0, 0, 0, 0.55f);
            var dbHlg = durBadge.AddComponent<HorizontalLayoutGroup>();
            dbHlg.padding = new RectOffset(12, 12, 6, 6);
            dbHlg.childAlignment = TextAnchor.MiddleCenter;
            var dbCsf = durBadge.AddComponent<ContentSizeFitter>();
            dbCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            dbCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var vpDurTxt = CreateTmp("Duration Text", durBadge.transform, "01:39", a.MontSemiBold, 15, Color.white, TextAlignmentOptions.Center);

            // 2. Playback Controls (536 x 155)
            var controls = CreateRect("Playback Controls", innerStack.transform, 536, 155);
            var ctrlLe = controls.AddComponent<LayoutElement>();
            ctrlLe.preferredHeight = 155;
            controls.AddComponent<Image>().color = ColVideoControls;
            var ctrlVlg = controls.AddComponent<VerticalLayoutGroup>();
            ctrlVlg.padding = new RectOffset(24, 24, 20, 20);
            ctrlVlg.spacing = 16;
            ctrlVlg.childAlignment = TextAnchor.UpperLeft;
            ctrlVlg.childControlWidth = true;
            ctrlVlg.childControlHeight = true;
            ctrlVlg.childForceExpandWidth = true;
            ctrlVlg.childForceExpandHeight = false;

            // Scrubber (488 x 43)
            var scrubberGo = CreateRect("Scrubber", controls.transform, 488, 43);
            var scVlg = scrubberGo.AddComponent<VerticalLayoutGroup>();
            scVlg.spacing = 8;
            scVlg.childAlignment = TextAnchor.UpperLeft;
            scVlg.childControlWidth = true;
            scVlg.childControlHeight = true;
            scVlg.childForceExpandWidth = true;
            scVlg.childForceExpandHeight = false;

            var trackGo = CreateRect("Progress Track", scrubberGo.transform, 488, 18);
            var trkLe = trackGo.AddComponent<LayoutElement>();
            trkLe.preferredHeight = 18;
            var trkHit = trackGo.AddComponent<Image>();
            trkHit.color = new Color(0, 0, 0, 0); // invisible raycast target

            var trkBg = CreateRect("Track Background", trackGo.transform, 488, 8);
            var tbRt = trkBg.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0, 0.5f);
            tbRt.anchorMax = new Vector2(1, 0.5f);
            tbRt.pivot = new Vector2(0.5f, 0.5f);
            tbRt.sizeDelta = new Vector2(0, 8);
            var tbImg = trkBg.AddComponent<Image>();
            tbImg.sprite = LoadUi("surface_scrubber_track.png");
            tbImg.type = Image.Type.Sliced;
            tbImg.color = new Color(1, 1, 1, 0.35f);
            tbImg.raycastTarget = false;

            var trkFill = CreateRect("Track Fill", trackGo.transform, 220, 8);
            var tfRt = trkFill.GetComponent<RectTransform>();
            tfRt.anchorMin = new Vector2(0, 0.5f);
            tfRt.anchorMax = new Vector2(0, 0.5f);
            tfRt.pivot = new Vector2(0, 0.5f);
            tfRt.anchoredPosition = Vector2.zero;
            tfRt.sizeDelta = new Vector2(220, 8);
            var tfImg = trkFill.AddComponent<Image>();
            tfImg.sprite = LoadUi("surface_scrubber_track.png");
            tfImg.type = Image.Type.Sliced;
            tfImg.color = ColScrubberGreen;
            tfImg.raycastTarget = false;

            var thumbGo = CreateRect("Scrubber Thumb", trackGo.transform, 18, 18);
            var thRt = thumbGo.GetComponent<RectTransform>();
            thRt.anchorMin = new Vector2(0, 0.5f);
            thRt.anchorMax = new Vector2(0, 0.5f);
            thRt.pivot = new Vector2(0.5f, 0.5f);
            thRt.anchoredPosition = new Vector2(220, 0);
            thRt.sizeDelta = new Vector2(18, 18);
            var thImg = thumbGo.AddComponent<Image>();
            thImg.sprite = LoadIcon("icon_scrubber_thumb.png");
            thImg.preserveAspect = true;
            thImg.raycastTarget = false;

            var scrubberComp = trackGo.AddComponent<ScrubberBar>();
            scrubberComp.trackRect = trackGo.GetComponent<RectTransform>();
            scrubberComp.fillRect = tfRt;
            scrubberComp.thumbRect = thRt;

            // Timestamps (488 x 17)
            var tsRow = CreateRect("Timestamps", scrubberGo.transform, 488, 17);
            var tsHlg = tsRow.AddComponent<HorizontalLayoutGroup>();
            tsHlg.childAlignment = TextAnchor.MiddleLeft;
            tsHlg.childControlWidth = true;
            tsHlg.childControlHeight = true;
            tsHlg.childForceExpandWidth = true;
            tsHlg.childForceExpandHeight = false;
            var curTimeTxt = CreateTmp("Current Time", tsRow.transform, "00:00", a.MontSemiBold, 14, Color.white, TextAlignmentOptions.Left);
            var totTimeTxt = CreateTmp("Total Time", tsRow.transform, "01:39", a.MontMedium, 14, Color.white, TextAlignmentOptions.Right);

            // Transport Buttons (488 x 56)
            var transRow = CreateRect("Transport Buttons", controls.transform, 488, 56);
            var transLe = transRow.AddComponent<LayoutElement>();
            transLe.preferredHeight = 56;
            var transHlg = transRow.AddComponent<HorizontalLayoutGroup>();
            transHlg.spacing = 36;
            transHlg.childAlignment = TextAnchor.MiddleCenter;
            transHlg.childControlWidth = true;
            transHlg.childControlHeight = true;
            transHlg.childForceExpandWidth = false;
            transHlg.childForceExpandHeight = false;

            var rewindGo = CreateRect("Rewind", transRow.transform, 32, 32);
            var rwLe = rewindGo.AddComponent<LayoutElement>();
            rwLe.preferredWidth = 32;
            rwLe.preferredHeight = 32;
            var rwImg = rewindGo.AddComponent<Image>();
            rwImg.sprite = LoadIcon("icon_rewind.png");
            rwImg.preserveAspect = true;
            var rwBtn = rewindGo.AddComponent<Button>();
            rwBtn.targetGraphic = rwImg;

            var playPauseGo = CreateRect("Play Pause Button", transRow.transform, 56, 56);
            var ppLe = playPauseGo.AddComponent<LayoutElement>();
            ppLe.preferredWidth = 56;
            ppLe.preferredHeight = 56;
            var ppBg = playPauseGo.AddComponent<Image>();
            ppBg.sprite = LoadUi("surface_circle.png");
            var ppBtn = playPauseGo.AddComponent<Button>();
            ppBtn.targetGraphic = ppBg;

            var ppIconGo = CreateRect("Icon", playPauseGo.transform, 24, 24);
            CenterRect(ppIconGo, 24, 24);
            ppIconGo.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            var ppIconImg = ppIconGo.AddComponent<Image>();
            ppIconImg.sprite = LoadIcon("icon_play_dark.png");
            ppIconImg.preserveAspect = true;

            var fwdGo = CreateRect("Forward", transRow.transform, 32, 32);
            var fwLe = fwdGo.AddComponent<LayoutElement>();
            fwLe.preferredWidth = 32;
            fwLe.preferredHeight = 32;
            var fwImg = fwdGo.AddComponent<Image>();
            fwImg.sprite = LoadIcon("icon_forward.png");
            fwImg.preserveAspect = true;
            var fwBtn = fwdGo.AddComponent<Button>();
            fwBtn.targetGraphic = fwImg;

            // 3. Video Info (536 x 179)
            var vInfo = CreateRect("Video Info", innerStack.transform, 536, 179);
            var viLe = vInfo.AddComponent<LayoutElement>();
            viLe.preferredHeight = 179;
            viLe.flexibleHeight = 1;
            var viBg = vInfo.AddComponent<Image>();
            viBg.sprite = LoadUi("surface_video_info_bottom.png");
            viBg.type = Image.Type.Sliced;
            var viVlg = vInfo.AddComponent<VerticalLayoutGroup>();
            viVlg.padding = new RectOffset(24, 24, 24, 26);
            viVlg.spacing = 12;
            viVlg.childAlignment = TextAnchor.UpperLeft;
            viVlg.childControlWidth = true;
            viVlg.childControlHeight = true;
            viVlg.childForceExpandWidth = true;
            viVlg.childForceExpandHeight = false;

            var vidTitleTxt = CreateTmp("Video Title", vInfo.transform, "Video Tutorial Edukasi Berkebun", a.PixelBold, 28.5f, ColTextPrimary, TextAlignmentOptions.Left);
            vidTitleTxt.characterSpacing = -1.5f;
            vidTitleTxt.enableWordWrapping = true;
            var vidDescTxt = CreateTmp("Video Description", vInfo.transform,
                "Pelajari langkah dasar menyiapkan media tanam, teknik penyiraman rutin, serta perawatan harian agar tanaman tumbuh subur dan cepat panen.",
                a.MontRegular, 18, ColTextSecondary, TextAlignmentOptions.TopLeft);
            vidDescTxt.enableWordWrapping = true;
            vidDescTxt.lineSpacing = 4f;

            // Card border overlay on top of inner stack so rounded corners have clean 1.5px stroke
            var borderOverlay = CreateRect("Card Border", playerCard.transform, 539, 641);
            StretchFull(borderOverlay);
            var boImg = borderOverlay.AddComponent<Image>();
            boImg.sprite = LoadUi("surface_card_24_border.png");
            boImg.type = Image.Type.Sliced;
            boImg.raycastTarget = false;

            // Section Header / Game yang Bisa Dicoba
            CreateSectionHeader(screen.transform, "Game yang Bisa Dicoba", null, a, out _);

            // Up Next Card (539 x 113)
            var upNext = CreateRect("Up Next Card", screen.transform, 539, 113);
            var unLe = upNext.AddComponent<LayoutElement>();
            unLe.preferredHeight = 113;
            AddShadowSibling(upNext.transform, "shadow_card.png", 35, 35, 35, 35);
            var unBg = upNext.AddComponent<Image>();
            unBg.sprite = LoadUi("surface_card_24.png");
            unBg.type = Image.Type.Sliced;
            var unBtn = upNext.AddComponent<Button>();
            unBtn.targetGraphic = unBg;
            var unHlg = upNext.AddComponent<HorizontalLayoutGroup>();
            unHlg.padding = new RectOffset(18, 18, 18, 18);
            unHlg.spacing = 18;
            unHlg.childAlignment = TextAnchor.MiddleLeft;
            unHlg.childControlWidth = true;
            unHlg.childControlHeight = true;
            unHlg.childForceExpandWidth = false;
            unHlg.childForceExpandHeight = false;

            var miniThumb = CreateRect("Mini Thumbnail", upNext.transform, 112, 74);
            var mtLe = miniThumb.AddComponent<LayoutElement>();
            mtLe.preferredWidth = 112;
            mtLe.preferredHeight = 74;
            var mtBg = miniThumb.AddComponent<Image>();
            mtBg.sprite = LoadUi("surface_rounded_14.png");
            mtBg.type = Image.Type.Sliced;
            mtBg.color = ColVideoMiniThumb;

            var mtPlay = CreateRect("Play Icon", miniThumb.transform, 22, 22);
            CenterRect(mtPlay, 22, 22);
            var mtPlayImg = mtPlay.AddComponent<Image>();
            mtPlayImg.sprite = LoadIcon("icon_play_mini.png");
            mtPlayImg.preserveAspect = true;

            var meta = CreateRect("Meta", upNext.transform, 370, 55);
            var metaLe = meta.AddComponent<LayoutElement>();
            metaLe.flexibleWidth = 1;
            var metaVlg = meta.AddComponent<VerticalLayoutGroup>();
            metaVlg.spacing = 6;
            metaVlg.childAlignment = TextAnchor.MiddleLeft;
            metaVlg.childControlWidth = true;
            metaVlg.childControlHeight = true;
            metaVlg.childForceExpandWidth = true;
            metaVlg.childForceExpandHeight = false;

            var upNextTitleTxt = CreateTmp("Up Next Title", meta.transform, "Klinik Tanaman Desa Minecraft", a.PixelBold, 23f, ColTextPrimary, TextAlignmentOptions.Left);
            upNextTitleTxt.overflowMode = TextOverflowModes.Ellipsis;
            var upNextMetaTxt = CreateTmp("Up Next Meta", meta.transform, "5 Kasus Edukasi • Pilih Dialog & Solusi", a.MontMedium, 16, ColTextSecondary, TextAlignmentOptions.Left);

            var videoClip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Videos/animasi_minecraft_mata_kuliah_animul.mp4");
            if (videoClip == null)
                Debug.LogError("[TanamCepatSceneBuilder] VideoClip not found at Assets/Videos/animasi_minecraft_mata_kuliah_animul.mp4");

            var ctrl = screen.AddComponent<VideoPlayerController>();
            ctrl.videoClip = videoClip;
            ctrl.headerBadgeText = headerBadgeTxt;
            ctrl.viewportDurationText = vpDurTxt;
            ctrl.currentTimeText = curTimeTxt;
            ctrl.totalTimeText = totTimeTxt;
            ctrl.videoTitleText = vidTitleTxt;
            ctrl.videoDescriptionText = vidDescTxt;
            ctrl.viewportButton = vpBtn;
            ctrl.centerPlayButtonObj = centerPlay;
            ctrl.centerPlayButton = cpBtn;
            ctrl.transportPlayPauseButton = ppBtn;
            ctrl.transportPlayPauseIcon = ppIconImg;
            ctrl.transportPlayPauseIconRect = ppIconGo.GetComponent<RectTransform>();
            ctrl.playDarkSprite = LoadIcon("icon_play_dark.png");
            ctrl.pauseDarkSprite = LoadIcon("icon_pause_dark.png");
            ctrl.rewindButton = rwBtn;
            ctrl.forwardButton = fwBtn;
            ctrl.scrubberBar = scrubberComp;
            ctrl.upNextCardButton = unBtn;
            ctrl.upNextTitleText = upNextTitleTxt;
            ctrl.upNextMetaText = upNextMetaTxt;
            return ctrl;
        }

        private static SeedScreenController BuildScreen03Benih(Transform parent, AssetsBundle a, GameObject seedCardPrefab)
        {
            var screen = CreateRect("Screen03_Benih", parent, RefWidth, 1143);
            StretchFull(screen);

            var content = CreateScrollableContent(screen.transform, 22, 32, 32, 32, 152);
            CreateSectionHeader(content, "Daftar Benih", "3 Jenis • 300 Butir", a, out TMP_Text summaryBadgeTxt);
            var addBtn = CreatePrimaryButton(content, "Button / Tambah Benih", "Tambah Benih", true, a, 80);

            var ctrl = screen.AddComponent<SeedScreenController>();
            ctrl.summaryBadgeText = summaryBadgeTxt;
            ctrl.listContainer = content;
            ctrl.seedCardPrefab = seedCardPrefab;
            ctrl.addSeedButton = addBtn;
            ctrl.ctaButtonTransform = addBtn.transform;
            return ctrl;
        }

        private static ReminderScreenController BuildScreen04Reminder(Transform parent, AssetsBundle a, GameObject scheduleCardPrefab)
        {
            var screen = CreateRect("Screen04_Reminder", parent, RefWidth, 1143);
            StretchFull(screen);

            var content = CreateScrollableContent(screen.transform, 22, 32, 32, 32, 152);
            CreateSectionHeader(content, "Pengingat Siram", "1 Aktif", a, out TMP_Text activeBadgeTxt);

            // Next Watering Card (539 x 235)
            var nextCard = CreateRect("Next Watering Card", content, 539, 235);
            var ncLe = nextCard.AddComponent<LayoutElement>();
            ncLe.preferredHeight = 235;
            AddShadowSibling(nextCard.transform, "shadow_card.png", 35, 35, 35, 35);
            var ncBg = nextCard.AddComponent<Image>();
            ncBg.sprite = LoadUi("surface_card_24.png");
            ncBg.type = Image.Type.Sliced;
            var ncVlg = nextCard.AddComponent<VerticalLayoutGroup>();
            ncVlg.padding = new RectOffset(26, 26, 26, 26);
            ncVlg.spacing = 18;
            ncVlg.childAlignment = TextAnchor.UpperLeft;
            ncVlg.childControlWidth = true;
            ncVlg.childControlHeight = true;
            ncVlg.childForceExpandWidth = true;
            ncVlg.childForceExpandHeight = false;

            var lblRow = CreateRect("Label Row", nextCard.transform, 300, 24);
            var lrHlg = lblRow.AddComponent<HorizontalLayoutGroup>();
            lrHlg.spacing = 10;
            lrHlg.childAlignment = TextAnchor.MiddleLeft;
            lrHlg.childControlWidth = true;
            lrHlg.childControlHeight = true;
            lrHlg.childForceExpandWidth = false;
            lrHlg.childForceExpandHeight = false;

            var dropGo = CreateRect("Water Drop Icon", lblRow.transform, 24, 24);
            var dLe = dropGo.AddComponent<LayoutElement>();
            dLe.preferredWidth = 24;
            dLe.preferredHeight = 24;
            var dImg = dropGo.AddComponent<Image>();
            dImg.sprite = LoadIcon("icon_water_drop.png");
            dImg.preserveAspect = true;

            CreateTmp("Next Label", lblRow.transform, "Jadwal siram selanjutnya", a.MontSemiBold, 20, ColTextSecondary, TextAlignmentOptions.Left);

            var timeTxt = CreateTmp("Next Time", nextCard.transform, "17:00 WIB", a.PixelBold, 56, ColTextPrimary, TextAlignmentOptions.Left);
            var ntLe = timeTxt.gameObject.AddComponent<LayoutElement>();
            ntLe.preferredHeight = 60;

            // Watering Action Button (484 x 60)
            var waterGo = CreateRect("Watering Action Button", nextCard.transform, 484, 60);
            var wbLe = waterGo.AddComponent<LayoutElement>();
            wbLe.preferredHeight = 60;
            var wbBg = waterGo.AddComponent<Image>();
            wbBg.sprite = LoadUi("surface_rounded_16.png");
            wbBg.type = Image.Type.Sliced;
            wbBg.color = ColWaterAccent;
            var wbBtn = waterGo.AddComponent<Button>();
            wbBtn.targetGraphic = wbBg;
            var wbHlg = waterGo.AddComponent<HorizontalLayoutGroup>();
            wbHlg.padding = new RectOffset(24, 24, 16, 16);
            wbHlg.spacing = 10;
            wbHlg.childAlignment = TextAnchor.MiddleCenter;
            wbHlg.childControlWidth = true;
            wbHlg.childControlHeight = true;
            wbHlg.childForceExpandWidth = false;
            wbHlg.childForceExpandHeight = false;

            var chkGo = CreateRect("Check Icon", waterGo.transform, 22, 22);
            var chkLe = chkGo.AddComponent<LayoutElement>();
            chkLe.preferredWidth = 22;
            chkLe.preferredHeight = 22;
            var chkImg = chkGo.AddComponent<Image>();
            chkImg.sprite = LoadIcon("icon_check_default.png");
            chkImg.preserveAspect = true;

            var wbTxt = CreateTmp("Action Label", waterGo.transform, "Tandai Sudah Disiram", a.PixelBold, 24, Color.white, TextAlignmentOptions.Left);

            // Section Header / Jadwal Rutin
            CreateSectionHeader(content, "Jadwal Rutin", null, a, out _);

            // Button / Tambah Jadwal (539 x 80)
            var addBtn = CreatePrimaryButton(content, "Button / Tambah Jadwal", "Tambah Jadwal", true, a, 80);

            var ctrl = screen.AddComponent<ReminderScreenController>();
            ctrl.activeCountBadgeText = activeBadgeTxt;
            ctrl.nextWateringTimeText = timeTxt;
            ctrl.wateringActionButton = wbBtn;
            ctrl.wateringActionBg = wbBg;
            ctrl.wateringActionIcon = chkImg;
            ctrl.wateringActionText = wbTxt;
            ctrl.checkDefaultSprite = LoadIcon("icon_check_default.png");
            ctrl.checkDoneSprite = LoadIcon("icon_check_done.png");
            ctrl.listContainer = content;
            ctrl.scheduleCardPrefab = scheduleCardPrefab;
            ctrl.addScheduleButton = addBtn;
            ctrl.ctaButtonTransform = addBtn.transform;
            return ctrl;
        }

        private static NavTabButton[] BuildBottomNavigation(Transform parent, AssetsBundle a)
        {
            var nav = CreateRect("Bottom Navigation", parent, 539, 96);
            var navRt = nav.GetComponent<RectTransform>();
            navRt.anchorMin = new Vector2(0.5f, 0f);
            navRt.anchorMax = new Vector2(0.5f, 0f);
            navRt.pivot = new Vector2(0.5f, 0f);
            navRt.anchoredPosition = new Vector2(0f, 36f);
            navRt.sizeDelta = new Vector2(539f, 96f);

            AddShadowSibling(nav.transform, "shadow_nav.png", 30, 30, 30, 30);

            var navBg = nav.AddComponent<Image>();
            navBg.sprite = LoadUi("surface_pill.png");
            navBg.type = Image.Type.Sliced;
            navBg.color = ColGreenPrimary;

            var hlg = nav.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 18, 10, 10);
            hlg.spacing = 0;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var specs = new[]
            {
                ("Nav Item / Tanam", "Tanam", "Tanam", "nav_tanam"),
                ("Nav Item / Video", "Video", "Edukasi", "nav_video"),
                ("Nav Item / Benih", "Benih", "Benih", "nav_benih"),
                ("Nav Item / Pengingat", "Pengingat", "Pengingat", "nav_pengingat"),
            };

            var tabs = new NavTabButton[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var (goName, inactiveLbl, activeLbl, iconPrefix) = specs[i];
                var item = CreateRect(goName, nav.transform, 125, 76);
                var pillImg = item.AddComponent<Image>();
                pillImg.sprite = LoadUi("surface_pill.png");
                pillImg.type = Image.Type.Sliced;
                pillImg.color = new Color(1, 1, 1, 0);

                var itemVlg = item.AddComponent<VerticalLayoutGroup>();
                itemVlg.padding = new RectOffset(14, 14, 6, 6);
                itemVlg.spacing = 4;
                itemVlg.childAlignment = TextAnchor.MiddleCenter;
                itemVlg.childControlWidth = true;
                itemVlg.childControlHeight = true;
                itemVlg.childForceExpandWidth = false;
                itemVlg.childForceExpandHeight = false;

                var iconGo = CreateRect("Artwork", item.transform, 50, 50);
                var iLe = iconGo.AddComponent<LayoutElement>();
                iLe.preferredWidth = 50;
                iLe.preferredHeight = 50;
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;

                var lblTxt = CreateTmp("Label", item.transform, inactiveLbl, a.MontMedium, 13, Color.white, TextAlignmentOptions.Center);

                var tab = item.AddComponent<NavTabButton>();
                tab.pillBg = pillImg;
                tab.iconImage = iconImg;
                tab.labelText = lblTxt;
                tab.normalSprite = LoadBrand($"{iconPrefix}_normal.png");
                tab.hoverSprite = LoadBrand($"{iconPrefix}_hover.png");
                tab.pressedSprite = LoadBrand($"{iconPrefix}_pressed.png");
                tab.mediumFont = a.MontMedium;
                tab.boldFont = a.MontBold;
                tab.inactiveLabel = inactiveLbl;
                tab.activeLabel = activeLbl;
                tab.tabIndex = i;
                tabs[i] = tab;
            }

            return tabs;
        }

        private static ModalController BuildModalsOverlay(Transform parent, AssetsBundle a)
        {
            var overlay = CreateRect("ModalOverlay", parent, RefWidth, RefHeight);
            StretchFull(overlay);
            var scrimImg = overlay.AddComponent<Image>();
            scrimImg.color = new Color(0.08f, 0.12f, 0.09f, 0.45f);
            var scrimBtn = overlay.AddComponent<Button>();
            scrimBtn.targetGraphic = scrimImg;
            scrimBtn.transition = Selectable.Transition.None;

            var ctrl = overlay.AddComponent<ModalController>();
            ctrl.overlayRoot = overlay;
            ctrl.scrimCloseButton = scrimBtn;
            ctrl.inputNormalSprite = LoadUi("surface_input_16.png");
            ctrl.inputErrorSprite = LoadUi("surface_input_error_16.png");
            ctrl.chipActiveSprite = LoadUi("surface_rounded_12.png");
            ctrl.chipInactiveSprite = LoadUi("surface_chip_unselected_12.png");

            // 1. Modal - Tambah Tanaman Baru
            {
                var panel = CreateModalShell(overlay.transform, "Modal - Tambah Tanaman Baru", "Tambah Tanaman Baru", 670f, a, out Button closeBtn, out _);
                ctrl.plantModalPanel = panel;
                ctrl.plantCloseButton = closeBtn;

                CreateModalInputField(panel.transform, "Nama Tanaman", "Contoh: Jagung, Blewah...", null, a,
                    out ctrl.plantNameInput, out ctrl.plantNameBoxBg, out _);
                CreateModalInputField(panel.transform, "Waktu Ditanam", "DD / MM / YYYY", LoadIcon("icon_calendar.png"), a,
                    out ctrl.plantDateInput, out ctrl.plantDateBoxBg, out ctrl.plantCalendarButton);
                CreateModalInputField(panel.transform, "Deskripsi", "Contoh: Media tanah kompos, siram pagi...", null, a,
                    out ctrl.plantDescriptionInput, out _, out _, 76f, true);
                CreateModalDropzone(panel.transform, a,
                    out ctrl.plantDropzoneButton, out ctrl.plantDropzoneLabel, out ctrl.plantDropzoneIconObj, out ctrl.plantDropzonePreview, 96f);
                ctrl.plantSubmitButton = CreatePrimaryButton(panel.transform, "Button / Catat Waktu Tanam", "Catat Waktu Tanam", false, a, 68);
            }

            // 2. Modal - Tambah Benih
            {
                var panel = CreateModalShell(overlay.transform, "Modal - Tambah Benih", "Tambah Benih", 670f, a, out Button closeBtn, out _);
                ctrl.seedModalPanel = panel;
                ctrl.seedCloseButton = closeBtn;

                CreateModalInputField(panel.transform, "Nama Benih", "Contoh: Benih Jagung", null, a,
                    out ctrl.seedNameInput, out ctrl.seedNameBoxBg, out _);
                CreateModalInputField(panel.transform, "Jumlah Benih", "Contoh: 150 Butir", null, a,
                    out ctrl.seedQtyInput, out ctrl.seedQtyBoxBg, out _);
                CreateModalInputField(panel.transform, "Deskripsi", "Contoh: Benih unggul tahan hama...", null, a,
                    out ctrl.seedDescriptionInput, out _, out _, 76f, true);
                CreateModalDropzone(panel.transform, a,
                    out ctrl.seedDropzoneButton, out ctrl.seedDropzoneLabel, out ctrl.seedDropzoneIconObj, out ctrl.seedDropzonePreview, 96f);
                ctrl.seedSubmitButton = CreatePrimaryButton(panel.transform, "Button / Catat Jumlah Benih", "Catat Jumlah Benih", false, a, 68);
            }

            // 3. Modal - Tambah Jadwal
            {
                var panel = CreateModalShell(overlay.transform, "Modal - Tambah Jadwal", "Tambah Jadwal", 630f, a, out Button closeBtn, out _);
                ctrl.scheduleModalPanel = panel;
                ctrl.scheduleCloseButton = closeBtn;

                CreateModalInputField(panel.transform, "Nama Jadwal", "Contoh: Sore, Siram Pupuk...", null, a,
                    out ctrl.scheduleNameInput, out ctrl.scheduleNameBoxBg, out _);
                CreateModalInputField(panel.transform, "Waktu Siram", "17:00 WIB", LoadIcon("icon_clock.png"), a,
                    out ctrl.scheduleTimeInput, out ctrl.scheduleTimeBoxBg, out ctrl.scheduleClockButton);
                CreateModalInputField(panel.transform, "Deskripsi", "Contoh: Siram merata ke akar tanaman...", null, a,
                    out ctrl.scheduleDescriptionInput, out _, out _, 76f, true);

                // Field / Pengulangan
                var repField = CreateRect("Field / Pengulangan", panel.transform, 439, 82);
                var rfVlg = repField.AddComponent<VerticalLayoutGroup>();
                rfVlg.spacing = 10;
                rfVlg.childAlignment = TextAnchor.UpperLeft;
                rfVlg.childControlWidth = true;
                rfVlg.childControlHeight = true;
                rfVlg.childForceExpandWidth = true;
                rfVlg.childForceExpandHeight = false;

                CreateTmp("Label", repField.transform, "Pengulangan", a.PixelSemiBold, 24, ColTextPrimary, TextAlignmentOptions.Left);

                var optRow = CreateRect("Repeat Options", repField.transform, 439, 45);
                var orHlg = optRow.AddComponent<HorizontalLayoutGroup>();
                orHlg.spacing = 12;
                orHlg.childAlignment = TextAnchor.MiddleLeft;
                orHlg.childControlWidth = true;
                orHlg.childControlHeight = true;
                orHlg.childForceExpandWidth = false;
                orHlg.childForceExpandHeight = false;

                CreateRepeatChip(optRow.transform, "Setiap Hari", true, a,
                    out ctrl.repeatSetiapHariBtn, out ctrl.repeatSetiapHariBg, out ctrl.repeatSetiapHariText);
                CreateRepeatChip(optRow.transform, "2 Hari Sekali", false, a,
                    out ctrl.repeatDuaHariBtn, out ctrl.repeatDuaHariBg, out ctrl.repeatDuaHariText);
                CreateRepeatChip(optRow.transform, "Mingguan", false, a,
                    out ctrl.repeatMingguanBtn, out ctrl.repeatMingguanBg, out ctrl.repeatMingguanText);

                ctrl.scheduleSubmitButton = CreatePrimaryButton(panel.transform, "Button / Simpan Jadwal", "Simpan Jadwal", false, a, 68);
            }

            // 4. Modal - Detail Item (Edit Deskripsi, Tanggal, & Hapus)
            {
                var panel = CreateModalShell(overlay.transform, "Modal - Detail Item", "Detail Item", 600f, a, out Button closeBtn, out ctrl.detailTitleText);
                ctrl.detailModalPanel = panel;
                ctrl.detailCloseButton = closeBtn;

                ctrl.detailMetaText = CreateTmp("Detail Meta", panel.transform, "Tanaman • Hari ke-1 • Aktif", a.MontMedium, 15, ColTextSecondary, TextAlignmentOptions.Left);
                ctrl.detailMetaText.transform.SetSiblingIndex(2); // right under Modal Header

                CreateModalInputField(panel.transform, "Deskripsi", "Belum ada deskripsi...", null, a,
                    out ctrl.detailDescriptionInput, out _, out _, 96f, true);

                var dateField = CreateModalInputField(panel.transform, "Tanggal", "DD / MM / YYYY", LoadIcon("icon_calendar.png"), a,
                    out ctrl.detailDateInput, out ctrl.detailDateBoxBg, out ctrl.detailCalendarButton);
                ctrl.detailDateLabelText = dateField.transform.Find("Label").GetComponent<TMP_Text>();

                var extraField = CreateModalInputField(panel.transform, "Waktu Siram", "17:00 WIB", LoadIcon("icon_clock.png"), a,
                    out ctrl.detailExtraInput, out ctrl.detailExtraBoxBg, out ctrl.detailExtraClockButton);
                ctrl.detailExtraFieldObj = extraField;
                ctrl.detailExtraLabelText = extraField.transform.Find("Label").GetComponent<TMP_Text>();

                var actionRow = CreateRect("Action Row", panel.transform, 439, 66);
                actionRow.AddComponent<LayoutElement>().preferredHeight = 66;
                var arHlg = actionRow.AddComponent<HorizontalLayoutGroup>();
                arHlg.spacing = 14;
                arHlg.childAlignment = TextAnchor.MiddleCenter;
                arHlg.childControlWidth = true;
                arHlg.childControlHeight = true;
                arHlg.childForceExpandWidth = true;
                arHlg.childForceExpandHeight = true;

                ctrl.detailDeleteButton = CreateActionPillButton(actionRow.transform, "Button / Hapus", "Hapus", ColTerracotta, a, 0.42f, 66);
                ctrl.detailSaveButton = CreateActionPillButton(actionRow.transform, "Button / Simpan", "Simpan", ColGreenPrimary, a, 0.58f, 66);
            }

            overlay.SetActive(false);
            return ctrl;
        }

        // =====================================================================
        // UI HELPER BUILDERS
        // =====================================================================

        private static RectTransform CreateScrollableContent(
            Transform parent,
            float spacing,
            int left,
            int right,
            int top,
            int bottom)
        {
            var scrollGo = CreateRect("ScrollView", parent, RefWidth, 1143);
            StretchFull(scrollGo);
            var sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 35f;

            var viewport = CreateRect("Viewport", scrollGo.transform, RefWidth, 1143);
            StretchFull(viewport);
            viewport.AddComponent<RectMask2D>();
            var vpImg = viewport.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0);

            var content = CreateRect("Content", viewport.transform, RefWidth, 1143);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0, 1);
            cRt.anchorMax = new Vector2(1, 1);
            cRt.pivot = new Vector2(0.5f, 1);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(0, 1143);

            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(left, right, top, bottom);
            vlg.spacing = spacing;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = content.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = viewport.GetComponent<RectTransform>();
            sr.content = cRt;
            return cRt;
        }

        private static GameObject CreateSectionHeader(
            Transform parent,
            string title,
            string badgeText,
            AssetsBundle a,
            out TMP_Text badgeTxtOut)
        {
            var row = CreateRect($"Section Header / {title}", parent, 539, 36);
            var rLe = row.AddComponent<LayoutElement>();
            rLe.preferredHeight = 36;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var t = CreateTmp("Title", row.transform, title, a.PixelBold, 30, ColTextPrimary, TextAlignmentOptions.Left);
            t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            badgeTxtOut = null;
            if (!string.IsNullOrEmpty(badgeText))
            {
                var badge = CreateRect($"Badge / {badgeText}", row.transform, 117, 34);
                var bBg = badge.AddComponent<Image>();
                bBg.sprite = LoadUi("surface_badge_neutral_10.png");
                bBg.type = Image.Type.Sliced;
                var bHlg = badge.AddComponent<HorizontalLayoutGroup>();
                bHlg.padding = new RectOffset(12, 12, 6, 6);
                bHlg.childAlignment = TextAnchor.MiddleCenter;
                bHlg.childControlWidth = true;
                bHlg.childControlHeight = true;
                bHlg.childForceExpandWidth = false;
                bHlg.childForceExpandHeight = false;
                var bCsf = badge.AddComponent<ContentSizeFitter>();
                bCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                bCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                badgeTxtOut = CreateTmp("Badge Text", badge.transform, badgeText, a.MontSemiBold, 16, ColBadgeNeutralText, TextAlignmentOptions.Center);
            }

            return row;
        }

        private static Button CreatePrimaryButton(
            Transform parent,
            string name,
            string label,
            bool withPlusIcon,
            AssetsBundle a,
            float height)
        {
            var go = CreateRect(name, parent, 539, height);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.flexibleWidth = 1;

            AddShadowSibling(go.transform, "shadow_button.png", 17.5f, 17.5f, 17.5f, 17.5f);

            var bg = go.AddComponent<Image>();
            bg.sprite = LoadUi("surface_rounded_20.png");
            bg.type = Image.Type.Sliced;
            bg.color = ColGreenPrimary;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;

            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(28, 28, 0, 0);
            hlg.spacing = 14;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            if (withPlusIcon)
            {
                var iconGo = CreateRect("Leading Icon", go.transform, 26, 26);
                var iLe = iconGo.AddComponent<LayoutElement>();
                iLe.preferredWidth = 26;
                iLe.preferredHeight = 26;
                var iImg = iconGo.AddComponent<Image>();
                iImg.sprite = LoadIcon("icon_plus_white.png");
                iImg.preserveAspect = true;
            }

            CreateTmp("Label", go.transform, label, a.PixelBold, 28, Color.white, TextAlignmentOptions.Left);
            return btn;
        }

        private static GameObject CreatePhotoUploadSlot(
            Transform parent,
            out Button slotBtn,
            out GameObject plusIconObj,
            out GameObject photoMaskObj,
            out Image previewImg,
            out AspectRatioFitter aspectFitter)
        {
            var slot = CreateRect("Photo Upload Slot", parent, 104, 104);
            var sLe = slot.AddComponent<LayoutElement>();
            sLe.preferredWidth = 104;
            sLe.preferredHeight = 104;

            var slotImg = slot.AddComponent<Image>();
            slotImg.sprite = LoadUi("surface_dashed_slot_104.png");
            slotBtn = slot.AddComponent<Button>();
            slotBtn.targetGraphic = slotImg;

            var plus = CreateRect("Plus Icon", slot.transform, 32, 32);
            CenterRect(plus, 32, 32);
            var pImg = plus.AddComponent<Image>();
            pImg.sprite = LoadIcon("icon_plus_gray.png");
            pImg.preserveAspect = true;
            plusIconObj = plus;

            var maskGo = CreateRect("PhotoMask", slot.transform, 100, 100);
            CenterRect(maskGo, 100, 100);
            var mImg = maskGo.AddComponent<Image>();
            mImg.sprite = LoadUi("surface_rounded_16.png");
            mImg.type = Image.Type.Sliced;
            var mask = maskGo.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var prevGo = CreateRect("Preview", maskGo.transform, 100, 100);
            StretchFull(prevGo);
            previewImg = prevGo.AddComponent<Image>();
            aspectFitter = prevGo.AddComponent<AspectRatioFitter>();
            aspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspectFitter.aspectRatio = 1f;
            maskGo.SetActive(false);
            photoMaskObj = maskGo;

            return slot;
        }

        private static Button CreateActionPillButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            AssetsBundle a,
            float flexWeight,
            float height)
        {
            var go = CreateRect(name, parent, 180, height);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.flexibleWidth = flexWeight;

            AddShadowSibling(go.transform, "shadow_button.png", 17.5f, 17.5f, 17.5f, 17.5f);

            var bg = go.AddComponent<Image>();
            bg.sprite = LoadUi("surface_rounded_20.png");
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;

            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 0, 0);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            CreateTmp("Label", go.transform, label, a.PixelBold, 24, Color.white, TextAlignmentOptions.Center);
            return btn;
        }

        private static GameObject CreateModalShell(
            Transform parent,
            string name,
            string title,
            float height,
            AssetsBundle a,
            out Button closeBtn,
            out TMP_Text titleTxtOut)
        {
            var panel = CreateRect(name, parent, 506, height);
            CenterRect(panel, 506, height);
            AddShadowSibling(panel.transform, "shadow_modal.png", 115, 115, 115, 115);

            var bg = panel.AddComponent<Image>();
            bg.sprite = LoadUi("surface_modal_32.png");
            bg.type = Image.Type.Sliced;

            var vlg = panel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 28, 30);
            vlg.spacing = 14;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panel.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Modal Header (439 x 44)
            var header = CreateRect("Modal Header", panel.transform, 439, 44);
            header.AddComponent<LayoutElement>().preferredHeight = 44;
            var hHlg = header.AddComponent<HorizontalLayoutGroup>();
            hHlg.childAlignment = TextAnchor.MiddleLeft;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childForceExpandHeight = false;

            titleTxtOut = CreateTmp("Modal Title", header.transform, title, a.PixelBold, 30, ColTextPrimary, TextAlignmentOptions.Left);
            titleTxtOut.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            var closeGo = CreateRect("Close Button", header.transform, 44, 44);
            var cLe = closeGo.AddComponent<LayoutElement>();
            cLe.preferredWidth = 44;
            cLe.preferredHeight = 44;
            var cBg = closeGo.AddComponent<Image>();
            cBg.sprite = LoadUi("surface_circle.png");
            cBg.color = Hex("#f3f0e9");
            closeBtn = closeGo.AddComponent<Button>();
            closeBtn.targetGraphic = cBg;

            var xGo = CreateRect("X Icon", closeGo.transform, 20, 20);
            CenterRect(xGo, 20, 20);
            var xImg = xGo.AddComponent<Image>();
            xImg.sprite = LoadIcon("icon_close.png");
            xImg.preserveAspect = true;

            // Divider (439 x 1.5)
            var div = CreateRect("Divider", panel.transform, 439, 1.5f);
            div.AddComponent<LayoutElement>().preferredHeight = 1.5f;
            div.AddComponent<Image>().color = ColDivider;

            return panel;
        }

        private static GameObject CreateModalInputField(
            Transform parent,
            string label,
            string placeholder,
            Sprite trailingIcon,
            AssetsBundle a,
            out TMP_InputField inputOut,
            out Image boxBgOut,
            out Button trailingBtnOut,
            float boxHeight = 52f,
            bool isMultiline = false)
        {
            var field = CreateRect($"Field / {label}", parent, 439, 30 + boxHeight);
            var fVlg = field.AddComponent<VerticalLayoutGroup>();
            fVlg.spacing = 6;
            fVlg.childAlignment = TextAnchor.UpperLeft;
            fVlg.childControlWidth = true;
            fVlg.childControlHeight = true;
            fVlg.childForceExpandWidth = true;
            fVlg.childForceExpandHeight = false;

            CreateTmp("Label", field.transform, label, a.PixelSemiBold, 24, ColTextPrimary, TextAlignmentOptions.Left);

            var box = CreateRect("Input Box", field.transform, 439, boxHeight);
            box.AddComponent<LayoutElement>().preferredHeight = boxHeight;
            boxBgOut = box.AddComponent<Image>();
            boxBgOut.sprite = LoadUi("surface_input_16.png");
            boxBgOut.type = Image.Type.Sliced;

            var boxHlg = box.AddComponent<HorizontalLayoutGroup>();
            boxHlg.padding = isMultiline ? new RectOffset(20, 20, 12, 12) : new RectOffset(20, 20, 0, 0);
            boxHlg.spacing = 12;
            boxHlg.childAlignment = isMultiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            boxHlg.childControlWidth = true;
            boxHlg.childControlHeight = true;
            boxHlg.childForceExpandWidth = false;
            boxHlg.childForceExpandHeight = isMultiline;

            var textArea = CreateRect("Text Area", box.transform, 360, isMultiline ? boxHeight - 24f : 36f);
            var taLe = textArea.AddComponent<LayoutElement>();
            taLe.flexibleWidth = 1;
            if (isMultiline)
                taLe.flexibleHeight = 1;
            else
                taLe.preferredHeight = 36f;
            textArea.AddComponent<RectMask2D>();

            var phTxt = CreateTmp("Placeholder", textArea.transform, placeholder, a.MontRegular, 17, ColTextMuted,
                isMultiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left);
            phTxt.enableWordWrapping = isMultiline;
            StretchFull(phTxt.gameObject);

            var valTxt = CreateTmp("Text", textArea.transform, "", a.MontMedium, 17, ColTextPrimary,
                isMultiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left);
            valTxt.enableWordWrapping = isMultiline;
            StretchFull(valTxt.gameObject);

            inputOut = box.AddComponent<TMP_InputField>();
            inputOut.textViewport = textArea.GetComponent<RectTransform>();
            inputOut.textComponent = valTxt;
            inputOut.placeholder = phTxt;
            inputOut.fontAsset = a.MontMedium;
            inputOut.pointSize = 17;
            inputOut.lineType = isMultiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            inputOut.caretColor = ColTextPrimary;
            inputOut.selectionColor = new Color(0.247f, 0.62f, 0.263f, 0.25f);
            phTxt.font = a.MontRegular;

            trailingBtnOut = null;
            if (trailingIcon != null)
            {
                var trGo = CreateRect("Trailing Icon", box.transform, 22, 22);
                var trLe = trGo.AddComponent<LayoutElement>();
                trLe.preferredWidth = 22;
                trLe.preferredHeight = 22;
                var trImg = trGo.AddComponent<Image>();
                trImg.sprite = trailingIcon;
                trImg.preserveAspect = true;
                trailingBtnOut = trGo.AddComponent<Button>();
                trailingBtnOut.targetGraphic = trImg;
            }

            return field;
        }

        private static void CreateModalDropzone(
            Transform parent,
            AssetsBundle a,
            out Button dzBtn,
            out TMP_Text dzLabel,
            out GameObject dzIconObj,
            out Image dzPreview,
            float dzHeight = 96f)
        {
            var field = CreateRect("Field / Tambah Gambar", parent, 439, 32f + dzHeight);
            var fVlg = field.AddComponent<VerticalLayoutGroup>();
            fVlg.spacing = 6;
            fVlg.childAlignment = TextAnchor.UpperLeft;
            fVlg.childControlWidth = true;
            fVlg.childControlHeight = true;
            fVlg.childForceExpandWidth = true;
            fVlg.childForceExpandHeight = false;

            CreateTmp("Label", field.transform, "Tambah Gambar", a.PixelSemiBold, 24, ColTextPrimary, TextAlignmentOptions.Left);

            var dz = CreateRect("Upload Dropzone", field.transform, 439, dzHeight);
            dz.AddComponent<LayoutElement>().preferredHeight = dzHeight;
            var dzBg = dz.AddComponent<Image>();
            dzBg.sprite = LoadUi("surface_dashed_dropzone_439x114.png");
            dzBtn = dz.AddComponent<Button>();
            dzBtn.targetGraphic = dzBg;

            var dzVlg = dz.AddComponent<VerticalLayoutGroup>();
            dzVlg.padding = new RectOffset(20, 20, 14, 14);
            dzVlg.spacing = 8;
            dzVlg.childAlignment = TextAnchor.MiddleCenter;
            dzVlg.childControlWidth = true;
            dzVlg.childControlHeight = true;
            dzVlg.childForceExpandWidth = false;
            dzVlg.childForceExpandHeight = false;

            var iconGo = CreateRect("Image Icon", dz.transform, 32, 32);
            var iLe = iconGo.AddComponent<LayoutElement>();
            iLe.preferredWidth = 32;
            iLe.preferredHeight = 32;
            var iImg = iconGo.AddComponent<Image>();
            iImg.sprite = LoadIcon("icon_image_upload.png");
            iImg.preserveAspect = true;
            dzIconObj = iconGo;

            var prevGo = CreateRect("Preview", dz.transform, 48, 48);
            var pLe = prevGo.AddComponent<LayoutElement>();
            pLe.preferredWidth = 48;
            pLe.preferredHeight = 48;
            dzPreview = prevGo.AddComponent<Image>();
            dzPreview.preserveAspect = true;
            prevGo.SetActive(false);

            dzLabel = CreateTmp("Dropzone Text", dz.transform, "Ketuk untuk unggah foto", a.MontSemiBold, 16, ColTextSecondary, TextAlignmentOptions.Center);
        }

        private static void CreateRepeatChip(
            Transform parent,
            string label,
            bool active,
            AssetsBundle a,
            out Button btnOut,
            out Image bgOut,
            out TMP_Text txtOut)
        {
            var chip = CreateRect($"Option / {label}", parent, 121, 44);
            bgOut = chip.AddComponent<Image>();
            bgOut.sprite = LoadUi(active ? "surface_rounded_12.png" : "surface_chip_unselected_12.png");
            bgOut.type = Image.Type.Sliced;
            bgOut.color = active ? ColTextPrimary : Color.white;
            btnOut = chip.AddComponent<Button>();
            btnOut.targetGraphic = bgOut;

            var hlg = chip.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 18, 12, 12);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = chip.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            txtOut = CreateTmp("Label", chip.transform, label, a.MontSemiBold, 15, active ? Color.white : ColTextSecondary, TextAlignmentOptions.Center);
        }

        // =====================================================================
        // PRIMITIVES & ASSET LOADERS
        // =====================================================================

        private static GameObject CreateRect(string name, Transform parent, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null)
                go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            return go;
        }

        private static void StretchFull(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void CenterRect(GameObject go, float w, float h)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void AddShadowSibling(Transform parent, string shadowSpriteName, float leftPad, float bottomPad, float rightPad, float topPad)
        {
            var sh = CreateRect("Shadow", parent, 100, 100);
            var shLe = sh.AddComponent<LayoutElement>();
            shLe.ignoreLayout = true;
            var rt = sh.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-leftPad, -bottomPad);
            rt.offsetMax = new Vector2(rightPad, topPad);
            var img = sh.AddComponent<Image>();
            img.sprite = LoadUi(shadowSpriteName);
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
        }

        private static TMP_Text CreateTmp(
            string name,
            Transform parent,
            string text,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment)
        {
            if (font == null)
                throw new Exception($"Null font passed for {name}");

            var go = CreateRect(name, parent, 100, fontSize + 6);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject SaveAsPrefab(GameObject root, string prefabPath)
        {
            if (File.Exists(prefabPath))
                AssetDatabase.DeleteAsset(prefabPath);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Sprite LoadBrand(string fileName) => LoadSprite($"Assets/Art/Brand/{fileName}");
        private static Sprite LoadIcon(string fileName) => LoadSprite($"Assets/Art/Icons/{fileName}");
        private static Sprite LoadUi(string fileName) => LoadSprite($"Assets/Art/UI/{fileName}");

        private static Sprite LoadSprite(string path)
        {
            var spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (spr == null)
                throw new Exception($"Sprite not found at '{path}'");
            return spr;
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }
    }
}
