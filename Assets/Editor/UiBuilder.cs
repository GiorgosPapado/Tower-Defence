using System.Linq;
using TMPro;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds the HUD, build bar, panels and end cards of the Main scene. Design rules: reference 1920x1080 (match 0.5),
/// an 8 px grid, Theme colours, one panel sprite. The bottom bar is at most 170 px tall so the lowest row of pads
/// stays uncovered with the camera of ArtAssembler.Light.
/// </summary>
public static class UiBuilder
{
    static Sprite fill, line, bar;

    static readonly Vector2 TopLeft = new Vector2(0f, 1f), Top = new Vector2(0.5f, 1f), TopRight = new Vector2(1f, 1f);
    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f), Right = new Vector2(1f, 0.5f), Left = new Vector2(0f, 0.5f);
    static readonly Vector2 BottomLeft = new Vector2(0f, 0f), Bottom = new Vector2(0.5f, 0f), BottomRight = new Vector2(1f, 0f);

    public static void Build(Shop shop, Paused paused, GameManager manager, WaveSpawner spawner,
        BuilderController ai, Material ghostOk, Material ghostNo, Material ringMaterial)
    {
        fill = UiSprites.Fill();
        line = UiSprites.Outline();
        bar = UiSprites.Bar();

        CanvasScaler scaler = CreateCanvas();
        GameObject canvasGo = scaler.gameObject;
        Transform ui = canvasGo.transform;
        var flow = canvasGo.AddComponent<SceneFlow>();
        flow.ai = ai;
        var sound = canvasGo.AddComponent<SoundControls>();

        Resources(ui);
        var controls = canvasGo.AddComponent<Toasts>();
        ToastCard(ui, controls);
        WaveCard(ui, spawner, controls);
        BuildBar cards = Cards(ui, shop, controls);
        TopControls(ui, paused, ai, out GameObject about);
        Inspector(ui, cards, controls, ghostOk, ghostNo, ringMaterial);

        string aiKey = ai != null ? "      B  AI" : "";   // campaign maps have no AI
        TMP_Text hint = Label(ui, "Hint", "1  2  3  select      Esc  cancel\nF  speed      P  pause" + aiKey + "\n"
            + "Wheel  zoom      Middle drag  pan\nH  hide HUD", 16,
            Theme.Muted, BottomLeft, new Vector2(24f, 24f), new Vector2(340f, 96f), TextAlignmentOptions.BottomLeft);
        hint.lineSpacing = 8f;
        canvasGo.AddComponent<PhotoMode>();

        // modal cards last, so they draw over the HUD
        if (about != null) AboutCard(about);
        PauseCard(ui, paused, scaler, flow, sound);
        manager.gameOverUI = EndCard(ui, "GameOverPanel", "BASE LOST", Theme.Danger, "Retry", spawner, flow);
        manager.winUI = EndCard(ui, "WinPanel", "BASE HELD", Theme.Teal, "Play again", spawner, flow);
        Finish(canvasGo);
    }

    // ---------- campaign extras (called after Build, only for campaign scenes) ----------

    /// <summary>
    /// Adds the turret panel and routes the Next-wave button through the early-call bonus. Classic scenes never call this,
    /// so Build and everything it makes stay as they were.
    /// </summary>
    public static void CampaignPanels(TurretUpgrades upgrades, CampaignShop shop, WaveCallBonus bonus, MapDefinition def, WaveSpawner spawner)
    {
        Transform ui = GameObject.Find("Canvas").transform;
        Toasts toasts = ui.GetComponent<Toasts>();

        Button next = ui.Find("Next wave").GetComponent<Button>();
        UnityEventTools.RemovePersistentListener(next.onClick, 0);   // the plain SkipCountdown of Build
        UnityEventTools.AddPersistentListener(next.onClick, new UnityAction(bonus.Call));
        bonus.toasts = toasts;
        bonus.label = next.GetComponentInChildren<TMP_Text>();

        Transform card = Card(ui, "TurretPanel", TopRight, new Vector2(-24f, -104f), new Vector2(336f, 380f));
        // the logic lives on its own always-active object: the card itself is hidden until a turret is picked
        var logic = new GameObject("TurretPanelLogic", typeof(RectTransform));
        logic.transform.SetParent(ui, false);
        var panel = logic.AddComponent<TurretPanel>();
        panel.upgrades = upgrades;
        panel.toasts = toasts;
        panel.root = card.gameObject;
        panel.title = Label(card, "Title", "Turret", 24, Theme.Text, TopLeft, new Vector2(20f, -14f), new Vector2(296f, 30f),
            TextAlignmentOptions.Left);
        panel.body = Label(card, "Body", "", 16, Theme.Muted, TopLeft, new Vector2(20f, -48f), new Vector2(296f, 96f),
            TextAlignmentOptions.TopLeft);   // TurretPanel writes short rows, never wrapped
        panel.weakness = Label(card, "Weakness", "", 15, Theme.Danger, TopLeft, new Vector2(20f, -146f), new Vector2(296f, 22f),
            TextAlignmentOptions.Left);

        panel.upgradeButton = Btn(card, "Upgrade", "Upgrade", Top, new Vector2(0f, -174f), new Vector2(296f, 46f), 20, Theme.Gold);
        panel.upgradeLabel = panel.upgradeButton.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(panel.upgradeButton.onClick, new UnityAction(panel.Upgrade));
        panel.repairButton = Btn(card, "Repair", "Repair", Top, new Vector2(0f, -226f), new Vector2(296f, 42f), 18, Theme.Teal);
        panel.repairLabel = panel.repairButton.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(panel.repairButton.onClick, new UnityAction(panel.Repair));
        panel.targetButton = Btn(card, "Target", "Target", Top, new Vector2(0f, -274f), new Vector2(296f, 42f), 20, Theme.Teal);
        panel.targetLabel = panel.targetButton.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(panel.targetButton.onClick, new UnityAction(panel.CycleTarget));
        panel.sellButton = Btn(card, "Sell", "Sell", Top, new Vector2(0f, -322f), new Vector2(296f, 40f), 18, Theme.Danger);
        panel.sellLabel = panel.sellButton.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(panel.sellButton.onClick, new UnityAction(panel.Sell));
        card.SetSiblingIndex(ui.Find("PausePanel").GetSiblingIndex());   // under the modal cards
        card.gameObject.SetActive(false);
        // the turret panel is the one stat block on a campaign map: the read-only card goes, the inspector keeps the ring
        Object.DestroyImmediate(ui.Find("TurretInfo").gameObject);
        var inspector = Object.FindFirstObjectByType<BoardInspector>();
        inspector.infoPanel = null;
        inspector.infoTitle = null;
        inspector.infoBody = null;
        inspector.bar = null;
        CampaignCards(ui, shop, toasts);
        NewCard(ui, def, shop);
        upgrades.ringTemplate = RingTemplate(ui);
        upgrades.healthTemplate = HealthTemplate(ui);
        upgrades.toasts = toasts;
        Slice(ui, def, spawner, upgrades, bonus);
        Dice(ui, spawner, upgrades, toasts);
        Finish(ui.gameObject);
    }

    // what the campaign's own cards say about each turret
    static (string name, string role, string use, Sprite icon, Color colour) Look(CampaignTurret kind)
    {
        switch (kind)
        {
            case CampaignTurret.Standard: return ("Standard", "Cheap, fast fire", "", UiSprites.Standard(), Theme.Standard);
            case CampaignTurret.Missile: return ("Missile", "Splash on groups", "", UiSprites.Missile(), Theme.Missile);
            case CampaignTurret.Laser: return ("Laser", "Beam that slows", "", UiSprites.Laser(), Theme.Laser);
            case CampaignTurret.Railgun:
                return ("Railgun", "One heavy shot", "One heavy shot at very long range. Strong on armour.", UiSprites.Railgun(), Theme.Railgun);
            case CampaignTurret.RepairStation:
                return ("Repair", "Heals turrets", "Heals finished turrets near it, all the time.", UiSprites.Repair(), Theme.Repair);
            case CampaignTurret.Frost:
                return ("Frost", "Slows all near", "Slows every robot near it.", UiSprites.Frost(), Theme.Frost);
            default: throw new System.ArgumentOutOfRangeException(nameof(kind), kind, "no card");
        }
    }

    const float CardWidth = 164f, CardPitch = 174f;

    // replaces the shared three-card bar: one card per turret the map offers. Up to three keep the classic cards.
    static void CampaignCards(Transform ui, CampaignShop shop, Toasts toasts)
    {
        Transform old = ui.Find("BuildBar");
        int at = old.GetSiblingIndex();
        Object.DestroyImmediate(old.gameObject);

        int count = shop.items.Length;
        bool wide = count <= 3;
        // the small cards sit in the middle of the space between the hint and the Next-wave button
        Transform holder = Rect(ui, "BuildBar", Bottom, new Vector2(wide ? 0f : 54f, 24f),
            new Vector2(wide ? 840f : count * CardPitch - (CardPitch - CardWidth), 144f));
        holder.SetSiblingIndex(at);
        var buildBar = holder.gameObject.AddComponent<CampaignBuildBar>();
        buildBar.shop = shop;
        buildBar.toasts = toasts;
        buildBar.cards = shop.items.Select((item, i) =>
        {
            var look = Look(item.kind);
            return wide
                ? TurretCard(holder, buildBar.Select, i, look.name, look.role, look.icon, look.colour, item.blueprint.cost)
                : SmallCard(holder, buildBar.Select, i, (i - (count - 1) / 2f) * CardPitch, look.name, look.role, look.icon, look.colour,
                    item.blueprint.cost);
        }).ToArray();
        if (!wide)
        {
            var hint = ui.Find("Hint").GetComponent<TMP_Text>();
            hint.text = hint.text.Replace("1  2  3  select", "1 - " + count + "  select");
        }
    }

    static BuildBar.Card SmallCard(Transform holder, UnityAction<int> select, int index, float x, string name, string role, Sprite icon,
        Color colour, int cost)
    {
        var size = new Vector2(CardWidth, 144f);
        Button button = Btn(holder, name, "", Middle, new Vector2(x, 0f), size, 20, colour);
        UnityEventTools.AddIntPersistentListener(button.onClick, select, index);
        var card = new BuildBar.Card { frame = button.transform.Find("Frame").GetComponent<Image>() };
        var body = Rect(button.transform, "Body", Middle, Vector2.zero, size);
        card.body = body.gameObject.AddComponent<CanvasGroup>();
        card.body.blocksRaycasts = false;
        card.icon = Icon(body, icon, colour, TopLeft, new Vector2(12f, -12f), 44f);
        Label(body, "Name", name.ToUpperInvariant(), 19, Theme.Text, TopLeft, new Vector2(12f, -60f), new Vector2(144f, 24f),
            TextAlignmentOptions.Left).characterSpacing = 4f;
        Label(body, "Role", role, 15, Theme.Muted, TopLeft, new Vector2(12f, -84f), new Vector2(146f, 20f), TextAlignmentOptions.Left);
        card.cost = Label(body, "Cost", "$" + cost, 24, Theme.Gold, BottomRight, new Vector2(-12f, 8f), new Vector2(100f, 30f),
            TextAlignmentOptions.Right);
        Picture(body, "KeyBox", line, Theme.Line, TopRight, new Vector2(-12f, -12f), new Vector2(30f, 30f));
        Label(body, "Key", (index + 1).ToString(), 17, Theme.Muted, TopRight, new Vector2(-12f, -12f), new Vector2(30f, 30f),
            TextAlignmentOptions.Center);
        return card;
    }

    // at map start: the turrets seen here first, with what they are good at and what beats them
    static void NewCard(Transform ui, MapDefinition def, CampaignShop shop)
    {
        CampaignTurret[] fresh = MapUnlocks.NewOn(def.id).ToArray();
        if (fresh.Length == 0) return;
        const float row = 76f;
        Transform card = Card(ui, "NewTurrets", Top, new Vector2(0f, -196f), new Vector2(560f, 60f + fresh.Length * row));
        var logic = card.gameObject.AddComponent<NewTurretCard>();
        Label(card, "Title", "NEW ON THIS MAP", 20, Theme.Gold, TopLeft, new Vector2(20f, -14f), new Vector2(400f, 28f),
            TextAlignmentOptions.Left).characterSpacing = 6f;
        Button close = Btn(card, "Close", "Got it", TopRight, new Vector2(-12f, -10f), new Vector2(96f, 36f), 18, Theme.Teal);
        UnityEventTools.AddPersistentListener(close.onClick, new UnityAction(logic.Dismiss));
        for (int i = 0; i < fresh.Length; i++)
        {
            var look = Look(fresh[i]);
            float y = -56f - i * row;
            Icon(card, look.icon, look.colour, TopLeft, new Vector2(20f, y - 8f), 48f);
            Label(card, "Name " + fresh[i], TurretStats.For(fresh[i]).Name + "  $" + shop.Blueprint(fresh[i]).cost, 19, Theme.Text, TopLeft,
                new Vector2(84f, y), new Vector2(456f, 24f), TextAlignmentOptions.Left);
            Label(card, "Use " + fresh[i], look.use, 16, Theme.Muted, TopLeft, new Vector2(84f, y - 24f), new Vector2(456f, 22f),
                TextAlignmentOptions.Left);
            Label(card, "Weakness " + fresh[i], TurretWeakness.For(fresh[i]), 16, Theme.Danger, TopLeft, new Vector2(84f, y - 45f),
                new Vector2(456f, 22f), TextAlignmentOptions.Left);
        }
        card.SetSiblingIndex(ui.Find("PausePanel").GetSiblingIndex());   // under the modal cards
    }

    // the wave die: a card under the credits, and the run seed on both end cards
    static void Dice(Transform ui, WaveSpawner spawner, TurretUpgrades upgrades, Toasts toasts)
    {
        Transform card = Card(ui, "DiceCard", TopLeft, new Vector2(24f, -112f), new Vector2(312f, 188f));
        var panel = spawner.gameObject.AddComponent<DicePanel>();
        panel.spawner = spawner;
        panel.upgrades = upgrades;
        panel.toasts = toasts;
        panel.root = card.gameObject;
        panel.faces = Enumerable.Range(1, RunRandom.Faces).Select(UiSprites.Die).ToArray();
        panel.die = Picture(card, "Die", panel.faces[0], Theme.Teal, TopLeft, new Vector2(16f, -14f), new Vector2(56f, 56f));
        panel.title = Label(card, "Title", "", 20, Theme.Text, TopLeft, new Vector2(84f, -14f), new Vector2(216f, 56f),
            TextAlignmentOptions.Left);
        panel.body = Label(card, "Body", "", 16, Theme.Muted, TopLeft, new Vector2(16f, -80f), new Vector2(280f, 48f),
            TextAlignmentOptions.TopLeft);
        panel.rerollButton = Btn(card, "Reroll", "Reroll $" + WaveDice.RerollCost, BottomLeft, new Vector2(16f, 12f),
            new Vector2(164f, 40f), 18, Theme.Gold);
        UnityEventTools.AddPersistentListener(panel.rerollButton.onClick, new UnityAction(panel.Reroll));
        panel.keepButton = Btn(card, "Keep", "Keep", BottomRight, new Vector2(-16f, 12f), new Vector2(108f, 40f), 18, Theme.Teal);
        UnityEventTools.AddPersistentListener(panel.keepButton.onClick, new UnityAction(panel.Keep));
        card.SetSiblingIndex(ui.Find("PausePanel").GetSiblingIndex());
        card.gameObject.SetActive(false);

        foreach (string end in new[] { "GameOverPanel", "WinPanel" })
        {
            Transform shade = ui.Find(end);
            var seed = shade.gameObject.AddComponent<RunSeedLabel>();
            seed.label = Label(shade.Find("Card"), "Seed", "", 16, Theme.Muted, Top, new Vector2(0f, -312f),
                new Vector2(400f, 22f), TextAlignmentOptions.Center);
        }
    }

    // hidden template of the build/upgrade timer; Construction copies it over a busy turret
    static ProgressRing RingTemplate(Transform ui)
    {
        Sprite ring = UiSprites.Ring();
        Image track = Picture(ui, "ProgressRing", ring, Theme.Panel, Vector2.zero, Vector2.zero, new Vector2(64f, 64f));
        track.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        Image done = Picture(track.transform, "Fill", ring, Theme.Gold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
        done.type = Image.Type.Filled;
        done.fillMethod = Image.FillMethod.Radial360;
        done.fillOrigin = (int)Image.Origin360.Top;
        var item = track.gameObject.AddComponent<ProgressRing>();
        item.fill = done;
        item.label = Label(track.transform, "Seconds", "", 18, Theme.Text, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(64f, 32f), TextAlignmentOptions.Center);
        track.transform.SetSiblingIndex(0);   // under every panel
        track.gameObject.SetActive(false);
        return item;
    }

    // hidden template of the health bar; Construction copies it over a damaged turret
    static TurretHealth HealthTemplate(Transform ui)
    {
        Image back = Picture(ui, "TurretHealthBar", bar, Theme.Panel, Vector2.zero, Vector2.zero, new Vector2(72f, 12f));
        back.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        Image done = Picture(back.transform, "Fill", bar, Theme.Teal, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 8f));
        done.type = Image.Type.Filled;
        done.fillMethod = Image.FillMethod.Horizontal;
        var item = back.gameObject.AddComponent<TurretHealth>();
        item.fill = done;
        back.transform.SetSiblingIndex(0);
        back.gameObject.SetActive(false);
        return item;
    }

    // first wave waits, spawn preview, tutorial, stars with "Next map", play log
    static void Slice(Transform ui, MapDefinition def, WaveSpawner spawner, TurretUpgrades upgrades, WaveCallBonus bonus)
    {
        GameObject master = spawner.gameObject;
        var wavePanel = ui.Find("WaveCard").GetComponent<WavePanel>();
        var gate = master.AddComponent<FirstWaveGate>();
        gate.spawner = spawner;
        gate.panel = wavePanel;
        var log = master.AddComponent<PlayLog>();
        log.spawner = spawner;
        log.upgrades = upgrades;
        log.bonus = bonus;

        if (def.routes.Length > 1)
        {
            var preview = master.AddComponent<RoutePreview>();
            preview.spawner = spawner;
            preview.panel = wavePanel;
            preview.markers = def.routes.Select(r =>
            {
                var label = new GameObject("SpawnLabel " + r.name).AddComponent<TextMeshPro>();
                label.transform.position = MapDefinition.CellPos(r.corners[0], 3.6f);
                label.text = r.name.ToUpperInvariant();
                label.fontSize = 9f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = Theme.Muted;
                label.gameObject.AddComponent<Billboard>();
                return (TMP_Text)label;
            }).ToArray();
            wavePanel.preview.enableAutoSizing = true;
            wavePanel.preview.fontSizeMin = 12f;
            wavePanel.preview.fontSizeMax = 18f;
        }

        Transform tip = Card(ui, "Tutorial", Top, new Vector2(0f, -124f), new Vector2(760f, 56f));
        var logic = new GameObject("TutorialLogic", typeof(RectTransform));
        logic.transform.SetParent(ui, false);
        var tutorial = logic.AddComponent<Tutorial>();
        tutorial.upgrades = upgrades;
        tutorial.bonus = bonus;
        tutorial.root = tip.gameObject;
        tutorial.text = Label(tip, "Text", "", 18, Theme.Text, Left, new Vector2(20f, 0f), new Vector2(620f, 44f),
            TextAlignmentOptions.Left);
        tutorial.text.textWrappingMode = TextWrappingModes.Normal;
        Button skip = Btn(tip, "Skip", "Skip", Right, new Vector2(-10f, 0f), new Vector2(96f, 40f), 18, Theme.Teal);
        UnityEventTools.AddPersistentListener(skip.onClick, new UnityAction(tutorial.Skip));
        tip.SetSiblingIndex(ui.Find("PausePanel").GetSiblingIndex());

        EndSlice(ui, def);
    }

    static void EndSlice(Transform ui, MapDefinition def)
    {
        Transform shade = ui.Find("WinPanel");
        Transform card = shade.Find("Card");
        var size = new Vector2(560f, 580f);
        var grow = size - ((RectTransform)card).sizeDelta;
        ((RectTransform)card).sizeDelta = size;
        if (card.Find("Frame") is RectTransform frame) frame.sizeDelta += grow;

        var end = shade.gameObject.AddComponent<CampaignEndCard>();
        end.mapId = def.id;
        end.label = Label(card, "StarsText", "", 22, Theme.Muted, Top, new Vector2(0f, -336f), new Vector2(400f, 30f),
            TextAlignmentOptions.Center);
        end.pips = new Image[StarRating.Max];
        for (int i = 0; i < StarRating.Max; i++)
        {
            end.pips[i] = Picture(card, "Star" + i, bar, Theme.Raised, Top, new Vector2((i - 1) * 56f, -374f), new Vector2(30f, 30f));
            var rt = end.pips[i].rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((i - 1) * 56f, -390f);
            rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        Button next = Btn(card, "NextMap", "Next map", Bottom, new Vector2(0f, 108f), new Vector2(448f, 56f), 24, Theme.Gold);
        UnityEventTools.AddPersistentListener(next.onClick, new UnityAction(end.NextMap));
        end.nextButton = next.gameObject;
    }

    // ---------- title screen ----------

    public static void Title(string credits)
    {
        fill = UiSprites.Fill();
        line = UiSprites.Outline();
        bar = UiSprites.Bar();
        CanvasScaler scaler = CreateCanvas();
        Transform ui = scaler.transform;
        var flow = scaler.gameObject.AddComponent<SceneFlow>();
        var sound = scaler.gameObject.AddComponent<SoundControls>();
        scaler.gameObject.AddComponent<UiOptions>().scaler = scaler;

        Transform card = Card(ui, "Menu", Left, new Vector2(96f, 0f), new Vector2(480f, 704f));
        Label(card, "Title", "AMAZEFRONT", 54, Theme.Text, Top, new Vector2(0f, -48f), new Vector2(456f, 88f),
            TextAlignmentOptions.Center).characterSpacing = 6f;
        Label(card, "Subtitle", "TOWER DEFENCE", 20, Theme.Muted, Top, new Vector2(0f, -128f), new Vector2(440f, 28f),
            TextAlignmentOptions.Center).characterSpacing = 24f;
        Picture(card, "Accent", bar, Theme.Gold, Top, new Vector2(0f, -172f), new Vector2(64f, 4f));

        Transform maps = Modal(ui, "CampaignPanel", "CAMPAIGN", Theme.Gold, new Vector2(640f, 440f));
        Button first = Btn(maps, "Map1", "Map 1: one road", Top, new Vector2(0f, -128f), new Vector2(448f, 80f), 28, Theme.Gold);
        UnityEventTools.AddStringPersistentListener(first.onClick, flow.PlayMap, "Map1");
        Button second = Btn(maps, "Map2", "Map 2: two spawns", Top, new Vector2(0f, -224f), new Vector2(448f, 80f), 28, Theme.Gold);
        UnityEventTools.AddStringPersistentListener(second.onClick, flow.PlayMap, "Map2");
        Button back = Btn(maps, "Close", "Back", Bottom, new Vector2(0f, 24f), new Vector2(200f, 56f), 22, Theme.Teal);
        UnityEventTools.AddBoolPersistentListener(back.onClick, maps.parent.gameObject.SetActive, false);

        Button campaign = Btn(card, "Campaign", "Campaign", Top, new Vector2(0f, -208f), new Vector2(384f, 80f), 32, Theme.Gold);
        UnityEventTools.AddBoolPersistentListener(campaign.onClick, maps.parent.gameObject.SetActive, true);
        Button play = Btn(card, "Play", "Training: the classic map", Top, new Vector2(0f, -304f), new Vector2(384f, 64f), 22,
            Theme.Teal);
        UnityEventTools.AddPersistentListener(play.onClick, new UnityAction(flow.Play));
        var note = Label(card, "TrainingNote", "Easy. The map the AI learned on.", 17, Theme.Muted, Top,
            new Vector2(0f, -372f), new Vector2(440f, 24f), TextAlignmentOptions.Center);
        Button watch = Btn(card, "Watch", "Watch the AI play", Top, new Vector2(0f, -404f), new Vector2(384f, 56f), 22, Theme.Teal);
        UnityEventTools.AddPersistentListener(watch.onClick, new UnityAction(flow.WatchAi));

        Transform how = Modal(ui, "HowToPanel", "HOW TO PLAY", Theme.Teal, new Vector2(800f, 640f));
        Body(how, "Hold your base through every wave. Every robot that reaches the exit costs one life.\n\n"
            + "Pick a turret (1, 2, 3 or the cards) and click a pad beside the road. Robots you destroy pay for more. "
            + "In the campaign, click a turret to upgrade or sell it, and call waves early for a bonus.\n\n"
            + "Standard: cheap, fast fire.\nMissile: splash damage on groups.\nLaser: a beam that slows.\n"
            + "Armoured robots shrug off small hits.\n\n"
            + "Esc cancel, F speed, P pause, M mute, H hides the HUD.\nWheel zooms, middle drag or WASD pans.", 456f);
        Button howButton = Open(card, "How", "How to play", new Vector2(-98f, -476f), 188f, how);
        Transform creditCard = Modal(ui, "CreditsPanel", "CREDITS", Theme.Teal, new Vector2(800f, 640f));
        Body(creditCard, credits, 432f);
        Button creditButton = Open(card, "Credits", "Credits", new Vector2(98f, -476f), 188f, creditCard);

        SoundRow(card, sound, -548f, 384f);
        Button quit = Btn(card, "Quit", "Quit", Top, new Vector2(0f, -620f), new Vector2(384f, 56f), 20, Theme.Danger);
        UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(flow.Quit));
        quit.gameObject.AddComponent<DesktopOnly>().shrinkParentBy = 72f;

        // a build without the classic map (the portal) has no Training and no AI: the menu closes up
        var menu = scaler.gameObject.AddComponent<TitleMenu>();
        menu.classicOnly = new[] { play.gameObject, note.gameObject, watch.gameObject };
        menu.below = new[] { (RectTransform)howButton.transform, (RectTransform)creditButton.transform,
            (RectTransform)card.Find("Mute"), (RectTransform)card.Find("Volume"), (RectTransform)quit.transform };
        menu.card = (RectTransform)card;
        menu.shift = 172f;
        maps.parent.SetAsLastSibling();
        how.parent.SetAsLastSibling();
        creditCard.parent.SetAsLastSibling();
        Finish(scaler.gameObject);
    }

    static void Body(Transform card, string text, float height)
    {
        var body = Label(card, "Body", text, 20, Theme.Muted, Top, new Vector2(0f, -124f), new Vector2(704f, height),
            TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        Button close = Btn(card, "Close", "Close", Bottom, new Vector2(0f, 24f), new Vector2(200f, 56f), 22, Theme.Teal);
        UnityEventTools.AddBoolPersistentListener(close.onClick, card.parent.gameObject.SetActive, false);
    }

    static Button Open(Transform menu, string name, string text, Vector2 pos, float width, Transform modal)
    {
        Button button = Btn(menu, name, text, Top, pos, new Vector2(width, 56f), 20, Theme.Teal);
        UnityEventTools.AddBoolPersistentListener(button.onClick, modal.parent.gameObject.SetActive, true);
        return button;
    }

    static CanvasScaler CreateCanvas()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return scaler;
    }

    static void Finish(GameObject canvasGo)
    {
        foreach (Transform t in canvasGo.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = LayerMask.NameToLayer("UI");
        // keys belong to the game, not to UI focus
        foreach (Button b in canvasGo.GetComponentsInChildren<Button>(true))
            b.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    // ---------- HUD ----------

    static void Resources(Transform ui)
    {
        Transform card = Card(ui, "Resources", TopLeft, new Vector2(24f, -16f), new Vector2(360f, 88f));
        Icon(card, UiSprites.Coin(), Theme.Gold, Left, new Vector2(20f, 0f), 40f);
        Caption(card, "CREDITS", Left, new Vector2(72f, 20f), 130f);
        var money = Label(card, "Money", "$500", 32, Theme.Gold, Left, new Vector2(72f, -10f), new Vector2(130f, 40f),
            TextAlignmentOptions.Left);
        money.gameObject.AddComponent<MoneyUI>().moneyText = money;

        Icon(card, UiSprites.Heart(), Theme.Danger, Left, new Vector2(208f, 0f), 36f);
        Caption(card, "BASE", Left, new Vector2(256f, 20f), 96f);
        var lives = Label(card, "Lives", "10 LIVES", 22, Theme.Text, Left, new Vector2(256f, -10f), new Vector2(100f, 40f),
            TextAlignmentOptions.Left);
        lives.gameObject.AddComponent<LifeUI>().livesText = lives;
    }

    static void WaveCard(Transform ui, WaveSpawner spawner, Toasts toasts)
    {
        Transform card = Card(ui, "WaveCard", Top, new Vector2(0f, -16f), new Vector2(520f, 96f));
        var title = Label(card, "Wave", "WAVE 1", 26, Theme.Text, TopLeft, new Vector2(20f, -10f), new Vector2(260f, 32f),
            TextAlignmentOptions.Left);
        title.characterSpacing = 6f;
        var hud = title.gameObject.AddComponent<WaveHUD>();
        hud.text = title;
        hud.spawner = spawner;

        var panel = card.gameObject.AddComponent<WavePanel>();
        panel.spawner = spawner;
        panel.toasts = toasts;
        panel.status = Label(card, "Status", "NEXT IN 2s", 18, Theme.Muted, TopRight, new Vector2(-20f, -14f),
            new Vector2(200f, 24f), TextAlignmentOptions.Right);
        Picture(card, "Track", bar, Theme.Raised, TopLeft, new Vector2(20f, -48f), new Vector2(480f, 6f));
        panel.countdown = Picture(card, "Countdown", bar, Theme.Gold, TopLeft, new Vector2(20f, -48f), new Vector2(480f, 6f));
        panel.countdown.type = Image.Type.Filled;
        panel.countdown.fillMethod = Image.FillMethod.Horizontal;
        panel.preview = Label(card, "Preview", "Next:  6 Grunt", 18, Theme.Muted, TopLeft, new Vector2(20f, -62f),
            new Vector2(480f, 24f), TextAlignmentOptions.Left);

        Button next = Btn(ui, "Next wave", "Next wave", BottomRight, new Vector2(-24f, 24f), new Vector2(232f, 64f), 24, Theme.Gold);
        UnityEventTools.AddPersistentListener(next.onClick, new UnityAction(spawner.SkipCountdown));
        panel.next = next;
    }

    static void ToastCard(Transform ui, Toasts toasts)
    {
        Transform card = Card(ui, "Toast", Bottom, new Vector2(0f, 180f), new Vector2(760f, 44f));
        toasts.group = card.gameObject.AddComponent<CanvasGroup>();
        toasts.group.alpha = 0f;
        toasts.group.blocksRaycasts = false;
        toasts.accent = Picture(card, "Accent", bar, Theme.Danger, Left, new Vector2(10f, 0f), new Vector2(4f, 24f));
        toasts.text = Label(card, "Message", "", 19, Theme.Text, Middle, Vector2.zero, new Vector2(712f, 36f),
            TextAlignmentOptions.Center);
    }

    static BuildBar Cards(Transform ui, Shop shop, Toasts toasts)
    {
        var holder = Rect(ui, "BuildBar", Bottom, new Vector2(0f, 24f), new Vector2(840f, 144f));
        var buildBar = holder.gameObject.AddComponent<BuildBar>();
        buildBar.shop = shop;
        buildBar.toasts = toasts;
        buildBar.cards = new[]
        {
            TurretCard(holder, buildBar.Select, 0, "Standard", "Cheap, fast fire", UiSprites.Standard(), Theme.Standard, shop.standardTurret.cost),
            TurretCard(holder, buildBar.Select, 1, "Missile", "Splash on groups", UiSprites.Missile(), Theme.Missile, shop.missileLauncher.cost),
            TurretCard(holder, buildBar.Select, 2, "Laser", "Beam that slows", UiSprites.Laser(), Theme.Laser, shop.LaserLauncher.cost),
        };
        return buildBar;
    }

    static BuildBar.Card TurretCard(Transform holder, UnityAction<int> select, int index, string name, string role, Sprite icon,
        Color colour, int cost)
    {
        Button button = Btn(holder, name, "", Middle, new Vector2((index - 1) * 280f, 0f), new Vector2(264f, 144f), 20, colour);
        UnityEventTools.AddIntPersistentListener(button.onClick, select, index);
        var card = new BuildBar.Card { frame = button.transform.Find("Frame").GetComponent<Image>() };
        var body = Rect(button.transform, "Body", Middle, Vector2.zero, new Vector2(264f, 144f));
        card.body = body.gameObject.AddComponent<CanvasGroup>();
        card.body.blocksRaycasts = false;
        card.icon = Icon(body, icon, colour, TopLeft, new Vector2(16f, -20f), 64f);
        Label(body, "Name", name.ToUpperInvariant(), 24, Theme.Text, TopLeft, new Vector2(96f, -20f), new Vector2(152f, 30f),
            TextAlignmentOptions.Left).characterSpacing = 4f;
        Label(body, "Role", role, 17, Theme.Muted, TopLeft, new Vector2(96f, -54f), new Vector2(160f, 24f),
            TextAlignmentOptions.Left);
        card.cost = Label(body, "Cost", "$" + cost, 30, Theme.Gold, BottomRight, new Vector2(-16f, 14f), new Vector2(120f, 36f),
            TextAlignmentOptions.Right);
        Picture(body, "KeyBox", line, Theme.Line, BottomLeft, new Vector2(16f, 16f), new Vector2(32f, 32f));
        Label(body, "Key", (index + 1).ToString(), 18, Theme.Muted, BottomLeft, new Vector2(16f, 16f), new Vector2(32f, 32f),
            TextAlignmentOptions.Center);
        return card;
    }

    static void TopControls(Transform ui, Paused paused, BuilderController ai, out GameObject about)
    {
        Transform card = Card(ui, "Controls", TopRight, new Vector2(-24f, -16f), new Vector2(ai != null ? 360f : 164f, 72f));
        Button speed = Btn(card, "Speed", "1x", Left, new Vector2(12f, 0f), new Vector2(72f, 48f), 22, Theme.Teal);
        var control = speed.gameObject.AddComponent<SpeedControl>();
        control.label = speed.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(speed.onClick, new UnityAction(control.Toggle));

        Button pause = Btn(card, "Pause", "", Left, new Vector2(92f, 0f), new Vector2(56f, 48f), 20, Theme.Teal);
        Icon(pause.transform, UiSprites.Pause(), Theme.Text, Middle, Vector2.zero, 24f);
        UnityEventTools.AddPersistentListener(pause.onClick, new UnityAction(paused.Toggle));

        about = null;
        if (ai == null) return;   // campaign maps: no AI button and no AI explanation

        Button toggle = Btn(card, "AI", "AI: OFF", Left, new Vector2(156f, 0f), new Vector2(136f, 48f), 20, Theme.Teal);
        ai.labelText = toggle.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(toggle.onClick, new UnityAction(ai.Toggle));

        about = Modal(ui, "AboutPanel", "ABOUT THE AI", Theme.Teal, new Vector2(720f, 400f)).gameObject;
        Button help = Btn(card, "About", "?", Left, new Vector2(300f, 0f), new Vector2(48f, 48f), 24, Theme.Teal);
        UnityEventTools.AddBoolPersistentListener(help.onClick, about.transform.parent.gameObject.SetActive, true);
    }

    static void Inspector(Transform ui, BuildBar cards, Toasts toasts, Material ghostOk, Material ghostNo, Material ringMaterial)
    {
        var inspector = new GameObject("BoardInspector").AddComponent<BoardInspector>();
        inspector.bar = cards;
        inspector.toasts = toasts;
        inspector.ghostAllowed = ghostOk;
        inspector.ghostDenied = ghostNo;
        var ring = inspector.gameObject.AddComponent<LineRenderer>();
        ring.loop = true;
        ring.useWorldSpace = true;
        ring.widthMultiplier = 0.12f;
        ring.sharedMaterial = ringMaterial;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ring.enabled = false;
        inspector.ring = ring;

        Transform card = Card(ui, "TurretInfo", Right, new Vector2(-24f, 0f), new Vector2(336f, 280f));
        inspector.infoPanel = card.gameObject;
        inspector.infoTitle = Label(card, "Title", "Turret", 26, Theme.Text, TopLeft, new Vector2(20f, -16f),
            new Vector2(296f, 32f), TextAlignmentOptions.Left);
        inspector.infoBody = Label(card, "Body", "", 18, Theme.Muted, TopLeft, new Vector2(20f, -60f), new Vector2(296f, 204f),
            TextAlignmentOptions.TopLeft);
        inspector.infoBody.textWrappingMode = TextWrappingModes.Normal;
        inspector.infoBody.lineSpacing = 12f;
        card.gameObject.SetActive(false);
    }

    // ---------- modal cards ----------

    // A dimmed full-screen layer (named 'name') holding a centred card; returns the card.
    static Transform Modal(Transform ui, string name, string title, Color accent, Vector2 size)
    {
        var shade = new GameObject(name, typeof(RectTransform), typeof(Image));
        shade.transform.SetParent(ui, false);
        var rt = shade.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        shade.GetComponent<Image>().color = new Color(0.008f, 0.012f, 0.02f, 0.78f);

        Transform card = Card(shade.transform, "Card", Middle, Vector2.zero, size);
        Picture(card, "Accent", bar, accent, Top, new Vector2(0f, -24f), new Vector2(64f, 4f));
        Label(card, "Title", title, 44, Theme.Text, Top, new Vector2(0f, -44f), new Vector2(size.x - 48f, 56f),
            TextAlignmentOptions.Center).characterSpacing = 10f;
        shade.SetActive(false);
        return card;
    }

    static void AboutCard(GameObject card)
    {
        // made early so the "?" button could be wired; moved on top of the HUD here
        Transform shade = card.transform.parent;
        shade.SetAsLastSibling();
        var body = Label(card.transform, "Body", "A small neural network learned where and what to build by playing "
            + "this game many times in simulation.\n\nIt sees the board, the wave and your money, and uses the same "
            + "turrets at the same prices as you.\n\nSwitch it on at any time (B) and watch it play.", 22, Theme.Muted, Top,
            new Vector2(0f, -124f), new Vector2(624f, 180f), TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        Button close = Btn(card.transform, "Close", "Close", Bottom, new Vector2(0f, 24f), new Vector2(200f, 56f), 22, Theme.Teal);
        UnityEventTools.AddBoolPersistentListener(close.onClick, shade.gameObject.SetActive, false);
    }

    static void SoundRow(Transform card, SoundControls sound, float y, float width)
    {
        float half = (width - 8f) / 2f;
        Button mute = Btn(card, "Mute", "Sound: On", Top, new Vector2(-(half + 8f) / 2f, y), new Vector2(half, 56f), 20, Theme.Teal);
        UnityEventTools.AddPersistentListener(mute.onClick, new UnityAction(sound.ToggleMute));
        Button volume = Btn(card, "Volume", "Volume: 75%", Top, new Vector2((half + 8f) / 2f, y), new Vector2(half, 56f), 20,
            Theme.Teal);
        UnityEventTools.AddPersistentListener(volume.onClick, new UnityAction(sound.CycleVolume));
        // the pause card and the title screen are in different scenes, so each has one pair of labels
        sound.muteLabel = mute.GetComponentInChildren<TMP_Text>();
        sound.volumeLabel = volume.GetComponentInChildren<TMP_Text>();
    }

    static void PauseCard(Transform ui, Paused paused, CanvasScaler scaler, SceneFlow flow, SoundControls sound)
    {
        Transform card = Modal(ui, "PausePanel", "PAUSED", Theme.Gold, new Vector2(480f, 528f));
        var options = scaler.gameObject.AddComponent<UiOptions>();
        options.scaler = scaler;
        Button resume = Btn(card, "Resume", "Resume", Top, new Vector2(0f, -128f), new Vector2(360f, 64f), 26, Theme.Gold);
        UnityEventTools.AddPersistentListener(resume.onClick, new UnityAction(paused.Toggle));
        Button motion = Btn(card, "Motion", "Reduced motion: Off", Top, new Vector2(0f, -216f), new Vector2(360f, 56f), 20, Theme.Teal);
        UnityEventTools.AddPersistentListener(motion.onClick, new UnityAction(options.ToggleMotion));
        options.motionLabel = motion.GetComponentInChildren<TMP_Text>();
        Button size = Btn(card, "Size", "UI size: 100%", Top, new Vector2(0f, -288f), new Vector2(360f, 56f), 20, Theme.Teal);
        UnityEventTools.AddPersistentListener(size.onClick, new UnityAction(options.CycleScale));
        options.scaleLabel = size.GetComponentInChildren<TMP_Text>();
        SoundRow(card, sound, -360f, 360f);
        Button menu = Btn(card, "Menu", "Menu", Top, new Vector2(0f, -440f), new Vector2(360f, 56f), 22, Theme.Teal);
        UnityEventTools.AddPersistentListener(menu.onClick, new UnityAction(flow.ToMenu));
        paused.ui = card.parent.gameObject;
    }

    static GameObject EndCard(Transform ui, string name, string title, Color accent, string action, WaveSpawner spawner,
        SceneFlow flow)
    {
        Transform card = Modal(ui, name, title, accent, new Vector2(560f, 440f));
        GameObject shade = card.parent.gameObject;
        var labels = Label(card, "Labels", "Wave reached\nLives left\nTurrets standing\nCredits", 24, Theme.Muted, Top,
            new Vector2(0f, -136f), new Vector2(400f, 176f), TextAlignmentOptions.TopLeft);
        labels.lineSpacing = 40f;
        var values = Label(card, "Values", "", 24, Theme.Text, Top, new Vector2(0f, -136f), new Vector2(400f, 176f),
            TextAlignmentOptions.TopRight);
        values.lineSpacing = 40f;
        var stats = shade.AddComponent<EndStats>();
        stats.spawner = spawner;
        stats.values = values;

        // GameOver still owns Retry and the time freeze; its rounds text is kept but hidden behind the figures above
        var rounds = Label(card, "Rounds", "0", 2, Color.clear, Bottom, Vector2.zero, new Vector2(8f, 8f),
            TextAlignmentOptions.Center);
        var over = shade.AddComponent<GameOver>();
        over.roundsText = rounds;
        Button retry = Btn(card, "Retry", action, Bottom, new Vector2(-92f, 32f), new Vector2(264f, 64f), 26, accent);
        UnityEventTools.AddPersistentListener(retry.onClick, new UnityAction(over.Retry));
        Button menu = Btn(card, "Menu", "Menu", Bottom, new Vector2(140f, 32f), new Vector2(168f, 64f), 24, Theme.Teal);
        UnityEventTools.AddPersistentListener(menu.onClick, new UnityAction(flow.ToMenu));
        return shade;
    }

    // ---------- primitives ----------

    static Transform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go.transform;
    }

    static Image Picture(Transform parent, string name, Sprite sprite, Color colour, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var image = Rect(parent, name, anchor, pos, size).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = colour;
        if (sprite == fill || sprite == line) image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        return image;
    }

    static Image Icon(Transform parent, Sprite sprite, Color colour, Vector2 anchor, Vector2 pos, float size)
    {
        return Picture(parent, "Icon", sprite, colour, anchor, pos, new Vector2(size, size));
    }

    // A panel: filled body plus a thin outline. It catches clicks, so the board cannot be clicked through it.
    static Transform Card(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image body = Picture(parent, name, fill, Theme.Panel, anchor, pos, size);
        body.raycastTarget = true;
        Picture(body.transform, "Frame", line, Theme.Line, Middle, Vector2.zero, size);
        return body.transform;
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, int size, Color colour, Vector2 anchor, Vector2 pos,
        Vector2 box, TextAlignmentOptions align)
    {
        var t = Rect(parent, name, anchor, pos, box).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = colour;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    static void Caption(Transform parent, string text, Vector2 anchor, Vector2 pos, float width)
    {
        Label(parent, "Caption", text, 14, Theme.Muted, anchor, pos, new Vector2(width, 20f), TextAlignmentOptions.Left)
            .characterSpacing = 8f;
    }

    static Button Btn(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, Color accent)
    {
        Image body = Picture(parent, name, fill, Theme.Raised, anchor, pos, size);
        body.raycastTarget = true;
        var button = body.gameObject.AddComponent<Button>();
        button.targetGraphic = body;
        var colours = button.colors;
        colours.normalColor = Color.white;
        colours.highlightedColor = new Color(1.45f, 1.45f, 1.5f);
        colours.pressedColor = new Color(0.75f, 0.75f, 0.8f);
        colours.selectedColor = Color.white;
        colours.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.5f);
        button.colors = colours;
        Picture(body.transform, "Frame", line, Theme.Line, Middle, Vector2.zero, size);
        Picture(body.transform, "Accent", bar, accent, Bottom, new Vector2(0f, 2f), new Vector2(size.x - 24f, 2f));
        if (text.Length > 0)
            Label(body.transform, "Label", text, fontSize, Theme.Text, Middle, Vector2.zero, size, TextAlignmentOptions.Center);
        return button;
    }
}
