using System;
using UnityEngine;
using UnityEngine.UI;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private const string GameTitle = "Fishy Pop";

        // Inner edge of the track in the Figma reel frame.
        private const float ReelFillWidth = 902f;
        private const float ReelFillHeight = 83f;
        private const float ReelFillLeft = 205f;
        private const float ReelFillCenterY = 419f;

        private Text reelInstruction;
        private RectTransform reelInputGlyph;
        private Image reelLine;
        private RawImage reelingFish;
        private RectTransform reelFill;
        private Image reelYellowFill;
        private Image reelRedFill;
        private Sprite reelSafeSprite;
        private Sprite reelYellowSprite;
        private Sprite reelRedSprite;

        private void DrawTitle()
        {
            Background(dim: false);
            Panel(new Rect(55, 42, 411, 611), new Color32(6, 40, 65, 225));
            Art(new Rect(69, 53, 382, 196), "Figma/screen1-logo");
            (string name, Action action)[] items =
            {
                ("Play", () => { fromMap = false; OpenWorlds(); }),
                ("Collection", () => OpenCollection(Screen.Title)),
                ("Shop", () => OpenShop(Screen.Title)),
                ("Settings", () => OpenSettings(Screen.Title))
            };
            for (int i = 0; i < items.Length; i++)
                Button(new Rect(93, 261 + i * 69, 335, 55), items[i].name, items[i].action);
            Footer("A  Select");
        }

        private void DrawWorlds()
        {
            Background();
            Header("Select a World");
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                bool available = profile.WorldOpen(i);
                Choice card = Button(new Rect(76 + 284 * i, 158, 266, 263), "",
                    () =>
                    {
                        if (!profile.WorldOpen(index))
                        {
                            Show(Screen.Worlds, Tr("Discover every species in {0} to unlock.", Tr(FishingContent.Worlds[index - 1])));
                            return;
                        }
                        inspectedWorld = index;
                        inspectedLevel = Mathf.Max(0, LatestLevel(index));
                        Show(Screen.Levels);
                    }, available ? Blue : Ink, preview: () => PreviewWorld(index));
                WorldIcon(new Rect(11, 5, 244, 201), i, card.transform);
                Label(new Rect(4, 204, 258, 38), available ? Tr("{0} / 16 species", profile.Discovered(i)) : "Locked", 24,
                    available ? White : Muted, parent: card.transform, title: true);
            }
            Panel(new Rect(117, 455, 1046, 129), Ink);
            detailTitle = Label(new Rect(143, 466, 994, 57), "", 37, Gold, title: true);
            detailBody = Label(new Rect(150, 522, 980, 42), "", 23, White);
            Focus(inspectedWorld);
            PreviewWorld(inspectedWorld);
            Footer("A  Select    B  Back", leave: () => Show(fromMap ? Screen.Pause : Screen.Title));
        }

        private int LatestLevel(int requestedWorld)
        {
            int last = 0;
            while (last < 5 && profile.LevelOpen(requestedWorld, last + 1)) last++;
            return last;
        }

        private void PreviewWorld(int index)
        {
            inspectedWorld = index;
            LocalizeLabel(detailTitle, FishingContent.Worlds[index]);
            LocalizeLabel(detailBody, FishingContent.WorldDescriptions[index]);
        }

        private void DrawLevels()
        {
            Background();
            Header("Select a Level", Tr("{0} World", Tr(FishingContent.Worlds[inspectedWorld])));
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                bool available = profile.LevelOpen(inspectedWorld, i);
                Choice card = Button(new Rect(64 + i * 193, 171, 181, 178), "",
                    () =>
                    {
                        if (profile.LevelOpen(inspectedWorld, index)) EnterLevel(index);
                        else Show(Screen.Levels, "Complete the previous level to unlock this location.");
                    }, available ? Blue : Ink, preview: () => PreviewLevel(index));
                Rect thumbnail = new Rect(5, 5, 171, 100);
                LocationArt(thumbnail, inspectedWorld, i, card.transform, preview: true);
                Label(new Rect(4, 105, 173, 34), available ? Tr("Level {0}", i + 1) : "Locked", 22, available ? Gold : Muted,
                    parent: card.transform, title: true);
                Label(new Rect(4, 138, 173, 33), FishingContent.Locations[inspectedWorld][i], 17, White, parent: card.transform);
            }
            Panel(new Rect(82, 381, 1116, 211), Ink);
            detailTitle = Label(new Rect(104, 390, 1060, 55), "", 34, Gold, title: true);
            detailBody = Label(new Rect(112, 446, 1056, 133), "", 22, White);
            Focus(inspectedLevel);
            PreviewLevel(inspectedLevel);
            Footer("A  Select    B  Worlds", leave: () => Show(Screen.Worlds));
        }

        private void PreviewLevel(int index)
        {
            inspectedLevel = index;
            LevelRecord record = profile.levels[inspectedWorld * 6 + index];
            string discovery = index == 5 ? (record.masterKept ? "Master Fish discovered" : "Discover the Master Fish") :
                Tr("Discover {0} new species ({1})", FishingContent.DiscoveryGoal(index), record.newSpecies);
            LocalizeLabel(detailTitle, Tr(FishingContent.Locations[inspectedWorld][index]) + (record.complete ? "  •  " + Tr("Complete") : ""));
            LocalizeLabel(detailBody, Tr("Catch {0} fish ({1})", FishingContent.CatchGoal(index), record.caught)
                + "  •  " + Tr(discovery)
                + "\n" + Tr("Catch a fish over {0} kg (best {1} kg)",
                    FishingContent.WeightGoal(inspectedWorld, index).ToString("0.0"), record.best.ToString("0.0"))
                + "\n" + Tr("Reward: +{0} coins", FishingContent.Reward(inspectedWorld, index)));
        }

        private void DrawFishing()
        {
            if (screen == Screen.Waiting) DrawUnderwaterScene();
            else if (screen == Screen.Hook)
                Art(new Rect(0, 0, 1280, 720), "Swimming/water", preserveAspect: false);
            else Background(fishing: true, dim: false);
            Hud();
            if (screen == Screen.Cast)
            {
                Button(new Rect(926, 423, 282, 61), "Cast Line", Cast, fontSize: 30);
                Button(new Rect(926, 502, 282, 53), "Choose Bait", () => OpenBait(Screen.Cast));
                Button(new Rect(926, 352, 282, 53), "Fishing Rod", () => OpenRods(Screen.Cast));
                Footer("A  Select    B  Level Select    +  Pause", Tr("{0} / {1} fish", Progress.caught, FishingContent.CatchGoal(level)),
                    ReturnToLevels);
                return;
            }
            if (screen == Screen.Waiting)
            {
                Panel(new Rect(352, 380, 576, 181), Ink);
                Label(new Rect(365, 389, 550, 68), "Waiting for a bite…", 37, Gold, title: true);
                UpdateFigmaWaiting();
                Footer("+  Pause");
                return;
            }

            if (IsReeling)
            {
                DrawReel(page);
                return;
            }

            Panel(new Rect(224, 227, 832, 342), Ink);
            string title = IsMaster ? Tr("Master Fish {0} / 3", phase + 1) : "Fish On!";
            Label(new Rect(248, 244, 784, 85), title, 57, Gold, title: true);
            track = Panel(new Rect(324, 364, 632, 48), Blue).rectTransform;
            zone = Panel(new Rect(0, 3, 0, 42), Green, track).rectTransform;
            marker = Panel(new Rect(0, 0, 8, 48), Red, track).rectTransform;
            Panel(new Rect(324, 424, 632, 8), Blue);
            timeFill = Panel(new Rect(324, 424, 632, 8), Sky).rectTransform;
            if (profile.hints || IsMaster)
                Label(new Rect(261, 463, 758, 62), "Press A when the red line is in the green zone.", 24, White);
            DrawStrikePrompt(page);
            RepaintMeter(1);
            Footer("A  Hook    +  Pause");
        }

        private void DrawReel(Transform parent)
        {
            bool designed = figmaLive != null;
            if (!designed)
            {
                Label(new Rect(180, 115, 920, 110), "Fish On!", 62, Gold, title: true);
                if (figmaLayers.TryGetValue("screen6-reel", out FigmaLayer chrome))
                {
                    const float trackTop = 350f;
                    float height = chrome.Bounds.yMax - trackTop;
                    Rect trackBounds = new Rect(chrome.x, trackTop, chrome.w, height);
                    Art(trackBounds, "Figma/screen6-reel", new Rect(0, 0, 1, height / chrome.h),
                        parent, preserveAspect: false);
                }
                else Panel(new Rect(180, 360, 950, 115), Ink, parent);
            }
            if (IsMaster)
                FigmaText(39, 110, 310, 44, Tr("Master Fish {0} / 3", 3), 30, "LilitaOne-Regular",
                    FigmaGold, TextAnchor.MiddleLeft, parent, outline: true);
            reelLine = Panel(new Rect(640, 278, 2, 40), FigmaWhite, parent);
            reelingFish = Art(new Rect(640, 290, 120, 68), "Swimming/fish" + world,
                GridUv(species, 4, 4), parent, false);
            reelingFish.color = new Color(0f, 0f, 0f, .65f);
            reelFill = DrawReelFill(parent, "Figma/reel-fill-green", ref reelSafeSprite).rectTransform;
            reelYellowFill = DrawReelFill(parent, "Figma/reel-fill-yellow", ref reelYellowSprite);
            reelRedFill = DrawReelFill(parent, "Figma/reel-fill-red", ref reelRedSprite);

            RectTransform noticeRow = Box(parent, "Reel notice", new Rect(120, 531, 1040, 64));
            var noticeLayout = noticeRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            noticeLayout.childAlignment = TextAnchor.MiddleCenter;
            noticeLayout.childControlWidth = noticeLayout.childControlHeight = true;
            noticeLayout.childForceExpandWidth = noticeLayout.childForceExpandHeight = false;
            noticeLayout.spacing = 12f;

            reelInputGlyph = Box(noticeRow, "Reel input glyph", Rect.zero);
            var glyphSize = reelInputGlyph.gameObject.AddComponent<LayoutElement>();
            glyphSize.preferredWidth = 50f;
            glyphSize.preferredHeight = 38f;
            Art(new Rect(0, 0, 50, 38), "Figma/light-panel", parent: reelInputGlyph, preserveAspect: false);
            FigmaText(0, 0, 50, 38, "ZR", 24, "Nunito-ExtraBold",
                FigmaInk, parent: reelInputGlyph);
            reelInstruction = FigmaText(0, 0, 0, 0, "", 43, "Baloo2-SemiBold",
                FigmaWhite, parent: noticeRow, outline: true);
            FigmaText(390, 613, 500, 32, "+  Pause", 22,
                "Baloo2-SemiBold", FigmaWhite, parent: parent, outline: true);
            PaintReel(ReelHeld);
        }

        private Image DrawReelFill(Transform parent, string artworkKey, ref Sprite sprite)
        {
            var fill = Box(parent, artworkKey, Rect.zero).gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            if (!sprite)
            {
                Texture2D texture = Texture(artworkKey);
                if (!texture)
                {
                    fill.enabled = false;
                    return fill;
                }

                float cap = Mathf.Ceil(texture.height * .5f);
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(cap, 0, cap, 0));
            }

            fill.sprite = sprite;
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = sprite.rect.height / ReelFillHeight;
            return fill;
        }

        private void PaintReel(bool reeling)
        {
            bool needsRelease = ReelNeedsRelease;
            reelInputGlyph.gameObject.SetActive(!needsRelease || reeling);
            string instruction = Tr(needsRelease ? (reeling ? "Let go!" : "Keep it released.") : "Hold to reel.");
            if (reelInstruction.text != instruction)
            {
                reelInstruction.text = instruction;
                reelInstruction.fontSize = 43;
                FitFigmaText(reelInstruction, reelInputGlyph.gameObject.activeSelf ? 978f : 1040f, 64f, true, autoSized: true);
            }
            reelInstruction.color = needsRelease && reeling ? FigmaGold : FigmaWhite;
            const float yellowTension = .38f;
            float yellowAmount = Mathf.InverseLerp(ReelSafeTension, yellowTension, lineTension);
            float redAmount = needsRelease ? 1f : .45f * Mathf.InverseLerp(yellowTension, ReelRedTension, lineTension);
            reelYellowFill.color = new Color(1f, 1f, 1f, yellowAmount);
            reelRedFill.color = new Color(1f, 1f, 1f, redAmount);
            float width = ReelFillWidth * reelProgress;
            float height = Mathf.Min(width, ReelFillHeight);
            Rect fillBounds = new Rect(ReelFillLeft, ReelFillCenterY - .5f * height, width, height);
            Place(reelFill, fillBounds);
            Place(reelYellowFill.rectTransform, fillBounds);
            Place(reelRedFill.rectTransform, fillBounds);

            float fishX = 640f + (fishSurging ? 35f + Mathf.Sin(elapsed * 45f) * 17f : Mathf.Sin(elapsed * 5f) * 12f);
            float fishY = Mathf.Lerp(323f, 303f, reelProgress);
            Place(reelingFish.rectTransform, new Rect(fishX, fishY - 32, 120, 68));
            Vector2 line = new Vector2(fishX + 12f - 640f, fishY - 278f);
            Place(reelLine.rectTransform, new Rect(639, 278, fishSurging ? 3f : 2f, line.magnitude));
            reelLine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(line.x, line.y) * Mathf.Rad2Deg);
            reelLine.color = fishSurging ? Color.Lerp(FigmaGold, Red, lineTension) : FigmaWhite;
        }

        private void RepaintMeter(float fraction)
        {
            if (!track) return;
            if (strikePrompt)
            {
                bool designedMeter = figmaFrame == 6 && figmaLive;
                float center = designedMeter ? 204 + 904 * target : 324 + 632 * target;
                Place(strikePrompt, new Rect(center - 78, designedMeter ? 487 : 405, 156, 54));
                strikePrompt.gameObject.SetActive(InsideZone);
            }
            if (figmaFrame == 6 && figmaLive)
            {
                const float meterWidth = 904f;
                float widthOfZone = meterWidth * zoneWidth;
                float zoneScale = widthOfZone / 260f;
                Rect zoneBounds = figmaLayers["hook-zone"].Bounds;
                Rect markerBounds = figmaLayers["hook-line"].Bounds;
                zoneBounds.x = 204f + meterWidth * target - widthOfZone * .5f + (zoneBounds.x - 526f) * zoneScale;
                zoneBounds.width *= zoneScale;
                markerBounds.x += 204f + meterWidth * indicator - 532.5f;
                Place(zone, zoneBounds);
                Place(marker, markerBounds);
                return;
            }
            const float width = 632;
            Place(zone, new Rect((target - zoneWidth * .5f) * width, 3, zoneWidth * width, 42));
            Place(marker, new Rect(Mathf.Clamp(indicator * width - 4, 0, width - 8), 0, 8, 48));
            Place(timeFill, new Rect(324, 424, width * Mathf.Clamp01(fraction), 8));
        }

        private void DrawCatch()
        {
            Background(fishing: true);
            Hud();
            Panel(new Rect(193, 116, 894, 474), Ink);
            Label(new Rect(210, 137, 860, 79), IsMaster ? "Master Fish Caught!" : "Nice Catch!", 57, Gold, title: true);
            Rect fishBounds = new Rect(240, 223, 393, 267);
            DrawCatchCelebration(fishBounds, page);
            CatchIllustration(fishBounds, world, species);
            Label(new Rect(637, 231, 400, 82), FishingContent.Species[world][species], 38, White, title: true);
            Label(new Rect(637, 321, 400, 108),
                Tr("Weight: {0} kg", weight.ToString("0.0")) + "\n" + Tr("Value: {0} coins", value) + "\n" + Tr(IsMaster ? "Master Fish" : species >= 9 ? "Rare" : "Common"),
                24, White);
            Button(new Rect(278, 498, 346, 67), "Keep  •  Add to Collection", () => ResolveCatch(true));
            Button(new Rect(656, 498, 346, 67), Tr("Sell for +{0} coins", value), () => ResolveCatch(false));
            Footer("A  Confirm");
        }

        private void DrawEscape(bool empty)
        {
            Background(fishing: true, underwater: true);
            Hud();
            Panel(new Rect(258, 175, 764, 412), Ink);
            Label(new Rect(278, 198, 724, 88), empty ? "Out of Bait" : "Oh No!", 62, Gold, title: true);
            Label(new Rect(288, 294, 704, 78), empty ? "Your equipped bait has run out." : "The Fish Escaped",
                36, White, title: true);
            if (empty || profile.hints)
                Label(new Rect(303, 379, 674, 64), empty ? "Choose another bait or refill your stock in the shop."
                    : "Press A when the red line is inside the green zone.", 23, Muted);
            Button(new Rect(312, 486, 310, 60), empty ? "Choose Bait" : "Try Again",
                empty ? () => OpenBait(Screen.OutOfBait) : Cast);
            Button(new Rect(658, 486, 310, 60), "Level Select", ReturnToLevels);
            Footer("A  Select    B  Level Select", leave: ReturnToLevels);
        }

        private void DrawPause()
        {
            Background(fishing: true);
            Header("Pause Menu", Tr(CurrentWorld) + "  •  " + Tr(CurrentLocation));
            (string name, Action action)[] items =
            {
                ("Continue", () => Show(pausedScreen)),
                ("Collection", () => OpenCollection(Screen.Pause)),
                ("Map", () => { fromMap = true; inspectedWorld = world; Show(Screen.Worlds); }),
                ("Shop", () => OpenShop(Screen.Pause)),
                ("Settings", () => OpenSettings(Screen.Pause))
            };
            for (int i = 0; i < items.Length; i++)
                Button(new Rect(107, 168 + i * 85, 355, 61), items[i].name, items[i].action);
            Panel(new Rect(523, 165, 642, 419), Ink);
            Label(new Rect(540, 175, 607, 75), "Player", 46, Gold, title: true);
            int discovered = 0;
            for (int i = 0; i < 4; i++) discovered += profile.Discovered(i);
            int seconds = profile.playSeconds + Mathf.FloorToInt(totalPlayTime);
            Label(new Rect(592, 258, 510, 292), Tr("Coins: {0}", profile.coins.ToString("N0")) + "\n\n" + Tr("Total fish: {0}", profile.totalFish)
                + "\n\n" + Tr("Species: {0} / 64", discovered) + "\n\n" + Tr("World: {0}", Tr(CurrentWorld))
                + "\n\n" + Tr("Play time: {0}", TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss")), 24, White, TextAnchor.MiddleLeft);
            Footer("A  Select    B / +  Resume", leave: () => Show(pausedScreen));
        }

        private void DrawResults()
        {
            Background(fishing: true);
            Header("Level Complete!", CurrentLocation);
            Panel(new Rect(348, 164, 584, 384), Ink);
            Label(new Rect(383, 182, 514, 276),
                Tr("Fish caught: {0}", Progress.caught) + "\n\n" + Tr("New species: {0}", Progress.newSpecies)
                + "\n\n" + Tr("Best catch: {0} kg", Progress.best.ToString("0.0")) + "\n\n" + Tr("Coins earned: {0}", Progress.coins),
                25, White);
            DrawResultUnlockIcon(new Rect(399, 464, 68, 62), page);
            Label(new Rect(456, 468, 378, 52), level < 5 ? "New bait unlocked" : "Master Fish collected", 28, Gold, title: true);
            Button(new Rect(463, 572, 354, 62), "Continue", ContinueAfterResults);
            Footer("A  Continue");
        }

        private RawImage DrawResultUnlockIcon(Rect bounds, Transform parent)
        {
            if (level + 1 < FishingContent.Baits[world].Length)
                return Art(bounds, "bait" + world, BaitIconUv(level + 1), parent);
            else
                return CatchIllustration(bounds, world, 15, parent);
        }

        private void DrawUnlock()
        {
            Background();
            if (screen == Screen.Finished)
            {
                Header("Collection Complete!");
                Panel(new Rect(292, 220, 696, 269), new Color32(183, 226, 246, 255));
                DrawFinaleAward(page);
                Button(new Rect(458, 528, 364, 64), "Continue", CloseFinale);
                Footer("A  Continue    B  Worlds", leave: CloseFinale);
                return;
            }

            Header("New World Unlocked!");
            int next = world + 1;
            Panel(new Rect(276, 162, 728, 385), Ink);
            WorldIcon(new Rect(476, 172, 328, 213), next);
            Label(new Rect(296, 377, 688, 56), FishingContent.Worlds[next], 38, Gold, title: true);
            Label(new Rect(306, 444, 668, 72), FishingContent.WorldDescriptions[next], 23, White);
            Action leave = () =>
            {
                profile.announced[world] = true;
                inspectedWorld = next;
                MarkDirty();
                Save(true);
                Show(Screen.Worlds);
            };
            Button(new Rect(458, 572, 364, 64), "Continue", leave);
            Footer("A  Continue    B  Worlds", leave: leave);
        }

        private void DrawCredits()
        {
            Background();
            Header("Credits");
            Panel(new Rect(311, 172, 658, 382), Ink);
            Label(new Rect(335, 202, 610, 88), GameTitle, 55, Gold, title: true);
            Label(new Rect(335, 319, 610, 153), Tr("Concept, visual design and artwork") + "\nMaria Racila\n\n" + Tr("Made with Unity"), 26, White);
            Button(new Rect(499, 572, 282, 58), "Back", () => Show(Screen.Title));
            Footer("B  Back", leave: () => Show(Screen.Title));
        }
    }
}
