using System;
using UnityEngine;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private void DrawShop()
        {
            Background(fishing: shopReturn == Screen.Cast || shopReturn == Screen.Pause);
            Header("Shop");
            Art(new Rect(96, 148, 1088, 438), "Figma/shop-panel", preserveAspect: false);
            DrawShopCoins();
            Choice rods = Button(new Rect(176, 187, 432, 346), "", () =>
            {
                OpenRods(Screen.Shop);
            });
            Art(new Rect(32, 16, 368, 252), "rod" + profile.rod, parent: rods.transform);
            Label(new Rect(12, 275, 408, 54), "Fishing Rods", 36, Gold, parent: rods.transform, title: true);
            Choice bait = Button(new Rect(672, 187, 432, 346), "", () => OpenBait(Screen.Shop));
            Art(new Rect(32, 16, 368, 252), "bait" + (profile.bait / 6), GridUv(profile.bait % 6, 3, 2), bait.transform);
            Label(new Rect(12, 275, 408, 54), "Bait", 36, Gold, parent: bait.transform, title: true);
            Footer("A  Select    B  Back", leave: () => Show(shopReturn));
        }

        private void DrawEquipment(bool rods)
        {
            Background(fishing: IsShopInGame);
            int baitWorld = inspectedBait / 6;
            Header(rods ? "Select Fishing Rod" : "Select Bait",
                Tr("{0} coins", profile.coins.ToString("N0")) + (rods ? "" : "   •   " + Tr(FishingContent.Worlds[baitWorld])));
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                Choice card = Button(new Rect(85 + i % 3 * 184, 172 + i / 3 * 183, 169, 163), "",
                    () => EquipmentAction(rods), preview: () => PreviewEquipment(rods, rods ? index : baitWorld * 6 + index));
                Rect slot = new Rect(11, 8, 147, 105);
                if (rods) Art(slot, "rod" + i, parent: card.transform);
                else Art(slot, "bait" + baitWorld, GridUv(i, 3, 2), card.transform);
                string name = rods ? FishingContent.Rods[i] : FishingContent.Baits[baitWorld][i];
                bool equipped = rods ? profile.rod == i : profile.bait == baitWorld * 6 + i;
                Label(new Rect(4, 111, 161, 42), equipped ? Tr(name) + "\n" + Tr("Equipped") : name, 17,
                    equipped ? Gold : White, parent: card.transform, title: true);
            }
            Panel(new Rect(646, 172, 549, 346), Ink);
            detailTitle = Label(new Rect(659, 180, 523, 60), "", 34, Gold, title: true);
            detailArtwork = Art(new Rect(687, 249, 167, 198), rods ? "rod0" : "bait0");
            detailBody = Label(new Rect(865, 244, 313, 200), "", 22, White, TextAnchor.MiddleLeft);
            Rect actionBounds = new Rect(680, 451, 481, 53);
            Transform actionFace = rods ? Button(actionBounds, "", () => EquipmentAction(true)).transform :
                Panel(actionBounds, Gold).transform;
            confirmLabel = Label(new Rect(6, 2, 469, 49), "", 23, rods ? White : Ink, parent: actionFace, title: true);
            shopStatus = Label(new Rect(91, 526, 1098, 36), notice ?? "", 21, Gold);
            if (!rods && baitReturn == Screen.Shop)
                Label(new Rect(85, 570, 307, 60), "X  Change World", 23, White);
            Action leave = rods ? () => Show(rodReturn) : CloseBait;
            if (rods) Button(new Rect(883, 570, 312, 60), "Confirm", leave);
            Focus(rods ? inspectedRod : inspectedBait % 6);
            PreviewEquipment(rods, rods ? inspectedRod : inspectedBait);
            Footer("A  Select    B  Back", leave: leave);
        }

        private bool IsShopInGame => shopReturn == Screen.Pause || shopReturn == Screen.Cast ||
            (screen == Screen.Bait && baitReturn != Screen.Shop);

        private void PreviewEquipment(bool rods, int index, int requestedPage = 0)
        {
            if (rods)
            {
                inspectedRod = index;
                LocalizeLabel(detailTitle, FishingContent.Rods[index]);
                SetArt(detailArtwork, new Rect(687, 249, 167, 198), "rod" + index, ArtFull);
                LocalizeLabel(detailBody, Tr("Maximum: {0} kg", FishingContent.Capacity[index]) + "\n\n"
                    + Tr("Power: {0} / 6", index + 1) + "\n" + Tr("Control: {0} / 6", index + 1)
                    + "\n" + Tr("Durability: {0} / 6", index + 1));
                LocalizeLabel(confirmLabel, profile.ownedRods[index] ? "Equip Rod" :
                    FishingContent.RodAvailable(profile, index) ? Tr("Buy for {0} coins", FishingContent.RodPrices[index]) : "Locked");
            }
            else
            {
                inspectedBait = index;
                int baitWorld = index / 6;
                int kind = index % 6;
                LocalizeLabel(detailTitle, FishingContent.Baits[baitWorld][kind]);
                SetArt(detailArtwork, new Rect(674, 260, 187, 174), "bait" + baitWorld, GridUv(kind, 3, 2));
                if (baitPreview)
                {
                    baitPreview.gameObject.SetActive(false);
                    Destroy(baitPreview.gameObject);
                }
                baitPreview = Box(page, "Compatible fish", new Rect(855, 246, 328, 194));
                DrawCompatibleBaitFish(index, requestedPage, new Rect(0, 53, 77, 66), 82, baitPreview);
                Label(new Rect(0, 0, 328, 48), "Works for", 23, White, parent: baitPreview);
                Label(new Rect(0, 122, 328, 34), BaitPageHint(), 19, White, parent: baitPreview);
                detailBody.text = "";
                Label(new Rect(0, 158, 328, 32), Tr("Remaining: {0}/10", profile.baitStock[index]),
                    20, White, parent: baitPreview);

                LocalizeLabel(confirmLabel, "A  " + Tr(BaitActionLabel(index)));
            }
        }

        private RectTransform baitPreview;

        private string BaitPageHint() => $"L   {baitFishPage + 1} / {baitFishPages}   R";

        private string BaitActionLabel(int bait)
        {
            if (!FishingContent.BaitAvailable(profile, bait)) return "Locked";
            if (profile.baitStock[bait] == 0) return "Buy";
            return profile.bait == bait ? "Confirm" : "Apply";
        }

        private void DrawCompatibleBaitFish(int bait, int requestedPage, Rect slot, float spacing, Transform parent)
        {
            const int perPage = 4;
            int region = bait / 6;
            int kind = bait % 6;
            int speciesCount = FishingContent.Species[region].Length;
            // Lead with the master on its bait and vary the first preview for Fish Bait and Bread.
            int first = kind == 5 ? speciesCount - 1 : kind == 4 ? 4 : 0;
            var compatible = new System.Collections.Generic.List<int>(speciesCount);
            for (int offset = 0; offset < speciesCount; offset++)
            {
                int species = (first + offset) % speciesCount;
                if (FishingContent.Compatible(bait, region, species)) compatible.Add(species);
            }

            baitFishPages = Mathf.Max(1, (compatible.Count + perPage - 1) / perPage);
            baitFishPage = (requestedPage % baitFishPages + baitFishPages) % baitFishPages;
            int start = baitFishPage * perPage;
            for (int i = start; i < Mathf.Min(start + perPage, compatible.Count); i++)
            {
                Reveal(CatchIllustration(slot, region, compatible[i], parent), Vector2.right * 15);
                slot.x += spacing;
            }
        }

        private bool CanEmergencyRefill(int index)
        {
            if (index % 6 != 0 || profile.baitStock[index] != 0 || profile.coins >= FishingContent.BaitPrice(index))
                return false;
            for (int i = index; i < index + 6; i++)
                if (profile.baitStock[i] > 0) return false;
            return true;
        }

        private void EquipmentAction(bool rods)
        {
            if (rods)
            {
                int rod = inspectedRod;
                if (profile.ownedRods[rod] && profile.rod == rod) { Show(rodReturn); return; }
                if (!profile.ownedRods[rod])
                {
                    if (!FishingContent.RodAvailable(profile, rod)) { LocalizeLabel(shopStatus, "Progress further to unlock this rod."); return; }
                    int cost = FishingContent.RodPrices[rod];
                    if (profile.coins < cost) { LocalizeLabel(shopStatus, "You need more coins for this rod."); return; }
                    profile.coins -= cost;
                    profile.ownedRods[rod] = true;
                }
                profile.rod = rod;
                MarkDirty();
                Show(Screen.Rods, Tr("{0} equipped.", Tr(FishingContent.Rods[rod])));
                return;
            }
            int bait = inspectedBait;
            if (!FishingContent.BaitAvailable(profile, bait)) { LocalizeLabel(shopStatus, "Progress further to unlock this bait."); return; }
            if (profile.baitStock[bait] == 0)
            {
                int cost = CanEmergencyRefill(bait) ? 0 : FishingContent.BaitPrice(bait);
                if (profile.coins < cost) { LocalizeLabel(shopStatus, "You need more coins to refill this bait."); return; }
                profile.coins -= cost;
                profile.baitStock[bait] = cost == 0 ? 3 : 10;
                MarkDirty();
                Show(Screen.Bait);
                return;
            }
            if (profile.bait == bait) { CloseBait(); return; }
            profile.bait = bait;
            MarkDirty();
            Show(Screen.Bait, Tr("{0} equipped.", Tr(FishingContent.Baits[bait / 6][bait % 6])));
            if (figmaLive) Accent("check", new Rect(863, 534, 36, 36), Vector2.up * 4, .48f);
        }

        private void DrawCollection()
        {
            Background(fishing: collectionReturn == Screen.Pause);
            Header("Fish Collection", Tr(CollectionFilterName) + "   •   " + CollectionCount);
            int start = collectionPage * CollectionPageSize;
            int end = Mathf.Min(start + CollectionPageSize, CollectionSize);
            for (int i = start; i < end; i++)
            {
                int slot = i - start;
                int id = CollectionId(i);
                bool found = profile.fish[id].discovered;
                Choice card = Button(new Rect(80 + slot % 5 * 226, 166 + slot / 5 * 180, 207, 159), "",
                    () => SelectCollectionFish(id), found ? Blue : Ink, preview: () => InspectCollectionFish(id));
                CatchIllustration(new Rect(12, 5, 183, 99), id / 16, id % 16, card.transform).color = found ? White : Ink;
                FigmaWorldIcon(new Rect(6, 112, 36, 35), id / 16, card.transform);
                Label(new Rect(44, 105, 158, 46), found ? FishingContent.Species[id / 16][id % 16] : "???",
                    20, found ? White : Muted, parent: card.transform, title: true);
            }
            Button(new Rect(420, 557, 140, 55), "L  ‹", () => TurnCollectionPage(-1));
            Label(new Rect(560, 557, 160, 55), CollectionPageCaption, 25, White);
            Button(new Rect(720, 557, 140, 55), "›  R", () => TurnCollectionPage(1));
            DrawCollectionFilters(614);
            Focus(CollectionSlot - start);
            Footer("A  View Fish    B  Back", leave: () => Show(collectionReturn));
        }

        private void DrawFish()
        {
            Background(fishing: collectionReturn == Screen.Pause);
            Header("Fish Details", FishingContent.Worlds[inspectedWorld]);
            FishRecord record = profile.fish[inspectedWorld * 16 + inspectedFish];
            Panel(new Rect(78, 158, 504, 423), Ink);
            Label(new Rect(94, 178, 472, 64), FishingContent.Species[inspectedWorld][inspectedFish], 35, Gold, title: true);
            CatchIllustration(new Rect(118, 245, 424, 253), inspectedWorld, inspectedFish);
            Label(new Rect(94, 511, 472, 41), inspectedFish == 15 ? "Master Fish" : inspectedFish >= 9 ? "Rare" : "Common",
                25, White, title: true);

            Panel(new Rect(605, 158, 597, 423), Ink);
            int sale = FishingContent.FishValue(inspectedWorld, inspectedFish, FishingContent.MinWeight(inspectedWorld, inspectedFish));
            Label(new Rect(640, 182, 527, 279),
                Tr("Habitat: {0}", Tr(FishingContent.Worlds[inspectedWorld])) + "\n\n"
                + Tr("Typical weight: {0}–{1} kg", FishingContent.MinWeight(inspectedWorld, inspectedFish).ToString("0.0"),
                    FishingContent.MaxWeight(inspectedWorld, inspectedFish).ToString("0.0")) + "\n\n"
                + Tr("Best catch: {0} kg", record.best.ToString("0.0")) + "\n\n"
                + Tr("Total caught: {0}", record.caught) + "\n\n" + Tr("Stored fish: {0}", record.stored),
                23, White, TextAnchor.MiddleLeft);
            Button(new Rect(655, 480, 500, 58), record.stored > 0 ? Tr("Sell stored fish for +{0} coins", sale) : "No Stored Fish",
                () =>
                {
                    record.stored--;
                    profile.coins += sale;
                    MarkDirty();
                    Show(Screen.Fish);
                }, enabled: record.stored > 0);
            Button(new Rect(286, 599, 269, 48), "Previous Fish", () => MoveFish(-1), fontSize: 20);
            Button(new Rect(727, 599, 269, 48), "Next Fish", () => MoveFish(1), fontSize: 20);
            Footer("A  Select    B  Collection", leave: () => Show(Screen.Collection));
        }

        private void MoveFish(int direction)
        {
            if (FindNextCollectionFish(direction))
            {
                Show(Screen.Fish);
                Focus(choices.Count - (direction > 0 ? 1 : 2));
                PaintFocus(false);
                return;
            }
        }

        private void OpenSettings(Screen origin)
        {
            settingsReturn = origin;
            draftMusic = profile.music;
            draftEffects = profile.effects;
            draftVibration = profile.vibration;
            draftHints = profile.hints;
            draftEasy = profile.easy;
            draftLanguage = FishingLocalization.Index(profile.language);
            Show(Screen.Settings);
        }

        private void DrawSettings()
        {
            Background(fishing: settingsReturn == Screen.Pause);
            Header("Settings");
            Panel(new Rect(309, 155, 662, 399), Ink);
            Setting(0, "Music Volume", () => Mathf.RoundToInt(draftMusic * 100) + "%", steps => draftMusic = Mathf.Clamp01(draftMusic + steps * .05f));
            Setting(1, "SFX Volume", () => Mathf.RoundToInt(draftEffects * 100) + "%", steps => draftEffects = Mathf.Clamp01(draftEffects + steps * .05f));
            Setting(2, "Vibration", () => draftVibration ? "On" : "Off", _ => draftVibration = !draftVibration);
            Setting(3, "Difficulty", () => draftEasy ? "Easy" : "Normal", _ => draftEasy = !draftEasy);
            Setting(4, "Language", () => FishingLocalization.Name(draftLanguage),
                delta => draftLanguage = FishingLocalization.Cycle(draftLanguage, delta),
                fontOverride: () => FishingLocalization.LoadFont(draftLanguage));
            Setting(5, "Display Hints", () => draftHints ? "On" : "Off", _ => draftHints = !draftHints);

            Button(new Rect(358, 575, 259, 63), "Back", () => Show(settingsReturn));
            Button(new Rect(663, 575, 259, 63), "Apply", ApplySettings);
            Footer("Left / Right  Adjust    A  Select    B  Back", leave: () => Show(settingsReturn));
        }

        private void Setting(int index, string name, Func<string> value, Action<int> adjust, Func<Font> fontOverride = null)
        {
            float y = 174 + 62 * index;
            Label(new Rect(333, y, 295, 50), name, 24, White, TextAnchor.MiddleLeft, title: true);
            if (adjust == null)
            {
                Label(new Rect(686, y, 250, 50), value(), 22, Muted);
                return;
            }
            string Format() => "‹     " + (fontOverride == null ? Tr(value()) : value()) + "     ›";
            Choice choice = Button(new Rect(686, y, 250, 50), "", null);
            var label = Label(new Rect(3, 1, 244, 48), Format(), 22, White, parent: choice.transform);
            Font defaultFont = label.font;
            void Refresh()
            {
                label.font = fontOverride?.Invoke() ?? defaultFont;
                label.text = Format();
            }
            Refresh();
            choice.adjust = delta => { adjust(delta); Refresh(); PlayCue(1); };
            choice.pick = () => choice.adjust(1);
        }
    }
}
