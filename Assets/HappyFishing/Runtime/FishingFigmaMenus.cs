using System;
using UnityEngine;
using UnityEngine.UI;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private void DrawFigmaAdditionalScreen()
        {
            FigmaArt("screen2-art");
            FigmaArt("wood-title");
            RefreshFigmaLive();
            string title = screen == Screen.Shop ? "Shop" : screen == Screen.Credits ? "Credits" : "Collection Complete!";
            FigmaText(365, 56, 550, 55, title, 48, "LilitaOne-Regular", FigmaWhite, outline: true);
            if (screen == Screen.Shop)
            {
                Art(new Rect(96, 161, 1088, 456), "Figma/shop-panel", parent: figmaLive, preserveAspect: false);
                DrawShopCoins();
                DrawFigmaShopCard(175, "Fishing Rods", "rod" + profile.rod, null, () =>
                {
                    OpenRods(Screen.Shop);
                });
                DrawFigmaShopCard(665, "Bait", "bait-icons" + (profile.bait / 6), GridUv(profile.bait % 6, 3, 2),
                    () => OpenBait(Screen.Shop));
                back = () => Show(shopReturn);
            }
            else
            {
                FigmaArt("light-panel", new Rect(292, 220, 696, 269), figmaLive);
                FigmaText(331, 252, 618, 182,
                    screen == Screen.Credits ? GameTitle + "\n\n" + Tr("Concept, visual design and artwork") + "\nMaria Racila" :
                    "All 64 species discovered", 36, "Baloo2-Bold");
                if (screen == Screen.Credits) back = () => Show(Screen.Title);
                else
                {
                    back = () =>
                    {
                        profile.announced[world] = true;
                        inspectedWorld = world;
                        MarkDirty();
                        Save(true);
                        Show(Screen.Worlds);
                    };
                    FigmaArt("button-yellow", new Rect(482, 528, 315, 56), figmaLive);
                    FigmaText(488, 529, 303, 54, "Continue", 33, "Nunito-ExtraBold");
                    FigmaChoice(482, 528, 315, 56, back);
                }
            }
            FigmaArt("button-back");
            FigmaChoice(40, 663, 141, 40, back, showFocus: false);
        }

        private void DrawShopCoins()
        {
            // The existing HUD texture includes both corners. Sample only its coin counter.
            Art(new Rect(1076, 26, 179, 60), "Figma/native-hud",
                new Rect(1066f / 1245, 44f / 130, 179f / 1245, 60f / 130), page, false);
            FigmaText(1081, 28, 121, 51, profile.coins.ToString("N0"), 32, "Baloo2-ExtraBold",
                FigmaWhite, parent: page);
        }

        private void DrawFigmaShopCard(float x, string title, string key, Rect? uv, Action select)
        {
            Art(new Rect(x, 206, 440, 365), "Figma/bait-card-neutral", parent: figmaLive, preserveAspect: false);
            Art(new Rect(x + 44, 234, 352, 247), key, uv, figmaLive);
            FigmaAction(new Rect(x + 62, 489, 315, 56), title, select);
        }

        private void FigmaSettings()
        {
            AddFigmaSetting(new Rect(693, 142, 408, 36), d => draftMusic = Mathf.Clamp01(draftMusic + d * .05f));
            AddFigmaSetting(new Rect(693, 215, 408, 36), d => draftEffects = Mathf.Clamp01(draftEffects + d * .05f));
            AddFigmaSetting(new Rect(697, 282, 298, 42), _ => draftVibration = !draftVibration);
            AddFigmaSetting(new Rect(699, 355, 298, 42), _ => draftEasy = !draftEasy);
            var languageBounds = new Rect(699, 431, 298, 42);
            Choice languageChoice = AddFigmaSetting(languageBounds,
                d => draftLanguage = FishingLocalization.Cycle(draftLanguage, d), showFocus: false);
            RawImage languageFocus = Art(new Rect(0, 0, languageBounds.width, languageBounds.height),
                "Figma/settings-language-focus", parent: languageChoice.transform, preserveAspect: false);
            languageChoice.visualFocus = selected => languageFocus.gameObject.SetActive(selected);
            AddFigmaSetting(new Rect(699, 500, 298, 42), _ => draftHints = !draftHints);
            back = () => Show(settingsReturn);
            FigmaAction(new Rect(312, 576, 315, 69), "Back", back);
            FigmaAction(new Rect(755, 575, 315, 70), "Apply", ApplySettings);
            DrawFigmaSettingValues();
        }

        private Choice AddFigmaSetting(Rect bounds, Action<int> change, bool showFocus = true)
        {
            Choice choice = FigmaChoice(bounds.x, bounds.y, bounds.width, bounds.height, () =>
            {
                change(1);
                DrawFigmaSettingValues();
            }, showFocus: showFocus);
            choice.adjust = direction =>
            {
                change(direction);
                DrawFigmaSettingValues();
            };
            return choice;
        }

        private void ApplySettings()
        {
            profile.music = draftMusic;
            profile.effects = draftEffects;
            profile.vibration = draftVibration;
            profile.hints = draftHints;
            profile.easy = draftEasy;
            profile.language = FishingLocalization.Code(draftLanguage);
            language.Select(profile.language);
            if (!profile.vibration) pad?.ResetHaptics();
            UpdateAudio();
            MarkDirty();
            Show(settingsReturn);
        }

        private void DrawFigmaSettingValues()
        {
            RefreshFigmaLive();
            Volume(695, 151, 1012, 129, draftMusic);
            Volume(693, 224, 1010, 202, draftEffects);
            string on = language.IsEnglish ? "ON" : "On";
            string off = language.IsEnglish ? "OFF" : "Off";
            Toggle(697, 282, draftVibration, on, off);
            Toggle(699, 355, draftEasy, "Easy", "Normal");
            Text languageValue = FigmaText(738, 431, 220, 42, FishingLocalization.Name(draftLanguage), 24, "Nunito-ExtraBold");
            languageValue.font = FishingLocalization.LoadFont(draftLanguage) ?? languageValue.font;
            FitFigmaText(languageValue, 220, 42, true);
            Toggle(699, 500, draftHints, on, off);
        }

        private void Volume(float x, float y, float tx, float ty, float value)
        {
            Rect fill = figmaLayers["volume-fill"].Bounds;
            Rect knob = figmaLayers["volume-knob"].Bounds;
            Vector2 offset = new Vector2(x - 695, y - 151);
            fill.position += offset;
            fill.width *= value / .5f;
            knob.position += offset + new Vector2(295 * (value - .5f), 0);
            if (value > 0) FigmaArt("volume-fill", fill, figmaLive);
            FigmaArt("volume-knob", knob, figmaLive);
            FigmaText(tx, ty, 82, 62, Mathf.RoundToInt(value * 100) + "%", 27);
        }

        private void Toggle(float x, float y, bool left, string a, string b)
        {
            Rect active = figmaLayers["toggle-active"].Bounds;
            active.position += new Vector2(x - 697 + (left ? 0 : 148), y - 282);
            FigmaArt("toggle-active", active, figmaLive);
            FigmaText(x, y, 150, 42, a, 27, "Nunito-ExtraBold", FigmaInk);
            FigmaText(x + 148, y, 150, 42, b, 27, "Nunito-ExtraBold", FigmaInk);
        }

        private void FigmaRods()
        {
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                int x = 132 + i * 184;
                bool locked = !FishingContent.RodAvailable(profile, i) && !profile.ownedRods[i];
                string card = "native-rod-card-" + i;
                FigmaArt(locked && i >= 2 ? card + "-locked" : card);
                if (locked && i < 2)
                {
                    Rect cover = figmaLayers["rod-lock"].Bounds;
                    cover.x += x - 498;
                    FigmaArt("rod-lock", cover);
                }
                FigmaChoice(x, 185, 174, 259, () => EquipmentAction(true), () => DrawFigmaRodDetails(index));
            }
            back = () => Show(rodReturn);
            FigmaChoice(21, 662, 145, 40, back, showFocus: false);
            FigmaChoice(1117, 662, 146, 42, back, showFocus: false);
            Focus(inspectedRod);
            DrawFigmaRodDetails(inspectedRod);
        }

        private void DrawFigmaRodDetails(int rod)
        {
            inspectedRod = rod;
            RefreshFigmaLive();
            Reveal(Art(new Rect(269, 487, 82, 109), "rod" + rod, parent: figmaLive), Vector2.zero, .25f, 4);
            foreach (string key in new[] { "rod-power", "rod-control", "rod-durability" })
            {
                Rect bar = figmaLayers[key].Bounds;
                bar.width = Mathf.Lerp(bar.width, 170, rod / 5f);
                FigmaArt(key, bar, figmaLive);
            }
            FigmaText(388, 480, 270, 43, FishingContent.Rods[rod], 35, "Baloo2-Bold", align: TextAnchor.MiddleLeft);
            FigmaText(388, 524, 235, 30, Tr("Maximum: {0} kg", FishingContent.Capacity[rod]), 25,
                "Baloo2-Medium", align: TextAnchor.MiddleLeft);
            string price = rod == 0 ? "Free" : profile.rod == rod ? "Equipped" : profile.ownedRods[rod] ? "Owned" :
                FishingContent.RodAvailable(profile, rod) ? FishingContent.RodPrices[rod].ToString("N0") : "Locked";
            FigmaText(385, 558, 121, 32, price, 26, "Baloo2-ExtraBold", FigmaWhite, TextAnchor.MiddleLeft);
            shopStatus = FigmaText(245, 632, 790, 31, notice ?? "", 24, "Nunito-ExtraBold", FigmaWhite, outline: true);
        }

        private readonly RawImage[] baitCards = new RawImage[6];

        private void FigmaBait()
        {
            int baitWorld = inspectedBait / 6;
            for (int i = 0; i < baitCards.Length; i++)
            {
                int candidate = baitWorld * 6 + i;
                int x = 157 + i % 3 * 189;
                int y = 216 + i / 3 * 164;
                baitCards[i] = FigmaArt("bait-card-neutral");
                RawImage icon = DrawCleanBaitIcon(new Rect(x + 16, y + 5, 142, 142), baitWorld, i, page);
                if (!FishingContent.BaitAvailable(profile, candidate))
                    icon.color = new Color32(142, 162, 179, 255);

                Choice card = FigmaChoice(x, y, 174, 152, () => EquipmentAction(false),
                    () => DrawFigmaBaitDetails(candidate), showFocus: false);
                card.pointerOnly = false;
            }
            back = CloseBait;
            Focus(inspectedBait % 6);
            DrawFigmaBaitDetails(inspectedBait);
        }

        private RawImage DrawCleanBaitIcon(Rect bounds, int baitWorld, int kind, Transform parent) =>
            Art(bounds, "bait-icons" + baitWorld, GridUv(kind, 3, 2), parent);

        private void SetBaitCardSelection(int selected)
        {
            for (int i = 0; i < baitCards.Length; i++)
            {
                bool focused = i == selected;
                string key = focused ? "bait-card-focused" : "bait-card-neutral";
                Rect bounds = figmaLayers[key].Bounds;
                bounds.position += new Vector2(157 + i % 3 * 189 - (focused ? 157 : 346), i / 3 * 164);
                SetFigmaArt(baitCards[i], key, bounds);
            }
        }

        private int baitFishPage;
        private int baitFishPages;

        private void DrawFigmaBaitDetails(int bait, int requestedPage = 0)
        {
            inspectedBait = bait;
            RefreshFigmaLive();
            int baitWorld = bait / 6;
            int kind = bait % 6;
            SetBaitCardSelection(kind);
            DrawCleanBaitIcon(new Rect(752, 158, 81, 78), baitWorld, kind, figmaLive);
            Text baitName = FigmaText(842, 162, 344, 66, FishingContent.Baits[baitWorld][kind], 34,
                "Nunito-ExtraBold", align: TextAnchor.MiddleLeft);
            FitFigmaText(baitName, 344, 66, true);
            if (baitReturn == Screen.Shop)
                FigmaText(170, 545, 515, 44, "X   " + Tr("{0} World", Tr(FishingContent.Worlds[baitWorld])) + "   ›", 24,
                    "Nunito-ExtraBold", FigmaWhite);
            FigmaText(854, 249, 320, 47, kind == 0 ? (baitWorld == 0 ? "Great for small lake fish." : "Great for local fish.") :
                kind == 5 ? "Attracts the Master Fish." : "Attracts select species.", 23, "Nunito-Medium");
            DrawCompatibleBaitFish(bait, requestedPage, new Rect(760, 363, 98, 71), 108, figmaLive);
            if (baitFishPages > 1)
            {
                ShoulderHint(1001, "L");
                FigmaText(1040, 313, 88, 35, $"{baitFishPage + 1} / {baitFishPages}", 22, "Nunito-ExtraBold");
                ShoulderHint(1130, "R");
            }
            Reveal(DrawCleanBaitIcon(new Rect(773, 468, 47, 46), baitWorld, kind, figmaLive), Vector2.up * 6);
            FigmaText(818, 472, 82, 43, profile.baitStock[bait] + "/10", 30, "Baloo2-ExtraBold", FigmaWhite);
            int cost = CanEmergencyRefill(bait) ? 0 : FishingContent.BaitPrice(bait);
            FigmaText(1058, 475, 75, 34, cost.ToString(), 32, "Baloo2-ExtraBold", FigmaWhite);
            FigmaText(920, 530, 164, 49, BaitActionLabel(bait), 32, "Nunito-ExtraBold");
            shopStatus = FigmaText(206, 625, 865, 32, notice ?? "", 24, "Nunito-ExtraBold", FigmaWhite, outline: true);
        }

        private void ShoulderHint(float x, string letter)
        {
            FigmaArt("light-panel", new Rect(x, 317, 39, 26), figmaLive);
            FigmaText(x, 314, 39, 32, letter, 20, "Nunito-ExtraBold");
        }

        private static Rect BaitIconUv(int index)
        {
            Rect crop = GridUv(index, 3, 2);
            crop.y += .13f;
            crop.height -= .13f;
            return crop;
        }

        private void FigmaCollection()
        {
            Art(new Rect(926, 103, 59, 58), "Figma/title-icon-collection");
            FigmaText(990, 98, 202, 68, Tr(CollectionFilterName) + "  " + CollectionCount, 28, color: FigmaWhite, align: TextAnchor.MiddleLeft);
            int start = collectionPage * CollectionPageSize;
            int end = Mathf.Min(start + CollectionPageSize, CollectionSize);
            for (int i = start; i < end; i++)
            {
                int slot = i - start;
                int id = CollectionId(i);
                int fishWorld = id / 16;
                int index = id % 16;
                int x = 77 + slot % 5 * 228;
                int y = 192 + slot / 5 * 200;
                bool found = profile.fish[id].discovered;
                string tileKey = found ? "fish-tile" : "fish-locked";
                Rect tileBounds = CollectionTileBounds(tileKey, x, y);
                RawImage plate = FigmaArt(tileKey, tileBounds);
                var illustration = DrawCollectionFish(fishWorld, index, x, y, found);
                var record = profile.fish[id];
                if (found && record.showDiscovery)
                {
                    record.showDiscovery = false;
                    MarkDirty();
                    Reveal(illustration, Vector2.down * 18, .36f);
                    WaterDrops(x + 107, y + 108, page);
                }
                Text name = FigmaText(x + 40, y + 139, 168, 35, found ? FishingContent.Species[fishWorld][index] : "???",
                    25, "Nunito-ExtraBold", parent: page);
                FitFigmaText(name, 168, 35, true);
                Choice choice = FigmaChoice(x, y, 214, 179, () => SelectCollectionFish(id), () => InspectCollectionFish(id), showFocus: !found);
                choice.pointerOnly = false;
                FigmaWorldIcon(new Rect(5, 140, 34, 33), fishWorld, choice.transform);
                if (found)
                {
                    choice.visualFocus = selected =>
                    {
                        string key = selected ? "fish-tile-selected" : "fish-tile";
                        FigmaLayer layer = figmaLayers[key];
                        SetArt(plate, CollectionTileBounds(key, x, y),
                            "Figma/" + (string.IsNullOrEmpty(layer.resource) ? key : layer.resource), ArtFull, false);
                    };
                }
            }

            FigmaAction(new Rect(476, 582, 99, 48), "L  ‹", () => TurnCollectionPage(-1), fontSize: 23);
            FigmaArt("button-blue", new Rect(575, 582, 130, 48));
            FigmaText(575, 582, 130, 48, CollectionPageCaption, 23, color: FigmaWhite, parent: page);
            FigmaAction(new Rect(705, 582, 99, 48), "›  R", () => TurnCollectionPage(1), fontSize: 23);
            DrawCollectionFilters(654);
            back = () => Show(collectionReturn);
            FigmaChoice(1117, 662, 146, 42, () => SelectCollectionFish(inspectedWorld * 16 + inspectedFish), showFocus: false);
            FigmaChoice(21, 662, 145, 40, back, showFocus: false);
            Focus(CollectionSlot - start);
        }

        private const int CollectionPageSize = 10;
        private int collectionFilter = -1;
        private int CollectionOffset => Mathf.Max(0, collectionFilter) * 16;
        private int CollectionSize => collectionFilter < 0 ? profile.fish.Length : FishingContent.Species[collectionFilter].Length;
        private string CollectionFilterName => collectionFilter < 0 ? "All" : FishingContent.Worlds[collectionFilter];

        private void DrawCollectionFilters(int y)
        {
            for (int filter = -1; filter < FishingContent.Worlds.Length; filter++)
            {
                int worldFilter = filter;
                string name = filter < 0 ? "All" : FishingContent.Worlds[filter];
                Rect bounds = new Rect(237 + (filter + 1) * 163, y, 154, 48);
                System.Action apply = () =>
                {
                    collectionFilter = worldFilter;
                    collectionPage = 0;
                    InspectCollectionFish(CollectionId(0));
                    Show(Screen.Collection);
                };
                if (figmaLive)
                    FigmaAction(bounds, name, apply, icon: filter == collectionFilter ? "Motion/check" : null, fontSize: 24);
                else
                    Button(bounds, filter == collectionFilter ? "» " + Tr(name) : name, apply);
            }
        }

        private int CollectionPages => (CollectionSize + CollectionPageSize - 1) / CollectionPageSize;
        private string CollectionPageCaption => (collectionPage + 1) + " / " + CollectionPages;
        private string CollectionCount => (collectionFilter < 0
            ? System.Array.FindAll(profile.fish, fish => fish.discovered).Length
            : profile.Discovered(collectionFilter)) + "/" + CollectionSize;

        // Keep the original Figma display order for Lake.
        private int CollectionId(int slot) => (slot + CollectionOffset) switch { 6 => 7, 7 => 8, 8 => 6, var id => id };
        private int CollectionSlot => ((inspectedWorld * 16 + inspectedFish) switch { 6 => 8, 7 => 6, 8 => 7, var id => id }) - CollectionOffset;

        private void InspectCollectionFish(int id)
        {
            inspectedWorld = id / 16;
            inspectedFish = id % 16;
        }

        private void TurnCollectionPage(int direction)
        {
            collectionPage = (collectionPage + direction + CollectionPages) % CollectionPages;
            InspectCollectionFish(CollectionId(collectionPage * CollectionPageSize));
            Show(Screen.Collection);
        }

        private Rect CollectionTileBounds(string key, int x, int y)
        {
            Rect bounds = figmaLayers[key].Bounds;
            Vector2 origin = key switch
            {
                "fish-tile-selected" => new Vector2(77, 192),
                "fish-tile" => new Vector2(305, 192),
                _ => new Vector2(761, 392)
            };
            bounds.position += new Vector2(x, y) - origin;
            return bounds;
        }

        private RawImage DrawCollectionFish(int fishWorld, int species, int x, int y, bool found)
        {
            Rect bounds = new Rect(x + 13, y + 8, 188, 130);
            RawImage art = CatchIllustration(bounds, fishWorld, species);
            if (!found) art.color = new Color32(21, 26, 31, 255);
            return art;
        }

        private void SelectCollectionFish(int id)
        {
            InspectCollectionFish(id);
            if (!profile.fish[id].discovered) return;
            Show(Screen.Fish);
        }

        private void FigmaFish()
        {
            FishRecord record = profile.fish[inspectedWorld * 16 + inspectedFish];
            CatchIllustration(new Rect(121, 184, 377, 234), inspectedWorld, inspectedFish, figmaLive);
            // Extend the header's own blue gradient over the baked dropdown glyph.
            Art(new Rect(1124, 99, 33, 29), "Figma/screen16-chrome",
                new Rect(1104f / 1207, 1f - 30f / 636, 33f / 1207, 1f / 636), figmaLive, false);
            FigmaWorldIcon(new Rect(924, 84, 59, 58), inspectedWorld);
            FigmaText(982, 79, 158, 68, FishingContent.Worlds[inspectedWorld], 34, "Nunito-ExtraBold", FigmaWhite);
            FigmaText(122, 426, 374, 60, FishingContent.Species[inspectedWorld][inspectedFish], 38, "Baloo2-Bold");
            FigmaText(247, 479, 123, 28, inspectedFish == 15 ? "Master Fish" : inspectedFish >= 9 ? "Rare" : "Common",
                21, "Nunito-Black", FigmaWhite);
            float min = FishingContent.MinWeight(inspectedWorld, inspectedFish);
            string[] values = { FishingContent.Worlds[inspectedWorld], min.ToString("0.0") + "–" +
                FishingContent.MaxWeight(inspectedWorld, inspectedFish).ToString("0.0") + " kg", record.best.ToString("0.0") + " kg",
                record.caught.ToString(), record.stored.ToString() };
            var labels = new Text[values.Length];
            int commonSize = 29;
            for (int i = 0; i < values.Length; i++)
            {
                Text label = FigmaText(963, 175 + i * 65, 180, 42, values[i], commonSize, "Nunito-ExtraBold");
                labels[i] = label;
                FitFigmaText(label, 180, 42, true);
                commonSize = label.fontSize;
            }
            foreach (Text label in labels) label.fontSize = commonSize;
            if (record.stored > 0)
                FigmaAction(new Rect(676, 543, 401, 70), "Sell Stored Fish", () =>
                {
                    record.stored--;
                    profile.coins += FishingContent.FishValue(inspectedWorld, inspectedFish, min);
                    MarkDirty();
                    Show(Screen.Fish);
                });
            else
            {
                FigmaArt("button-blue", new Rect(676, 543, 401, 70), figmaLive);
                FigmaText(676, 543, 401, 70, "Sell Stored Fish", 30, color: FigmaWhite);
            }
            back = () => { collectionPage = CollectionSlot / CollectionPageSize; Show(Screen.Collection); };
            FigmaAction(new Rect(76, 560, 223, 55), "‹  Previous", () => MoveFigmaFish(-1), fontSize: 25);
            FigmaAction(new Rect(336, 560, 223, 55), "Next Fish  ›", () => MoveFigmaFish(1), fontSize: 25);
            FigmaChoice(21, 662, 145, 40, back, showFocus: false);
        }

        private bool FindNextCollectionFish(int direction)
        {
            int slot = CollectionSlot;
            for (int offset = 1; offset < CollectionSize; offset++)
            {
                int next = (slot + offset * direction + CollectionSize) % CollectionSize;
                int id = CollectionId(next);
                if (!profile.fish[id].discovered) continue;
                InspectCollectionFish(id);
                collectionPage = next / CollectionPageSize;
                return true;
            }
            return false;
        }

        private void MoveFigmaFish(int direction)
        {
            if (FindNextCollectionFish(direction))
            {
                Show(Screen.Fish);
                Focus(choices.Count - (direction > 0 ? 2 : 3));
                PaintFocus(false);
                return;
            }
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FigmaFocus : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Rect rect = rectTransform.rect;
            const float width = 4;
            float radius = Mathf.Min(rect.height * .5f, 24f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 center = Corner(rect, i, radius);
                for (int j = 0; j < 9; j++)
                {
                    float angle = Mathf.Deg2Rad * (90f * i + 11.25f * j);
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    vertices.AddVert(center + direction * radius, color, Vector2.zero);
                    vertices.AddVert(center + direction * (radius - width), color, Vector2.zero);
                }
            }
            for (int i = 0; i < 36; i++)
            {
                int current = i * 2;
                int next = (i + 1) % 36 * 2;
                vertices.AddTriangle(current, next, current + 1);
                vertices.AddTriangle(current + 1, next, next + 1);
            }
        }

        private static Vector2 Corner(Rect r, int index, float radius) => index switch
        {
            0 => new Vector2(r.xMax - radius, r.yMax - radius),
            1 => new Vector2(r.xMin + radius, r.yMax - radius),
            2 => new Vector2(r.xMin + radius, r.yMin + radius),
            _ => new Vector2(r.xMax - radius, r.yMin + radius)
        };
    }
}
