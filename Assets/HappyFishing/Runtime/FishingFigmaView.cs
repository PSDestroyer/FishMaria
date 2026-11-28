using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        [Serializable]
        private sealed class FigmaLayout
        {
            public FigmaLayer[] layers;
        }

        [Serializable]
        private sealed class FigmaLayer
        {
            public string name;
            public string resource;
            public float x, y, w, h;
            public Rect Bounds => new Rect(x, y, w, h);
        }

        private static readonly Color FigmaInk = new Color32(9, 39, 66, 255);
        private static readonly Color FigmaWhite = new Color32(246, 252, 255, 255);
        private static readonly Color FigmaGold = new Color32(255, 224, 74, 255);
        private readonly Dictionary<string, FigmaLayer> figmaLayers = new Dictionary<string, FigmaLayer>();
        private readonly Dictionary<string, Font> figmaFonts = new Dictionary<string, Font>();
        private RectTransform figmaLive;
        private int figmaFrame;
        private int collectionPage;
        private RawImage waitingFish;
        private RawImage waitingFill;
        private RawImage figmaMenu;
        private Text figmaPlayLabel;

        private void LoadFigmaLayout()
        {
            TextAsset manifest = Resources.Load<TextAsset>("HappyFishing/Figma/layout");
            if (!manifest) return;
            foreach (FigmaLayer layer in JsonUtility.FromJson<FigmaLayout>(manifest.text).layers)
                figmaLayers.Add(layer.name, layer);
        }

        private RawImage FigmaArt(string key, Rect? bounds = null, Transform parent = null, string resourcePrefix = "")
        {
            if (!figmaLayers.TryGetValue(key, out FigmaLayer layer)) return null;
            return Art(bounds ?? layer.Bounds, "Figma/" + resourcePrefix + (string.IsNullOrEmpty(layer.resource) ? key : layer.resource),
                parent: parent, preserveAspect: false);
        }

        private void SetFigmaArt(RawImage image, string key, Rect? bounds = null, string resourcePrefix = "")
        {
            if (!image || !figmaLayers.TryGetValue(key, out FigmaLayer layer)) return;
            string resource = string.IsNullOrEmpty(layer.resource) ? key : layer.resource;
            SetArt(image, bounds ?? layer.Bounds, "Figma/" + resourcePrefix + resource, ArtFull, false);
        }

        private Text FigmaText(float x, float y, float w, float h, string value, int size, string face = "Nunito-Bold",
            Color? color = null, TextAnchor align = TextAnchor.MiddleCenter, Transform parent = null, bool outline = false)
        {
            Text label = Box(parent ?? figmaLive ?? page, value, new Rect(x, y, w, h)).gameObject.AddComponent<Text>();
            if (!figmaFonts.TryGetValue(face, out Font figmaFont))
            {
                figmaFont = Resources.Load<Font>("HappyFishing/Figma/Fonts/" + face) ?? font;
                figmaFonts[face] = figmaFont;
            }
            label.font = figmaFont;
            label.fontSize = size;
            label.color = color ?? FigmaInk;
            label.alignment = align;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.text = value;
            if (outline)
            {
                var edge = label.gameObject.AddComponent<Outline>();
                edge.effectColor = FigmaInk;
                edge.effectDistance = new Vector2(2, -2);
            }
            return label;
        }

        private Choice FigmaChoice(float x, float y, float w, float h, Action action, Action preview = null, bool showFocus = true)
        {
            Choice choice = Button(new Rect(x, y, w, h), "", action, Color.clear, preview: preview);
            choice.pointerOnly = !showFocus;
            choice.referenceFocus = showFocus ? Box(choice.transform, "Focus ring", new Rect(0, 0, w, h)).gameObject.AddComponent<FigmaFocus>() : null;
            return choice;
        }

        private void RefreshFigmaLive()
        {
            if (figmaLive)
            {
                figmaLive.gameObject.SetActive(false);
                Destroy(figmaLive.gameObject);
            }
            figmaLive = Box(page, "Live values", new Rect(0, 0, 1280, 720));
        }

        private bool DrawFigma()
        {
            figmaFrame = screen switch
            {
                Screen.Title => 1, Screen.Worlds => 2, Screen.Levels => 3, Screen.Cast => 4,
                Screen.Waiting => 5, Screen.Hook => 6, Screen.Catch => 7, Screen.Escaped => 8, Screen.OutOfBait => 8,
                Screen.Pause => 9, Screen.Results => 10, Screen.Settings => 11, Screen.WorldUnlocked => 12,
                Screen.Rods => 13, Screen.Bait => 14, Screen.Collection => 15, Screen.Fish => 16,
                Screen.Shop => 17, Screen.Credits => 18, Screen.Finished => 19,
                _ => 0
            };
            figmaLive = null;
            waitingFish = null;
            waitingFill = null;
            figmaMenu = null;
            figmaPlayLabel = null;
            if (figmaFrame >= 17 && figmaLayers.ContainsKey("wood-title"))
            {
                DrawFigmaAdditionalScreen();
                return true;
            }
            string prefix = "screen" + figmaFrame;
            if (figmaFrame == 0 || !figmaLayers.ContainsKey(prefix + (figmaFrame == 1 ? "-menu-0" : "-chrome"))) return false;

            if ((figmaFrame == 4 || figmaFrame == 7 || figmaFrame == 9) && (world != 0 || level != 0))
                Background(fishing: true, dim: false);
            else
                FigmaArt(prefix + "-art");
            if (figmaFrame == 1)
            {
                FigmaArt(prefix + "-logo");
                figmaMenu = FigmaArt(prefix + "-menu-0");
                FigmaArt(prefix + "-controls");
            }
            else
            {
                string variant = screen == Screen.OutOfBait ? "-empty" : screen == Screen.Hook && phase == 2 ? "-reel" :
                    screen == Screen.Levels && inspectedWorld <= 1 ? "-lake" : "-chrome";
                if (!FigmaArt(prefix + variant)) FigmaArt(prefix + "-chrome");
            }

            if (figmaFrame == 9) figmaMenu = FigmaArt(prefix + "-menu-0");
            RefreshFigmaLive();
            switch (screen)
            {
                case Screen.Title: FigmaTitle(); break;
                case Screen.Worlds: FigmaWorlds(); break;
                case Screen.Levels: FigmaLevels(); break;
                case Screen.Cast:
                case Screen.Waiting:
                case Screen.Hook: FigmaFishing(); break;
                case Screen.Catch: FigmaCatch(); break;
                case Screen.Escaped: FigmaEscape(false); break;
                case Screen.OutOfBait: FigmaEscape(true); break;
                case Screen.Pause: FigmaPause(); break;
                case Screen.Results: FigmaResults(); break;
                case Screen.Settings: FigmaSettings(); break;
                case Screen.WorldUnlocked: FigmaUnlock(); break;
                case Screen.Rods: FigmaRods(); break;
                case Screen.Bait: FigmaBait(); break;
                case Screen.Collection: FigmaCollection(); break;
                case Screen.Fish: FigmaFish(); break;
            }
            return true;
        }

        private void RefreshFigmaMenuFocus()
        {
            if (!figmaMenu || !figmaLayers.TryGetValue("screen" + figmaFrame + "-menu-" + focus, out FigmaLayer layer)) return;
            string key = string.IsNullOrEmpty(layer.resource) ? layer.name : layer.resource;
            SetArt(figmaMenu, layer.Bounds, "Figma/" + key, ArtFull, false);
            if (figmaPlayLabel) figmaPlayLabel.enabled = focus == 0;
        }

        private void FigmaTitle()
        {
            figmaPlayLabel = FigmaText(186, 292, 179, 47, "Play", 35, "Nunito-ExtraBold", align: TextAnchor.MiddleLeft);
            Action[] actions =
            {
                () => { fromMap = false; OpenWorlds(); }, () => OpenCollection(Screen.Title),
                () => OpenShop(Screen.Title), () => OpenSettings(Screen.Title), () => Show(Screen.Credits)
            };
            for (int i = 0; i < actions.Length; i++)
                FigmaChoice(77, 288 + i * 64, 315, 60, actions[i]);
        }

        private void FigmaWorlds()
        {
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                int x = 172 + i * 269;
                bool locked = !profile.WorldOpen(index);
                string neutral = index == 0 ? "native-world-card-0-neutral" : "native-world-card-" + index + (locked ? "-locked" : "");
                string focused = index == 0 ? "native-world-card-0" : "world-card-" + index + "-focus" + (locked ? "-locked" : "");
                RawImage cardArt = FigmaArt(neutral);
                if (cardArt) cardArt.transform.SetSiblingIndex(1 + i);
                Choice choice = FigmaChoice(x, 163, 245, 315, () =>
                {
                    if (locked)
                    {
                        Show(Screen.Worlds, "Discover every species in " + FishingContent.Worlds[index - 1] + " to unlock.");
                        return;
                    }
                    inspectedLevel = LatestLevel(index);
                    Show(Screen.Levels);
                }, () => FigmaWorldDetails(index), showFocus: false);
                choice.pointerOnly = false;
                choice.visualFocus = selected => SetFigmaArt(cardArt, selected ? focused : neutral);
            }
            back = () => Show(fromMap ? Screen.Pause : Screen.Title);
            FigmaChoice(40, 663, 141, 40, back, showFocus: false);
            Focus(inspectedWorld);
            FigmaWorldDetails(inspectedWorld);
        }

        private void FigmaWorldDetails(int index)
        {
            inspectedWorld = index;
            RefreshFigmaLive();
            int count = profile.Discovered(index);
            FigmaText(287, 516, 455, 43, (index + 1) + ". " + FishingContent.Worlds[index], 35,
                "Baloo2-Bold", align: TextAnchor.MiddleLeft);
            string description = index == 0 ? "A peaceful lake with many familiar fish.\nPerfect for beginners!" :
                FishingContent.WorldDescriptions[index];
            FigmaText(287, 555, 475, 62, description, 25, "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            FigmaText(795, 525, 313, 34, "Discovered species:   " + count + " / 16", 25, "Baloo2-SemiBold", align: TextAnchor.MiddleLeft);
            if (count > 0)
            {
                Rect progress = figmaLayers["progress"].Bounds;
                progress.width = count <= 8 ? progress.width * count / 8f :
                    Mathf.Lerp(progress.width, 250f, (count - 8) / 8f);
                FigmaArt("progress", progress, figmaLive);
            }
        }

        private void FigmaLevels()
        {
            bool framedCards = inspectedWorld <= 1;
            string cardPrefix = inspectedWorld == 1 ? "river-" : "";
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                int x = 159 + i * 185;
                string card = "level-card-" + index;
                RawImage cardArt = framedCards ? FigmaArt(card, resourcePrefix: cardPrefix) :
                    LocationArt(new Rect(x + 5, 276, 156, 111), inspectedWorld, i, preview: true);
                if (!profile.LevelOpen(inspectedWorld, i))
                {
                    Rect cover = figmaLayers["level-lock"].Bounds;
                    Rect icon = figmaLayers["level-lock-icon"].Bounds;
                    cover.x += x - 714;
                    icon.x += x - 714;
                    FigmaArt("level-lock", cover);
                    FigmaArt("level-lock-icon", icon);
                }
                else
                    FigmaLevelStars(x, FishingContent.CompletedObjectives(profile.levels[inspectedWorld * 6 + index],
                        inspectedWorld, index));

                Choice choice = FigmaChoice(x, 271, 166, 174, () => SelectFigmaLevel(index), () => FigmaLevelDetails(index),
                    showFocus: !framedCards);
                choice.pointerOnly = false;
                if (framedCards)
                    choice.visualFocus = selected => SetFigmaArt(cardArt, selected ? card + "-focus" : card,
                        resourcePrefix: cardPrefix);
            }
            back = () => Show(Screen.Worlds);
            FigmaChoice(40, 663, 141, 40, back, showFocus: false);
            FigmaChoice(1115, 663, 141, 40, () => SelectFigmaLevel(inspectedLevel), showFocus: false);
            Focus(inspectedLevel);
            FigmaLevelDetails(inspectedLevel);
        }

        private void FigmaLevelStars(int cardX, LevelObjectives completed)
        {
            DrawLevelStar(cardX, 0, (completed & LevelObjectives.Catch) != 0);
            DrawLevelStar(cardX, 1, (completed & LevelObjectives.Discovery) != 0);
            DrawLevelStar(cardX, 2, (completed & LevelObjectives.Weight) != 0);
        }

        private void DrawLevelStar(int cardX, int slot, bool earned)
        {
            string key = earned ? "level-star-earned" : "level-star-empty";
            Rect star = figmaLayers[key].Bounds;
            star.x = cardX + 39 + slot * 30;
            RawImage image = FigmaArt(key, star);
            if (!earned && image) image.color = new Color32(123, 151, 170, 255);
        }

        private void SelectFigmaLevel(int index)
        {
            if (profile.LevelOpen(inspectedWorld, index)) EnterLevel(index);
            else Show(Screen.Levels, "Complete the previous level to unlock this location.");
        }

        private void FigmaLevelDetails(int index)
        {
            inspectedLevel = index;
            RefreshFigmaLive();
            if (inspectedWorld == 0) FigmaArt("native-level-lake", parent: figmaLive);
            else FigmaWorldIcon(new Rect(554, 129, 133, 129), inspectedWorld);
            DrawFigmaLevelPreview(index);
            LevelRecord record = profile.levels[inspectedWorld * 6 + index];
            FigmaText(277, 486, 540, 46, "Level " + (index + 1) + " - " + FishingContent.Locations[inspectedWorld][index],
                35, "Baloo2-Bold", align: TextAnchor.MiddleLeft);
            FigmaText(493, 551, 329, 30, "Catch " + FishingContent.CatchGoal(index) + " Fish" + (record.caught == 0 ? "" : " (" + record.caught + ")"),
                25, "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            string discovery = index == 5 ? "Discover the Master Fish" :
                "Discover " + FishingContent.DiscoveryGoal(index) + " New Species" + (record.newSpecies == 0 ? "" : " (" + record.newSpecies + ")");
            FigmaText(493, 582, 329, 30, discovery, 24, "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            FigmaText(493, 613, 329, 30, "Catch a Fish over " + FishingContent.WeightGoal(inspectedWorld, index).ToString("0.0") + " kg",
                25, "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            int reward = FishingContent.Reward(inspectedWorld, index);
            FigmaText(921, 528, 79, 38, "+ " + reward, reward < 1000 ? 28 : 21);
            Text gear = FigmaText(824, 595, 258, 38,
                "Recommended: " + FishingContent.Rods[FishingContent.RequiredRod(inspectedWorld)], 19);
            gear.resizeTextForBestFit = true;
            gear.resizeTextMinSize = 14;
            gear.resizeTextMaxSize = 19;
        }

        private void DrawFigmaLevelPreview(int index)
        {
            RawImage preview = FigmaArt("native-level-preview", parent: figmaLive);
            if (!preview || (inspectedWorld == 0 && index == 0)) return;

            preview.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Vector2 size = preview.rectTransform.sizeDelta;
            Rect bounds = new Rect(0, 0, size.x, size.y);
            LocationArt(bounds, inspectedWorld, index, preview.transform, preview: true);
        }

        private void FigmaWorldIcon(Rect bounds, int index)
        {
            Rect crop = new Rect(.00725f + .249f * index, .14874f, .23849f, .69675f);
            Art(bounds, "worlds", crop, figmaLive, false);
        }

        private void FigmaHud(bool gear = false)
        {
            if (screen == Screen.Pause) FigmaArt("native-hud", parent: figmaLive);
            if (world == 0) FigmaArt("native-lake-icon", parent: figmaLive);
            else FigmaWorldIcon(new Rect(39, 16, 82, 80), world);
            FigmaText(1081, 28, 121, 51, profile.coins.ToString("N0"), 32, "Baloo2-ExtraBold", FigmaWhite);
            FigmaText(103, 40, 121, 48, "Lvl. " + (level + 1), 32, "Baloo2-ExtraBold", FigmaWhite);
            if (gear)
                FigmaText(1142, 112, 98, 47, FishingContent.Capacity[profile.rod] + " kg", 25, "Nunito-Bold");
        }

        private void FigmaFishing()
        {
            FigmaHud(true);
            if (screen == Screen.Cast)
            {
                FigmaArt("controller-a", new Rect(959, 449, 32, 32), figmaLive);
                FigmaChoice(924, 438, 315, 56, Cast);
                FigmaChoice(1081, 184, 174, 62, () => OpenBait(Screen.Cast));
                back = ReturnToLevels;
                return;
            }
            if (screen == Screen.Waiting)
            {
                waitingFill = FigmaArt("wait-fill", new Rect(324, 531, 2, 29), figmaLive);
                waitingFish = FigmaArt("wait-fish", new Rect(324, 471, 150, 112), figmaLive);
                UpdateFigmaWaiting();
                return;
            }

            RawImage fill = FigmaArt("hook-zone", parent: figmaLive);
            RawImage line = FigmaArt("hook-line", parent: figmaLive);
            if (fill != null && line != null)
            {
                zone = fill.rectTransform;
                marker = line.rectTransform;
                track = zone;
                timeFill = null;
                RepaintMeter(0);
            }
            if (IsMaster)
                FigmaText(393, 282, 510, 46, "Master Fish  " + (phase + 1) + " / 3", 32,
                    "LilitaOne-Regular", FigmaGold, outline: true);
            if (phase == 2)
            {
                RawImage tension = FigmaArt("wait-fill", new Rect(390, 523, 500, 12), figmaLive);
                timeFill = tension ? tension.rectTransform : null;
                RepaintMeter(0);
                FigmaText(140, 556, 1000, 55, "Hold and release ZR to stay in the green zone.", 42,
                    "Baloo2-SemiBold", FigmaWhite, outline: true);
            }
        }

        private void UpdateFigmaWaiting()
        {
            if (!waitingFill || !waitingFish) return;
            float progress = Mathf.Clamp01(elapsed / Mathf.Max(.1f, biteDelay));
            Rect fillBounds = figmaLayers["wait-fill"].Bounds;
            Rect fishBounds = figmaLayers["wait-fish"].Bounds;
            fillBounds.width = Mathf.Max(2, fillBounds.width * progress / .81f);
            fishBounds.x += (progress - .81f) * 420f;
            Place(waitingFill.rectTransform, fillBounds);
            Place(waitingFish.rectTransform, fishBounds);
        }

        private void FigmaCatch()
        {
            FigmaHud();
            if (world == 0 && species == 8) FigmaArt("native-catch-pike", parent: figmaLive);
            else if (world == 1) RiverCatchArt(new Rect(365, 98, 550, 287), figmaLive);
            else FeaturedFigmaFish(new Rect(427, 115, 505, 297), world, species, .20175f, .58772f);
            FigmaText(420, 388, 450, 60, FishingContent.Species[world][species], 43, "Baloo2-Bold");
            FigmaText(327, 453, 107, 40, weight.ToString("0.0") + " kg", 28, "Nunito-ExtraBold");
            FigmaText(991, 452, 73, 40, value.ToString(), 28, "Nunito-ExtraBold");
            FigmaText(546, 452, 180, 41, IsMaster ? "Master Fish" : species >= 9 ? "Rare" : "Common", 28,
                "Nunito-Black", FigmaWhite);
            FigmaText(831, 560, 177, 40, "+" + value + " coins", 29, "Nunito-ExtraBold", align: TextAnchor.MiddleLeft);
            FigmaChoice(260, 513, 355, 102, () => ResolveCatch(true));
            FigmaChoice(657, 513, 355, 102, () => ResolveCatch(false));
        }

        private void FeaturedFigmaFish(Rect bounds, int fishWorld, int index, float cropY, float cropHeight)
        {
            if (fishWorld == 0 && index < 10)
                Art(bounds, FishingContent.LakeSpeciesArt(index), new Rect(0, cropY, 1, cropHeight), figmaLive, false);
            else
                FishArt(bounds, fishWorld, index, figmaLive);
        }

        private void FigmaEscape(bool empty)
        {
            FigmaHud();
            if (empty)
                FigmaText(377, 327, 659, 93, "Choose another bait or refill your stock.", 34, "Nunito-ExtraBold",
                    align: TextAnchor.MiddleLeft);
            FigmaText(330, 515, 238, 59, "Level Select", 31, "Nunito-ExtraBold", FigmaWhite, outline: true);
            FigmaChoice(690, 509, 315, 70, empty ? () => OpenBait(Screen.OutOfBait) : Cast);
            FigmaChoice(259, 510, 315, 69, ReturnToLevels);
            back = ReturnToLevels;
        }

        private void FigmaPause()
        {
            FigmaHud();
            Action[] actions =
            {
                () => Show(pausedScreen),
                () => { fromMap = true; inspectedWorld = world; Show(Screen.Worlds); },
                () => OpenCollection(Screen.Pause), () => OpenShop(Screen.Pause), () => OpenSettings(Screen.Pause)
            };
            for (int i = 0; i < actions.Length; i++)
                FigmaChoice(154, 251 + i * 77, 315, 60, actions[i]);
            int discovered = 0;
            for (int i = 0; i < 4; i++) discovered += profile.Discovered(i);
            var playTime = TimeSpan.FromSeconds(profile.playSeconds + Mathf.FloorToInt(totalPlayTime));
            string[] values = { profile.coins.ToString("N0"), profile.totalFish.ToString(), discovered + "/64", CurrentWorld,
                playTime.ToString(playTime.TotalHours >= 1 ? @"hh\:mm\:ss" : @"mm\:ss") };
            int[] offsets = { 1022, 1024, 1059, 1005, 1022 };
            int[] widths = { 126, 124, 89, 132, 126 };
            for (int i = 0; i < values.Length; i++)
                FigmaText(offsets[i], 302 + i * 63, widths[i], 44, values[i], 30, align: TextAnchor.MiddleCenter);
            back = () => Show(pausedScreen);
        }

        private void FigmaResults()
        {
            FigmaText(423, 181, 431, 43, "Level " + (level + 1) + "  -  " + CurrentLocation, 34, "Baloo2-ExtraBold", FigmaWhite, outline: true);
            string[] values = { Progress.caught.ToString(), Progress.newSpecies.ToString(), Progress.best.ToString("0.0") + " kg",
                Progress.coins.ToString("N0") };
            for (int i = 0; i < values.Length; i++)
                FigmaText(725, 252 + i * 60, 164, 47, values[i], 36, "Nunito-ExtraBold");
            DrawResultUnlockIcon(new Rect(452, 484, 68, 76), figmaLive);
            FigmaText(515, 502, 304, 49, level < 5 ? "New Bait Unlocked" : "Master Fish Collected", 28, "Nunito-ExtraBold", new Color32(254, 212, 2, 255));
            FigmaChoice(448, 573, 352, 67, ContinueAfterResults);
        }

        private void FigmaUnlock()
        {
            int next = world + 1;
            if (next == 1) FigmaArt("native-unlock-river", parent: figmaLive);
            else FigmaWorldIcon(new Rect(523, 172, 241, 232), next);
            FigmaText(236, 432, 411, 43, FishingContent.Worlds[next], 40, "Baloo2-Bold", align: TextAnchor.MiddleLeft);
            FigmaText(236, 479, 460, 56, FishingContent.WorldDescriptions[next], 25,
                "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            FigmaText(744, 441, 322, 34, "Discovered species :    " + profile.Discovered(next) + " / 16",
                25, "Baloo2-SemiBold", align: TextAnchor.MiddleLeft);
            back = () =>
            {
                profile.announced[world] = true;
                inspectedWorld = next;
                MarkDirty();
                Save(true);
                Show(Screen.Worlds);
            };
            FigmaChoice(465, 586, 352, 67, back);
            FigmaChoice(40, 663, 141, 40, back, showFocus: false);
        }
    }
}
