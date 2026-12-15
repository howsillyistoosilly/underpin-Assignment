using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnderpinSlot.Audio;
using UnderpinSlot.Core;
using UnderpinSlot.Data;
using UnderpinSlot.Reels;
using UnderpinSlot.UI;

namespace UnderpinSlot.Editor
{
    /// <summary>
    /// Editor utility that imports & slices provided slot machine sprites, creates ScriptableObject
    /// configs & prefabs, and builds the complete playable MainSlotGame scene.
    /// Can be invoked from the Unity menu or CLI (-executeMethod).
    /// </summary>
    public static class SlotProjectSetupTool
    {
        private const string ScenePath = "Assets/Scenes/MainSlotGame.unity";
        private const string ConfigPath = "Assets/ScriptableObjects/SlotMachineConfig.asset";

        [MenuItem("Underpin Slot/Setup Complete Project")]
        public static void SetupCompleteProject()
        {
            PlayerSettings.companyName = "UnderpinCandidate";
            PlayerSettings.productName = "Jackpot Slots";

            EnsureDirectories();
            GeneratePurplePaylineSprite();
            ConfigureAllTextures();
            AssetDatabase.Refresh();

            SlotMachineConfig config = CreateOrUpdateConfig();
            CreatePrefabs(config);
            BuildMainScene(config);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotProjectSetupTool] Complete slot machine project setup finished.");
        }

        private static void GeneratePurplePaylineSprite()
        {
            const int w = 760;
            const int h = 204;
            const int outerRim = 3;
            const int border = 8;
            const int radius = 18;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color darkRim = new Color(0.08f, 0.03f, 0.22f, 0.95f);
            Color gradLeft = new Color(0.45f, 0.18f, 0.95f, 0.98f);
            Color gradMid = new Color(0.82f, 0.28f, 0.98f, 0.98f);
            Color gradRight = new Color(0.55f, 0.22f, 0.96f, 0.98f);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float edgeGlowY = Mathf.Pow(Mathf.Abs(ny - 0.5f) * 2f, 1.8f);

                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);

                    // Signed distance inside rounded rectangle [0..w-1, 0..h-1]
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (w - 1 - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (h - 1 - radius)));
                    float cornerDist = Mathf.Sqrt(dx * dx + dy * dy);
                    float distFromEdge = Mathf.Min(
                        Mathf.Min(x, w - 1 - x),
                        Mathf.Min(y, h - 1 - y));
                    if (dx > 0f && dy > 0f)
                    {
                        distFromEdge = radius - cornerDist;
                    }

                    if (distFromEdge < 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Horizontal/vertical purple-to-magenta gradient along the border.
                    Color borderGrad = nx < 0.5f
                        ? Color.Lerp(gradLeft, gradMid, nx * 2f)
                        : Color.Lerp(gradMid, gradRight, (nx - 0.5f) * 2f);
                    // Subtle vertical shine across top half of the border.
                    borderGrad = Color.Lerp(borderGrad, new Color(0.95f, 0.65f, 1f, 1f), 0.22f * ny);

                    if (distFromEdge < outerRim)
                    {
                        tex.SetPixel(x, y, darkRim);
                    }
                    else if (distFromEdge < outerRim + border)
                    {
                        tex.SetPixel(x, y, borderGrad);
                    }
                    else if (distFromEdge < outerRim + border + 2f)
                    {
                        tex.SetPixel(x, y, new Color(0.16f, 0.06f, 0.35f, 0.75f));
                    }
                    else
                    {
                        // Soft translucent purple gradient inside so symbols stay sharp and legible.
                        Color innerGrad = Color.Lerp(
                            new Color(0.50f, 0.20f, 0.95f, 1f),
                            new Color(0.84f, 0.30f, 0.98f, 1f),
                            nx);
                        innerGrad.a = Mathf.Lerp(0.08f, 0.24f, edgeGlowY);
                        tex.SetPixel(x, y, innerGrad);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes("Assets/UI/Machine/payline_highlight_box.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void EnsureDirectories()
        {
            string[] dirs =
            {
                "Assets/Scenes",
                "Assets/ScriptableObjects",
                "Assets/Prefabs",
                "Assets/Animations"
            };
            foreach (string dir in dirs)
            {
                if (!AssetDatabase.IsValidFolder(dir))
                {
                    string parent = Path.GetDirectoryName(dir).Replace("\\", "/");
                    string folderName = Path.GetFileName(dir);
                    AssetDatabase.CreateFolder(parent, folderName);
                }
            }
        }

        private static void ConfigureAllTextures()
        {
            ConfigureSingleSprite("Assets/UI/Backgrounds/bg_gradient.png", FilterMode.Bilinear, TextureWrapMode.Repeat);
            ConfigureSingleSprite("Assets/UI/Machine/slot-machine1.png", FilterMode.Point);
            SliceLeverSheet("Assets/UI/Machine/slot-machine2.png");
            ConfigureSingleSprite("Assets/UI/Machine/slot-machine3.png", FilterMode.Point);
            ConfigureSingleSprite("Assets/UI/Machine/slot-machine4.png", FilterMode.Point);
            ConfigureSingleSprite("Assets/UI/Machine/slot-machine5.png", FilterMode.Point);
            ConfigureSingleSprite("Assets/UI/Machine/payline_highlight_box.png", FilterMode.Bilinear);
            ConfigureSingleSprite("Assets/UI/Machine/slot_machine_Middle_box.png", FilterMode.Bilinear);
            ConfigureSlicedSprite("Assets/UI/Dialogs/popup.png", FilterMode.Bilinear, new Vector4(130f, 125f, 130f, 125f));

            ConfigureSingleSprite("Assets/UI/Symbols/slot-symbol1.png", FilterMode.Point);
            ConfigureSingleSprite("Assets/UI/Symbols/slot-symbol2.png", FilterMode.Point);
            ConfigureSingleSprite("Assets/UI/Symbols/slot-symbol3.png", FilterMode.Point);
            ConfigureSingleSprite("Assets/UI/Symbols/slot-symbol4.png", FilterMode.Point);

            SliceVerticalButtonSheet("Assets/UI/Buttons/slot_machine_buttons-02.png", "CloseBtn");
            SliceVerticalButtonSheet("Assets/UI/Buttons/slot_machine_buttons-03.png", "RightBtn");
            SliceVerticalButtonSheet("Assets/UI/Buttons/slot_machine_buttons-04.png", "LeftBtn");
            SliceYesNoSheet("Assets/UI/Buttons/Yes_No_Btn.png");
        }

        private static void ConfigureSingleSprite(string assetPath, FilterMode filterMode, TextureWrapMode wrapMode = TextureWrapMode.Clamp)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SlotProjectSetupTool] Missing texture at {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Vector4.zero;
            importer.wrapMode = wrapMode;
            importer.filterMode = filterMode;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void ConfigureSlicedSprite(string assetPath, FilterMode filterMode, Vector4 border)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SlotProjectSetupTool] Missing texture at {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.filterMode = filterMode;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void SliceLeverSheet(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            List<SpriteRect> rects = new List<SpriteRect>(2)
            {
                new SpriteRect
                {
                    name = "LeverFull",
                    rect = new Rect(0f, 0f, 816f, 624f),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = SpriteAlignment.Center,
                    spriteID = GUID.Generate()
                },
                new SpriteRect
                {
                    name = "LeverHandle",
                    rect = new Rect(672f, 58f, 94f, 270f),
                    pivot = new Vector2(0.5f, 0.1f),
                    alignment = SpriteAlignment.Custom,
                    spriteID = GUID.Generate()
                }
            };

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void SliceVerticalButtonSheet(string assetPath, string prefix)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            string[] states = { "Normal", "Hover", "Pressed", "Disabled" };
            List<SpriteRect> rects = new List<SpriteRect>(4);
            for (int i = 0; i < 4; i++)
            {
                // Top-down row i corresponds to Unity bottom-up y = 768 - i*256.
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_{states[i]}",
                    rect = new Rect(0, 768 - (i * 256), 256, 256),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = SpriteAlignment.Center,
                    spriteID = GUID.Generate()
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void SliceYesNoSheet(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            // Exact measured bounds inside 990x690 sheet (bottom-up Y).
            float[] rowY = { 465f, 274f, 83f };
            string[] states = { "Normal", "Hover", "Pressed" };
            List<SpriteRect> rects = new List<SpriteRect>(6);

            for (int r = 0; r < 3; r++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"YES_{states[r]}",
                    rect = new Rect(68f, rowY[r], 374f, 144f),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = SpriteAlignment.Center,
                    spriteID = GUID.Generate()
                });
                rects.Add(new SpriteRect
                {
                    name = $"NO_{states[r]}",
                    rect = new Rect(546f, rowY[r], 374f, 144f),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = SpriteAlignment.Center,
                    spriteID = GUID.Generate()
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static SlotMachineConfig CreateOrUpdateConfig()
        {
            SlotSymbolData cherry = CreateSymbolAsset(
                "Assets/ScriptableObjects/Symbol_Cherry.asset",
                "cherry", "Cherry",
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol2.png"),
                new Color(1f, 0.35f, 0.35f),
                weight: 45, multiplier: 5, jackpot: false, freeSpins: 0);

            SlotSymbolData bell = CreateSymbolAsset(
                "Assets/ScriptableObjects/Symbol_Bell.asset",
                "bell", "Golden Bell",
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol3.png"),
                new Color(1f, 0.82f, 0.25f),
                weight: 27, multiplier: 10, jackpot: false, freeSpins: 2);

            SlotSymbolData bar = CreateSymbolAsset(
                "Assets/ScriptableObjects/Symbol_BAR.asset",
                "bar", "Triple BAR",
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol4.png"),
                new Color(0.75f, 0.88f, 1f),
                weight: 17, multiplier: 20, jackpot: false, freeSpins: 0);

            SlotSymbolData seven = CreateSymbolAsset(
                "Assets/ScriptableObjects/Symbol_Seven.asset",
                "seven", "Lucky 7",
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol1.png"),
                new Color(1f, 0.55f, 0.15f),
                weight: 11, multiplier: 50, jackpot: true, freeSpins: 3);

            SlotMachineConfig config = AssetDatabase.LoadAssetAtPath<SlotMachineConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotMachineConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            config.SetSymbols(new List<SlotSymbolData> { cherry, bell, bar, seven });
            EditorUtility.SetDirty(config);
            return config;
        }

        private static SlotSymbolData CreateSymbolAsset(
            string path, string id, string displayName, Sprite sprite, Color color,
            int weight, int multiplier, bool jackpot, int freeSpins)
        {
            SlotSymbolData asset = AssetDatabase.LoadAssetAtPath<SlotSymbolData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SlotSymbolData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.Configure(id, displayName, sprite, color, weight, multiplier, jackpot, freeSpins);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void CreatePrefabs(SlotMachineConfig config)
        {
            // Create a reusable ReelViewport prefab in Assets/Prefabs/.
            GameObject reelGo = new GameObject("ReelViewport", typeof(RectTransform), typeof(RectMask2D), typeof(ReelStripView));
            RectTransform rt = reelGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(108f, 210f);

            ReelStripView view = reelGo.GetComponent<ReelStripView>();
            view.Initialize(config.Symbols, 0);

            PrefabUtility.SaveAsPrefabAsset(reelGo, "Assets/Prefabs/ReelViewport.prefab");
            Object.DestroyImmediate(reelGo);
        }

        private static void BuildMainScene(SlotMachineConfig config)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Configure Main Camera for clean 2D background.
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.backgroundColor = new Color(0.08f, 0.05f, 0.18f, 1f);
            }

            // EventSystem using Unity 6 InputSystemUIInputModule.
            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Root Canvas (1920x1080 responsive).
            GameObject canvasGo = new GameObject("SlotCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 1. Animated Background (base gradient + scrolling halftone shimmer + floating symbol silhouettes)
            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Backgrounds/bg_gradient.png");
            Image bgImg = CreateImage("Background", canvasGo.transform, bgSprite, Vector2.zero, new Vector2(1920f, 1080f));
            StretchFull(bgImg.rectTransform);
            bgImg.raycastTarget = false;

            GameObject bgShimmerGo = CreatePanel("BackgroundShimmer", canvasGo.transform, Vector2.zero, new Vector2(1920f, 1080f));
            StretchFull(bgShimmerGo.GetComponent<RectTransform>());
            RawImage bgShimmer = bgShimmerGo.AddComponent<RawImage>();
            bgShimmer.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/Backgrounds/bg_gradient.png");
            bgShimmer.color = new Color(0.85f, 0.78f, 1f, 0.22f);
            bgShimmer.uvRect = new Rect(0f, 0f, 1f, 1f);
            bgShimmer.raycastTarget = false;

            GameObject floatingLayerGo = CreatePanel("FloatingSymbolsLayer", canvasGo.transform, Vector2.zero, new Vector2(1920f, 1080f));
            StretchFull(floatingLayerGo.GetComponent<RectTransform>());
            AnimatedBackgroundController animatedBg = canvasGo.AddComponent<AnimatedBackgroundController>();
            animatedBg.Configure(bgImg, bgShimmer, floatingLayerGo.GetComponent<RectTransform>());
            animatedBg.InitializeSymbols(config.Symbols);

            // 2. Left Column of Centered Hero Group: Slot Machine Cabinet (visual bounds ~ [-662 .. +66])
            GameObject cabinetRoot = CreatePanel("SlotCabinetRoot", canvasGo.transform, new Vector2(-348f, 6f), new Vector2(816f, 624f));
            cabinetRoot.transform.localScale = new Vector3(1.16f, 1.16f, 1f);

            // Solid backdrop + shaded reel drum background (slot-machine5.png is opaque cyan drum shading).
            Image reelBackdrop = CreateImage("ReelBackdrop", cabinetRoot.transform, null, new Vector2(4.5f, -38.5f), new Vector2(382f, 214f));
            reelBackdrop.color = new Color(0.87f, 0.96f, 0.99f, 1f);
            reelBackdrop.raycastTarget = false;

            Sprite reelDrumSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Machine/slot-machine5.png");
            Image reelDrumImg = CreateImage("ReelDrumBackground", cabinetRoot.transform, reelDrumSprite, Vector2.zero, new Vector2(816f, 624f));
            reelDrumImg.raycastTarget = false;

            // 3 Masked Reel Viewports at exact pixel coordinates of slot-machine4.png windows.
            float[] reelX = { -125.5f, 4.5f, 134.5f };
            GameObject reelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ReelViewport.prefab");
            ReelStripView[] reelViews = new ReelStripView[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(reelPrefab, cabinetRoot.transform);
                instance.name = $"Reel_{i}";
                RectTransform rrt = instance.GetComponent<RectTransform>();
                rrt.anchoredPosition = new Vector2(reelX[i], -38.5f);
                rrt.sizeDelta = new Vector2(108f, 210f);
                reelViews[i] = instance.GetComponent<ReelStripView>();
            }

            // Cabinet frame (slot-machine4.png) over reels (its windows are transparent).
            Sprite cabinetSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Machine/slot-machine4.png");
            Image cabinetImg = CreateImage("CabinetFrame", cabinetRoot.transform, cabinetSprite, Vector2.zero, new Vector2(816f, 624f));
            cabinetImg.raycastTarget = false;

            // Single big purple-gradient highlight rectangle framing the active center payline across all 3 reels.
            Sprite paylineBoxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Machine/payline_highlight_box.png");
            Image paylineBox = CreateImage("PaylineHighlightBox", cabinetRoot.transform, paylineBoxSprite, new Vector2(4.5f, -38.5f), new Vector2(380f, 102f));
            paylineBox.raycastTarget = false;
            Image[] paylineEdges = { paylineBox };

            Sprite leftMarkerSprite = FindSubSprite(AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Buttons/slot_machine_buttons-03.png"), "RightBtn_Normal");
            Sprite rightMarkerSprite = FindSubSprite(AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Buttons/slot_machine_buttons-04.png"), "LeftBtn_Normal");
            Image payMarkerL = CreateImage("PaylineMarkerLeft", cabinetRoot.transform, leftMarkerSprite, new Vector2(-198f, -38.5f), new Vector2(28f, 28f));
            payMarkerL.raycastTarget = false;
            Image payMarkerR = CreateImage("PaylineMarkerRight", cabinetRoot.transform, rightMarkerSprite, new Vector2(207f, -38.5f), new Vector2(28f, 28f));
            payMarkerR.raycastTarget = false;

            // Cabinet Lever visual (slot-machine2 LeverFull / slot-machine3) + clickable hit zone over handle.
            Object[] leverAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Machine/slot-machine2.png");
            Sprite leverUp = FindSubSprite(leverAssets, "LeverFull");
            Sprite leverHandleSprite = FindSubSprite(leverAssets, "LeverHandle");
            Sprite leverDown = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Machine/slot-machine3.png");
            Image leverImg = CreateImage("LeverVisual", cabinetRoot.transform, leverUp, Vector2.zero, new Vector2(816f, 624f));
            leverImg.raycastTarget = false;

            GameObject leverHitGo = CreatePanel("LeverHitZone", cabinetRoot.transform, new Vector2(311f, -110f), new Vector2(110f, 300f));
            Image leverHitImg = leverHitGo.AddComponent<Image>();
            leverHitImg.color = new Color(1f, 1f, 1f, 0.001f);
            Button leverBtn = leverHitGo.AddComponent<Button>();
            leverBtn.transition = Selectable.Transition.None;
            LeverAnimator leverAnimator = leverHitGo.AddComponent<LeverAnimator>();
            leverAnimator.Configure(leverImg, leverUp, leverDown, leverBtn);

            Sprite boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Machine/slot_machine_Middle_box.png");
            Sprite popupSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Dialogs/popup.png");

            // 3. Top Floating HUD Pills (no solid bar; consistent 28px safe-area padding)
            // Top-Left: Credits + Credit Delta Popup + Last Win
            GameObject topLeftHud = CreateAnchoredPanel("TopLeftHud", canvasGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -26f), new Vector2(660f, 84f));
            Image creditsBox = CreateImage("CreditsBox", topLeftHud.transform, boxSprite, new Vector2(-175f, 0f), new Vector2(310f, 80f));
            CreateText("CreditsCaption", creditsBox.transform, font, "CREDITS", 14, new Vector2(0f, 16f), new Vector2(240f, 22f), new Color(1f, 0.85f, 0.35f), FontStyle.Bold);
            Text creditsText = CreateText("CreditsValue", creditsBox.transform, font, "1,000G", 28, new Vector2(0f, -10f), new Vector2(250f, 36f), Color.white, FontStyle.Bold);
            Text creditDeltaText = CreateText("CreditDeltaPopup", creditsBox.transform, font, "+0G", 26, new Vector2(0f, -52f), new Vector2(220f, 36f), new Color(0.42f, 1f, 0.58f), FontStyle.Bold);
            creditDeltaText.gameObject.SetActive(false);

            Image winBox = CreateImage("LastWinBox", topLeftHud.transform, boxSprite, new Vector2(155f, 0f), new Vector2(280f, 80f));
            CreateText("LastWinCaption", winBox.transform, font, "LAST WIN", 14, new Vector2(0f, 16f), new Vector2(220f, 22f), new Color(1f, 0.85f, 0.35f), FontStyle.Bold);
            Text lastWinText = CreateText("LastWinValue", winBox.transform, font, "0G", 28, new Vector2(0f, -10f), new Vector2(230f, 36f), new Color(0.55f, 1f, 0.65f), FontStyle.Bold);

            // Top-Center: Floating Bonus / Streak Status Pill
            GameObject topCenterHud = CreateAnchoredPanel("TopCenterHud", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(460f, 52f));
            Image bonusPillBg = topCenterHud.AddComponent<Image>();
            bonusPillBg.color = new Color(0.08f, 0.05f, 0.22f, 0.72f);
            bonusPillBg.raycastTarget = false;
            Outline bonusOutline = topCenterHud.AddComponent<Outline>();
            bonusOutline.effectColor = new Color(0.65f, 0.45f, 1f, 0.45f);
            bonusOutline.effectDistance = new Vector2(1.5f, -1.5f);
            Text bonusBadgeText = CreateText("BonusBadge", topCenterHud.transform, font, "MATCH 3 SYMBOLS TO WIN", 20, Vector2.zero, new Vector2(440f, 40f), new Color(0.88f, 0.92f, 1f), FontStyle.Bold);

            // Top-Right: Floating Win History Icon/Button
            GameObject topRightHud = CreateAnchoredPanel("TopRightHud", canvasGo.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -26f), new Vector2(280f, 80f));
            Button historyBtn = CreateStyledButton("HistoryButton", topRightHud.transform, boxSprite, Vector2.zero, new Vector2(280f, 76f), new Color(0.75f, 0.52f, 1f), "WIN HISTORY", 20, font, out Text historyLabel);

            // 4. Right Column of Centered Hero Group (all 3 main rectangles strictly center-aligned at x=0 with identical width)
            GameObject rightPanel = CreatePanel("RightControlsRoot", canvasGo.transform, new Vector2(395f, 6f), new Vector2(540f, 620f));

            Image bannerBox = CreateImage("BannerBox", rightPanel.transform, boxSprite, new Vector2(0f, 186f), new Vector2(420f, 108f));
            Text bannerMsg = CreateText("BannerMessage", bannerBox.transform, font, "PULL LEVER OR PRESS SPIN!", 22, Vector2.zero, new Vector2(376f, 68f), Color.white, FontStyle.Bold);
            WinBannerAnimator winBanner = bannerBox.gameObject.AddComponent<WinBannerAnimator>();
            winBanner.Configure(bannerMsg, bannerBox, paylineEdges);

            // Big SPIN button centered cleanly at x=0 with the extended animated lever mounted on its outer right edge.
            Button spinBtn = CreateStyledButton("SpinButton", rightPanel.transform, boxSprite, new Vector2(0f, 22f), new Vector2(420f, 148f), Color.white, "SPIN", 44, font, out Text spinLabel);
            spinLabel.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            CreateText("SpinHint", spinBtn.transform, font, "SPACE / LEVER", 15, new Vector2(0f, -26f), new Vector2(240f, 24f), new Color(1f, 0.88f, 0.55f, 0.92f), FontStyle.Bold);
            AttachSpinPulseAnimator(spinBtn.gameObject);

            // Extended lever socket & animated lever handle mounted flush on SpinButton's right edge (outside the 420px column).
            Image leverSocket = CreateImage("SpinButtonLeverSocket", spinBtn.transform, null, new Vector2(198f, -24f), new Vector2(42f, 34f));
            leverSocket.color = new Color(0.24f, 0.25f, 0.48f, 1f);
            leverSocket.raycastTarget = false;
            Outline socketOutline = leverSocket.gameObject.AddComponent<Outline>();
            socketOutline.effectColor = new Color(1f, 0.78f, 0.22f, 0.9f);
            socketOutline.effectDistance = new Vector2(2f, -2f);

            Image buttonLeverImg = CreateImage("SpinButtonLeverGraphic", spinBtn.transform, leverHandleSprite, new Vector2(222f, -28f), new Vector2(66f, 190f));
            buttonLeverImg.rectTransform.pivot = new Vector2(0.5f, 0.1f);
            buttonLeverImg.preserveAspect = true;
            Button buttonLeverBtn = buttonLeverImg.gameObject.AddComponent<Button>();
            buttonLeverBtn.transition = Selectable.Transition.None;
            LeverAnimator buttonLeverAnimator = buttonLeverImg.gameObject.AddComponent<LeverAnimator>();
            buttonLeverAnimator.Configure(buttonLeverImg, leverHandleSprite, leverHandleSprite, buttonLeverBtn, useTransformPull: true, dropPixels: 34f, squashY: 0.42f);

            // Compact Bet Adjuster Bar matching the 420px column alignment and equal 36px vertical spacing.
            Image betBox = CreateImage("BetBox", rightPanel.transform, boxSprite, new Vector2(0f, -142f), new Vector2(420f, 108f));
            Text betText = CreateText("BetValue", betBox.transform, font, "BET 10G", 29, Vector2.zero, new Vector2(200f, 48f), Color.white, FontStyle.Bold);
            Button betPrevBtn = CreateSpriteButton("BetPrevButton", betBox.transform, "Assets/UI/Buttons/slot_machine_buttons-04.png", "LeftBtn", new Vector2(-136f, 0f), new Vector2(56f, 56f));
            Button betNextBtn = CreateSpriteButton("BetNextButton", betBox.transform, "Assets/UI/Buttons/slot_machine_buttons-03.png", "RightBtn", new Vector2(136f, 0f), new Vector2(56f, 56f));

            CreateText("QuickPayHint", rightPanel.transform, font, "7: 50x (+3 Free)  |  BAR: 20x  |  Bell: 10x (+2 Free)  |  Cherry: 5x", 16, new Vector2(0f, -228f), new Vector2(540f, 32f), new Color(1f, 0.86f, 0.42f, 0.92f), FontStyle.Bold);

            // 5. Bottom Floating Utility Icons (centered at bottom with 28px padding, zero solid bar)
            GameObject bottomFloating = CreateAnchoredPanel("BottomFloatingControls", canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(640f, 72f));

            Button paytableBtn = CreateStyledButton("PaytableButton", bottomFloating.transform, boxSprite, new Vector2(-190f, 0f), new Vector2(210f, 68f), new Color(0.45f, 0.65f, 1f), "INFO / RULES", 20, font, out _);
            Button muteBtn = CreateStyledButton("MuteButton", bottomFloating.transform, boxSprite, new Vector2(40f, 0f), new Vector2(190f, 68f), new Color(0.58f, 0.58f, 0.88f), "SFX: ON", 20, font, out Text muteLabel);
            Button resetBtn = CreateSpriteButton("ResetButton", bottomFloating.transform, "Assets/UI/Buttons/slot_machine_buttons-02.png", "CloseBtn", new Vector2(195f, 0f), new Vector2(58f, 58f));
            CreateText("ResetCaption", bottomFloating.transform, font, "RESET", 17, new Vector2(262f, 0f), new Vector2(76f, 32f), new Color(0.95f, 0.82f, 0.72f), FontStyle.Bold);

            // 6. Modal Popup Dialog (Popup.png + Yes_No_Btn.png)
            GameObject modalBackdrop = CreatePanel("PopupModalBackdrop", canvasGo.transform, Vector2.zero, new Vector2(1920f, 1080f));
            StretchFull(modalBackdrop.GetComponent<RectTransform>());
            Image modalDim = modalBackdrop.AddComponent<Image>();
            modalDim.color = new Color(0f, 0f, 0f, 0.70f);

            Image modalBox = CreateSlicedImage("PopupFrame", modalBackdrop.transform, popupSprite, Vector2.zero, new Vector2(1160f, 740f), 2.3f);
            Text modalTitle = CreateText("ModalTitle", modalBox.transform, font, "TITLE", 32, new Vector2(0f, 254f), new Vector2(820f, 48f), new Color(1f, 0.85f, 0.3f), FontStyle.Bold);
            Text modalBody = CreateText("ModalBody", modalBox.transform, font, "Body text", 24, new Vector2(0f, 26f), new Vector2(880f, 240f), Color.white);
            modalBody.alignment = TextAnchor.MiddleCenter;

            GameObject rulesRoot = BuildStructuredRulesView(modalBox.transform, config, font, leverHandleSprite);
            rulesRoot.SetActive(false);

            WinHistoryModalView historyView = BuildStructuredHistoryView(modalBox.transform, config, font);
            historyView.gameObject.SetActive(false);

            Button yesBtn = CreateYesNoButton("YesButton", modalBox.transform, "YES", new Vector2(-185f, -195f), new Vector2(250f, 92f));
            Button noBtn = CreateYesNoButton("NoButton", modalBox.transform, "NO", new Vector2(185f, -195f), new Vector2(250f, 92f));
            Button modalCloseBtn = CreateSpriteButton("ModalCloseButton", modalBox.transform, "Assets/UI/Buttons/slot_machine_buttons-02.png", "CloseBtn", new Vector2(466f, 260f), new Vector2(60f, 60f));

            PopupModalView popupView = canvasGo.AddComponent<PopupModalView>();
            popupView.Configure(modalBackdrop, modalTitle, modalBody, yesBtn, noBtn, modalCloseBtn, rulesRoot, historyView);
            modalBackdrop.SetActive(false);

            // 7. HUD Controller + Audio Controller + Game Controller
            SlotHudView hudView = canvasGo.AddComponent<SlotHudView>();
            hudView.Configure(creditsText, betText, lastWinText, bonusBadgeText, spinLabel, muteLabel, historyLabel, creditDeltaText, spinBtn, betPrevBtn, betNextBtn, paytableBtn, historyBtn, resetBtn, muteBtn);

            GameObject audioGo = new GameObject("SlotAudioController", typeof(AudioSource), typeof(SlotAudioController));
            AudioSource audioSource = audioGo.GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            SlotAudioController audioCtrl = audioGo.GetComponent<SlotAudioController>();
            audioCtrl.ConfigureClips(
                audioSource,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/spin_start.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_tick.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_stop.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/win_chime.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/jackpot_fanfare.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/bonus_trigger.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/button_click.wav"));

            GameObject controllerGo = new GameObject("SlotGameController", typeof(SlotGameController));
            SlotGameController gameController = controllerGo.GetComponent<SlotGameController>();
            gameController.ConfigureReferences(config, reelViews, leverAnimator, hudView, popupView, winBanner, audioCtrl, animatedBg, buttonLeverAnimator);

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Set MainSlotGame as the active startup scene in EditorBuildSettings.
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static Image CreateSlicedImage(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, float ppuMultiplier = 1f)
        {
            Image img = CreateImage(name, parent, sprite, pos, size);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            return img;
        }

        private static GameObject BuildStructuredRulesView(
            Transform parent,
            SlotMachineConfig config,
            Font font,
            Sprite leverSprite)
        {
            GameObject root = CreatePanel("RulesContentRoot", parent, new Vector2(0f, -24f), new Vector2(960f, 520f));

            // 1. Intro paragraph
            Text intro = CreateText(
                "IntroParagraph",
                root.transform,
                font,
                "Match 3 identical symbols across the center purple payline to win.\nPayouts scale with your active wager and any active Free Spin or Streak multipliers.",
                18,
                new Vector2(0f, 222f),
                new Vector2(880f, 52f),
                new Color(0.86f, 0.91f, 1f));
            intro.lineSpacing = 1.25f;

            // 2. Structured Paytable Table Header
            Image headerBar = CreateImage("PaytableHeader", root.transform, null, new Vector2(0f, 166f), new Vector2(920f, 34f));
            headerBar.color = new Color(0.16f, 0.12f, 0.38f, 0.92f);
            headerBar.raycastTarget = false;

            CreateTableText("ColSymbol", headerBar.transform, font, "SYMBOL", 15, new Vector2(-395f, 0f), new Vector2(110f, 28f), new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleLeft);
            CreateTableText("ColCombo", headerBar.transform, font, "3 OF A KIND", 15, new Vector2(-175f, 0f), new Vector2(240f, 28f), new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleLeft);
            CreateTableText("ColPayout", headerBar.transform, font, "PAYOUT", 15, new Vector2(65f, 0f), new Vector2(160f, 28f), new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter);
            CreateTableText("ColBonus", headerBar.transform, font, "BONUS / TIER", 15, new Vector2(305f, 0f), new Vector2(270f, 28f), new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleRight);

            // 3. 4 Symbol Rows using actual symbol assets
            float startY = 118f;
            float rowStep = 55f;
            int rowIdx = 0;
            for (int i = config.Symbols.Count - 1; i >= 0; i--)
            {
                SlotSymbolData sym = config.Symbols[i];
                float y = startY - (rowIdx * rowStep);
                rowIdx++;

                Image rowCard = CreateImage($"RuleRow_{sym.SymbolId}", root.transform, null, new Vector2(0f, y), new Vector2(920f, 46f));
                rowCard.color = (rowIdx % 2 == 1) ? new Color(0.06f, 0.04f, 0.18f, 0.82f) : new Color(0.09f, 0.06f, 0.24f, 0.82f);
                rowCard.raycastTarget = false;
                Outline rowOutline = rowCard.gameObject.AddComponent<Outline>();
                rowOutline.effectColor = new Color(0.45f, 0.35f, 0.85f, 0.30f);
                rowOutline.effectDistance = new Vector2(1f, -1f);

                Image icon = CreateImage("Icon", rowCard.transform, sym.Sprite, new Vector2(-410f, 0f), new Vector2(36f, 36f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                CreateTableText("Name", rowCard.transform, font, sym.DisplayName, 20, new Vector2(-175f, 0f), new Vector2(240f, 38f), sym.AccentColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                CreateTableText("Multiplier", rowCard.transform, font, $"{sym.ThreeOfAKindMultiplier}x Bet", 20, new Vector2(65f, 0f), new Vector2(160f, 38f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

                string bonusText = sym.IsJackpotSymbol
                    ? $"+{sym.FreeSpinsOnWin} Free Spins  •  JACKPOT"
                    : sym.FreeSpinsOnWin > 0
                        ? $"+{sym.FreeSpinsOnWin} Free Spins"
                        : "Standard Match";
                Color bonusColor = sym.IsJackpotSymbol
                    ? new Color(1f, 0.82f, 0.25f)
                    : sym.FreeSpinsOnWin > 0
                        ? new Color(0.45f, 1f, 0.65f)
                        : new Color(0.72f, 0.76f, 0.88f);
                CreateTableText("Bonus", rowCard.transform, font, bonusText, 18, new Vector2(305f, 0f), new Vector2(270f, 38f), bonusColor, TextAnchor.MiddleRight, FontStyle.Bold);
            }

            // 4. Bottom Two-Column Feature & Controls Cards with Asset Icons
            Sprite bellSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol3.png");
            CreateRuleFeatureCard(
                "BonusCard",
                root.transform,
                font,
                new Vector2(-234f, -168f),
                new Vector2(452f, 150f),
                bellSprite,
                "BONUS MECHANICS",
                $"• Free Spins: Costs 0G and applies an automatic {config.FreeSpinMultiplier:0.#}x win multiplier.\n• Win Streak: Consecutive wins scale multipliers up (1x → 1.5x → 2x → 3x).");

            CreateRuleFeatureCard(
                "ControlsCard",
                root.transform,
                font,
                new Vector2(234f, -168f),
                new Vector2(452f, 150f),
                leverSprite,
                "CONTROLS & SHORTCUTS",
                "• Spin: Click SPIN, pull either Lever, or press Space / Enter.\n• Wager & Popups: Use < / > (Left / Right) to change bet; Esc to close.");

            return root;
        }

        private static void CreateRuleFeatureCard(
            string name,
            Transform parent,
            Font font,
            Vector2 pos,
            Vector2 size,
            Sprite iconSprite,
            string title,
            string body)
        {
            Image card = CreateImage(name, parent, null, pos, size);
            card.color = new Color(0.06f, 0.04f, 0.19f, 0.88f);
            card.raycastTarget = false;
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.55f, 0.38f, 0.98f, 0.55f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            if (iconSprite != null)
            {
                Image icon = CreateImage("CardIcon", card.transform, iconSprite, new Vector2(-184f, 44f), new Vector2(34f, 34f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }

            CreateTableText("CardTitle", card.transform, font, title, 18, new Vector2(20f, 44f), new Vector2(350f, 32f), new Color(1f, 0.85f, 0.32f), TextAnchor.MiddleLeft, FontStyle.Bold);
            Text bodyTxt = CreateTableText("CardBody", card.transform, font, body, 16, new Vector2(0f, -18f), new Vector2(412f, 88f), new Color(0.88f, 0.92f, 1f), TextAnchor.UpperLeft);
            bodyTxt.lineSpacing = 1.32f;
        }

        private static WinHistoryModalView BuildStructuredHistoryView(
            Transform parent,
            SlotMachineConfig config,
            Font font)
        {
            const int maxHistoryRows = 15;
            GameObject root = CreatePanel("HistoryContentRoot", parent, new Vector2(0f, -24f), new Vector2(960f, 520f));
            WinHistoryModalView view = root.AddComponent<WinHistoryModalView>();

            // 1. Top Row: 4 Equal-Gutter KPI Summary Cards
            WinHistoryModalView.SummaryStatCard spinsCard = CreateHistoryStatCard(
                "StatCard_Spins", root.transform, font, new Vector2(-345f, 204f),
                "TOTAL SPINS", new Color(0.45f, 0.78f, 1f));
            WinHistoryModalView.SummaryStatCard winsCard = CreateHistoryStatCard(
                "StatCard_Wins", root.transform, font, new Vector2(-115f, 204f),
                "WINS / RATE", new Color(0.42f, 0.96f, 0.64f));
            WinHistoryModalView.SummaryStatCard bestCard = CreateHistoryStatCard(
                "StatCard_Best", root.transform, font, new Vector2(115f, 204f),
                "BEST WIN", new Color(1f, 0.85f, 0.32f));
            WinHistoryModalView.SummaryStatCard netCard = CreateHistoryStatCard(
                "StatCard_Net", root.transform, font, new Vector2(345f, 204f),
                "NET CREDITS", new Color(0.75f, 0.56f, 1f));

            // 2. Empty State Card (shown before first spin)
            Image emptyCard = CreateImage("EmptyHistoryCard", root.transform, null, new Vector2(0f, -38f), new Vector2(920f, 348f));
            emptyCard.color = new Color(0.06f, 0.04f, 0.19f, 0.88f);
            emptyCard.raycastTarget = false;
            Outline emptyOutline = emptyCard.gameObject.AddComponent<Outline>();
            emptyOutline.effectColor = new Color(0.55f, 0.38f, 0.98f, 0.50f);
            emptyOutline.effectDistance = new Vector2(1.5f, -1.5f);

            Sprite emblemSprite = (config != null && config.Symbols != null && config.Symbols.Count > 0)
                ? config.Symbols[config.Symbols.Count - 1].Sprite
                : null;
            if (emblemSprite != null)
            {
                Image emblemBg = CreateImage("EmptyEmblemBg", emptyCard.transform, null, new Vector2(0f, 66f), new Vector2(88f, 88f));
                emblemBg.color = new Color(0.14f, 0.10f, 0.34f, 0.90f);
                emblemBg.raycastTarget = false;
                Outline emblemOutline = emblemBg.gameObject.AddComponent<Outline>();
                emblemOutline.effectColor = new Color(1f, 0.82f, 0.32f, 0.45f);
                emblemOutline.effectDistance = new Vector2(1.5f, -1.5f);

                Image emblem = CreateImage("EmptyEmblem", emblemBg.transform, emblemSprite, Vector2.zero, new Vector2(64f, 64f));
                emblem.preserveAspect = true;
                emblem.color = new Color(1f, 1f, 1f, 0.88f);
                emblem.raycastTarget = false;
            }

            CreateText("EmptyTitle", emptyCard.transform, font, "NO SPINS RECORDED YET", 26, new Vector2(0f, -14f), new Vector2(720f, 38f), new Color(1f, 0.85f, 0.32f), FontStyle.Bold);
            Text emptyBody = CreateText("EmptySubtitle", emptyCard.transform, font, "Pull the cabinet lever, click SPIN, or press Space to play.\nEvery spin's wager, reel symbols, multipliers, and payouts will be logged here.", 18, new Vector2(0f, -70f), new Vector2(760f, 64f), new Color(0.84f, 0.88f, 1f));
            emptyBody.lineSpacing = 1.3f;

            // 3. Table Container (Header + ScrollRect Viewport)
            GameObject tableContainer = CreatePanel("HistoryTableContainer", root.transform, new Vector2(0f, -38f), new Vector2(924f, 356f));

            Image headerBar = CreateImage("HistoryHeaderBar", tableContainer.transform, null, new Vector2(0f, 162f), new Vector2(920f, 34f));
            headerBar.color = new Color(0.16f, 0.12f, 0.38f, 0.94f);
            headerBar.raycastTarget = false;
            Outline headerOutline = headerBar.gameObject.AddComponent<Outline>();
            headerOutline.effectColor = new Color(0.55f, 0.42f, 0.98f, 0.45f);
            headerOutline.effectDistance = new Vector2(1f, -1f);

            CreateTableText("ColSpin", headerBar.transform, font, "SPIN", 14, new Vector2(-406f, 0f), new Vector2(72f, 28f), new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateTableText("ColWager", headerBar.transform, font, "WAGER", 14, new Vector2(-296f, 0f), new Vector2(104f, 28f), new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateTableText("ColReels", headerBar.transform, font, "REEL OUTCOME", 14, new Vector2(-4f, 0f), new Vector2(360f, 28f), new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateTableText("ColResult", headerBar.transform, font, "PAYOUT", 14, new Vector2(314f, 0f), new Vector2(246f, 28f), new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleRight, FontStyle.Bold);

            GameObject viewportGo = CreatePanel("HistoryViewport", tableContainer.transform, new Vector2(0f, -18f), new Vector2(924f, 320f));
            Image viewportImg = viewportGo.AddComponent<Image>();
            viewportImg.color = new Color(0.03f, 0.02f, 0.10f, 0.32f);
            viewportGo.AddComponent<RectMask2D>();

            GameObject contentGo = CreateAnchoredPanel("HistoryScrollContent", viewportGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(920f, 320f));
            RectTransform contentRt = contentGo.GetComponent<RectTransform>();

            ScrollRect scroller = viewportGo.AddComponent<ScrollRect>();
            scroller.content = contentRt;
            scroller.viewport = viewportGo.GetComponent<RectTransform>();
            scroller.horizontal = false;
            scroller.vertical = true;
            scroller.movementType = ScrollRect.MovementType.Clamped;
            scroller.scrollSensitivity = 28f;

            // 4. Pooled History Rows
            WinHistoryModalView.HistoryRowView[] rowViews = new WinHistoryModalView.HistoryRowView[maxHistoryRows];
            for (int i = 0; i < maxHistoryRows; i++)
            {
                float rowY = -6f - 22.5f - (i * 51f);
                GameObject rowGo = CreateAnchoredPanel(
                    $"HistoryRow_{i:00}",
                    contentRt,
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0f, rowY),
                    new Vector2(916f, 45f));

                Image rowBg = rowGo.AddComponent<Image>();
                rowBg.color = (i % 2 == 0) ? new Color(0.06f, 0.04f, 0.18f, 0.84f) : new Color(0.09f, 0.06f, 0.24f, 0.84f);
                rowBg.raycastTarget = false;

                Outline rowOutline = rowGo.AddComponent<Outline>();
                rowOutline.effectColor = new Color(0.45f, 0.35f, 0.85f, 0.30f);
                rowOutline.effectDistance = new Vector2(1f, -1f);

                Text spinNum = CreateTableText("SpinNum", rowGo.transform, font, "#01", 18, new Vector2(-404f, 0f), new Vector2(72f, 34f), Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);

                Image wagerBg = CreateImage("WagerBadge", rowGo.transform, null, new Vector2(-296f, 0f), new Vector2(88f, 28f));
                wagerBg.color = new Color(0.14f, 0.12f, 0.34f, 0.95f);
                wagerBg.raycastTarget = false;
                Outline wagerOutline = wagerBg.gameObject.AddComponent<Outline>();
                wagerOutline.effectColor = new Color(0.45f, 0.42f, 0.86f, 0.45f);
                wagerOutline.effectDistance = new Vector2(1f, -1f);
                Text wagerTxt = CreateTableText("WagerText", wagerBg.transform, font, "50G", 15, Vector2.zero, new Vector2(80f, 24f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

                Image[] reelIcons = new Image[3];
                for (int r = 0; r < 3; r++)
                {
                    float iconX = -170f + (r * 38f);
                    Image slotFrame = CreateImage($"IconFrame_{r}", rowGo.transform, null, new Vector2(iconX, 0f), new Vector2(34f, 34f));
                    slotFrame.color = new Color(0.03f, 0.02f, 0.12f, 0.85f);
                    slotFrame.raycastTarget = false;
                    Outline slotOutline = slotFrame.gameObject.AddComponent<Outline>();
                    slotOutline.effectColor = new Color(0.42f, 0.34f, 0.80f, 0.42f);
                    slotOutline.effectDistance = new Vector2(1f, -1f);

                    Image icon = CreateImage($"SymbolIcon_{r}", slotFrame.transform, null, Vector2.zero, new Vector2(28f, 28f));
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    reelIcons[r] = icon;
                }

                Text symbolsTxt = CreateTableText("SymbolsText", rowGo.transform, font, "Cherry | Bell | Cherry", 15, new Vector2(64f, 0f), new Vector2(256f, 34f), new Color(0.82f, 0.86f, 0.96f), TextAnchor.MiddleLeft);
                symbolsTxt.resizeTextForBestFit = true;
                symbolsTxt.resizeTextMinSize = 11;
                symbolsTxt.resizeTextMaxSize = 15;
                symbolsTxt.verticalOverflow = VerticalWrapMode.Truncate;

                Image outcomeBg = CreateImage("OutcomeBadge", rowGo.transform, null, new Vector2(326f, 0f), new Vector2(236f, 30f));
                outcomeBg.color = new Color(0.12f, 0.10f, 0.24f, 0.78f);
                outcomeBg.raycastTarget = false;
                Text outcomeTxt = CreateTableText("OutcomeText", outcomeBg.transform, font, "No win", 15, Vector2.zero, new Vector2(222f, 26f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

                rowViews[i] = new WinHistoryModalView.HistoryRowView
                {
                    Root = rowGo,
                    RowBackground = rowBg,
                    RowOutline = rowOutline,
                    SpinNumberText = spinNum,
                    WagerBadgeBg = wagerBg,
                    WagerBadgeText = wagerTxt,
                    ReelIcons = reelIcons,
                    SymbolsLabel = symbolsTxt,
                    OutcomeBadgeBg = outcomeBg,
                    OutcomeBadgeText = outcomeTxt
                };
            }

            // 5. Footer Hint
            Text footerText = CreateText("HistoryFooterHint", root.transform, font, "Every spin is verified by unbiased cryptographic RNG.", 14, new Vector2(0f, -234f), new Vector2(880f, 26f), new Color(0.68f, 0.74f, 0.92f));

            view.Configure(spinsCard, winsCard, bestCard, netCard, emptyCard.gameObject, tableContainer, scroller, contentRt, footerText, rowViews);
            return view;
        }

        private static WinHistoryModalView.SummaryStatCard CreateHistoryStatCard(
            string name,
            Transform parent,
            Font font,
            Vector2 pos,
            string label,
            Color accentColor)
        {
            Image card = CreateImage(name, parent, null, pos, new Vector2(216f, 82f));
            card.color = new Color(0.05f, 0.04f, 0.18f, 0.97f);
            card.raycastTarget = false;
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.55f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            Image accentBar = CreateImage("TopAccent", card.transform, null, new Vector2(0f, 39f), new Vector2(216f, 4f));
            accentBar.color = accentColor;
            accentBar.raycastTarget = false;

            CreateText("Label", card.transform, font, label, 13, new Vector2(0f, 18f), new Vector2(196f, 22f), new Color(0.74f, 0.80f, 0.94f), FontStyle.Bold);
            Text valTxt = CreateText("Value", card.transform, font, "0", 24, new Vector2(0f, -14f), new Vector2(196f, 34f), accentColor, FontStyle.Bold);

            return new WinHistoryModalView.SummaryStatCard
            {
                ValueText = valTxt,
                CardBackground = card,
                CardOutline = outline
            };
        }

        private static Text CreateTableText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            Vector2 pos,
            Vector2 size,
            Color color,
            TextAnchor alignment,
            FontStyle style = FontStyle.Normal)
        {
            Text txt = CreateText(name, parent, font, content, fontSize, pos, size, color, style);
            txt.alignment = alignment;
            return txt;
        }

        private static GameObject CreateAnchoredPanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            GameObject go = CreatePanel(name, parent, pos, size);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            return img;
        }

        private static Text CreateText(
            string name, Transform parent, Font font, string content, int fontSize,
            Vector2 pos, Vector2 size, Color color, FontStyle style = FontStyle.Normal)
        {
            GameObject go = CreatePanel(name, parent, pos, size);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private static Button CreateSpriteButton(string name, Transform parent, string sheetPath, string prefix, Vector2 pos, Vector2 size)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
            Sprite normal = FindSubSprite(assets, $"{prefix}_Normal");
            Sprite hover = FindSubSprite(assets, $"{prefix}_Hover");
            Sprite pressed = FindSubSprite(assets, $"{prefix}_Pressed");
            Sprite disabled = FindSubSprite(assets, $"{prefix}_Disabled");

            Image img = CreateImage(name, parent, normal, pos, size);
            img.preserveAspect = true;
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                pressedSprite = pressed,
                disabledSprite = disabled
            };
            return btn;
        }

        private static Button CreateYesNoButton(string name, Transform parent, string key, Vector2 pos, Vector2 size)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Buttons/Yes_No_Btn.png");
            Sprite normal = FindSubSprite(assets, $"{key}_Normal");
            Sprite hover = FindSubSprite(assets, $"{key}_Hover");
            Sprite pressed = FindSubSprite(assets, $"{key}_Pressed");

            Image img = CreateImage(name, parent, normal, pos, size);
            img.preserveAspect = true;
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                pressedSprite = pressed
            };
            return btn;
        }

        private static Button CreateStyledButton(
            string name, Transform parent, Sprite bgSprite, Vector2 pos, Vector2 size,
            Color tint, string label, int fontSize, Font font, out Text labelText)
        {
            Image img = CreateImage(name, parent, bgSprite, pos, size);
            img.color = tint;
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            labelText = CreateText("Label", img.transform, font, label, fontSize, Vector2.zero, size - new Vector2(36f, 20f), Color.white, FontStyle.Bold);
            return btn;
        }

        private static Sprite FindSubSprite(Object[] assets, string spriteName)
        {
            foreach (Object obj in assets)
            {
                if (obj is Sprite sp && sp.name == spriteName)
                {
                    return sp;
                }
            }

            return null;
        }

        private static void AttachSpinPulseAnimator(GameObject target)
        {
            const string clipPath = "Assets/Animations/SpinButtonPulse.anim";
            const string ctrlPath = "Assets/Animations/SpinButton.controller";

            AnimationClip clip = new AnimationClip
            {
                name = "SpinButtonPulse",
                legacy = false
            };

            AnimationCurve scaleCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.75f, 1.045f),
                new Keyframe(1.5f, 1f));
            clip.SetCurve("", typeof(RectTransform), "m_LocalScale.x", scaleCurve);
            clip.SetCurve("", typeof(RectTransform), "m_LocalScale.y", scaleCurve);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);

            AssetDatabase.DeleteAsset(ctrlPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            AnimatorState state = controller.layers[0].stateMachine.AddState("IdlePulse");
            state.motion = clip;

            Animator anim = target.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
