using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private static readonly Color Ink = new Color32(6, 31, 56, 245);
        private static readonly Color Blue = new Color32(11, 82, 128, 245);
        private static readonly Color Sky = new Color32(103, 218, 246, 255);
        private static readonly Color Gold = new Color32(255, 211, 76, 255);
        private static readonly Color White = new Color32(250, 251, 235, 255);
        private static readonly Color Muted = new Color32(173, 215, 234, 255);
        private static readonly Color Green = new Color32(110, 233, 96, 255);
        private static readonly Color Red = new Color32(251, 84, 76, 255);
        private static readonly Color Wash = new Color32(6, 31, 57, 105);
        private static readonly Rect ArtFull = new Rect(0, 0, 1, 1);
        private static readonly string[] LocationRegions = { "", "river", "sea", "ocean" };

        private sealed class Choice
        {
            public RectTransform transform;
            public Image face;
            public Outline outline;
            public FigmaFocus referenceFocus;
            public bool pointerOnly;
            public Action<bool> visualFocus;
            public Color color;
            public Action pick;
            public Action preview;
            public Action<int> adjust;
            public Vector2 center;
        }

        private readonly List<Choice> choices = new List<Choice>();
        private readonly Dictionary<string, Texture2D> artwork = new Dictionary<string, Texture2D>();
        private RectTransform canvasFrame;
        private RectTransform page;
        private Font font;
        private Font headingFont;
        private int focus;
        private Vector2Int lastDirection;
        private float nextDirection;
        private Action back;
        private RectTransform track;
        private RectTransform marker;
        private RectTransform zone;
        private RectTransform timeFill;
        private Text detailTitle;
        private Text detailBody;
        private RawImage detailArtwork;
        private Text confirmLabel;
        private Text shopStatus;
        private float draftMusic;
        private float draftEffects;
        private bool draftVibration;
        private bool draftHints;
        private bool draftEasy;
        private int draftLanguage;
        private bool fromMap;

        private void CreateView()
        {
            var canvasObject = new GameObject("Happy Fishing Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Image surround = Box(canvasObject.transform, "Letterbox", Rect.zero).gameObject.AddComponent<Image>();
            surround.color = Ink;
            surround.raycastTarget = false;
            surround.rectTransform.anchorMax = Vector2.one;
            canvasFrame = Box(canvasObject.transform, "Game area", new Rect(0, 0, 1280, 720));
            canvasFrame.anchorMin = canvasFrame.anchorMax = canvasFrame.pivot = new Vector2(.5f, .5f);
            canvasFrame.anchoredPosition = Vector2.zero;
            canvasFrame.gameObject.AddComponent<RectMask2D>();
            font = Resources.Load<Font>("HappyFishing/Nunito") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            headingFont = Resources.Load<Font>("HappyFishing/LilitaOne") ?? font;
            LoadFigmaLayout();
            LoadLocalizedArtwork();
        }

        private void BuildView()
        {
            if (page)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            page = Box(canvasFrame, screen.ToString(), new Rect(0, 0, 1280, 720));
            choices.Clear();
            focus = 0;
            back = null;
            detailTitle = null;
            detailBody = null;
            detailArtwork = null;
            confirmLabel = null;
            shopStatus = null;
            track = null;
            if (!DrawFigma()) switch (screen)
            {
                case Screen.Title: DrawTitle(); break;
                case Screen.Worlds: DrawWorlds(); break;
                case Screen.Levels: DrawLevels(); break;
                case Screen.Cast:
                case Screen.Waiting:
                case Screen.Hook: DrawFishing(); break;
                case Screen.Catch: DrawCatch(); break;
                case Screen.Escaped: DrawEscape(false); break;
                case Screen.OutOfBait: DrawEscape(true); break;
                case Screen.Pause: DrawPause(); break;
                case Screen.Results: DrawResults(); break;
                case Screen.Settings: DrawSettings(); break;
                case Screen.WorldUnlocked:
                case Screen.Finished: DrawUnlock(); break;
                case Screen.Shop: DrawShop(); break;
                case Screen.Rods: DrawEquipment(true); break;
                case Screen.Bait: DrawEquipment(false); break;
                case Screen.Collection: DrawCollection(); break;
                case Screen.Fish: DrawFish(); break;
                case Screen.Credits: DrawCredits(); break;
            }
            if (shopStatus == null && !string.IsNullOrEmpty(notice))
            {
                Panel(new Rect(320, 604, 640, 47), Ink);
                Label(new Rect(334, 604, 612, 47), notice, 19, Gold);
            }
            PaintFocus(false);
        }

        private void ReadControls()
        {
            Keyboard keyboard = Keyboard.current;
            // On a Nintendo layout, A is the east button and B is south.
            bool accept = (pad?.buttonEast.wasPressedThisFrame ?? false) ||
                (keyboard?.enterKey.wasPressedThisFrame ?? false) || (screen != Screen.Bait && (keyboard?.spaceKey.wasPressedThisFrame ?? false));
            bool cancel = (pad?.buttonSouth.wasPressedThisFrame ?? false) || (keyboard?.escapeKey.wasPressedThisFrame ?? false);
            bool pause = (pad?.startButton.wasPressedThisFrame ?? false) || (keyboard?.pKey.wasPressedThisFrame ?? false);
            if (pause)
            {
                if (screen == Screen.Pause) Show(pausedScreen);
                else if (IsFishing) OpenPause();
                return;
            }
            if (cancel && back != null) { back(); return; }
            if (screen == Screen.Bait && baitReturn == Screen.Shop &&
                ((pad?.buttonNorth.wasPressedThisFrame ?? false) || (keyboard?.xKey.wasPressedThisFrame ?? false)))
            {
                NextBaitWorld();
                return;
            }
            if (screen == Screen.Collection || (screen == Screen.Bait && baitFishPages > 1))
            {
                bool previous = (pad?.leftShoulder.wasPressedThisFrame ?? false) || (keyboard?.qKey.wasPressedThisFrame ?? false);
                bool next = (pad?.rightShoulder.wasPressedThisFrame ?? false) || (keyboard?.eKey.wasPressedThisFrame ?? false);
                if (previous != next)
                {
                    if (screen == Screen.Collection)
                    {
                        TurnCollectionPage(previous ? -1 : 1);
                        return;
                    }
                    int requestedPage = baitFishPage + (next ? 1 : -1);
                    if (figmaLive) DrawFigmaBaitDetails(inspectedBait, requestedPage);
                    else PreviewEquipment(false, inspectedBait, requestedPage);
                    return;
                }
            }
            Vector2 direction = screen == Screen.Bait ? Vector2.zero : pad?.dpad.ReadValue() ?? Vector2.zero;
            if (direction.sqrMagnitude < .1f) direction = pad?.leftStick.ReadValue() ?? Vector2.zero;
            if (keyboard != null)
                direction += new Vector2(
                    (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0),
                    (keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0));
            Vector2Int digital = Vector2Int.zero;
            if (direction.sqrMagnitude >= .25f)
                digital = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
                    ? new Vector2Int(direction.x > 0 ? 1 : -1, 0)
                    : new Vector2Int(0, direction.y > 0 ? -1 : 1);
            if (digital != Vector2Int.zero && (digital != lastDirection || Time.unscaledTime >= nextDirection))
            {
                MoveFocus(digital);
                nextDirection = Time.unscaledTime + (digital == lastDirection ? .12f : .30f);
            }
            lastDirection = digital;

            Mouse mouse = Mouse.current;
            if (screen != Screen.Bait && mouse != null && (mouse.delta.ReadValue().sqrMagnitude > .1f || mouse.leftButton.wasPressedThisFrame))
            {
                Vector2 pointer = mouse.position.ReadValue();
                for (int i = 0; i < choices.Count; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(choices[i].transform, pointer)) continue;
                    if (i != focus) { focus = i; PaintFocus(true); }
                    if (mouse.leftButton.wasPressedThisFrame) accept = true;
                    break;
                }
            }
            if (!accept || screen == Screen.Waiting) return;
            PlayCue(0);
            if (screen == Screen.Hook) Strike();
            else if (choices.Count > 0) choices[focus].pick?.Invoke();
        }

        private void MoveFocus(Vector2Int direction)
        {
            if (choices.Count == 0) return;
            Choice current = choices[focus];
            if (direction.x != 0 && current.adjust != null)
            {
                current.adjust(direction.x);
                return;
            }
            int best = -1;
            float score = float.MaxValue;
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i].pointerOnly) continue;
                Vector2 offset = choices[i].center - current.center;
                float forward = Vector2.Dot(offset, direction);
                if (forward < 12) continue;
                float sideways = Mathf.Abs(Vector2.Dot(offset, new Vector2(-direction.y, direction.x)));
                float rank = forward + sideways * 3f;
                if (rank >= score) continue;
                score = rank;
                best = i;
            }
            if (best < 0) return;
            focus = best;
            PlayCue(1);
            PaintFocus(true);
        }

        private void PaintFocus(bool preview)
        {
            RefreshFigmaMenuFocus();
            for (int i = 0; i < choices.Count; i++)
            {
                bool selected = i == focus;
                Choice choice = choices[i];
                choice.visualFocus?.Invoke(selected);
                if (figmaFrame != 0 && choice.color.a == 0)
                {
                    if (choice.referenceFocus)
                    {
                        choice.referenceFocus.color = FigmaGold;
                        choice.referenceFocus.raycastTarget = false;
                        choice.referenceFocus.enabled = selected && !figmaMenu && !(i == 0 &&
                            (figmaFrame == 4 || figmaFrame == 8 || figmaFrame == 10 || figmaFrame == 12));
                    }
                    continue;
                }
                choice.outline.effectColor = selected ? Gold : new Color32(39, 125, 164, 220);
                choice.outline.effectDistance = selected ? new Vector2(3, -3) : new Vector2(1, -1);
                choice.face.color = selected ? Gold : Blue;
                Text caption = choice.face.GetComponentInChildren<Text>();
                if (caption) caption.color = selected ? Ink : White;
            }
            if (preview && choices.Count > 0) choices[focus].preview?.Invoke();
        }

        private void Focus(int index)
        {
            if (index >= 0 && index < choices.Count) focus = index;
        }

        private static RectTransform Box(Transform parent, string name, Rect rect)
        {
            var element = new GameObject(name, typeof(RectTransform));
            var transform = element.GetComponent<RectTransform>();
            transform.SetParent(parent, false);
            transform.anchorMin = transform.anchorMax = transform.pivot = new Vector2(0, 1);
            Place(transform, rect);
            return transform;
        }

        private static void Place(RectTransform transform, Rect rect)
        {
            transform.anchoredPosition = new Vector2(rect.x, -rect.y);
            transform.sizeDelta = rect.size;
        }

        private Image Panel(Rect rect, Color color, Transform parent = null)
        {
            Image image = Box(parent ?? page, "Panel", rect).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(Rect rect, string text, int size, Color color, TextAnchor alignment = TextAnchor.MiddleCenter,
            Transform parent = null, bool title = false)
        {
            Text label = Box(parent ?? page, text, rect).gameObject.AddComponent<Text>();
            label.font = title ? headingFont : font;
            label.fontSize = size;
            label.fontStyle = title && headingFont == font ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            Shadow shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(0, 14, 33, 210);
            shadow.effectDistance = new Vector2(1, -2);
            LocalizeLabel(label, text);
            return label;
        }

        private void LocalizeLabel(Text label, string text)
        {
            label.text = Tr(text);
            if (language.IsEnglish) return;
            if (language.Font) label.font = language.Font;
            if (language.IsRightToLeft && label.alignment == TextAnchor.MiddleLeft)
                label.alignment = TextAnchor.MiddleRight;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Max(12, label.fontSize / 2);
            label.resizeTextMaxSize = label.fontSize;
        }

        private Choice Button(Rect rect, string text, Action pick, Color? color = null, int fontSize = 23,
            Action preview = null, bool enabled = true)
        {
            Image panel = Panel(rect, color ?? Blue);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            var choice = new Choice
            {
                transform = panel.rectTransform, face = panel, outline = outline, color = panel.color,
                pick = pick, preview = preview, center = rect.center
            };
            Label(new Rect(5, 1, rect.width - 10, rect.height - 2), text, fontSize,
                enabled ? White : Muted, parent: panel.transform, title: true);
            if (enabled) choices.Add(choice);
            return choice;
        }

        private Texture2D Texture(string name)
        {
            if (!artwork.TryGetValue(name, out Texture2D texture))
            {
                texture = Resources.Load<Texture2D>("HappyFishing/" + name);
                artwork[name] = texture;
            }
            return texture;
        }

        private RawImage Art(Rect rect, string key, Rect? uv = null, Transform parent = null, bool preserveAspect = true)
        {
            RawImage art = Box(parent ?? page, key, rect).gameObject.AddComponent<RawImage>();
            art.raycastTarget = false;
            SetArt(art, rect, key, uv ?? ArtFull, preserveAspect);
            return art;
        }

        private void SetArt(RawImage art, Rect rect, string key, Rect uv, bool preserveAspect = true)
        {
            art.texture = LocalizedArtworkTexture(key);
            art.enabled = art.texture != null;
            art.uvRect = uv;
            if (art.enabled && preserveAspect)
            {
                float ratio = art.texture.width * uv.width / (art.texture.height * uv.height);
                float width = Mathf.Min(rect.width, rect.height * ratio);
                float height = width / ratio;
                rect = new Rect(rect.x + (rect.width - width) * .5f, rect.y + (rect.height - height) * .5f, width, height);
            }
            Place(art.rectTransform, rect);
            DrawLocalizedArtworkText(art, key, uv, rect);
        }

        private static Rect GridUv(int index, int columns, int rows, float inset = 0)
        {
            float width = 1f / columns;
            float height = 1f / rows;
            return new Rect((index % columns) * width + inset, 1f - (index / columns + 1) * height + inset,
                width - 2 * inset, height - 2 * inset);
        }

        private void Background(bool fishing = false, bool underwater = false, bool dim = true)
        {
            Panel(new Rect(0, 0, 1280, 720), Ink);
            Rect fill = new Rect(0, 0, 1280, 720);
            if (underwater) Art(fill, "underwater", preserveAspect: false);
            else if (!fishing) Art(fill, "title", preserveAspect: false);
            else DrawFishingLocation(world, level);
            if (dim) Panel(fill, Wash);
        }

        private void DrawFishingLocation(int locationWorld, int locationLevel)
        {
            LocationArt(new Rect(0, 0, 1280, 720), locationWorld, locationLevel);
            // The six transparent illustrations share a bottom edge and a common float position.
            const float scale = 1280f / 960f;
            Art(new Rect(0, 50 * scale, 650 * scale, 490 * scale),
                "Equipped/held-rod-" + profile.rod, preserveAspect: false);
        }

        private RawImage LocationArt(Rect rect, int locationWorld, int locationLevel, Transform parent = null, bool preview = false)
        {
            if (locationWorld == 0)
                return Art(rect, "spot" + (locationLevel + 1), parent: parent, preserveAspect: false);

            const float aspect = 16f / 9f;
            float width = Mathf.Min(1f, rect.width / rect.height / aspect);
            float height = Mathf.Min(1f, rect.height / rect.width * aspect);
            Rect crop = new Rect((1f - width) * .5f, (1f - height) * .5f, width, height);
            int number = locationLevel + 1;
            string region = LocationRegions[locationWorld];
            string key = region + (preview ? "-preview-" : "-location-") + number;
            if (!preview && locationWorld == 1 && locationLevel == 0)
                key = "river-location";
            return Art(rect, key, crop, parent, false);
        }

        private void WorldIcon(Rect rect, int index, Transform parent = null) =>
            Art(rect, "worlds", GridUv(index, 4, 1), parent);

        private RawImage CatchIllustration(Rect bounds, int fishWorld, int fishSpecies, Transform parent = null)
        {
            if (fishWorld == 0) return Art(bounds, FishingContent.LakeSpeciesArt(fishSpecies), parent: parent);
            string prefix = fishWorld switch
            {
                1 => "RiverCatch/river-catch-",
                2 => "SeaCatch/sea-catch-",
                3 => "OceanCatch/ocean-catch-",
                _ => throw new ArgumentOutOfRangeException(nameof(fishWorld))
            };
            return Art(bounds, prefix + fishSpecies, parent: parent);
        }

        private void Header(string title, string subtitle = null)
        {
            Panel(new Rect(58, 40, 1164, 88), Ink);
            Label(new Rect(78, 44, 1124, subtitle == null ? 75 : 53), title, 47, Gold, title: true);
            if (subtitle != null) Label(new Rect(88, 96, 1104, 26), subtitle, 19, Muted);
        }

        private void Footer(string controls = "A  Select", string left = null, Action leave = null)
        {
            Panel(new Rect(58, 658, 1164, 41), Ink);
            Label(new Rect(76, 659, 570, 38), left ?? "", 18, Muted, TextAnchor.MiddleLeft);
            Label(new Rect(580, 659, 622, 38), controls, 18, White, TextAnchor.MiddleRight);
            back = leave;
        }

        private void Hud()
        {
            Panel(new Rect(35, 24, 275, 63), Ink);
            WorldIcon(new Rect(40, 24, 87, 62), world);
            Label(new Rect(126, 26, 175, 59), Tr(CurrentLocation) + "\n" + Tr("Level {0}", level + 1), 18, White, TextAnchor.MiddleLeft);
            Panel(new Rect(930, 24, 315, 83), Ink);
            Art(new Rect(945, 29, 45, 31), "hud-icons", GridUv(3, 5, 1));
            Label(new Rect(996, 26, 234, 35), Tr("{0} coins", profile.coins.ToString("N0")), 25, Gold, TextAnchor.MiddleRight, title: true);
            Label(new Rect(944, 62, 286, 34), Tr("{0} kg max  •  Bait {1}/10", FishingContent.Capacity[profile.rod], profile.baitStock[profile.bait]), 20, White, TextAnchor.MiddleRight);
        }
    }
}
