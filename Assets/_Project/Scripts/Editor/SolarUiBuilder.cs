using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Rebuilds the entire SolarSystem Canvas (HUD, Planet Details, Title, Pause, Settings, Victory, FadeOverlay)
/// with a unified dark-glass NASA telemetry look using Palette.cs and Orbitron SDF.
/// </summary>
public static class SolarUiBuilder
{
    static TMP_FontAsset _font;
    static Sprite _flatSprite;
    static Sprite _diamondSprite;
    static Sprite _arrowSprite;
    static Sprite _gradientSprite;

    [MenuItem("Tools/Solar Voyager/Rebuild UI")]
    public static void BuildAllUI()
    {
        EnsureSprites();
        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/Fonts/Orbitron-Bold SDF.asset");
        if (_font == null) _font = TMP_Settings.defaultFontAsset;

        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null)
            canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

#pragma warning disable 0618 // UIManager is legacy; we only look for it to strip it from old scenes.
        var legacyUi = canvasGo.GetComponent<UIManager>();
#pragma warning restore 0618
        if (legacyUi != null) Object.DestroyImmediate(legacyUi, true);

        for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(canvasGo.transform.GetChild(i).gameObject);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var hud = canvasGo.GetComponent<HudController>();
        if (hud == null) hud = canvasGo.AddComponent<HudController>();

        var shell = canvasGo.GetComponent<GameShellUI>();
        if (shell == null) shell = canvasGo.AddComponent<GameShellUI>();

        var flow = Object.FindFirstObjectByType<GameFlowManager>();
        if (flow == null)
        {
            var flowGo = new GameObject("GameFlowManager");
            flow = flowGo.AddComponent<GameFlowManager>();
        }

        BuildHud(canvasGo.transform, hud);
        BuildPlanetDetails(canvasGo.transform, hud);
        BuildTitleScreen(canvasGo.transform, shell);
        BuildPauseScreen(canvasGo.transform, shell);
        BuildSettingsScreen(canvasGo.transform, shell);
        BuildVictoryScreen(canvasGo.transform, shell);
        var fadeGroup = BuildFadeOverlay(canvasGo.transform);

        flow.hud = hud;
        flow.shell = shell;
        flow.fadeOverlay = fadeGroup;
        flow.ship = Object.FindFirstObjectByType<SpaceShipControl>();
        flow.cameraRig = Object.FindFirstObjectByType<SpaceCameraRig>();
        flow.orbitLines = Object.FindFirstObjectByType<OrbitLines>();

        EditorUtility.SetDirty(canvasGo);
        EditorUtility.SetDirty(flow.gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    }

    static void BuildHud(Transform root, HudController hud)
    {
        var hudRoot = CreateStretchPanel("HUD", root, Color.clear, false);
        hud.hudRoot = hudRoot;
        hud.hudGroup = hudRoot.AddComponent<CanvasGroup>();

        // 1. Mission Tracker (top-left)
        var missionCard = CreateGlassPanel("MissionTracker", hudRoot.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(36f, -36f), new Vector2(440f, 174f));
        CreateAccentStrip(missionCard.transform, Palette.AccentCyan);
        hud.missionTagText = CreateTopBandText("MissionTag", missionCard.transform, "MISSION 01 / 05", 14, Palette.AccentCyan, TextAlignmentOptions.Left, 22f, 18f, 12f, 22f);
        hud.missionTitleText = CreateTopBandText("MissionTitle", missionCard.transform, "FIRST FLIGHT", 24, Palette.TextPrimary, TextAlignmentOptions.Left, 22f, 18f, 36f, 32f);
        hud.missionObjectiveText = CreateTopBandText("MissionObjective", missionCard.transform, "Navigate to Earth", 15, Palette.TextMuted, TextAlignmentOptions.TopLeft, 22f, 18f, 74f, 66f);
        hud.missionProgressFill = CreateBar("MissionProgress", missionCard.transform, Palette.AccentCyan,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 14f), new Vector2(-18f, 22f));

        // 2. Waypoint Marker
        var wpGo = new GameObject("WaypointMarker", typeof(RectTransform));
        wpGo.transform.SetParent(hudRoot.transform, false);
        var wpRt = wpGo.GetComponent<RectTransform>();
        wpRt.sizeDelta = new Vector2(180f, 84f);
        hud.waypointRoot = wpRt;

        var diamondGo = new GameObject("Diamond", typeof(RectTransform), typeof(Image));
        diamondGo.transform.SetParent(wpRt, false);
        diamondGo.GetComponent<RectTransform>().sizeDelta = new Vector2(24f, 24f);
        var dImg = diamondGo.GetComponent<Image>();
        dImg.sprite = _diamondSprite; dImg.color = Palette.AccentCyan; dImg.raycastTarget = false;
        hud.waypointDiamond = dImg;

        var arrowGo = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
        arrowGo.transform.SetParent(wpRt, false);
        var aRt = arrowGo.GetComponent<RectTransform>();
        aRt.sizeDelta = new Vector2(26f, 26f);
        var aImg = arrowGo.GetComponent<Image>();
        aImg.sprite = _arrowSprite; aImg.color = Palette.AccentAmber; aImg.raycastTarget = false;
        hud.waypointArrow = aRt;

        hud.waypointLabel = CreateAnchoredText("WaypointLabel", wpRt, "EARTH", 14, Palette.TextPrimary, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 28f), new Vector2(220f, 22f));
        hud.waypointDistText = CreateAnchoredText("WaypointDist", wpRt, "240 M", 13, Palette.AccentCyan, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(160f, 20f));

        // 3. Center Reticle
        var reticle = new GameObject("Reticle", typeof(RectTransform));
        reticle.transform.SetParent(hudRoot.transform, false);
        var rRt = reticle.GetComponent<RectTransform>();
        rRt.anchorMin = rRt.anchorMax = new Vector2(0.5f, 0.5f);
        rRt.sizeDelta = new Vector2(36f, 36f);
        Color retCol = new Color(Palette.TextPrimary.r, Palette.TextPrimary.g, Palette.TextPrimary.b, 0.45f);
        CreateTick(rRt, new Vector2(0f, 11f), new Vector2(2f, 7f), retCol);
        CreateTick(rRt, new Vector2(0f, -11f), new Vector2(2f, 7f), retCol);
        CreateTick(rRt, new Vector2(-11f, 0f), new Vector2(7f, 2f), retCol);
        CreateTick(rRt, new Vector2(11f, 0f), new Vector2(7f, 2f), retCol);

        // 4. Scan Progress Bar
        var scanRoot = CreateGlassPanel("ScanBar", hudRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -46f), new Vector2(270f, 38f));
        CreateTopBandText("ScanLbl", scanRoot.transform, "SCANNING TARGET...", 12, Palette.AccentCyan, TextAlignmentOptions.Center, 8f, 8f, 4f, 18f);
        hud.scanBarFill = CreateBar("ScanFill", scanRoot.transform, Palette.AccentCyan,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 7f), new Vector2(-10f, 13f));
        hud.scanBarRoot = scanRoot;
        scanRoot.SetActive(false);

        // 5. Contextual Prompt (cleanly beneath crosshair, above shuttle)
        var promptGo = CreateGlassPanel("ContextPrompt", hudRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -110f), new Vector2(600f, 44f));
        hud.promptText = CreateFillText("PromptText", promptGo.transform, "EARTH  |  [F] HOLD TO SCAN  |  [I] DATA", 16, Palette.TextPrimary, TextAlignmentOptions.Center, 12f, 4f);
        hud.promptPanel = promptGo;
        promptGo.SetActive(false);

        // 6. Orbit Hold Gauge & Beacon Signal Meter (top-right)
        var orbitGo = CreateGlassPanel("OrbitGauge", hudRoot.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-36f, -36f), new Vector2(340f, 74f));
        CreateAccentStrip(orbitGo.transform, Palette.SuccessGreen);
        hud.orbitGaugeText = CreateTopBandText("OrbitText", orbitGo.transform, "ORBIT LOCKED 0%", 15, Palette.TextPrimary, TextAlignmentOptions.Left, 20f, 14f, 12f, 26f);
        hud.orbitGaugeFill = CreateBar("OrbitFill", orbitGo.transform, Palette.SuccessGreen,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 14f), new Vector2(-16f, 24f));
        hud.orbitGaugeRoot = orbitGo;
        orbitGo.SetActive(false);

        var beaconGo = CreateGlassPanel("BeaconMeter", hudRoot.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-36f, -36f), new Vector2(340f, 74f));
        CreateAccentStrip(beaconGo.transform, Palette.AccentAmber);
        hud.beaconMeterText = CreateTopBandText("BeaconText", beaconGo.transform, "DISTRESS SIGNAL 0%", 15, Palette.AccentAmber, TextAlignmentOptions.Left, 20f, 14f, 12f, 26f);
        hud.beaconMeterFill = CreateBar("BeaconFill", beaconGo.transform, Palette.AccentAmber,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 14f), new Vector2(-16f, 24f));
        hud.beaconMeterRoot = beaconGo;
        beaconGo.SetActive(false);

        // 7. Toast Banner (top-center)
        var toastGo = CreateGlassPanel("ToastBanner", hudRoot.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -36f), new Vector2(580f, 98f));
        hud.toastAccentBar = CreateAccentStrip(toastGo.transform, Palette.SuccessGreen);
        hud.toastTitle = CreateTopBandText("ToastTitle", toastGo.transform, "MISSION COMPLETE", 19, Palette.TextPrimary, TextAlignmentOptions.Left, 22f, 18f, 12f, 28f);
        hud.toastSubtitle = CreateTopBandText("ToastSub", toastGo.transform, "", 14, Palette.TextMuted, TextAlignmentOptions.TopLeft, 22f, 18f, 44f, 44f);
        hud.toastGroup = toastGo.AddComponent<CanvasGroup>();
        hud.toastGroup.alpha = 0f;
        hud.toastGroup.blocksRaycasts = false;

        // 8. Bottom Telemetry Bar
        var telGo = CreateGlassPanel("TelemetryBar", hudRoot.transform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 24f), new Vector2(860f, 88f));
        hud.speedText = CreateAnchoredText("SpeedText", telGo.transform, "000 M/S", 28, Palette.TextPrimary, TextAlignmentOptions.Left,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(26f, 52f), new Vector2(210f, 38f));
        CreateAnchoredText("BoostLbl", telGo.transform, "BOOST FUEL", 13, Palette.TextMuted, TextAlignmentOptions.Left,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(245f, 60f), new Vector2(180f, 20f));
        hud.boostBarFill = CreateBar("BoostFill", telGo.transform, Palette.AccentCyan,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(245f, 34f), new Vector2(590f, 44f));

        var alignGo = CreatePanel("AutoAlignBadge", telGo.transform,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-210f, 32f), new Vector2(-24f, 68f),
            new Color(Palette.AccentAmber.r, Palette.AccentAmber.g, Palette.AccentAmber.b, 0.22f), false);
        CreateFillText("AlignText", alignGo.transform, "AUTO-ALIGN", 13, Palette.AccentAmber, TextAlignmentOptions.Center, 4f, 2f);
        hud.autoAlignBadge = alignGo;
        alignGo.SetActive(false);

        CreateAnchoredText("ControlsLegend", telGo.transform,
            "WASD / SPACE / CTRL: FLY   •   SHIFT: BOOST   •   T: AUTO-ALIGN   •   F: SCAN   •   I: DATA   •   O: ORBITS   •   ESC: PAUSE",
            11, Palette.TextMuted, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(820f, 18f));

        // Hidden by default in Edit Mode so TitleScreen renders cleanly without HUD overlap
        hudRoot.SetActive(false);
    }

    static void BuildPlanetDetails(Transform root, HudController hud)
    {
        var dim = CreateStretchPanel("PlanetDetailsPanel", root,
            new Color(Palette.VoidBlack.r, Palette.VoidBlack.g, Palette.VoidBlack.b, 0.72f), true);
        hud.detailsPanel = dim;

        var card = CreateGlassPanel("DossierCard", dim.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1080f, 620f));
        hud.detailAccentBar = CreateAccentStrip(card.transform, Palette.AccentCyan);

        var imgFrame = CreateGlassPanel("ImageFrame", card.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(36f, 0f), new Vector2(360f, 480f));
        var imgGo = new GameObject("PlanetImage", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(imgFrame.transform, false);
        var imgRt = imgGo.GetComponent<RectTransform>();
        imgRt.anchorMin = new Vector2(0.08f, 0.08f);
        imgRt.anchorMax = new Vector2(0.92f, 0.92f);
        imgRt.offsetMin = imgRt.offsetMax = Vector2.zero;
        var pImg = imgGo.GetComponent<Image>();
        pImg.preserveAspect = true;
        hud.detailPlanetImage = pImg;

        hud.detailNameText = CreateTopBandText("PlanetName", card.transform, "EARTH", 38, Palette.TextPrimary, TextAlignmentOptions.Left, 428f, 200f, 30f, 52f);
        CreateTopBandText("DossierSub", card.transform, "PLANETARY TELEMETRY DOSSIER", 14, Palette.AccentCyan, TextAlignmentOptions.Left, 428f, 40f, 86f, 24f);

        hud.detailCloseButton = CreateButton("CloseButton", card.transform, "CLOSE [I]",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-108f, -56f), new Vector2(140f, 44f), false);

        var scrollGo = CreateGlassPanel("DescScroll", card.transform,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        var sRt = scrollGo.GetComponent<RectTransform>();
        sRt.anchorMin = Vector2.zero; sRt.anchorMax = Vector2.one;
        sRt.offsetMin = new Vector2(428f, 36f);
        sRt.offsetMax = new Vector2(-36f, -124f);

        var scroll = scrollGo.AddComponent<ScrollRect>();
        scroll.horizontal = false;

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = new Vector2(18f, 14f);
        vpRt.offsetMax = new Vector2(-18f, -14f);
        viewport.GetComponent<Image>().color = Color.white;
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        var cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.offsetMin = new Vector2(0f, -500f);
        cRt.offsetMax = Vector2.zero;

        var descTxt = content.AddComponent<TextMeshProUGUI>();
        descTxt.font = _font;
        descTxt.fontSize = 19;
        descTxt.color = Palette.TextPrimary;
        descTxt.alignment = TextAlignmentOptions.TopLeft;
        descTxt.textWrappingMode = TextWrappingModes.Normal;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = vpRt;
        scroll.content = cRt;
        hud.detailDescText = descTxt;

        dim.SetActive(false);
    }

    static void BuildTitleScreen(Transform root, GameShellUI shell)
    {
        var panel = CreateStretchPanel("TitleScreen", root, Color.clear, false);
        shell.titlePanel = panel;

        var scrim = CreateStretchPanel("LeftScrim", panel.transform, Color.clear, false);

        CreateTopBandText("BrandTag", scrim.transform, "DEEP SPACE EXPLORATION", 16, Palette.AccentCyan, TextAlignmentOptions.Left,
            88f, 40f, 145f, 28f);
        var titleTmp = CreateTopBandText("GameTitle", scrim.transform, "SOLAR\nHORIZON", 74, Palette.TextPrimary, TextAlignmentOptions.TopLeft,
            84f, 40f, 185f, 175f);
        titleTmp.lineSpacing = -10f;
        CreateTopBandText("TitleSub", scrim.transform, "Chart all eight worlds, hold gas giant orbit, and recover the lost Voyager-IX beacon.",
            18, Palette.TextMuted, TextAlignmentOptions.TopLeft, 88f, 1120f, 378f, 90f);

        shell.continueButton = CreateButton("ContinueBtn", scrim.transform, "CONTINUE EXPEDITION",
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(258f, 330f), new Vector2(340f, 52f), true);
        shell.launchButton = CreateButton("LaunchBtn", scrim.transform, "LAUNCH EXPEDITION",
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(258f, 262f), new Vector2(340f, 52f), true);
        shell.titleSettingsButton = CreateButton("SettingsBtn", scrim.transform, "SETTINGS",
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(258f, 194f), new Vector2(340f, 50f), false);
        shell.titleQuitButton = CreateButton("QuitBtn", scrim.transform, "QUIT TO DESKTOP",
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(258f, 128f), new Vector2(340f, 50f), false);
    }

    static void BuildPauseScreen(Transform root, GameShellUI shell)
    {
        var dim = CreateStretchPanel("PausePanel", root,
            new Color(Palette.VoidBlack.r, Palette.VoidBlack.g, Palette.VoidBlack.b, 0.74f), true);
        shell.pausePanel = dim;

        var card = CreateGlassPanel("PauseCard", dim.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(440f, 470f));
        CreateAccentStrip(card.transform, Palette.AccentCyan);

        CreateTopBandText("PauseTitle", card.transform, "MISSION PAUSED", 28, Palette.TextPrimary, TextAlignmentOptions.Center,
            20f, 20f, 30f, 44f);

        shell.resumeButton = CreateButton("ResumeBtn", card.transform, "RESUME FLIGHT",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(320f, 50f), true);
        shell.restartButton = CreateButton("RestartBtn", card.transform, "RESTART EXPEDITION",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(320f, 50f), false);
        shell.pauseSettingsButton = CreateButton("PauseSettingsBtn", card.transform, "SETTINGS",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -255f), new Vector2(320f, 50f), false);
        shell.pauseMainMenuButton = CreateButton("MainMenuBtn", card.transform, "MAIN MENU",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(320f, 50f), false);
        shell.pauseQuitButton = CreateButton("PauseQuitBtn", card.transform, "QUIT GAME",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -385f), new Vector2(320f, 50f), false);

        dim.SetActive(false);
    }

    static void BuildSettingsScreen(Transform root, GameShellUI shell)
    {
        var dim = CreateStretchPanel("SettingsPanel", root,
            new Color(Palette.VoidBlack.r, Palette.VoidBlack.g, Palette.VoidBlack.b, 0.78f), true);
        shell.settingsPanel = dim;

        var card = CreateGlassPanel("SettingsCard", dim.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(620f, 648f));
        CreateAccentStrip(card.transform, Palette.AccentCyan);

        CreateTopBandText("SettingsTitle", card.transform, "SYSTEM SETTINGS", 28, Palette.TextPrimary, TextAlignmentOptions.Center,
            20f, 20f, 26f, 44f);

        shell.musicSlider = CreateSliderRow(card.transform, "MUSIC VOLUME", 110f, 0f, 1f, out shell.musicValueText);
        shell.sfxSlider = CreateSliderRow(card.transform, "SFX VOLUME", 170f, 0f, 1f, out shell.sfxValueText);
        shell.sensSlider = CreateSliderRow(card.transform, "MOUSE SENSITIVITY", 230f, 0.1f, 1.5f, out shell.sensValueText);

        shell.invertYToggle = CreateToggleRow(card.transform, "INVERT PITCH (Y-AXIS)", 290f);
        shell.orbitsToggle = CreateToggleRow(card.transform, "SHOW ORBIT LINES", 344f);
        shell.unlimitedBoostToggle = CreateToggleRow(card.transform, "UNLIMITED BOOST", 398f);

        CreateTopBandText("QualLbl", card.transform, "GRAPHICS QUALITY", 16, Palette.TextPrimary, TextAlignmentOptions.Left,
            44f, 280f, 446f, 34f);
        shell.qualityCycleButton = CreateButton("QualityBtn", card.transform, "PC",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -462f), new Vector2(220f, 40f), false);
        shell.qualityValueText = shell.qualityCycleButton.GetComponentInChildren<TextMeshProUGUI>();

        CreateTopBandText("CreatorTxt", card.transform, "Creator: Ahmed Abdelrazek Elsayed", 15, Palette.TextMuted, TextAlignmentOptions.Left,
            44f, 44f, 504f, 28f);

        shell.settingsBackButton = CreateButton("BackBtn", card.transform, "BACK",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(240f, 48f), true);

        dim.SetActive(false);
    }

    static void BuildVictoryScreen(Transform root, GameShellUI shell)
    {
        var dim = CreateStretchPanel("VictoryPanel", root,
            new Color(Palette.VoidBlack.r, Palette.VoidBlack.g, Palette.VoidBlack.b, 0.80f), true);
        shell.victoryPanel = dim;

        var card = CreateGlassPanel("VictoryCard", dim.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(640f, 460f));
        CreateAccentStrip(card.transform, Palette.SuccessGreen);

        CreateTopBandText("VicTag", card.transform, "SOLAR SYSTEM SURVEY COMPLETE", 15, Palette.SuccessGreen, TextAlignmentOptions.Center,
            24f, 24f, 26f, 24f);
        CreateTopBandText("VicTitle", card.transform, "EXPEDITION COMPLETE", 34, Palette.TextPrimary, TextAlignmentOptions.Center,
            24f, 24f, 56f, 48f);
        shell.victoryStatsText = CreateTopBandText("VicStats", card.transform, "", 20, Palette.TextMuted, TextAlignmentOptions.Center,
            44f, 44f, 130f, 140f);

        shell.freeRoamButton = CreateButton("FreeRoamBtn", card.transform, "CONTINUE FREE ROAM",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 136f), new Vector2(340f, 48f), true);
        shell.victoryRestartButton = CreateButton("VicRestartBtn", card.transform, "RESTART EXPEDITION",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-135f, 68f), new Vector2(240f, 46f), false);
        shell.victoryMenuButton = CreateButton("VicMenuBtn", card.transform, "MAIN MENU",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(135f, 68f), new Vector2(240f, 46f), false);

        dim.SetActive(false);
    }

    static CanvasGroup BuildFadeOverlay(Transform root)
    {
        var go = CreateStretchPanel("FadeOverlay", root, Palette.VoidBlack, false);
        var cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;
        return cg;
    }

    // --- UI Primitives ---

    static GameObject CreateStretchPanel(string name, Transform parent, Color color, bool raycast)
    {
        return CreatePanel(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color, raycast);
    }

    static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        var img = go.GetComponent<Image>();
        img.sprite = _flatSprite;
        img.color = color;
        img.raycastTarget = raycast;
        return go;
    }

    static GameObject CreateGlassPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        var img = go.GetComponent<Image>();
        img.sprite = _flatSprite;
        img.color = Palette.PanelBg;
        var ol = go.GetComponent<Outline>();
        ol.effectColor = Palette.PanelBorder;
        ol.effectDistance = new Vector2(1.5f, -1.5f);
        return go;
    }

    static Image CreateAccentStrip(Transform parent, Color color)
    {
        var go = CreatePanel("AccentStrip", parent, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(4f, 0f), color, false);
        return go.GetComponent<Image>();
    }

    static TextMeshProUGUI CreateTopBandText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align,
        float leftPad, float rightPad, float topOffset, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(leftPad, -(topOffset + height));
        rt.offsetMax = new Vector2(-rightPad, -topOffset);
        return ConfigureTmp(go, text, size, color, align);
    }

    static TextMeshProUGUI CreateFillText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, float padX, float padY)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
        return ConfigureTmp(go, text, size, color, align);
    }

    static TextMeshProUGUI CreateAnchoredText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return ConfigureTmp(go, text, size, color, align);
    }

    static TextMeshProUGUI ConfigureTmp(GameObject go, string text, float size, Color color, TextAlignmentOptions align)
    {
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = _font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.text = text;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Image CreateBar(string name, Transform parent, Color fillCol, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var bg = CreatePanel(name + "_BG", parent, anchorMin, anchorMax, offsetMin, offsetMax,
            new Color(Palette.VoidBlack.r, Palette.VoidBlack.g, Palette.VoidBlack.b, 0.85f), false);
        var fillGo = CreatePanel(name + "_Fill", bg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, fillCol, false);
        var fillImg = fillGo.GetComponent<Image>();
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 1f;
        return fillImg;
    }

    static void CreateTick(Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject("Tick", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = _flatSprite;
        img.color = color;
        img.raycastTarget = false;
    }

    static Button CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, bool primary)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var img = go.GetComponent<Image>();
        img.sprite = _flatSprite;
        img.color = primary
            ? new Color(Palette.AccentCyan.r, Palette.AccentCyan.g, Palette.AccentCyan.b, 0.22f)
            : Palette.PanelBg;

        var ol = go.GetComponent<Outline>();
        ol.effectColor = primary ? Palette.AccentCyan : Palette.PanelBorder;
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        var btn = go.GetComponent<Button>();
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.25f, 1.35f, 1.45f, 1f);
        cb.pressedColor = new Color(0.75f, 0.85f, 0.95f, 1f);
        btn.colors = cb;

        CreateFillText("Label", go.transform, label, 17, Palette.TextPrimary, TextAlignmentOptions.Center, 8f, 4f);
        return btn;
    }

    static Slider CreateSliderRow(Transform parent, string label, float topOffset, float min, float max, out TextMeshProUGUI valText)
    {
        CreateTopBandText(label + "_Lbl", parent, label, 15, Palette.TextPrimary, TextAlignmentOptions.Left,
            44f, 330f, topOffset - 12f, 28f);

        var sGo = new GameObject(label + "_Slider", typeof(RectTransform), typeof(Slider));
        sGo.transform.SetParent(parent, false);
        var sRt = sGo.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(1f, 1f); sRt.anchorMax = new Vector2(1f, 1f);
        sRt.anchoredPosition = new Vector2(-210f, -topOffset);
        sRt.sizeDelta = new Vector2(210f, 22f);

        CreatePanel("Background", sGo.transform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero, Palette.VoidBlack, false);
        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sGo.transform, false);
        var faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.3f); faRt.anchorMax = new Vector2(1f, 0.7f); faRt.offsetMin = faRt.offsetMax = Vector2.zero;
        var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.AccentCyan, false);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sGo.transform, false);
        var haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one; haRt.offsetMin = haRt.offsetMax = Vector2.zero;
        var handle = CreatePanel("Handle", handleArea.transform, Vector2.zero, Vector2.one, new Vector2(-8f, 0f), new Vector2(8f, 0f), Palette.TextPrimary, true);

        var slider = sGo.GetComponent<Slider>();
        slider.minValue = min; slider.maxValue = max;
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = handle.GetComponent<Image>();

        valText = CreateAnchoredText(label + "_Val", parent, "100%", 15, Palette.AccentCyan, TextAlignmentOptions.Right,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-38f, -topOffset), new Vector2(68f, 26f));
        return slider;
    }

    static Toggle CreateToggleRow(Transform parent, string label, float topOffset)
    {
        CreateTopBandText(label + "_Lbl", parent, label, 15, Palette.TextPrimary, TextAlignmentOptions.Left,
            44f, 130f, topOffset - 14f, 28f);

        var tGo = new GameObject(label + "_Toggle", typeof(RectTransform), typeof(Toggle));
        tGo.transform.SetParent(parent, false);
        var tRt = tGo.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(1f, 1f); tRt.anchorMax = new Vector2(1f, 1f);
        tRt.anchoredPosition = new Vector2(-56f, -topOffset);
        tRt.sizeDelta = new Vector2(32f, 32f);

        var bg = CreatePanel("Background", tGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.VoidBlack, true);
        bg.AddComponent<Outline>().effectColor = Palette.PanelBorder;
        var check = CreatePanel("Checkmark", bg.transform, new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.8f), Vector2.zero, Vector2.zero, Palette.AccentCyan, false);

        var toggle = tGo.GetComponent<Toggle>();
        toggle.targetGraphic = bg.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        return toggle;
    }

    static void EnsureSprites()
    {
        string uiDir = "Assets/_Project/UI";
        if (!AssetDatabase.IsValidFolder(uiDir)) AssetDatabase.CreateFolder("Assets/_Project", "UI");

        _flatSprite = CreateOrLoadSprite(uiDir + "/FlatWhite.png", 8, (x, y, s) => Color.white);
        _gradientSprite = CreateOrLoadSprite(uiDir + "/LeftGradient.png", 64, (x, y, s) =>
        {
            float t = x / (float)(s - 1);
            float a = Mathf.Pow(Mathf.Clamp01(1f - t * 1.18f), 1.8f);
            return new Color(1f, 1f, 1f, a);
        }, true);
        _diamondSprite = CreateOrLoadSprite(uiDir + "/Diamond.png", 32, (x, y, s) =>
        {
            float cx = Mathf.Abs(x - (s - 1) * 0.5f) / (s * 0.5f);
            float cy = Mathf.Abs(y - (s - 1) * 0.5f) / (s * 0.5f);
            float d = cx + cy;
            float a = (d <= 0.92f && d >= 0.62f) ? 1f : 0f;
            return new Color(1f, 1f, 1f, a);
        });
        _arrowSprite = CreateOrLoadSprite(uiDir + "/Arrow.png", 32, (x, y, s) =>
        {
            float nx = (x / (float)(s - 1)) * 2f - 1f;
            float ny = y / (float)(s - 1);
            bool inside = ny >= 0.15f && Mathf.Abs(nx) <= (1f - ny) * 0.95f;
            return inside ? Color.white : new Color(1f, 1f, 1f, 0f);
        });
    }

    static Sprite CreateOrLoadSprite(string path, int size, System.Func<int, int, int, Color> pixelFn, bool overwrite = false)
    {
        if (overwrite || !File.Exists(path))
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, pixelFn(x, y, size));
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single || imp.wrapMode != TextureWrapMode.Clamp))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.spritePixelsPerUnit = 100f;
            imp.SaveAndReimport();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
