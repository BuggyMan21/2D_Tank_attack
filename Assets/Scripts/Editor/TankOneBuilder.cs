using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TankOne.Editor
{
    public static class TankOneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("TankOne/Build Complete Game Scene")]
        public static void BuildAll()
        {
            ConfigureSpritesAndSortingLayers();
            ConfigureAndroidSettings();
            BuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[TankOneBuilder] Complete TANK ONE scene & assets built successfully.");
        }

        public static void BuildSceneAndAndroidApk()
        {
            BuildAll();
            PerformAndroidBuild();
        }

        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.productName = "Tank One";
            PlayerSettings.companyName = "TankOneStudio";
            PlayerSettings.bundleVersion = "1.0.1";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.tankone.tankfighting");
            PlayerSettings.Android.bundleVersionCode = 2;
#if UNITY_6000_6_OR_NEWER
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
#else
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
#endif
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.buildApkPerCpuArchitecture = false;
            PlayerSettings.Android.splitApplicationBinary = false;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.Android.resizeableActivity = true;
            PlayerSettings.Android.maxAspectRatio = 3.0f;
            PlayerSettings.Android.forceSDCardPermission = false;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/AppIcon_512.png");
            if (iconTex == null) iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/Logo_TankOne.png");
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { iconTex }, IconKind.Application);
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Application);
            }
        }

        [MenuItem("TankOne/Build Android APK")]
        public static void PerformAndroidBuild()
        {
            ConfigureAndroidSettings();
            AssetDatabase.SaveAssets();

            string outputPath = "Builds/TankOne.apk";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-buildOutput")
                {
                    outputPath = args[i + 1];
                    break;
                }
            }

            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[TankOneBuilder] Android build failed: {report.summary.result} (Errors: {report.summary.totalErrors})");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[TankOneBuilder] Android APK built successfully: {Path.GetFullPath(outputPath)} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        private static void ConfigureSpritesAndSortingLayers()
        {
            AddSortingLayers(new[] { "Background", "Terrain", "Props", "Characters", "Projectiles", "VFX", "UI" });

            AssetDatabase.Refresh();
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }

                // Exact pivots & 9-slice borders
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);

                if (path.EndsWith("UI_Btn_Bevel.png"))
                {
                    importer.spriteBorder = new Vector4(24, 24, 24, 24);
                    changed = true;
                }
                else if (path.EndsWith("UI_Panel_Round.png"))
                {
                    importer.spriteBorder = new Vector4(32, 32, 32, 32);
                    changed = true;
                }
                else if (path.EndsWith("Terrain_Soil_Tile.png") || path.EndsWith("UI_Striped_Magenta.png"))
                {
                    if (importer.wrapMode != TextureWrapMode.Repeat)
                    {
                        importer.wrapMode = TextureWrapMode.Repeat;
                        changed = true;
                    }
                }
                else if (path.Contains("/Tanks/") && path.EndsWith("_Body.png"))
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f, 0.08f);
                    importer.SetTextureSettings(settings);
                    changed = true;
                }
                else if (path.Contains("/Tanks/") && path.EndsWith("_Turret.png"))
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.43f, 0.5f);
                    importer.SetTextureSettings(settings);
                    changed = true;
                }

                if (changed) importer.SaveAndReimport();
            }
        }

        private static void AddSortingLayers(string[] layerNames)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var sortingLayers = tagManager.FindProperty("m_SortingLayers");
            var existing = new HashSet<string>();
            for (int i = 0; i < sortingLayers.arraySize; i++)
            {
                existing.Add(sortingLayers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue);
            }

            foreach (var name in layerNames)
            {
                if (existing.Contains(name)) continue;
                int idx = sortingLayers.arraySize;
                sortingLayers.InsertArrayElementAtIndex(idx);
                var elem = sortingLayers.GetArrayElementAtIndex(idx);
                elem.FindPropertyRelative("name").stringValue = name;
                elem.FindPropertyRelative("uniqueID").intValue = Mathf.Abs(name.GetHashCode()) + idx + 100;
            }
            tagManager.ApplyModifiedProperties();
        }

        private static Sprite LoadSprite(string relPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/" + relPath);
        }

        private static Texture2D LoadTexture(string relPath)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/" + relPath);
        }

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera + Cinemachine
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.backgroundColor = TankPalette.SkyDeep;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

            var cmProxy = new GameObject("CamTargetProxy");
            var cmCamGo = new GameObject("CinemachineCamera");
            cmCamGo.transform.position = new Vector3(0f, 0f, -10f);
            var cmCam = cmCamGo.AddComponent<CinemachineCamera>();
            cmCam.Lens.OrthographicSize = 7.5f;
            cmCam.Follow = cmProxy.transform;
            var composer = cmCamGo.AddComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 10f;
            composer.Damping = new Vector3(0.45f, 0.45f, 0f);
            cmCamGo.AddComponent<CinemachineImpulseListener>();

            // 2. Managers
            var mgrGo = new GameObject("GameManagers");
            var soundMgr = mgrGo.AddComponent<SoundManager>();
            var vfxMgr = mgrGo.AddComponent<VfxManager>();
            vfxMgr.SetSprites(LoadSprite("VFX/Circle_Soft.png"), LoadSprite("VFX/Circle_Solid.png"));
            var camRig = mgrGo.AddComponent<CameraRigController>();
            var impulse = mgrGo.AddComponent<CinemachineImpulseSource>();
            camRig.Initialize(cmCam, impulse, cmProxy.transform);
            var aiCtrl = mgrGo.AddComponent<AIController>();
            var battleMgr = mgrGo.AddComponent<BattleManager>();

            // 3. Hangar Stage & Battle Stage
            var hangarStage = new GameObject("HangarStage");
            var battleStage = new GameObject("BattleStage");

            var skyGo = new GameObject("BattleSkyBG");
            skyGo.transform.SetParent(battleStage.transform, false);
            skyGo.transform.position = new Vector3(0f, 0.5f, 2f);
            var skySr = skyGo.AddComponent<SpriteRenderer>();
            skySr.sprite = LoadSprite("Battle/Battle_BG_1.png");
            skySr.sortingLayerName = "Background";
            skySr.sortingOrder = -10;
            skyGo.transform.localScale = new Vector3(4.5f, 2.6f, 1f);

            var levelBgs = new Sprite[10];
            for (int i = 0; i < 10; i++)
            {
                levelBgs[i] = LoadSprite($"Battle/Battle_BG_{i + 1}.png");
            }

            var terrainGo = new GameObject("DeformableTerrain");
            terrainGo.transform.SetParent(battleStage.transform, false);
            var terrain = terrainGo.AddComponent<DeformableTerrain>();
            terrain.SetSoilTexture(LoadTexture("Battle/Terrain_Soil_Tile.png"));

            battleMgr.ConfigureReferences(
                terrain, camRig, aiCtrl, battleStage,
                LoadSprite("Battle/Projectile_Shell.png"),
                LoadSprite("VFX/Circle_Solid.png"),
                skySr,
                levelBgs
            );

            // 4. EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 5. ScreenSpaceCamera UI Canvas
            var canvasGo = new GameObject("UICanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingLayerName = "UI";
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var shell = canvasGo.AddComponent<GameShellUI>();

            BuildUIHierarchy(
                canvasGo.transform, shell, battleMgr, camRig, hangarStage, battleStage
            );

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void BuildUIHierarchy(
            Transform root,
            GameShellUI shell,
            BattleManager battleMgr,
            CameraRigController camRig,
            GameObject hangarStage,
            GameObject battleStage)
        {
            var sBtnBevel = LoadSprite("UI/UI_Btn_Bevel.png");
            var sPanelRound = LoadSprite("UI/UI_Panel_Round.png");
            var sStriped = LoadSprite("UI/UI_Striped_Magenta.png");
            var sHangarBg = LoadSprite("UI/Hangar_BG.png");
            var sLogo = LoadSprite("UI/Logo_TankOne.png");
            var sRibbon = LoadSprite("UI/UI_Banner_Ribbon.png");
            var sShieldOrange = LoadSprite("UI/UI_Shield_Orange.png");
            var sShieldPurple = LoadSprite("UI/UI_Shield_Purple.png");
            var sCoin = LoadSprite("UI/UI_Icon_Coin.png");
            var sGem = LoadSprite("UI/UI_Icon_Gem.png");
            var sPlus = LoadSprite("UI/UI_Icon_Plus.png");
            var sGear = LoadSprite("UI/UI_Icon_Gear.png");
            var sArrowL = LoadSprite("UI/UI_Arrow_Left.png");
            var sArrowR = LoadSprite("UI/UI_Arrow_Right.png");
            var sKnob = LoadSprite("UI/UI_Knob_Crosshair.png");
            var sSwap = LoadSprite("UI/UI_Icon_Swap.png");
            var sCircle = LoadSprite("VFX/Circle_Solid.png");

            var tankIds = new[] { "Abrams", "Blazer", "Buratino", "Coalition", "Titan" };
            var fullSprites = new Sprite[tankIds.Length];
            var bodySprites = new Sprite[tankIds.Length];
            var turretSprites = new Sprite[tankIds.Length];
            for (int i = 0; i < tankIds.Length; i++)
            {
                fullSprites[i] = LoadSprite($"Tanks/Tank_{tankIds[i]}_Full.png");
                bodySprites[i] = LoadSprite($"Tanks/Tank_{tankIds[i]}_Body.png");
                turretSprites[i] = LoadSprite($"Tanks/Tank_{tankIds[i]}_Turret.png");
            }
            var wepSprites = new[]
            {
                LoadSprite("Weapons/Wep_Standard.png"),
                LoadSprite("Weapons/Wep_Triple.png"),
                LoadSprite("Weapons/Wep_Heavy.png"),
                LoadSprite("Weapons/Wep_Cluster.png"),
                LoadSprite("Weapons/Wep_AirStrike.png")
            };
            shell.SetAssetCatalog(fullSprites, bodySprites, turretSprites, wepSprites);

            // ============== MENU / HANGAR SHELL ==============
            var menuRoot = CreateRect("MenuShellRoot", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var hangarImg = CreateImage("HangarBackdrop", menuRoot.transform, sHangarBg, TankPalette.White, false);
            Stretch(hangarImg.rectTransform);

            // Hangar Tank Preview (left-center on steel platform)
            var hangarTankGo = CreateRect("HangarTankPreview", menuRoot.transform, new Vector2(0.31f, 0.36f), new Vector2(0.31f, 0.36f), Vector2.zero, new Vector2(760f, 475f));
            var hangarTankImg = hangarTankGo.AddComponent<Image>();
            hangarTankImg.sprite = fullSprites[0];
            hangarTankImg.preserveAspect = true;
            hangarTankImg.raycastTarget = false;

            // Title Logo (top-left)
            var logoGo = CreateRect("TitleLogo", menuRoot.transform, new Vector2(0.31f, 0.80f), new Vector2(0.31f, 0.80f), Vector2.zero, new Vector2(560f, 300f));
            var logoImg = logoGo.AddComponent<Image>();
            logoImg.sprite = sLogo;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;

            // Tank Name Banner + HP Shield (shown in TankSelect & Upgrade)
            var bannerGroup = CreateRect("TankBannerGroup", menuRoot.transform, new Vector2(0.31f, 0.83f), new Vector2(0.31f, 0.83f), Vector2.zero, new Vector2(520f, 220f));
            var ribbonImg = CreateImage("BannerRibbon", bannerGroup.transform, sRibbon, TankPalette.White, false);
            ribbonImg.rectTransform.anchoredPosition = new Vector2(0f, 45f);
            ribbonImg.rectTransform.sizeDelta = new Vector2(460f, 100f);
            var tankNameTxt = CreateTMP("TankNameText", ribbonImg.transform, "ABRAMS", 40f, TankPalette.TextLight, FontStyles.Bold);
            tankNameTxt.rectTransform.anchoredPosition = new Vector2(0f, 6f);

            var hpPill = CreateImage("HpPill", bannerGroup.transform, sPanelRound, TankPalette.ScrimDark, false);
            hpPill.type = Image.Type.Sliced;
            hpPill.rectTransform.anchoredPosition = new Vector2(10f, -45f);
            hpPill.rectTransform.sizeDelta = new Vector2(260f, 58f);
            var shieldImg = CreateImage("HpShield", hpPill.transform, sShieldOrange, TankPalette.White, false);
            shieldImg.rectTransform.anchoredPosition = new Vector2(-115f, 0f);
            shieldImg.rectTransform.sizeDelta = new Vector2(72f, 76f);
            var tankHpTxt = CreateTMP("TankHpText", hpPill.transform, "HP 1050", 30f, TankPalette.TextLight, FontStyles.Bold);
            tankHpTxt.rectTransform.anchoredPosition = new Vector2(16f, 0f);

            var tankStatsSubTxt = CreateTMP("TankSubStats", bannerGroup.transform, "SPD Lv.1  •  PWR Lv.1", 22f, TankPalette.AccentCyan, FontStyles.Bold);
            tankStatsSubTxt.rectTransform.anchoredPosition = new Vector2(10f, -94f);

            // Top-left Gear & Back button
            var gearBtn = CreateIconButton("SettingsButton", menuRoot.transform, sGear, new Vector2(0f, 1f), new Vector2(68f, -68f), new Vector2(82f, 82f));
            AddClick(gearBtn, shell.OnClickOpenSettings);

            var backMenuBtn = CreateRoundedButton("BackToMenuBtn", menuRoot.transform, sBtnBevel, TankPalette.AccentViolet, "BACK", TankPalette.TextLight, 26f,
                new Vector2(0f, 1f), new Vector2(215f, -68f), new Vector2(165f, 64f));
            AddClick(backMenuBtn, shell.OnClickBackToMenu);

            // Right Striped Sidebar (x: 0.63 .. 1.0)
            var sidebar = CreateRect("RightSidebar", menuRoot.transform, new Vector2(0.63f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var sidebarImg = sidebar.AddComponent<RawImage>();
            sidebarImg.texture = sStriped.texture;
            sidebarImg.uvRect = new Rect(0f, 0f, 1.5f, 2.2f);
            sidebarImg.raycastTarget = true;

            var borderLine = CreateImage("SidebarBorder", sidebar.transform, null, TankPalette.SidebarBorder, false);
            borderLine.rectTransform.anchorMin = new Vector2(0f, 0f);
            borderLine.rectTransform.anchorMax = new Vector2(0f, 1f);
            borderLine.rectTransform.pivot = new Vector2(0f, 0.5f);
            borderLine.rectTransform.sizeDelta = new Vector2(5f, 0f);

            // Top-Right Currency Bar (Gems + Coins)
            var currBar = CreateRect("CurrencyBar", sidebar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(620f, 70f));
            var gemsPill = CreateImage("GemsPill", currBar.transform, sPanelRound, TankPalette.ScrimDark, false);
            gemsPill.type = Image.Type.Sliced;
            gemsPill.rectTransform.anchoredPosition = new Vector2(-110f, 0f);
            gemsPill.rectTransform.sizeDelta = new Vector2(235f, 58f);
            var gemIcon = CreateImage("GemIcon", gemsPill.transform, sGem, TankPalette.White, false);
            gemIcon.rectTransform.anchoredPosition = new Vector2(-78f, 0f);
            gemIcon.rectTransform.sizeDelta = new Vector2(44f, 44f);
            var gemsTxt = CreateTMP("GemsText", gemsPill.transform, "35", 28f, TankPalette.TextLight, FontStyles.Bold);
            gemsTxt.rectTransform.anchoredPosition = new Vector2(-4f, 0f);
            var plusBtn = CreateIconButton("AddGemsBtn", gemsPill.transform, sPlus, new Vector2(0.5f, 0.5f), new Vector2(82f, 0f), new Vector2(42f, 42f));
            AddClick(plusBtn, shell.OnClickOpenBonusGems);

            var coinsPill = CreateImage("CoinsPill", currBar.transform, sPanelRound, TankPalette.ScrimDark, false);
            coinsPill.type = Image.Type.Sliced;
            coinsPill.rectTransform.anchoredPosition = new Vector2(145f, 0f);
            coinsPill.rectTransform.sizeDelta = new Vector2(220f, 58f);
            var coinIcon = CreateImage("CoinIcon", coinsPill.transform, sCoin, TankPalette.White, false);
            coinIcon.rectTransform.anchoredPosition = new Vector2(-72f, 0f);
            coinIcon.rectTransform.sizeDelta = new Vector2(44f, 44f);
            var coinsTxt = CreateTMP("CoinsText", coinsPill.transform, "150", 28f, TankPalette.TextLight, FontStyles.Bold);
            coinsTxt.rectTransform.anchoredPosition = new Vector2(14f, 0f);

            // --- Title Right Panel ---
            var titlePanel = CreateRect("TitleRightPanel", sidebar.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var vsCompBtn = CreateRoundedButton("VsComputerBtn", titlePanel.transform, sBtnBevel, TankPalette.AccentLime, "VS COMPUTER", TankPalette.TextDark, 32f,
                new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(390f, 96f));
            AddClick(vsCompBtn, shell.OnClickVsComputer);

            var vsFriendBtn = CreateRoundedButton("VsFriendBtn", titlePanel.transform, sBtnBevel, TankPalette.AccentLime, "VS FRIEND", TankPalette.TextDark, 32f,
                new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(390f, 96f));
            AddClick(vsFriendBtn, shell.OnClickVsFriend);

            var hintTxt = CreateTMP("ControlsHint", titlePanel.transform, "Move: A / D  •  Aim: W / S or Drag  •  Fire: Space", 20f, TankPalette.TextMuted, FontStyles.Normal);
            hintTxt.rectTransform.anchorMin = new Vector2(0.5f, 0.10f);
            hintTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.10f);
            hintTxt.rectTransform.sizeDelta = new Vector2(620f, 60f);

            // --- Level Select Right Panel ---
            var levelPanel = CreateRect("LevelSelectRightPanel", sidebar.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var chapHeaderBg = CreateImage("ChapterHeaderBg", levelPanel.transform, sPanelRound, TankPalette.ScrimDark, false);
            chapHeaderBg.type = Image.Type.Sliced;
            chapHeaderBg.rectTransform.anchorMin = new Vector2(0.5f, 0.82f);
            chapHeaderBg.rectTransform.anchorMax = new Vector2(0.5f, 0.82f);
            chapHeaderBg.rectTransform.sizeDelta = new Vector2(450f, 60f);
            var chapTitleTxt = CreateTMP("ChapterTitleText", chapHeaderBg.transform, "CHAPTER 1  (LV 1-5)", 24f, TankPalette.TextLight, FontStyles.Bold);

            var prevChapBtn = CreateIconButton("PrevChapBtn", levelPanel.transform, sArrowL, new Vector2(0.5f, 0.82f), new Vector2(-262f, 0f), new Vector2(54f, 64f));
            AddClick(prevChapBtn, shell.OnClickPrevChapter);
            var nextChapBtn = CreateIconButton("NextChapBtn", levelPanel.transform, sArrowR, new Vector2(0.5f, 0.82f), new Vector2(262f, 0f), new Vector2(54f, 64f));
            AddClick(nextChapBtn, shell.OnClickNextChapter);

            var slotImgs = new Image[5];
            var slotTitles = new TextMeshProUGUI[5];
            var slotSubs = new TextMeshProUGUI[5];
            UnityAction[] slotHandlers = { shell.OnClickLevel0, shell.OnClickLevel1, shell.OnClickLevel2, shell.OnClickLevel3, shell.OnClickLevel4 };

            for (int i = 0; i < 5; i++)
            {
                bool isBossSlot = i == 4;
                float yAnchor = isBossSlot ? 0.17f : (0.68f - i * 0.125f);
                float h = isBossSlot ? 112f : 90f;
                var slotBtn = CreateRoundedButton($"LevelSlot_{i}", levelPanel.transform, sBtnBevel,
                    isBossSlot ? TankPalette.BossCrimson : TankPalette.AccentGold, "", TankPalette.TextDark, 24f,
                    new Vector2(0.5f, yAnchor), Vector2.zero, new Vector2(540f, h));
                AddClick(slotBtn, slotHandlers[i]);
                slotImgs[i] = slotBtn.GetComponent<Image>();

                var tTxt = CreateTMP("SlotTitle", slotBtn.transform, isBossSlot ? "BOSS 5" : $"LEVEL {i + 1}", isBossSlot ? 28f : 24f,
                    isBossSlot ? TankPalette.TextLight : TankPalette.TextDark, FontStyles.Bold);
                tTxt.rectTransform.anchoredPosition = new Vector2(0f, 15f);
                slotTitles[i] = tTxt;

                var sTxt = CreateTMP("SlotSub", slotBtn.transform, "ABRAMS • 1050 HP", isBossSlot ? 21f : 19f,
                    isBossSlot ? TankPalette.TextMuted : TankPalette.TextDark, FontStyles.Normal);
                sTxt.rectTransform.anchoredPosition = new Vector2(0f, -18f);
                slotSubs[i] = sTxt;
            }

            // --- Tank Select Right Panel ---
            var selectPanel = CreateRect("TankSelectRightPanel", sidebar.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var targetBadgeTxt = CreateTMP("TargetLevelBadge", selectPanel.transform, "CAMPAIGN • LEVEL 1", 23f, TankPalette.AccentLime, FontStyles.Bold);
            targetBadgeTxt.rectTransform.anchorMin = new Vector2(0.5f, 0.84f);
            targetBadgeTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.84f);
            targetBadgeTxt.rectTransform.sizeDelta = new Vector2(460f, 44f);
            var chHeaderBg = CreateImage("ChooseHeaderBg", selectPanel.transform, sPanelRound, TankPalette.ScrimDark, false);
            chHeaderBg.type = Image.Type.Sliced;
            chHeaderBg.rectTransform.anchorMin = new Vector2(0.5f, 0.76f);
            chHeaderBg.rectTransform.anchorMax = new Vector2(0.5f, 0.76f);
            chHeaderBg.rectTransform.sizeDelta = new Vector2(370f, 54f);
            var chHeaderTxt = CreateTMP("ChooseHeaderText", chHeaderBg.transform, "PLAYER ONE CHOOSE", 25f, TankPalette.TextLight, FontStyles.Bold);

            // Carousel box
            var carBox = CreateImage("CarouselBox", selectPanel.transform, sPanelRound, TankPalette.CardContainer, false);
            carBox.type = Image.Type.Sliced;
            carBox.rectTransform.anchorMin = new Vector2(0.5f, 0.54f);
            carBox.rectTransform.anchorMax = new Vector2(0.5f, 0.54f);
            carBox.rectTransform.sizeDelta = new Vector2(460f, 220f);

            var prevCircle = CreateImage("PrevCircle", carBox.transform, sCircle, TankPalette.HangarBgDark, false);
            prevCircle.rectTransform.anchoredPosition = new Vector2(-148f, 0f);
            prevCircle.rectTransform.sizeDelta = new Vector2(106f, 106f);
            var prevIcon = CreateImage("PrevTankIcon", prevCircle.transform, fullSprites[4], TankPalette.White, false);
            prevIcon.preserveAspect = true;
            prevIcon.rectTransform.sizeDelta = new Vector2(88f, 64f);

            var nextCircle = CreateImage("NextCircle", carBox.transform, sCircle, TankPalette.HangarBgDark, false);
            nextCircle.rectTransform.anchoredPosition = new Vector2(148f, 0f);
            nextCircle.rectTransform.sizeDelta = new Vector2(106f, 106f);
            var nextIcon = CreateImage("NextTankIcon", nextCircle.transform, fullSprites[1], TankPalette.White, false);
            nextIcon.preserveAspect = true;
            nextIcon.rectTransform.sizeDelta = new Vector2(88f, 64f);

            var centerRing = CreateImage("CenterRing", carBox.transform, sCircle, TankPalette.AccentCyan, false);
            centerRing.rectTransform.anchoredPosition = Vector2.zero;
            centerRing.rectTransform.sizeDelta = new Vector2(174f, 174f);
            var centerBg = CreateImage("CenterBg", centerRing.transform, sCircle, TankPalette.HangarWallMid, false);
            centerBg.rectTransform.sizeDelta = new Vector2(162f, 162f);
            var centerIcon = CreateImage("CenterTankIcon", centerBg.transform, fullSprites[0], TankPalette.White, false);
            centerIcon.preserveAspect = true;
            centerIcon.rectTransform.sizeDelta = new Vector2(140f, 96f);

            var badgeCircle = CreateImage("PlayerBadge", centerRing.transform, sCircle, TankPalette.AccentCyan, false);
            badgeCircle.rectTransform.anchoredPosition = new Vector2(64f, 64f);
            badgeCircle.rectTransform.sizeDelta = new Vector2(54f, 54f);
            var pBadgeTxt = CreateTMP("PlayerBadgeText", badgeCircle.transform, "1P", 22f, TankPalette.TextDark, FontStyles.Bold);

            var prevArrowBtn = CreateIconButton("PrevArrowBtn", selectPanel.transform, sArrowL, new Vector2(0.5f, 0.54f), new Vector2(-282f, 0f), new Vector2(74f, 90f));
            AddClick(prevArrowBtn, shell.OnClickPrevTank);
            var nextArrowBtn = CreateIconButton("NextArrowBtn", selectPanel.transform, sArrowR, new Vector2(0.5f, 0.54f), new Vector2(282f, 0f), new Vector2(74f, 90f));
            AddClick(nextArrowBtn, shell.OnClickNextTank);

            // Unlock button (when locked)
            var unlockBtn = CreateRoundedButton("UnlockBtn", selectPanel.transform, sBtnBevel, TankPalette.AccentLime, "", TankPalette.TextDark, 32f,
                new Vector2(0.5f, 0.30f), Vector2.zero, new Vector2(300f, 84f));
            AddClick(unlockBtn, shell.OnClickUnlockTank);
            var unlockCostTxt = CreateTMP("UnlockCostText", unlockBtn.transform, "40", 34f, TankPalette.TextDark, FontStyles.Bold);
            unlockCostTxt.rectTransform.anchoredPosition = new Vector2(-26f, 3f);
            var unlockCoinImg = CreateImage("UnlockCoinIcon", unlockBtn.transform, sCoin, TankPalette.White, false);
            unlockCoinImg.rectTransform.anchoredPosition = new Vector2(60f, 3f);
            unlockCoinImg.rectTransform.sizeDelta = new Vector2(48f, 48f);

            // Choose + Upgrade buttons (when unlocked)
            var unlockedGroup = CreateRect("UnlockedActions", selectPanel.transform, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(340f, 210f));
            var chooseBtn = CreateRoundedButton("ChooseBtn", unlockedGroup.transform, sBtnBevel, TankPalette.AccentGold, "CHOOSE", TankPalette.TextDark, 32f,
                new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(300f, 84f));
            AddClick(chooseBtn, shell.OnClickChooseTank);
            var upgradeBtn = CreateRoundedButton("UpgradeBtn", unlockedGroup.transform, sBtnBevel, TankPalette.AccentLime, "UPGRADE", TankPalette.TextDark, 32f,
                new Vector2(0.5f, 0.24f), Vector2.zero, new Vector2(300f, 84f));
            AddClick(upgradeBtn, shell.OnClickOpenUpgrade);

            // --- Upgrade Right Panel ---
            var upgradePanel = CreateRect("UpgradeRightPanel", sidebar.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var upgContainer = CreateImage("UpgradeContainer", upgradePanel.transform, sPanelRound, TankPalette.CardContainer, false);
            upgContainer.type = Image.Type.Sliced;
            upgContainer.rectTransform.anchorMin = new Vector2(0.5f, 0.54f);
            upgContainer.rectTransform.anchorMax = new Vector2(0.5f, 0.54f);
            upgContainer.rectTransform.sizeDelta = new Vector2(600f, 520f);

            // Speed Card
            var speedCard = CreateImage("SpeedCard", upgContainer.transform, sPanelRound, TankPalette.SidebarPurple, false);
            speedCard.type = Image.Type.Sliced;
            speedCard.rectTransform.anchoredPosition = new Vector2(-145f, 15f);
            speedCard.rectTransform.sizeDelta = new Vector2(260f, 390f);
            var spdTitle = CreateTMP("SpeedTitle", speedCard.transform, "Speed", 28f, TankPalette.TextLight, FontStyles.Bold);
            spdTitle.rectTransform.anchoredPosition = new Vector2(0f, 155f);
            var upgTankThumb = CreateImage("SpeedTankThumb", speedCard.transform, fullSprites[0], TankPalette.White, false);
            upgTankThumb.preserveAspect = true;
            upgTankThumb.rectTransform.anchoredPosition = new Vector2(0f, 55f);
            upgTankThumb.rectTransform.sizeDelta = new Vector2(185f, 120f);
            var spdMultTxt = CreateTMP("SpeedMultText", speedCard.transform, "x2\nSpeed", 28f, TankPalette.TextLight, FontStyles.Bold);
            spdMultTxt.rectTransform.anchoredPosition = new Vector2(0f, -55f);
            var spdBuyBtn = CreateRoundedButton("BuySpeedBtn", speedCard.transform, sBtnBevel, TankPalette.AccentLime, "", TankPalette.TextDark, 26f,
                new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(220f, 64f));
            AddClick(spdBuyBtn, shell.OnClickUpgradeSpeed);
            var spdCostTxt = CreateTMP("SpeedCostText", spdBuyBtn.transform, "100", 26f, TankPalette.TextDark, FontStyles.Bold);
            spdCostTxt.rectTransform.anchoredPosition = new Vector2(-22f, 2f);
            var spdCoin = CreateImage("SpeedCoin", spdBuyBtn.transform, sCoin, TankPalette.White, false);
            spdCoin.rectTransform.anchoredPosition = new Vector2(45f, 2f);
            spdCoin.rectTransform.sizeDelta = new Vector2(36f, 36f);

            // Power Card
            var powerCard = CreateImage("PowerCard", upgContainer.transform, sPanelRound, TankPalette.SidebarPurple, false);
            powerCard.type = Image.Type.Sliced;
            powerCard.rectTransform.anchoredPosition = new Vector2(145f, 15f);
            powerCard.rectTransform.sizeDelta = new Vector2(260f, 390f);
            var powTitle = CreateTMP("PowerTitle", powerCard.transform, "Power", 28f, TankPalette.TextLight, FontStyles.Bold);
            powTitle.rectTransform.anchoredPosition = new Vector2(0f, 155f);
            var powIcon = CreateImage("PowerIcon", powerCard.transform, wepSprites[0], TankPalette.White, false);
            powIcon.preserveAspect = true;
            powIcon.rectTransform.anchoredPosition = new Vector2(0f, 55f);
            powIcon.rectTransform.sizeDelta = new Vector2(130f, 130f);
            var powMultTxt = CreateTMP("PowerMultText", powerCard.transform, "x2\nPower", 28f, TankPalette.TextLight, FontStyles.Bold);
            powMultTxt.rectTransform.anchoredPosition = new Vector2(0f, -55f);
            var powBuyBtn = CreateRoundedButton("BuyPowerBtn", powerCard.transform, sBtnBevel, TankPalette.AccentLime, "", TankPalette.TextDark, 26f,
                new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(220f, 64f));
            AddClick(powBuyBtn, shell.OnClickUpgradePower);
            var powCostTxt = CreateTMP("PowerCostText", powBuyBtn.transform, "5", 26f, TankPalette.TextDark, FontStyles.Bold);
            powCostTxt.rectTransform.anchoredPosition = new Vector2(-22f, 2f);
            var powGem = CreateImage("PowerGem", powBuyBtn.transform, sGem, TankPalette.White, false);
            powGem.rectTransform.anchoredPosition = new Vector2(45f, 2f);
            powGem.rectTransform.sizeDelta = new Vector2(36f, 36f);

            var upgBackBtn = CreateRoundedButton("UpgradeBackBtn", upgradePanel.transform, sBtnBevel, TankPalette.AccentViolet, "BACK", TankPalette.TextLight, 32f,
                new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(310f, 82f));
            AddClick(upgBackBtn, shell.OnClickUpgradeBack);

            // ============== BATTLE HUD ==============
            var hudRoot = CreateRect("BattleHudRoot", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top Pause Gear
            var battlePauseBtn = CreateIconButton("BattlePauseBtn", hudRoot.transform, sGear, new Vector2(0f, 1f), new Vector2(54f, -54f), new Vector2(68f, 68f));
            AddClick(battlePauseBtn, shell.OnClickPause);

            // Top Center VS Shield + P1/P2 HP Bars (matching Screenshot 7)
            var topBar = CreateRect("TopHpBar", hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(1060f, 90f));
            var p1BarBg = CreateImage("P1HpBg", topBar.transform, sPanelRound, TankPalette.HealthBarBg, false);
            p1BarBg.type = Image.Type.Sliced;
            p1BarBg.rectTransform.anchoredPosition = new Vector2(-250f, 0f);
            p1BarBg.rectTransform.sizeDelta = new Vector2(410f, 44f);
            var p1Fill = CreateImage("P1HpFill", p1BarBg.transform, sPanelRound, TankPalette.HealthBarFill, false);
            p1Fill.type = Image.Type.Filled;
            p1Fill.fillMethod = Image.FillMethod.Horizontal;
            p1Fill.fillOrigin = (int)Image.OriginHorizontal.Right;
            p1Fill.fillAmount = 1f;
            Stretch(p1Fill.rectTransform, 4f);
            var p1NameTxt = CreateTMP("P1NameText", p1BarBg.transform, "PLAYER 1", 21f, TankPalette.TextLight, FontStyles.Bold);
            var p1ValTxt = CreateTMP("P1HpValText", p1BarBg.transform, "1050/1050", 18f, TankPalette.TextLight, FontStyles.Bold);
            p1ValTxt.rectTransform.anchoredPosition = new Vector2(0f, -34f);

            var p1Shield = CreateImage("P1Shield", topBar.transform, sShieldOrange, TankPalette.White, false);
            p1Shield.rectTransform.anchoredPosition = new Vector2(-460f, 0f);
            p1Shield.rectTransform.sizeDelta = new Vector2(78f, 84f);

            var p2BarBg = CreateImage("P2HpBg", topBar.transform, sPanelRound, TankPalette.HealthBarBg, false);
            p2BarBg.type = Image.Type.Sliced;
            p2BarBg.rectTransform.anchoredPosition = new Vector2(250f, 0f);
            p2BarBg.rectTransform.sizeDelta = new Vector2(410f, 44f);
            var p2Fill = CreateImage("P2HpFill", p2BarBg.transform, sPanelRound, TankPalette.HealthBarFill, false);
            p2Fill.type = Image.Type.Filled;
            p2Fill.fillMethod = Image.FillMethod.Horizontal;
            p2Fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            p2Fill.fillAmount = 1f;
            Stretch(p2Fill.rectTransform, 4f);
            var p2NameTxt = CreateTMP("P2NameText", p2BarBg.transform, "COMPUTER", 21f, TankPalette.TextLight, FontStyles.Bold);
            var p2ValTxt = CreateTMP("P2HpValText", p2BarBg.transform, "1050/1050", 18f, TankPalette.TextLight, FontStyles.Bold);
            p2ValTxt.rectTransform.anchoredPosition = new Vector2(0f, -34f);

            var p2Shield = CreateImage("P2Shield", topBar.transform, sShieldOrange, TankPalette.White, false);
            p2Shield.rectTransform.anchoredPosition = new Vector2(460f, 0f);
            p2Shield.rectTransform.sizeDelta = new Vector2(78f, 84f);

            var vsShield = CreateImage("VsShield", topBar.transform, sShieldPurple, TankPalette.White, false);
            vsShield.rectTransform.anchoredPosition = Vector2.zero;
            vsShield.rectTransform.sizeDelta = new Vector2(86f, 92f);
            CreateTMP("VsLabel", vsShield.transform, "VS", 30f, TankPalette.TextLight, FontStyles.Bold);

            var turnTxt = CreateTMP("TurnBanner", topBar.transform, "P1 TURN", 22f, TankPalette.AccentGold, FontStyles.Bold);
            turnTxt.rectTransform.anchoredPosition = new Vector2(0f, -58f);

            // Boss Fight Intro Banner
            var bossBanner = CreateImage("BossIntroBanner", hudRoot.transform, sBtnBevel, TankPalette.BossCrimson, false);
            bossBanner.type = Image.Type.Sliced;
            bossBanner.rectTransform.anchorMin = new Vector2(0.5f, 0.68f);
            bossBanner.rectTransform.anchorMax = new Vector2(0.5f, 0.68f);
            bossBanner.rectTransform.sizeDelta = new Vector2(720f, 130f);
            var bossBannerTxt = CreateTMP("BossIntroText", bossBanner.transform, "BOSS FIGHT!  LEVEL 5", 34f, TankPalette.BossGold, FontStyles.Bold);
            bossBanner.gameObject.SetActive(false);

            // Bottom-Left Fuel + Move Joystick
            var fuelBg = CreateImage("FuelBg", hudRoot.transform, sPanelRound, TankPalette.FuelBarBg, false);
            fuelBg.type = Image.Type.Sliced;
            fuelBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            fuelBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            fuelBg.rectTransform.anchoredPosition = new Vector2(275f, 255f);
            fuelBg.rectTransform.sizeDelta = new Vector2(310f, 52f);
            var fuelFill = CreateImage("FuelFill", fuelBg.transform, sPanelRound, TankPalette.FuelBarFill, false);
            fuelFill.type = Image.Type.Filled;
            fuelFill.fillMethod = Image.FillMethod.Horizontal;
            fuelFill.fillAmount = 1f;
            Stretch(fuelFill.rectTransform, 3f);
            CreateTMP("FuelLabel", fuelBg.transform, "FUEL", 26f, TankPalette.TextDark, FontStyles.Bold);

            var moveJoyBg = CreateImage("MoveJoystickBG", hudRoot.transform, sCircle, new Color(0.2f, 0.1f, 0.2f, 0.35f), true);
            moveJoyBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            moveJoyBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            moveJoyBg.rectTransform.anchoredPosition = new Vector2(250f, 125f);
            moveJoyBg.rectTransform.sizeDelta = new Vector2(180f, 180f);
            var moveKnob = CreateImage("MoveKnob", moveJoyBg.transform, sCircle, new Color(0.85f, 0.82f, 0.88f, 0.85f), false);
            moveKnob.rectTransform.sizeDelta = new Vector2(96f, 96f);
            var moveJoy = moveJoyBg.gameObject.AddComponent<VirtualJoystick>();
            moveJoy.Configure(moveJoyBg.rectTransform, moveKnob.rectTransform, 52f, true);

            // Bottom-Right Weapon Selector + FIRE! + Aim Joystick
            var wepBox = CreateImage("WeaponBox", hudRoot.transform, sPanelRound, TankPalette.ScrimDark, false);
            wepBox.type = Image.Type.Sliced;
            wepBox.rectTransform.anchorMin = new Vector2(1f, 0f);
            wepBox.rectTransform.anchorMax = new Vector2(1f, 0f);
            wepBox.rectTransform.anchoredPosition = new Vector2(-710f, 195f);
            wepBox.rectTransform.sizeDelta = new Vector2(220f, 145f);
            var swapBtn = CreateIconButton("SwapWeaponBtn", wepBox.transform, sSwap, new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(58f, 58f));
            AddClick(swapBtn, shell.OnClickSwapWeapon);
            var wepIconImg = CreateImage("WeaponIcon", wepBox.transform, wepSprites[0], TankPalette.White, true);
            wepIconImg.rectTransform.anchoredPosition = new Vector2(36f, 0f);
            wepIconImg.rectTransform.sizeDelta = new Vector2(124f, 124f);
            var wepBtn = wepIconImg.gameObject.AddComponent<Button>();
            AddClick(wepBtn, shell.OnClickSwapWeapon);
            var wepAmmoTxt = CreateTMP("WeaponAmmoText", wepIconImg.transform, "∞", 24f, TankPalette.TextLight, FontStyles.Bold);
            wepAmmoTxt.rectTransform.anchoredPosition = new Vector2(36f, -42f);

            var fireBtn = CreateRoundedButton("FireBtn", hudRoot.transform, sBtnBevel, TankPalette.AccentGold, "FIRE!", TankPalette.TextDark, 38f,
                new Vector2(1f, 0f), new Vector2(-460f, 195f), new Vector2(240f, 138f));
            AddClick(fireBtn, shell.OnClickFire);

            var aimJoyBg = CreateImage("AimJoystickBG", hudRoot.transform, sCircle, new Color(0.2f, 0.1f, 0.2f, 0.35f), true);
            aimJoyBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            aimJoyBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            aimJoyBg.rectTransform.anchoredPosition = new Vector2(-190f, 190f);
            aimJoyBg.rectTransform.sizeDelta = new Vector2(240f, 240f);
            var aimKnob = CreateImage("AimKnob", aimJoyBg.transform, sKnob, TankPalette.White, false);
            aimKnob.rectTransform.sizeDelta = new Vector2(96f, 96f);
            var aimJoy = aimJoyBg.gameObject.AddComponent<VirtualJoystick>();
            aimJoy.Configure(aimJoyBg.rectTransform, aimKnob.rectTransform, 75f, false);

            // ============== MODALS & OVERLAYS ==============
            // Information Modal (matching Screenshot 6)
            var infoOverlay = CreateModalBase("InfoModal", root, sStriped, out var infoCard, new Vector2(680f, 380f));
            var infoHeader = CreateTMP("InfoHeader", infoCard, "Information", 34f, TankPalette.TextLight, FontStyles.Bold);
            infoHeader.rectTransform.anchoredPosition = new Vector2(0f, 145f);
            var infoMsgTxt = CreateTMP("InfoMessage", infoCard, "You have successfully upgraded power", 30f, TankPalette.TextLight, FontStyles.Normal);
            infoMsgTxt.rectTransform.sizeDelta = new Vector2(600f, 140f);
            infoMsgTxt.rectTransform.anchoredPosition = new Vector2(0f, 15f);
            var infoOkBtn = CreateRoundedButton("InfoOkBtn", infoCard, sBtnBevel, TankPalette.AccentViolet, "OK", TankPalette.TextLight, 30f,
                new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(230f, 74f));
            AddClick(infoOkBtn, shell.OnClickCloseInfo);

            // Settings Modal
            var settingsOverlay = CreateModalBase("SettingsModal", root, sStriped, out var settingsCard, new Vector2(680f, 520f));
            var setHeader = CreateTMP("SettingsHeader", settingsCard, "SETTINGS", 36f, TankPalette.TextLight, FontStyles.Bold);
            setHeader.rectTransform.anchoredPosition = new Vector2(0f, 210f);

            var musSlider = CreateLabeledSlider("MusicSlider", settingsCard, "Music Volume", new Vector2(0f, 115f), sPanelRound);
            var sfxSlider = CreateLabeledSlider("SfxSlider", settingsCard, "SFX Volume", new Vector2(0f, 25f), sPanelRound);
            var shakeToggle = CreateLabeledToggle("ShakeToggle", settingsCard, "Screen Shake", new Vector2(0f, -65f), sPanelRound);

            var resetBtn = CreateRoundedButton("ResetProgressBtn", settingsCard, sBtnBevel, TankPalette.HealthBarLow, "RESET DATA", TankPalette.TextLight, 24f,
                new Vector2(0.32f, 0.13f), Vector2.zero, new Vector2(220f, 68f));
            AddClick(resetBtn, shell.OnClickResetProgress);
            var closeSetBtn = CreateRoundedButton("CloseSettingsBtn", settingsCard, sBtnBevel, TankPalette.AccentViolet, "CLOSE", TankPalette.TextLight, 26f,
                new Vector2(0.68f, 0.13f), Vector2.zero, new Vector2(220f, 68f));
            AddClick(closeSetBtn, shell.OnClickCloseSettings);

            // Bonus Gems Modal
            var gemsOverlay = CreateModalBase("BonusGemsModal", root, sStriped, out var gemsCard, new Vector2(620f, 360f));
            var gemsHeader = CreateTMP("GemsHeader", gemsCard, "SUPPLY DROP", 34f, TankPalette.AccentGold, FontStyles.Bold);
            gemsHeader.rectTransform.anchoredPosition = new Vector2(0f, 130f);
            var gemsBody = CreateTMP("GemsBody", gemsCard, "Claim +25 Gems & +50 Coins\nto upgrade your tank arsenal!", 28f, TankPalette.TextLight, FontStyles.Normal);
            gemsBody.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            var claimBtn = CreateRoundedButton("ClaimBtn", gemsCard, sBtnBevel, TankPalette.AccentLime, "CLAIM", TankPalette.TextDark, 28f,
                new Vector2(0.33f, 0.17f), Vector2.zero, new Vector2(210f, 70f));
            AddClick(claimBtn, shell.OnClickClaimBonusGems);
            var closeGemsBtn = CreateRoundedButton("CloseGemsBtn", gemsCard, sBtnBevel, TankPalette.AccentViolet, "CLOSE", TankPalette.TextLight, 28f,
                new Vector2(0.67f, 0.17f), Vector2.zero, new Vector2(210f, 70f));
            AddClick(closeGemsBtn, shell.OnClickCloseBonusGems);

            // Pause Overlay
            var pauseOverlay = CreateModalBase("PauseOverlay", root, sStriped, out var pauseCard, new Vector2(560f, 460f));
            var pTitle = CreateTMP("PauseTitle", pauseCard, "PAUSED", 42f, TankPalette.AccentGold, FontStyles.Bold);
            pTitle.rectTransform.anchoredPosition = new Vector2(0f, 170f);
            var resumeBtn = CreateRoundedButton("ResumeBtn", pauseCard, sBtnBevel, TankPalette.AccentLime, "RESUME", TankPalette.TextDark, 30f,
                new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(320f, 76f));
            AddClick(resumeBtn, shell.OnClickResume);
            var restartBtn = CreateRoundedButton("RestartBtn", pauseCard, sBtnBevel, TankPalette.AccentGold, "RESTART", TankPalette.TextDark, 30f,
                new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(320f, 76f));
            AddClick(restartBtn, shell.OnClickRestartMatch);
            var menuExitBtn = CreateRoundedButton("ExitMenuBtn", pauseCard, sBtnBevel, TankPalette.AccentViolet, "MAIN MENU", TankPalette.TextLight, 30f,
                new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(320f, 76f));
            AddClick(menuExitBtn, shell.OnClickExitToMainMenu);

            // Ended Overlay
            var endedOverlay = CreateModalBase("EndedOverlay", root, sStriped, out var endedCard, new Vector2(720f, 480f));
            endedCard.name = "Card";
            var endTitleTxt = CreateTMP("EndedTitle", endedCard, "VICTORY!", 52f, TankPalette.AccentGold, FontStyles.Bold);
            endTitleTxt.rectTransform.anchoredPosition = new Vector2(0f, 170f);
            var endStatsTxt = CreateTMP("EndedStats", endedCard, "Match Time: 42s", 26f, TankPalette.TextLight, FontStyles.Normal);
            endStatsTxt.rectTransform.anchoredPosition = new Vector2(0f, 92f);

            var rewRow = CreateRect("RewardsRow", endedCard, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(460f, 80f));
            var cIc = CreateImage("RewardCoinIcon", rewRow.transform, sCoin, TankPalette.White, false);
            cIc.rectTransform.anchoredPosition = new Vector2(-145f, 0f);
            cIc.rectTransform.sizeDelta = new Vector2(56f, 56f);
            var endCoinsTxt = CreateTMP("EndedCoinsText", rewRow.transform, "+60", 36f, TankPalette.AccentGold, FontStyles.Bold);
            endCoinsTxt.rectTransform.anchoredPosition = new Vector2(-70f, 0f);

            var gIc = CreateImage("RewardGemIcon", rewRow.transform, sGem, TankPalette.White, false);
            gIc.rectTransform.anchoredPosition = new Vector2(65f, 0f);
            gIc.rectTransform.sizeDelta = new Vector2(56f, 56f);
            var endGemsTxt = CreateTMP("EndedGemsText", rewRow.transform, "+10", 36f, TankPalette.AccentGem, FontStyles.Bold);
            endGemsTxt.rectTransform.anchoredPosition = new Vector2(140f, 0f);

            var playAgainBtn = CreateRoundedButton("PlayAgainBtn", endedCard, sBtnBevel, TankPalette.AccentLime, "PLAY AGAIN", TankPalette.TextDark, 30f,
                new Vector2(0.32f, 0.18f), Vector2.zero, new Vector2(250f, 80f));
            AddClick(playAgainBtn, shell.OnClickEndedPrimaryAction);
            var endPrimaryTxt = playAgainBtn.GetComponentInChildren<TextMeshProUGUI>();
            var endMenuBtn = CreateRoundedButton("EndMenuBtn", endedCard, sBtnBevel, TankPalette.AccentViolet, "MAIN MENU", TankPalette.TextLight, 30f,
                new Vector2(0.68f, 0.18f), Vector2.zero, new Vector2(250f, 80f));
            AddClick(endMenuBtn, shell.OnClickExitToMainMenu);

            // Flash & Fade Overlays (topmost)
            var flashOverlay = CreateImage("MilestoneFlash", root, null, TankPalette.Clear, false);
            Stretch(flashOverlay.rectTransform);
            flashOverlay.gameObject.SetActive(false);

            var fadeOverlay = CreateImage("FadeOverlay", root, null, TankPalette.Clear, false);
            Stretch(fadeOverlay.rectTransform);
            fadeOverlay.gameObject.SetActive(false);

            // Bind everything to GameShellUI
            shell.BindCampaignReferences(
                levelPanel, chapTitleTxt, slotImgs, slotTitles, slotSubs,
                targetBadgeTxt, bossBanner.gameObject, bossBannerTxt, endPrimaryTxt
            );
            shell.BindSceneReferences(
                battleMgr, camRig,
                hangarStage, battleStage, hangarTankImg,
                menuRoot, titlePanel, selectPanel, upgradePanel,
                bannerGroup, logoGo, backMenuBtn.gameObject,
                hudRoot, pauseOverlay, endedOverlay,
                infoOverlay, settingsOverlay, gemsOverlay,
                fadeOverlay, flashOverlay,
                gemsTxt, coinsTxt,
                tankNameTxt, tankHpTxt, tankStatsSubTxt,
                chHeaderTxt, prevIcon, centerIcon, nextIcon, pBadgeTxt,
                unlockBtn.gameObject, unlockCostTxt, unlockedGroup,
                upgTankThumb, spdMultTxt, spdCostTxt, powMultTxt, powCostTxt,
                p1NameTxt, p2NameTxt, p1Fill, p2Fill,
                p1ValTxt, p2ValTxt, turnTxt,
                fuelFill, wepIconImg, wepAmmoTxt, moveJoy, aimJoy,
                infoMsgTxt, musSlider, sfxSlider, shakeToggle,
                endTitleTxt, endStatsTxt, endCoinsTxt, endGemsTxt
            );
        }

        // ============== UI HELPER BUILDERS ==============
        private static void AddClick(Button btn, UnityAction action)
        {
            UnityEventTools.AddPersistentListener(btn.onClick, action);
        }

        private static GameObject CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            Stretch(tmp.rectTransform);
            return tmp;
        }

        private static Button CreateRoundedButton(
            string name, Transform parent, Sprite sprite, Color tint, string label, Color labelCol, float fontSize,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = CreateRect(name, parent, anchor, anchor, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (!string.IsNullOrEmpty(label))
            {
                CreateTMP("Label", go.transform, label, fontSize, labelCol, FontStyles.Bold);
            }
            return btn;
        }

        private static Button CreateIconButton(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = CreateRect(name, parent, anchor, anchor, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = TankPalette.White;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            return btn;
        }

        private static GameObject CreateModalBase(string name, Transform parent, Sprite stripedBg, out Transform cardTransform, Vector2 cardSize)
        {
            var overlay = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var scrim = overlay.AddComponent<Image>();
            scrim.color = TankPalette.ScrimDark;
            scrim.raycastTarget = true;

            var cardGo = CreateRect("ModalCard", overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, cardSize);
            var border = cardGo.AddComponent<Image>();
            border.sprite = LoadSprite("UI/UI_Panel_Round.png");
            border.type = Image.Type.Sliced;
            border.color = TankPalette.SidebarBorder;

            var inner = CreateRect("Inner", cardGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Stretch(inner.GetComponent<RectTransform>(), 5f);
            var raw = inner.AddComponent<RawImage>();
            raw.texture = stripedBg.texture;
            raw.uvRect = new Rect(0f, 0f, 1.4f, 1.0f);

            cardTransform = cardGo.transform;
            overlay.SetActive(false);
            return overlay;
        }

        private static Slider CreateLabeledSlider(string name, Transform parent, string label, Vector2 pos, Sprite roundSprite)
        {
            var row = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(560f, 64f));
            var txt = CreateTMP("Label", row.transform, label, 26f, TankPalette.TextLight, FontStyles.Bold);
            txt.alignment = TextAlignmentOptions.Left;
            txt.rectTransform.anchorMin = new Vector2(0f, 0f);
            txt.rectTransform.anchorMax = new Vector2(0.45f, 1f);

            var slGo = CreateRect("Slider", row.transform, new Vector2(0.73f, 0.5f), new Vector2(0.73f, 0.5f), Vector2.zero, new Vector2(280f, 36f));
            var bg = CreateImage("Background", slGo.transform, roundSprite, TankPalette.HangarBgDark, false);
            bg.type = Image.Type.Sliced;
            Stretch(bg.rectTransform);

            var fillArea = CreateRect("Fill Area", slGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Stretch(fillArea.GetComponent<RectTransform>(), 4f);
            var fill = CreateImage("Fill", fillArea.transform, roundSprite, TankPalette.AccentLime, false);
            fill.type = Image.Type.Sliced;

            var handleArea = CreateRect("Handle Slide Area", slGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = CreateImage("Handle", handleArea.transform, LoadSprite("VFX/Circle_Solid.png"), TankPalette.AccentGold, true);
            handle.rectTransform.sizeDelta = new Vector2(38f, 38f);

            var sl = slGo.AddComponent<Slider>();
            sl.fillRect = fill.rectTransform;
            sl.handleRect = handle.rectTransform;
            sl.targetGraphic = handle;
            sl.minValue = 0f;
            sl.maxValue = 1f;
            sl.value = 0.7f;
            return sl;
        }

        private static Toggle CreateLabeledToggle(string name, Transform parent, string label, Vector2 pos, Sprite roundSprite)
        {
            var row = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(560f, 64f));
            var txt = CreateTMP("Label", row.transform, label, 26f, TankPalette.TextLight, FontStyles.Bold);
            txt.alignment = TextAlignmentOptions.Left;
            txt.rectTransform.anchorMin = new Vector2(0f, 0f);
            txt.rectTransform.anchorMax = new Vector2(0.6f, 1f);

            var togGo = CreateRect("Toggle", row.transform, new Vector2(0.80f, 0.5f), new Vector2(0.80f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            var bg = togGo.AddComponent<Image>();
            bg.sprite = roundSprite;
            bg.type = Image.Type.Sliced;
            bg.color = TankPalette.HangarBgDark;
            var check = CreateImage("Checkmark", togGo.transform, roundSprite, TankPalette.AccentLime, false);
            check.type = Image.Type.Sliced;
            Stretch(check.rectTransform, 10f);

            var tog = togGo.AddComponent<Toggle>();
            tog.targetGraphic = bg;
            tog.graphic = check;
            tog.isOn = true;
            return tog;
        }
    }
}
