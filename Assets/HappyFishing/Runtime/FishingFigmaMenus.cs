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
                FigmaText(940, 151, 254, 47, profile.coins.ToString("N0") + " coins", 32, "Nunito-ExtraBold",
                    FigmaWhite, outline: true);
                DrawFigmaShopCard(175, "Fishing Rods", "rod2", null, () =>
                {
                    inspectedRod = profile.rod;
                    Show(Screen.Rods);
                });
                DrawFigmaShopCard(665, "Bait", "bait" + (profile.bait / 6), BaitIconUv(profile.bait % 6),
                    () => OpenBait(Screen.Shop));
                back = () => Show(shopReturn);
            }
            else
            {
                FigmaArt("light-panel", new Rect(292, 220, 696, 269), figmaLive);
                FigmaText(331, 252, 618, 182,
                    screen == Screen.Credits ? "Happy Fishing\n\nConcept, visual design and artwork\nMaria Racila" :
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

        private void DrawFigmaShopCard(float x, string title, string key, Rect? uv, Action select)
        {
            FigmaArt("light-panel", new Rect(x, 220, 440, 360), figmaLive);
            Art(new Rect(x + 44, 234, 352, 247), key, uv, figmaLive);
            FigmaArt("button-blue", new Rect(x + 62, 489, 315, 56), figmaLive);
            FigmaText(x + 63, 490, 313, 54, title, 32, "Nunito-ExtraBold", FigmaWhite, outline: true);
            FigmaChoice(x + 62, 489, 315, 56, select);
        }

        private void FigmaSettings()
        {
            AddFigmaSetting(new Rect(693, 142, 408, 36), d => draftMusic = Mathf.Clamp01(draftMusic + d * .05f));
            AddFigmaSetting(new Rect(693, 215, 408, 36), d => draftEffects = Mathf.Clamp01(draftEffects + d * .05f));
            AddFigmaSetting(new Rect(697, 282, 298, 42), _ => draftVibration = !draftVibration);
            AddFigmaSetting(new Rect(699, 355, 298, 42), _ => draftEasy = !draftEasy);
            AddFigmaSetting(new Rect(699, 500, 298, 42), _ => draftHints = !draftHints);
            back = () => Show(settingsReturn);
            FigmaChoice(312, 576, 315, 69, back);
            FigmaChoice(755, 575, 315, 70, ApplySettings);
            DrawFigmaSettingValues();
        }

        private void AddFigmaSetting(Rect bounds, Action<int> change)
        {
            Choice choice = FigmaChoice(bounds.x, bounds.y, bounds.width, bounds.height, () =>
            {
                change(1);
                DrawFigmaSettingValues();
            });
            choice.adjust = direction =>
            {
                change(direction);
                DrawFigmaSettingValues();
            };
        }

        private void ApplySettings()
        {
            profile.music = draftMusic;
            profile.effects = draftEffects;
            profile.vibration = draftVibration;
            profile.hints = draftHints;
            profile.easy = draftEasy;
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
            Toggle(697, 282, draftVibration, "ON", "OFF");
            Toggle(699, 355, draftEasy, "Easy", "Normal");
            Toggle(699, 500, draftHints, "ON", "OFF");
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
            back = () => Show(Screen.Shop);
            FigmaChoice(21, 662, 145, 40, back, showFocus: false);
            FigmaChoice(1117, 662, 146, 42, back, showFocus: false);
            Focus(inspectedRod);
            DrawFigmaRodDetails(inspectedRod);
        }

        private void DrawFigmaRodDetails(int rod)
        {
            inspectedRod = rod;
            RefreshFigmaLive();
            Art(new Rect(269, 487, 82, 109), "rod" + rod, parent: figmaLive);
            foreach (string key in new[] { "rod-power", "rod-control", "rod-durability" })
            {
                Rect bar = figmaLayers[key].Bounds;
                bar.width = Mathf.Lerp(bar.width, 170, rod / 5f);
                FigmaArt(key, bar, figmaLive);
            }
            FigmaText(388, 480, 270, 43, FishingContent.Rods[rod], 35, "Baloo2-Bold", align: TextAnchor.MiddleLeft);
            FigmaText(388, 524, 235, 30, "maximum " + FishingContent.Capacity[rod] + " kg", 25,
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

                Choice card = FigmaChoice(x, y, 174, 152, () =>
                {
                    DrawFigmaBaitDetails(candidate);
                    Focus(baitCards.Length);
                    PaintFocus(false);
                }, () => DrawFigmaBaitDetails(candidate), showFocus: false);
                card.pointerOnly = false;
            }
            FigmaChoice(861, 530, 234, 49, () => EquipmentAction(false));
            if (baitReturn == Screen.Shop)
                FigmaChoice(374, 546, 150, 47, () =>
                {
                    inspectedBait = ((inspectedBait / 6 + 1) % 4) * 6;
                    Show(Screen.Bait);
                });
            back = () =>
            {
                if (baitReturn == Screen.OutOfBait && profile.bait / 6 == world && profile.baitStock[profile.bait] > 0)
                    Show(Screen.Cast);
                else Show(baitReturn);
            };
            FigmaChoice(1117, 662, 146, 42, back);
            FigmaChoice(21, 662, 145, 40, back, showFocus: false);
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

        private void DrawFigmaBaitDetails(int bait)
        {
            inspectedBait = bait;
            RefreshFigmaLive();
            int baitWorld = bait / 6;
            int kind = bait % 6;
            SetBaitCardSelection(kind);
            DrawCleanBaitIcon(new Rect(906, 156, 86, 86), baitWorld, kind, figmaLive);
            Text baitName = FigmaText(753, 178, 149, 54, FishingContent.Baits[baitWorld][kind], 38,
                "Nunito-Bold", align: TextAnchor.MiddleLeft);
            baitName.resizeTextForBestFit = true;
            baitName.resizeTextMinSize = 19;
            baitName.resizeTextMaxSize = 38;
            FigmaText(854, 249, 320, 47, kind == 0 ? (baitWorld == 0 ? "Great for small lake fish." : "Great for local fish.") :
                kind == 5 ? "Attracts the Master Fish." : "Attracts select species.", 23, "Nunito-Medium");
            int slot = 0;
            // Fish Bait and Bread share a catch pool. Preview different examples from that pool.
            int startSpecies = kind == 4 ? 4 : kind == 5 ? 15 : 0;
            for (int offset = 0; offset < 16 && slot < 4; offset++)
            {
                int species = (startSpecies + offset) % 16;
                if (!FishingContent.Compatible(bait, baitWorld, species)) continue;
                Rect bounds = new Rect(760 + slot++ * 108, 363, 98, 71);
                DrawBaitPreviewFish(bounds, baitWorld, species);
            }
            DrawCleanBaitIcon(new Rect(773, 468, 47, 46), baitWorld, kind, figmaLive);
            FigmaText(818, 472, 82, 43, profile.baitStock[bait] + "/10", 30, "Baloo2-ExtraBold", FigmaWhite);
            int cost = CanEmergencyRefill(bait) ? 0 : FishingContent.BaitPrice(bait);
            FigmaText(1058, 475, 75, 34, cost.ToString(), 32, "Baloo2-ExtraBold", FigmaWhite);
            string action = !FishingContent.BaitAvailable(profile, bait) ? "Locked" : profile.baitStock[bait] > 0 ? "Apply" :
                cost == 0 ? "Claim Bait" : "Refill";
            FigmaText(920, 530, 164, 49, action, 36, "Nunito-ExtraBold");
            shopStatus = FigmaText(206, 625, 865, 32, notice ?? "", 24, "Nunito-ExtraBold", FigmaWhite, outline: true);
        }

        private void DrawBaitPreviewFish(Rect bounds, int fishWorld, int species)
        {
            string key = "collection-fish-" + species;
            if (fishWorld == 0 && species != 6 && species != 9 && figmaLayers.ContainsKey(key))
            {
                Art(bounds, "Figma/" + key, parent: figmaLive);
                return;
            }
            int atlasIndex = CollectionFishAtlasIndex(fishWorld, species);
            Rect crop = GridUv(atlasIndex, 5, 2);
            Vector2Int row = BaitFishRows[fishWorld * 2 + atlasIndex / 5];
            const float sheetHeight = 1086f;
            crop.y = 1 - row.y / sheetHeight;
            crop.height = (row.y - row.x) / sheetHeight;
            Art(bounds, FishSheets[fishWorld], crop, figmaLive);
        }

        // Vertical artwork bounds inside the original 1086 px fish sheets, top then bottom row.
        private static readonly Vector2Int[] BaitFishRows =
        {
            new Vector2Int(207, 451), new Vector2Int(592, 821),
            new Vector2Int(270, 476), new Vector2Int(603, 822),
            new Vector2Int(245, 465), new Vector2Int(588, 828),
            new Vector2Int(221, 479), new Vector2Int(579, 896)
        };

        private static Rect BaitIconUv(int index)
        {
            Rect crop = GridUv(index, 3, 2);
            crop.y += .13f;
            crop.height -= .13f;
            return crop;
        }

        private void FigmaCollection()
        {
            FigmaWorldIcon(new Rect(926, 103, 59, 58), inspectedWorld);
            FigmaText(993, 98, 165, 68, FishingContent.Worlds[inspectedWorld] + " " +
                profile.Discovered(inspectedWorld) + "/16", 28, color: FigmaWhite, align: TextAnchor.MiddleLeft);
            int start = collectionPage * 10;
            int end = Mathf.Min(start + 10, 16);
            for (int i = start; i < end; i++)
            {
                int slot = i - start;
                int index = CollectionSpecies(i);
                int x = 77 + slot % 5 * 228;
                int y = 192 + slot / 5 * 200;
                bool found = profile.fish[inspectedWorld * 16 + index].discovered;
                string tileKey = found ? "fish-tile" : "fish-locked";
                Rect tileBounds = CollectionTileBounds(tileKey, x, y);
                RawImage plate = FigmaArt(tileKey, tileBounds);
                DrawCollectionFish(index, x, y, found);
                FigmaText(x + 10, y + 139, 194, 35, found ? FishingContent.Species[inspectedWorld][index] : "???",
                    25, "Nunito-ExtraBold", parent: page);
                Choice choice = FigmaChoice(x, y, 214, 179, () => SelectFigmaFish(index), () => inspectedFish = index, showFocus: !found);
                choice.pointerOnly = false;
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

            Choice selector = FigmaChoice(555, 577, 170, 54, () =>
            {
                collectionPage = 1 - collectionPage;
                inspectedFish = collectionPage * 10;
                Show(Screen.Collection);
            });
            selector.adjust = delta =>
            {
                inspectedWorld = (inspectedWorld + delta + 4) % 4;
                collectionPage = 0;
                inspectedFish = 0;
                Show(Screen.Collection);
                Focus(choices.Count - 3);
                PaintFocus(false);
            };
            FigmaText(565, 609, 150, 25, (collectionPage + 1) + " / 2", 16, color: FigmaWhite, outline: true);
            back = () => Show(collectionReturn);
            FigmaChoice(1117, 662, 146, 42, () => SelectFigmaFish(inspectedFish), showFocus: false);
            FigmaChoice(21, 662, 145, 40, back, showFocus: false);
            int focusedSlot = inspectedFish;
            for (int i = start; i < end; i++) if (CollectionSpecies(i) == inspectedFish) focusedSlot = i;
            Focus(Mathf.Clamp(focusedSlot - start, 0, end - start - 1));
        }

        private int CollectionSpecies(int slot) => inspectedWorld != 0 ? slot : slot switch
        {
            6 => 7, 7 => 8, 8 => 6, _ => slot
        };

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

        private void DrawCollectionFish(int species, int x, int y, bool found)
        {
            string key = "collection-fish-" + species;
            if (inspectedWorld == 0 && figmaLayers.TryGetValue(key, out FigmaLayer layer) &&
                (found != (species == 6 || species == 9)))
            {
                Rect position = layer.Bounds;
                position.position += new Vector2(x, y);
                FigmaArt(key, position);
                return;
            }
            int atlasIndex = CollectionFishAtlasIndex(inspectedWorld, species);
            RawImage art = Art(new Rect(x + 13, y + 8, 188, 130), FishSheets[inspectedWorld], GridUv(atlasIndex, 5, 2));
            if (!found) art.color = new Color32(21, 26, 31, 255);
        }

        private static int CollectionFishAtlasIndex(int fishWorld, int species) =>
            fishWorld == 0 && species < 10 ? (species switch { 6 => 8, 7 => 6, 8 => 7, _ => species }) :
            FishArtIndex(fishWorld, species);

        private void SelectFigmaFish(int index)
        {
            if (!profile.fish[inspectedWorld * 16 + index].discovered) return;
            inspectedFish = index;
            Show(Screen.Fish);
        }

        private void FigmaFish()
        {
            FishRecord record = profile.fish[inspectedWorld * 16 + inspectedFish];
            if (inspectedWorld == 0 && inspectedFish == 0) FigmaArt("native-detail-roach", parent: figmaLive);
            else FeaturedFigmaFish(new Rect(121, 184, 377, 234), inspectedWorld, inspectedFish, .18286f, .62f);
            FigmaWorldIcon(new Rect(924, 84, 59, 58), inspectedWorld);
            FigmaText(982, 79, 158, 68, FishingContent.Worlds[inspectedWorld], 34, "Nunito-ExtraBold", FigmaWhite);
            FigmaText(122, 426, 374, 60, FishingContent.Species[inspectedWorld][inspectedFish], 38, "Baloo2-Bold");
            FigmaText(247, 479, 123, 28, inspectedFish == 15 ? "Master Fish" : inspectedFish >= 9 ? "Rare" : "Common",
                21, "Nunito-Black", FigmaWhite);
            float min = FishingContent.MinWeight(inspectedWorld, inspectedFish);
            string[] values = { FishingContent.Worlds[inspectedWorld], min.ToString("0.0") + "–" +
                FishingContent.MaxWeight(inspectedWorld, inspectedFish).ToString("0.0") + " kg", record.best.ToString("0.0") + " kg",
                record.caught.ToString(), record.stored.ToString() };
            for (int i = 0; i < values.Length; i++)
                FigmaText(955, 175 + i * 65, 196, 42, values[i], 29, "Nunito-ExtraBold");
            if (record.stored > 0)
                FigmaChoice(676, 543, 401, 70, () =>
                {
                    record.stored--;
                    profile.coins += FishingContent.FishValue(inspectedWorld, inspectedFish, min);
                    MarkDirty();
                    Show(Screen.Fish);
                });
            back = () => { collectionPage = inspectedFish / 10; Show(Screen.Collection); };
            FigmaChoice(76, 560, 223, 55, () => MoveFigmaFish(-1));
            FigmaChoice(336, 560, 223, 55, () => MoveFigmaFish(1));
            FigmaChoice(21, 662, 145, 40, back, showFocus: false);
        }

        private void MoveFigmaFish(int direction)
        {
            for (int offset = 1; offset < 16; offset++)
            {
                int candidate = (inspectedFish + offset * direction + 16) % 16;
                if (!profile.fish[inspectedWorld * 16 + candidate].discovered) continue;
                inspectedFish = candidate;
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
