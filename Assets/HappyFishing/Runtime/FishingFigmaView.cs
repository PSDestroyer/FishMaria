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
        private RawImage castBait;
        private Image baitLine;
        // Eyelet offsets from the centre of each 104 px bait illustration, in shop order.
        private static readonly Vector2[] BaitEyelets =
        {
            new(26,-31), new(22,-32), new(20,-31), new(23,-31), new(21,-29), new(20,-32),
            new(22,-33), new(20,-33), new(26,-33), new(23,-32), new(21,-33), new(21,-33),
            new(24,-33), new(22,-33), new(23,-33), new(26,-35), new(19,-34), new(24,-36),
            new(16,-34), new(17,-34), new(19,-34), new(17,-34), new(25,-34), new(23,-34)
        };
        private readonly RawImage[] distantFish = new RawImage[3];
        private readonly RawImage[] risingBubbles = new RawImage[21];
        private RawImage landingRing;
        private RawImage approachingFish;
        private RectTransform strikePrompt;
        private RawImage figmaMenu;
        private RawImage titleMenuCenter;
        private RawImage titleMenuRight;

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
            Color? color = null, TextAnchor align = TextAnchor.MiddleCenter, Transform parent = null, bool outline = false,
            bool alignByGeometry = false, float outlineSize = 2f, bool preferDesignFont = false)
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
            label.alignByGeometry = alignByGeometry;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            LocalizeLabel(label, value);
            if (preferDesignFont && label.font != figmaFont &&
                Array.TrueForAll(label.text.ToCharArray(), character => char.IsWhiteSpace(character) || figmaFont.HasCharacter(character)))
                label.font = figmaFont;
            if (outline)
            {
                var edge = label.gameObject.AddComponent<Outline>();
                edge.effectColor = FigmaInk;
                edge.effectDistance = new Vector2(outlineSize, -outlineSize);
            }
            if (w > 0 && h > 0)
                FitFigmaText(label, w, h, h < size * 1.8f && !label.text.Contains("\n"));
            return label;
        }

        private static void FitFigmaText(Text label, float width, float height, bool singleLine, bool autoSized = false)
        {
            label.resizeTextForBestFit = false;
            if (singleLine) label.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (string.IsNullOrEmpty(label.text) || width <= 0f || height <= 0f) return;

            var outline = label.GetComponent<Outline>();
            Vector2 stroke = outline ? outline.effectDistance : Vector2.zero;
            width = Mathf.Max(1f, width - 2f * Mathf.Abs(stroke.x) - 2f);
            height = Mathf.Max(1f, height - 2f * Mathf.Abs(stroke.y));
            float scale = label.pixelsPerUnit;
            var settings = label.GetGenerationSettings(new Vector2(width, height));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            var generator = label.cachedTextGeneratorForLayout;
            int min = Mathf.Min(6, label.fontSize);
            int max = label.fontSize;
            while (min < max)
            {
                settings.fontSize = (min + max + 1) / 2;
                bool fits = generator.GetPreferredHeight(label.text, settings) <= height * scale &&
                    (!singleLine || generator.GetPreferredWidth(label.text, settings) <= width * scale) &&
                    FitsFigmaInk(label, generator, settings, scale, autoSized);
                if (fits) min = settings.fontSize;
                else max = settings.fontSize - 1;
            }
            label.fontSize = min;
        }

        private static bool FitsFigmaInk(Text label, TextGenerator generator, TextGenerationSettings settings, float scale,
            bool autoSized)
        {
            Rect slot = label.rectTransform.rect;
            if (autoSized || slot.width <= 0f || slot.height <= 0f)
            {
                // The reel prompt is sized by its layout group after its text is assigned.
                Vector2 size = new Vector2(generator.GetPreferredWidth(label.text, settings),
                    generator.GetPreferredHeight(label.text, settings)) / scale;
                slot = new Rect(-Vector2.Scale(label.rectTransform.pivot, size), size);
            }
            settings.generationExtents = slot.size;
            if (!generator.Populate(label.text, settings)) return false;

            // Allow Unity's subpixel rounding and small typographic overhangs.
            const float tolerance = 2.25f;
            var vertices = generator.verts;
            for (int i = 0; i + 3 < vertices.Count; i += 4)
            {
                Vector2 a = (Vector2)vertices[i].position / scale;
                Vector2 b = (Vector2)vertices[i + 2].position / scale;
                if (Mathf.Abs(a.x - b.x) < .01f || Mathf.Abs(a.y - b.y) < .01f) continue;
                if (Mathf.Min(a.x, b.x) < slot.xMin - tolerance || Mathf.Max(a.x, b.x) > slot.xMax + tolerance ||
                    Mathf.Min(a.y, b.y) < slot.yMin - tolerance || Mathf.Max(a.y, b.y) > slot.yMax + tolerance)
                    return false;
            }
            return true;
        }

        private Choice FigmaChoice(float x, float y, float w, float h, Action action, Action preview = null, bool showFocus = true)
        {
            Choice choice = Button(new Rect(x, y, w, h), "", action, Color.clear, preview: preview);
            choice.pointerOnly = !showFocus;
            choice.referenceFocus = showFocus ? Box(choice.transform, "Focus ring", new Rect(0, 0, w, h)).gameObject.AddComponent<FigmaFocus>() : null;
            return choice;
        }

        private Choice FigmaAction(Rect bounds, string caption, Action action, string icon = null,
            int fontSize = 32, string subtitle = null, Rect? iconUv = null)
        {
            RawImage face = FigmaArt("button-blue", bounds, page);
            Choice choice = FigmaChoice(bounds.x, bounds.y, bounds.width, bounds.height, action, showFocus: false);
            choice.pointerOnly = false;
            float lineHeight = subtitle == null ? bounds.height : bounds.height * .52f;
            Text label = FigmaText(0, 0, bounds.width, lineHeight, caption, fontSize, "Nunito-ExtraBold",
                FigmaWhite, parent: choice.transform);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            float iconSize = iconUv.HasValue || icon == "Figma/hud-rod" ? bounds.height - 10 : Mathf.Min(38, bounds.height * .58f);
            float available = bounds.width - 16 - (icon == null ? 0 : iconSize + 12);
            FitFigmaText(label, available, lineHeight, true);
            float groupWidth = label.preferredWidth + (icon == null ? 0 : iconSize + 12);
            if (icon != null)
            {
                float left = (bounds.width - groupWidth) * .5f;
                Art(new Rect(left, (lineHeight - iconSize) * .5f, iconSize, iconSize), icon, iconUv, choice.transform);
                Place(label.rectTransform, new Rect(left + iconSize + 12, 0, label.preferredWidth + 1, lineHeight));
                FitFigmaText(label, label.rectTransform.rect.width, lineHeight, true);
            }
            Text detail = subtitle == null ? null : FigmaText(0, lineHeight, bounds.width, bounds.height - lineHeight,
                subtitle, 21, "Nunito-Bold", FigmaWhite, parent: choice.transform);
            choice.visualFocus = selected =>
            {
                SetFigmaArt(face, selected ? "button-yellow" : "button-blue", bounds);
                label.color = selected ? FigmaInk : FigmaWhite;
                if (detail) detail.color = label.color;
            };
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
            strikePrompt = null;
            figmaMenu = null;
            titleMenuCenter = null;
            titleMenuRight = null;
            if (figmaFrame >= 17 && figmaLayers.ContainsKey("wood-title"))
            {
                DrawFigmaAdditionalScreen();
                return true;
            }
            string prefix = "screen" + figmaFrame;
            if (figmaFrame == 0 || !figmaLayers.ContainsKey(prefix + (figmaFrame == 1 ? "-menu-0" : "-chrome"))) return false;

            if (screen == Screen.Cast || screen == Screen.Catch || screen == Screen.Pause || screen == Screen.Results)
                DrawFishingLocation(world, level);
            else if (screen == Screen.Waiting)
                DrawUnderwaterScene();
            else if (screen == Screen.Hook)
                Art(new Rect(0, 0, 1280, 720), "Swimming/water", preserveAspect: false);
            else if (screen == Screen.Settings)
                DrawFishingLocation(0, 4);
            else if (screen == Screen.Rods || screen == Screen.Bait || screen == Screen.Collection || screen == Screen.Fish)
                DrawFishingLocation(0, 5);
            else
                FigmaArt(prefix + "-art");
            if (figmaFrame == 1)
            {
                Reveal(FigmaArt(prefix + "-logo"), Vector2.down * 8, .38f, 2);
                figmaMenu = FigmaArt(prefix + "-menu-0");
                titleMenuCenter = FigmaArt(prefix + "-menu-0");
                titleMenuRight = FigmaArt(prefix + "-menu-0");
                FigmaArt(prefix + "-controls");
            }
            else
            {
                string variant = screen == Screen.OutOfBait ? "-empty" : screen == Screen.Hook && IsReeling ? "-reel" :
                    screen == Screen.Levels ? "-lake" : "-chrome";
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
            string resource = "Figma/" + key;
            Rect bounds = layer.Bounds;
            if (screen != Screen.Title)
            {
                SetArt(figmaMenu, bounds, resource, ArtFull, false);
                return;
            }

            // Keep the button edges and focus decoration behind the live icon and label.
            const float afterLeftEdge = 100f, beforeDecoration = 370f;
            const float settingsRowBottom = 541f;
            float uLeft = (afterLeftEdge - bounds.x) / bounds.width;
            float uRight = (beforeDecoration - bounds.x) / bounds.width;
            float vBottom = (bounds.yMax - settingsRowBottom) / bounds.height;
            float visibleHeight = 1f - vBottom;
            SetArt(figmaMenu, Rect.MinMaxRect(bounds.x, bounds.y, afterLeftEdge, settingsRowBottom),
                resource, new Rect(0, vBottom, uLeft, visibleHeight), false);
            SetArt(titleMenuCenter, Rect.MinMaxRect(afterLeftEdge, bounds.y, beforeDecoration, settingsRowBottom),
                resource, new Rect(uRight - 1f / bounds.width, vBottom, 1f / bounds.width, visibleHeight), false);
            SetArt(titleMenuRight, Rect.MinMaxRect(beforeDecoration, bounds.y, bounds.xMax, settingsRowBottom),
                resource, new Rect(uRight, vBottom, 1 - uRight, visibleHeight), false);
        }

        private void FigmaTitle()
        {
            Glint(338, 284, .12f);
            (string label, Action select)[] items =
            {
                ("Play", () => { fromMap = false; OpenWorlds(); }),
                ("Collection", () => OpenCollection(Screen.Title)),
                ("Shop", () => OpenShop(Screen.Title)),
                ("Settings", () => OpenSettings(Screen.Title))
            };
            for (int i = 0; i < items.Length; i++)
            {
                float y = 287 + i * 64;
                Rect bounds = new Rect(75, y, 319, 60);
                const float iconCenter = 56f;
                const float labelInset = 104f;
                // Rasterize at a higher resolution while retaining the same on-screen label bounds.
                const int textScale = 4;
                Text label = FigmaText(bounds.x + labelInset, y, (bounds.width - labelInset) * textScale,
                    bounds.height * textScale, items[i].label, 37 * textScale, "Nunito-ExtraBold",
                    Color.white, TextAnchor.MiddleLeft, outline: true, alignByGeometry: true, outlineSize: 2f * textScale);
                label.rectTransform.localScale = Vector3.one / textScale;
                string iconKey = "Figma/title-icon-" + items[i].label.ToLowerInvariant();
                Texture2D icon = Texture(iconKey);
                Art(new Rect(bounds.x + iconCenter - icon.width * .5f, bounds.center.y - icon.height * .5f,
                    icon.width, icon.height), iconKey, parent: figmaLive);
                Outline edge = label.GetComponent<Outline>();
                Choice choice = FigmaChoice(bounds.x, bounds.y, bounds.width, bounds.height, items[i].select);
                choice.visualFocus = selected =>
                {
                    label.color = selected ? FigmaInk : Color.white;
                    edge.effectColor = selected ? new Color32(53, 71, 76, 255) : FigmaInk;
                    float stroke = selected ? .7f : 2f;
                    edge.effectDistance = new Vector2(stroke, -stroke) * textScale;
                };
            }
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
                choice.visualFocus = selected =>
                {
                    SetFigmaArt(cardArt, selected ? focused : neutral);
                    if (cardArt) cardArt.rectTransform.localScale = Vector3.one * (selected ? 1.018f : 1f);
                };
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
            Accent("ring", new Rect(225 + index * 269, 380, 128, 40), Vector2.up * 4, .24f);
            int count = profile.Discovered(index);
            FigmaText(287, 516, 455, 43, (index + 1) + ". " + Tr(FishingContent.Worlds[index]), 35,
                "Baloo2-Bold", align: TextAnchor.MiddleLeft);
            string description = index == 0 ? "A peaceful lake with many familiar fish.\nPerfect for beginners!" :
                FishingContent.WorldDescriptions[index];
            FigmaText(287, 555, 475, 62, description, 25, "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            FigmaText(795, 525, 313, 34, Tr("Discovered species: {0} / 16", count), 25, "Baloo2-SemiBold", align: TextAnchor.MiddleLeft);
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
            string cardPrefix = inspectedWorld == 0 ? "" : LocationRegions[inspectedWorld] + "-";
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                int x = 159 + i * 185;
                string card = "level-card-" + index;
                RawImage cardArt = FigmaArt(card, resourcePrefix: cardPrefix);
                var record = profile.levels[inspectedWorld * 6 + i];
                if (record.showUnlock)
                {
                    record.showUnlock = false;
                    MarkDirty();
                    Rect lockBounds = figmaLayers["level-lock-icon"].Bounds;
                    lockBounds.x += x - 714;
                    var released = FigmaArt("level-lock-icon", lockBounds);
                    StartCoroutine(AnimateArt(released, Vector2.down * 42, .35f, 12, true, 0));
                }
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
                    showFocus: false);
                choice.pointerOnly = false;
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
            FigmaText(277, 486, 540, 46, Tr("Level {0}", index + 1) + " - " + Tr(FishingContent.Locations[inspectedWorld][index]),
                35, "Baloo2-Bold", align: TextAnchor.MiddleLeft);
            const float objectiveWidth = 260f;
            string catchGoal = record.caught == 0 ? Tr("Catch {0} fish", FishingContent.CatchGoal(index)) :
                Tr("Catch {0} fish ({1})", FishingContent.CatchGoal(index), record.caught);
            FigmaText(493, 551, objectiveWidth, 30, catchGoal,
                25, "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            string discovery = index == 5 ? "Discover the Master Fish" :
                record.newSpecies == 0 ? Tr("Discover {0} new species", FishingContent.DiscoveryGoal(index)) :
                Tr("Discover {0} new species ({1})", FishingContent.DiscoveryGoal(index), record.newSpecies);
            FigmaText(493, 582, objectiveWidth, 30, discovery, 24, "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            FigmaText(493, 613, objectiveWidth, 30, Tr("Catch a fish over {0} kg", FishingContent.WeightGoal(inspectedWorld, index).ToString("0.0")),
                25, "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            int reward = FishingContent.Reward(inspectedWorld, index);
            if (language.IsEnglish)
                FigmaText(921, 528, 79, 38, "+ " + reward, reward < 1000 ? 28 : 21);
            else
                FigmaText(830, 528, 248, 38, Tr("Reward: +{0} coins", reward), 24, "Nunito-ExtraBold");
            Text gear = FigmaText(824, 595, 258, 38,
                Tr("Required: {0}", Tr(FishingContent.Rods[FishingContent.RequiredRod(inspectedWorld, index)])), 19);
            FitFigmaText(gear, 258, 38, true);
        }

        private void DrawFigmaLevelPreview(int index)
        {
            RawImage preview = FigmaArt("native-level-preview", parent: figmaLive);
            if (!preview) return;
            if (inspectedWorld == 0 && index == 0)
            {
                Reveal(preview, Vector2.left * 5);
                return;
            }

            preview.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Vector2 size = preview.rectTransform.sizeDelta;
            Rect bounds = new Rect(0, 0, size.x, size.y);
            Reveal(LocationArt(bounds, inspectedWorld, index, preview.transform, preview: true), Vector2.left * 5);
        }

        private RawImage FigmaWorldIcon(Rect bounds, int index, Transform parent = null)
        {
            Rect crop = new Rect(.00725f + .249f * index, .14874f, .23849f, .69675f);
            return Art(bounds, "worlds", crop, parent ?? figmaLive, false);
        }

        private void FigmaHud(bool gear = false)
        {
            if (screen == Screen.Pause) FigmaArt("native-hud", parent: figmaLive);
            if (world == 0) FigmaArt("native-lake-icon", parent: figmaLive);
            else FigmaWorldIcon(new Rect(39, 16, 82, 80), world);
            FigmaText(1081, 28, 121, 51, profile.coins.ToString("N0"), 32, "Baloo2-ExtraBold", FigmaWhite);
            FigmaText(103, 40, 121, 48, Tr("Lvl. {0}", level + 1), 32, "Baloo2-ExtraBold", FigmaWhite);
            if (gear && screen != Screen.Cast)
                FigmaText(1142, 112, 98, 47, FishingContent.Capacity[profile.rod] + " kg", 25, "Nunito-Bold");
        }

        private void FigmaFishing()
        {
            FigmaHud(true);
            if (screen == Screen.Cast)
            {
                FigmaAction(new Rect(924, 438, 315, 56), "Cast Line", Cast);
                FigmaAction(new Rect(1081, 184, 174, 62), "Bait", () => OpenBait(Screen.Cast),
                    "bait-icons" + profile.bait / 6, 28, iconUv: GridUv(profile.bait % 6, 3, 2));
                FigmaAction(new Rect(1081, 105, 174, 60), FishingContent.Capacity[profile.rod] + " kg",
                    () => OpenRods(Screen.Cast), "Figma/hud-rod", 25);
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

            if (IsReeling)
            {
                DrawReel(figmaLive);
                return;
            }

            if (phase == 0) WaterDrops(640, 332);
            RawImage fill = FigmaArt("hook-zone", parent: figmaLive);
            RawImage line = FigmaArt("hook-line", parent: figmaLive);
            if (fill != null && line != null)
            {
                zone = fill.rectTransform;
                marker = line.rectTransform;
                track = zone;
                DrawStrikePrompt(figmaLive);
                RepaintMeter(0);
            }
            if (IsMaster)
                FigmaText(393, 282, 510, 46, Tr("Master Fish {0} / 3", phase + 1), 32,
                    "LilitaOne-Regular", FigmaGold, outline: true);
            if (!language.IsEnglish) DrawFigmaTimingHint(false);
        }

        private void DrawFigmaTimingHint(bool retry)
        {
            const float gap = 12f;
            const float lineHeight = 43f;
            const float glyphSize = 40f;
            float width = retry ? 642f : 1120f;
            RectTransform hint = Box(figmaLive, retry ? "Retry timing hint" : "Hook timing hint",
                new Rect(retry ? 395f : 80f, retry ? 333f : 530f, width, retry ? 2 * lineHeight : lineHeight));
            Color color = retry ? FigmaInk : FigmaWhite;
            Text lead = FigmaText(0, 0, width - glyphSize - 2 * gap, lineHeight,
                retry ? "Try again and press" : "Press", 32, "Nunito-ExtraBold", color,
                TextAnchor.MiddleLeft, hint, outline: !retry, alignByGeometry: true, preferDesignFont: true);
            Text body = FigmaText(0, retry ? lineHeight : 0, width, lineHeight, "when the indicator is in the green zone.",
                32, "Nunito-ExtraBold", color, TextAnchor.MiddleLeft, hint, outline: !retry,
                alignByGeometry: true, preferDesignFont: true);

            int size = Mathf.Min(lead.fontSize, body.fontSize);
            lead.fontSize = body.fontSize = size;
            float padding = retry ? 2f : 6f;
            float leadWidth = Mathf.Ceil(lead.preferredWidth) + padding;
            float bodyWidth = Mathf.Ceil(body.preferredWidth) + padding;
            while (!retry && leadWidth + bodyWidth + glyphSize + 2 * gap > width && size > 6)
            {
                lead.fontSize = body.fontSize = --size;
                leadWidth = Mathf.Ceil(lead.preferredWidth) + padding;
                bodyWidth = Mathf.Ceil(body.preferredWidth) + padding;
            }

            bool rtl = language.IsRightToLeft;
            float rowWidth = leadWidth + glyphSize + gap + (retry ? 0f : bodyWidth + gap);
            float start = retry ? (rtl ? width - rowWidth : 0f) : (width - rowWidth) * .5f;
            float leadX = rtl ? start + rowWidth - leadWidth : start;
            float glyphX = rtl ? leadX - gap - glyphSize : leadX + leadWidth + gap;
            Place(lead.rectTransform, new Rect(leadX, 0, leadWidth, lineHeight));
            if (!retry)
                Place(body.rectTransform, new Rect(rtl ? start : glyphX + glyphSize + gap, 0, bodyWidth, lineHeight));
            Art(new Rect(glyphX, (lineHeight - glyphSize) * .5f, glyphSize, glyphSize),
                retry ? "Figma/action-a" : "Figma/controller-a", parent: hint);
        }

        private void DrawStrikePrompt(Transform parent)
        {
            strikePrompt = Box(parent, "Strike now", new Rect(0, 0, 156, 54));
            Art(new Rect(0, 0, 156, 54), "Figma/button-yellow", parent: strikePrompt, preserveAspect: false);
            Art(new Rect(12, 8, 38, 38), "Figma/controller-a", parent: strikePrompt);
            FigmaText(52, 0, 92, 54, "Now!", 31, "Nunito-ExtraBold", parent: strikePrompt);
        }

        private void DrawUnderwaterScene()
        {
            Art(new Rect(0, 0, 1280, 720), "Swimming/water", preserveAspect: false);
            var water = Box(page, "Underwater movement", new Rect(0, 0, 1280, 720));
            string atlas = "Swimming/fish" + world;
            for (int i = 0; i < distantFish.Length; i++)
            {
                float width = 152 - 22 * i;
                Rect uv = GridUv((species + 3 + 5 * i) % 16, 4, 4);
                if (i != 1) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
                distantFish[i] = Art(new Rect(0, 0, width, width * 9 / 16), atlas, uv, water, false);
                distantFish[i].color = new Color(.14f, .48f, .66f, .39f - .045f * i);
            }
            for (int i = 0; i < risingBubbles.Length; i++)
            {
                float size = 6 + (i * 7 % 15);
                risingBubbles[i] = Art(new Rect(0, 0, size, size), "Swimming/air", parent: water);
            }
            landingRing = Art(new Rect(0, 0, 1, 1), "Motion/ring", parent: water);
            baitLine = Panel(new Rect(0, 0, 1.6f, 1), new Color(.85f, .96f, 1f, .6f), water);
            approachingFish = Art(new Rect(0, 0, 174, 98), atlas, GridUv(species, 4, 4), water, false);
            approachingFish.rectTransform.pivot = new Vector2(0, .5f);
            castBait = DrawCleanBaitIcon(new Rect(0, 0, 104, 104), profile.bait / 6, profile.bait % 6, water);
            approachingFish.transform.SetAsLastSibling();
        }

        private void AnimateUnderwaterBackground()
        {
            for (int i = 0; i < distantFish.Length; i++)
            {
                float speed = i == 1 ? -31 : 25 - i * 4;
                float x = Mathf.Repeat(270 + 461 * i + speed * elapsed, 1480) - 170;
                float y = 218 + 43 * i + 9 * Mathf.Sin(elapsed * .91f + i);
                RectTransform fish = distantFish[i].rectTransform;
                fish.anchoredPosition = new Vector2(x, -y);
                fish.localScale = new Vector3(1 + .027f * Mathf.Sin(elapsed * 4 + i), 1, 1);
                fish.localRotation = Quaternion.Euler(0, 0, 2 * Mathf.Sin(elapsed * 2 + i));
            }
            for (int i = 0; i < risingBubbles.Length; i++)
            {
                float rise = Mathf.Repeat(i * 157 + elapsed * (47 + i * 11 % 37), 560);
                float x = 48 + (i % 6) * 230 + (i * 13 % 37) + 9 * Mathf.Sin(elapsed * 1.7f + i);
                Color color = Color.white;
                color.a = .78f * Mathf.Clamp01(Mathf.Min(rise, 560 - rise) / 38);
                risingBubbles[i].color = color;
                risingBubbles[i].rectTransform.anchoredPosition = new Vector2(x, -(625 - rise));
            }
        }

        private void UpdateFigmaWaiting()
        {
            AnimateUnderwaterBackground();
            const float flightTime = .40f;
            float biteElapsed = elapsed - biteDelay;
            float flight = Mathf.Clamp01(elapsed / flightTime);
            float swim = Mathf.Clamp01((elapsed - flightTime) / Mathf.Max(.01f, biteDelay - flightTime));
            float snap = Mathf.SmoothStep(0, 1, Mathf.Clamp01(biteElapsed / .16f));
            float pull = Mathf.SmoothStep(0, 1, Mathf.Clamp01((biteElapsed - .26f) / .31f));
            float settle = Mathf.SmoothStep(0, 1, Mathf.Clamp01((biteElapsed - .58f) / .20f));

            // One clock drives the cast, the approaching fish and the tug, including after pause.
            float waterY = 193f;
            float floatX = Mathf.Lerp(365f, 635f, flight);
            float floatY = Mathf.Lerp(282f, waterY, flight) - 118f * Mathf.Sin(flight * Mathf.PI);
            floatY += Mathf.Sin((elapsed - flightTime) * 5f) * 4f * swim * (1f - snap);
            floatY += 48f * pull - 7f * settle;
            floatX += 78f * pull - 9f * settle;
            castBait.rectTransform.anchoredPosition = new Vector2(floatX - 52, -floatY + 52);
            Vector2 eyelet = BaitEyelets[profile.bait];
            float sideways = floatX - Mathf.Lerp(365f, 635f, flight);
            float depth = floatY + eyelet.y;
            Place(baitLine.rectTransform, new Rect(floatX - sideways + eyelet.x, 0, 1.6f + pull,
                new Vector2(sideways, depth).magnitude));
            baitLine.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(sideways, depth) * Mathf.Rad2Deg);

            float ripple = Mathf.Clamp01((elapsed - flightTime) / .45f);
            float diameter = Mathf.Lerp(42f, 165f, ripple);
            Place(landingRing.rectTransform, new Rect(635f - diameter / 2, waterY + 12 - diameter / 6, diameter, diameter / 3));
            landingRing.color = new Color(1, 1, 1, elapsed < flightTime ? 0 : 1 - ripple);

            float approach = Mathf.SmoothStep(0, 1, swim);
            float noseX = Mathf.Lerp(1040, 677, approach) - 55f * snap + sideways;
            float noseY = Mathf.Lerp(282, floatY + 7, approach) + (1 - approach) * 5 * Mathf.Sin(elapsed * 5);
            approachingFish.rectTransform.anchoredPosition = new Vector2(noseX, -noseY);
            approachingFish.rectTransform.localRotation = Quaternion.Euler(0, 0, -12f * pull + 6f * settle);
            approachingFish.rectTransform.localScale = new Vector3(1 + .025f * Mathf.Sin(elapsed * 8), 1, 1);
            approachingFish.color = new Color(0f, 0f, 0f, .65f * Mathf.Clamp01(swim * 5));

            if (!waitingFill || !waitingFish) return;

            float progress = Mathf.Clamp01((elapsed - flightTime) / Mathf.Max(.01f, biteDelay - flightTime));
            Rect fillBounds = figmaLayers["wait-fill"].Bounds;
            Rect fishBounds = figmaLayers["wait-fish"].Bounds;
            fillBounds.width = Mathf.Max(2, fillBounds.width * progress / .81f);
            fishBounds.y += Mathf.Sin(elapsed * 5f) * 4f + Mathf.Sin(snap * Mathf.PI) * 10f;
            fishBounds.x += (progress - .81f) * 420f;
            Place(waitingFill.rectTransform, fillBounds);
            Place(waitingFish.rectTransform, fishBounds);
        }

        private void FigmaCatch()
        {
            FigmaHud();
            var fishBounds = new Rect(365, 98, 550, 287);
            DrawCatchCelebration(fishBounds, figmaLive);
            Reveal(FigmaArt("motion-title-7", parent: figmaLive), Vector2.down * 18, .29f, 1.5f, .58f);
            RawImage caught = CatchIllustration(fishBounds, world, species, figmaLive);
            Accent("ring", new Rect(500, 310, 280, 58), Vector2.zero, .42f);
            StartCoroutine(LeapIntoCatch(caught));
            if (!IsMaster) WaterDrops(640, 327, delay: .16f);
            Glint(800, 152, .76f);
            if (IsMaster)
            {
                Glint(478, 194, .83f);
                Glint(700, 134, .94f);
            }
            FigmaText(420, 388, 450, 60, FishingContent.Species[world][species], 43, "Baloo2-Bold");
            FigmaText(327, 453, 107, 40, weight.ToString("0.0") + " kg", 28, "Nunito-ExtraBold");
            FigmaText(991, 452, 73, 40, value.ToString(), 28, "Nunito-ExtraBold");
            FigmaText(546, 452, 180, 41, IsMaster ? "Master Fish" : species >= 9 ? "Rare" : "Common", 28,
                "Nunito-Black", FigmaWhite);
            FigmaAction(new Rect(260, 513, 355, 102), "Keep", () => ResolveCatch(true),
                "Figma/title-icon-collection", subtitle: "Add to Collection");
            FigmaAction(new Rect(657, 513, 355, 102), "Sell", () => ResolveCatch(false),
                "Figma/action-coin", subtitle: Tr("+{0} coins", value));
        }

        private void FigmaEscape(bool empty)
        {
            FigmaHud();
            if (!empty)
            {
                Reveal(FigmaArt("motion-title-8", parent: figmaLive), Vector2.down * 22, .32f, 2, .74f);
                var escaping = CatchIllustration(new Rect(520, 127, 240, 136), world, species, figmaLive);
                escaping.color = new Color(.12f, .36f, .47f, .94f);
                StartCoroutine(DiveAway(escaping));
                Accent("bubble", new Rect(566, 199, 18, 18), Vector2.up * 35, .36f, .32f);
                Accent("bubble", new Rect(495, 216, 24, 24), Vector2.up * 32, .36f, .44f);
                Accent("ring", new Rect(323, 246, 145, 48), Vector2.zero, .44f, .59f);
            }
            if (empty)
                FigmaText(377, 327, 659, 93, "Choose another bait or refill your stock.", 34, "Nunito-ExtraBold",
                    align: TextAnchor.MiddleLeft);
            else if (!language.IsEnglish)
                DrawFigmaTimingHint(true);
            FigmaAction(new Rect(690, 509, 315, 70), empty ? "Choose Bait" : "Try Again",
                empty ? () => OpenBait(Screen.OutOfBait) : Cast);
            FigmaAction(new Rect(259, 510, 315, 69), "Level Select", ReturnToLevels);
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
            {
                Text label = FigmaText(offsets[i], 302 + i * 63, widths[i], 44, values[i], 30,
                    align: TextAnchor.MiddleCenter);
                if (i == 2 && language.IsRightToLeft)
                    FitFigmaText(label, 36, 44, true);
            }
            back = () => Show(pausedScreen);
        }

        private void FigmaResults()
        {
            for (int star = 0; star < 3; star++)
                Reveal(FigmaArt("motion-result-star-" + star, parent: figmaLive), Vector2.down * 12, .22f, 3f, star * .09f);
            FigmaText(423, 181, 431, 43, Tr("Level {0}", level + 1) + "  -  " + Tr(CurrentLocation), 34, "Baloo2-ExtraBold", FigmaWhite, outline: true);
            string[] values = { Progress.caught.ToString(), Progress.newSpecies.ToString(), Progress.best.ToString("0.0") + " kg",
                Progress.coins.ToString("N0") };
            for (int i = 0; i < values.Length; i++)
                FigmaText(725, 252 + i * 60, 164, 47, values[i], 36, "Nunito-ExtraBold");
            Reveal(DrawResultUnlockIcon(new Rect(452, 484, 68, 76), figmaLive), Vector2.down * 12, .30f);
            Glint(478, 485, .24f);
            FigmaText(515, 502, 304, 49, level < 5 ? "New Bait Unlocked" : "Master Fish Collected", 28, "Nunito-ExtraBold", new Color32(254, 212, 2, 255));
            FigmaChoice(448, 573, 352, 67, ContinueAfterResults);
        }

        private void FigmaUnlock()
        {
            int next = world + 1;
            var emblem = next == 1 ? FigmaArt("native-unlock-river", parent: figmaLive) :
                FigmaWorldIcon(new Rect(523, 172, 241, 232), next);
            Reveal(emblem, Vector2.down * 26, .48f);
            WaterDrops(640, 370);
            Glint(726, 201, .22f);
            FigmaText(236, 432, 411, 43, FishingContent.Worlds[next], 40, "Baloo2-Bold", align: TextAnchor.MiddleLeft);
            FigmaText(236, 479, 460, 56, FishingContent.WorldDescriptions[next], 25,
                "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            FigmaText(744, 441, 322, 34, Tr("Discovered species: {0} / 16", profile.Discovered(next)),
                25, "Baloo2-SemiBold", align: TextAnchor.MiddleLeft);
            back = () =>
            {
                profile.announced[world] = true;
                inspectedWorld = next;
                MarkDirty();
                Save(true);
                Show(Screen.Worlds);
            };
            FigmaAction(new Rect(465, 586, 352, 67), "Continue", back);
            FigmaChoice(40, 663, 141, 40, back, showFocus: false);
        }
    }
}
