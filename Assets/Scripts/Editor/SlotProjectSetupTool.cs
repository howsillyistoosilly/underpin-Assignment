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
            ConfigureSingleSprite("Assets/UI/Machine/slot-machine2.png", FilterMode.Point);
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

            // 2. Slot Machine Cabinet Root (816x624 native registration seated flush on ControlDeck)
            GameObject cabinetRoot = CreatePanel("SlotCabinetRoot", canvasGo.transform, new Vector2(-255f, 43f), new Vector2(816f, 624f));
            cabinetRoot.transform.localScale = new Vector3(1.24f, 1.24f, 1f);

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

            // Lever visual (slot-machine2.png / 3.png) + clickable hit zone over handle.
            Sprite leverUp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Machine/slot-machine2.png");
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

            // 3. Bottom Control Deck (Credits, Bet < X >, SPIN, Last Win)
            Sprite boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Machine/slot_machine_Middle_box.png");
            GameObject deck = CreatePanel("ControlDeck", canvasGo.transform, new Vector2(0f, -430f), new Vector2(1760f, 172f));
            Image deckBg = deck.AddComponent<Image>();
            deckBg.color = new Color(0.06f, 0.04f, 0.16f, 0.92f);

            // Credits box
            Image creditsBox = CreateImage("CreditsBox", deck.transform, boxSprite, new Vector2(-610f, 0f), new Vector2(340f, 140f));
            CreateText("CreditsCaption", creditsBox.transform, font, "CREDITS", 18, new Vector2(0f, 25f), new Vector2(260f, 28f), new Color(1f, 0.85f, 0.35f), FontStyle.Bold);
            Text creditsText = CreateText("CreditsValue", creditsBox.transform, font, "1,000G", 36, new Vector2(0f, -13f), new Vector2(270f, 48f), Color.white, FontStyle.Bold);

            // Bet selector (< BET 10G >)
            Image betBox = CreateImage("BetBox", deck.transform, boxSprite, new Vector2(-205f, 0f), new Vector2(400f, 140f));
            Text betText = CreateText("BetValue", betBox.transform, font, "BET 10G", 30, Vector2.zero, new Vector2(190f, 50f), Color.white, FontStyle.Bold);
            Button betPrevBtn = CreateSpriteButton("BetPrevButton", betBox.transform, "Assets/UI/Buttons/slot_machine_buttons-04.png", "LeftBtn", new Vector2(-128f, 0f), new Vector2(60f, 60f));
            Button betNextBtn = CreateSpriteButton("BetNextButton", betBox.transform, "Assets/UI/Buttons/slot_machine_buttons-03.png", "RightBtn", new Vector2(128f, 0f), new Vector2(60f, 60f));

            // Prominent SPIN button with subtle pulse animation
            Button spinBtn = CreateStyledButton("SpinButton", deck.transform, boxSprite, new Vector2(205f, 0f), new Vector2(336f, 140f), Color.white, "SPIN", 38, font, out Text spinLabel);
            spinLabel.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            CreateText("SpinHint", spinBtn.transform, font, "SPACE / LEVER", 14, new Vector2(0f, -24f), new Vector2(220f, 22f), new Color(1f, 0.88f, 0.55f, 0.90f), FontStyle.Bold);
            AttachSpinPulseAnimator(spinBtn.gameObject);

            // Last Win box
            Image winBox = CreateImage("LastWinBox", deck.transform, boxSprite, new Vector2(610f, 0f), new Vector2(340f, 140f));
            CreateText("LastWinCaption", winBox.transform, font, "LAST WIN", 18, new Vector2(0f, 25f), new Vector2(260f, 28f), new Color(1f, 0.85f, 0.35f), FontStyle.Bold);
            Text lastWinText = CreateText("LastWinValue", winBox.transform, font, "0G", 36, new Vector2(0f, -13f), new Vector2(270f, 48f), new Color(0.55f, 1f, 0.65f), FontStyle.Bold);

            // 4. Right Side Status & Paytable Panel (9-sliced with pixelsPerUnitMultiplier for crisp slim rim)
            Sprite popupSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Dialogs/popup.png");
            Image sidePanel = CreateSlicedImage("SideInfoPanel", canvasGo.transform, popupSprite, new Vector2(545f, 95f), new Vector2(640f, 710f), 2.3f);

            CreateText("SideTitle", sidePanel.transform, font, "JACKPOT SLOTS", 32, new Vector2(0f, 266f), new Vector2(520f, 46f), new Color(1f, 0.84f, 0.28f), FontStyle.Bold);

            // Status Banner inside middle box
            Image bannerBox = CreateImage("BannerBox", sidePanel.transform, boxSprite, new Vector2(0f, 178f), new Vector2(536f, 114f));
            Text bannerMsg = CreateText("BannerMessage", bannerBox.transform, font, "PULL LEVER OR PRESS SPIN!", 23, Vector2.zero, new Vector2(440f, 66f), Color.white, FontStyle.Bold);
            WinBannerAnimator winBanner = bannerBox.gameObject.AddComponent<WinBannerAnimator>();
            winBanner.Configure(bannerMsg, bannerBox, paylineEdges);

            // Bonus badge
            Text bonusBadgeText = CreateText("BonusBadge", sidePanel.transform, font, "MATCH 3 SYMBOLS TO WIN", 20, new Vector2(0f, 96f), new Vector2(520f, 34f), new Color(0.82f, 0.86f, 1f), FontStyle.Bold);

            // Compact Visual Paytable Rows on Side Panel (3-column aligned cards)
            BuildMiniPaytable(sidePanel.transform, config, font);

            // Bottom utility buttons on Side Panel: RULES, SFX, RESET (X)
            Button paytableBtn = CreateStyledButton("PaytableButton", sidePanel.transform, boxSprite, new Vector2(-155f, -244f), new Vector2(182f, 80f), new Color(0.42f, 0.62f, 1f), "RULES", 22, font, out _);
            Button muteBtn = CreateStyledButton("MuteButton", sidePanel.transform, boxSprite, new Vector2(55f, -244f), new Vector2(182f, 80f), new Color(0.55f, 0.55f, 0.85f), "SFX: ON", 22, font, out Text muteLabel);
            Button resetBtn = CreateSpriteButton("ResetButton", sidePanel.transform, "Assets/UI/Buttons/slot_machine_buttons-02.png", "CloseBtn", new Vector2(215f, -244f), new Vector2(68f, 68f));

            // 5. Modal Popup Dialog (Popup.png + Yes_No_Btn.png)
            GameObject modalBackdrop = CreatePanel("PopupModalBackdrop", canvasGo.transform, Vector2.zero, new Vector2(1920f, 1080f));
            StretchFull(modalBackdrop.GetComponent<RectTransform>());
            Image modalDim = modalBackdrop.AddComponent<Image>();
            modalDim.color = new Color(0f, 0f, 0f, 0.70f);

            Image modalBox = CreateSlicedImage("PopupFrame", modalBackdrop.transform, popupSprite, Vector2.zero, new Vector2(980f, 620f), 2.3f);
            Text modalTitle = CreateText("ModalTitle", modalBox.transform, font, "TITLE", 34, new Vector2(0f, 206f), new Vector2(760f, 52f), new Color(1f, 0.85f, 0.3f), FontStyle.Bold);
            Text modalBody = CreateText("ModalBody", modalBox.transform, font, "Body text", 24, new Vector2(0f, 26f), new Vector2(780f, 220f), Color.white);
            modalBody.alignment = TextAnchor.MiddleCenter;

            Button yesBtn = CreateYesNoButton("YesButton", modalBox.transform, "YES", new Vector2(-180f, -165f), new Vector2(250f, 92f));
            Button noBtn = CreateYesNoButton("NoButton", modalBox.transform, "NO", new Vector2(180f, -165f), new Vector2(250f, 92f));
            Button modalCloseBtn = CreateSpriteButton("ModalCloseButton", modalBox.transform, "Assets/UI/Buttons/slot_machine_buttons-02.png", "CloseBtn", new Vector2(405f, 212f), new Vector2(64f, 64f));

            PopupModalView popupView = canvasGo.AddComponent<PopupModalView>();
            popupView.Configure(modalBackdrop, modalTitle, modalBody, yesBtn, noBtn, modalCloseBtn);
            modalBackdrop.SetActive(false);

            // 6. HUD Controller + Audio Controller + Game Controller
            SlotHudView hudView = canvasGo.AddComponent<SlotHudView>();
            hudView.Configure(creditsText, betText, lastWinText, bonusBadgeText, spinLabel, muteLabel, spinBtn, betPrevBtn, betNextBtn, paytableBtn, resetBtn, muteBtn);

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
            gameController.ConfigureReferences(config, reelViews, leverAnimator, hudView, popupView, winBanner, audioCtrl, animatedBg);

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Set MainSlotGame as the active startup scene in EditorBuildSettings.
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void BuildMiniPaytable(Transform parent, SlotMachineConfig config, Font font)
        {
            // Display highest payout first (7 -> BAR -> Bell -> Cherry) in clean aligned columns.
            float startY = 38f;
            float rowStep = 62f;
            int row = 0;

            for (int i = config.Symbols.Count - 1; i >= 0; i--)
            {
                SlotSymbolData sym = config.Symbols[i];
                float y = startY - (row * rowStep);
                row++;

                Image rowBg = CreateImage($"PayRowBg_{sym.SymbolId}", parent, null, new Vector2(0f, y), new Vector2(516f, 52f));
                rowBg.color = new Color(0.04f, 0.03f, 0.14f, 0.55f);
                rowBg.raycastTarget = false;

                Image icon = CreateImage($"PayIcon_{sym.SymbolId}", rowBg.transform, sym.Sprite, new Vector2(-216f, 0f), new Vector2(40f, 40f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                Text nameText = CreateText($"PayName_{sym.SymbolId}", rowBg.transform, font, $"3x {sym.DisplayName}", 21, new Vector2(-72f, 0f), new Vector2(220f, 42f), sym.AccentColor, FontStyle.Bold);
                nameText.alignment = TextAnchor.MiddleLeft;

                string payoutLabel = sym.FreeSpinsOnWin > 0
                    ? $"{sym.ThreeOfAKindMultiplier}x  (+{sym.FreeSpinsOnWin} Free)"
                    : $"{sym.ThreeOfAKindMultiplier}x Bet";
                Text payoutText = CreateText($"PayValue_{sym.SymbolId}", rowBg.transform, font, payoutLabel, 21, new Vector2(138f, 0f), new Vector2(210f, 42f), Color.white, FontStyle.Bold);
                payoutText.alignment = TextAnchor.MiddleRight;
            }
        }

        private static Image CreateSlicedImage(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, float ppuMultiplier = 1f)
        {
            Image img = CreateImage(name, parent, sprite, pos, size);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            return img;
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
