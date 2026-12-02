using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private const string ArtworkTextLayer = "Localized artwork text";

        [Serializable]
        private sealed class ArtworkTextCatalog
        {
            public ArtworkTextAsset[] assets;
        }

        [Serializable]
        private sealed class ArtworkTextAsset
        {
            public string key;
            public string asset;
            public ArtworkLabel[] labels;
        }

        [Serializable]
        private sealed class ArtworkLabel
        {
            public string text;
            public string style;
            public float x, y, w, h, size;
            public bool left;
        }

        private readonly Dictionary<string, ArtworkTextAsset> localizedArtwork =
            new Dictionary<string, ArtworkTextAsset>();

        private void LoadLocalizedArtwork()
        {
            var asset = Resources.Load<TextAsset>("HappyFishing/Localization/Artwork/ArtworkText");
            if (!asset) return;
            var catalog = JsonUtility.FromJson<ArtworkTextCatalog>(asset.text);
            foreach (ArtworkTextAsset artwork in catalog.assets)
                localizedArtwork.Add(artwork.key, artwork);
        }

        private Texture2D LocalizedArtworkTexture(string key)
        {
            if (language.IsEnglish || !localizedArtwork.TryGetValue(key, out ArtworkTextAsset artwork))
                return Texture(key);
            return Texture("Localization/Artwork/" + artwork.asset) ?? Texture(key);
        }

        private void DrawLocalizedArtworkText(RawImage image, string key, Rect uv, Rect bounds)
        {
            if (language.IsEnglish) return;

            Transform previous = image.transform.Find(ArtworkTextLayer);
            if (previous)
            {
                previous.gameObject.SetActive(false);
                previous.SetParent(null, false);
                Destroy(previous.gameObject);
            }
            if (!localizedArtwork.TryGetValue(key, out ArtworkTextAsset artwork) || artwork.labels.Length == 0) return;

            RectTransform container = Box(image.transform, ArtworkTextLayer, new Rect(Vector2.zero, bounds.size));
            container.gameObject.AddComponent<CanvasGroup>();
            float cropTop = 1f - uv.yMax;
            foreach (ArtworkLabel label in artwork.labels)
            {
                float offset = uv.width > 0 ? label.x - uv.x : uv.x - label.x - label.w;
                float x = offset / Mathf.Abs(uv.width);
                float y = (label.y - cropTop) / uv.height;
                float width = label.w / Mathf.Abs(uv.width);
                float height = label.h / uv.height;
                if (x < -.02f || y < -.02f || x + width > 1.02f || y + height > 1.02f)
                    continue;

                bool compactWorldBadge = (key == "worlds" || key == "Figma/native-lake-icon") && bounds.width < 100f &&
                    label.text.EndsWith(" World", StringComparison.Ordinal);
                string caption = compactWorldBadge ? label.text.Substring(0, label.text.Length - " World".Length) : label.text;
                if (compactWorldBadge)
                {
                    y -= .035f;
                    height += .070f;
                }
                bool rightAlignedArtwork = label.left && language.IsRightToLeft;
                bool heading = label.style is "wood" or "gold";
                bool outlined = heading || label.style is "light" or "badge" or "level";
                Color color = label.style switch
                {
                    "wood" => new Color32(255, 247, 222, 255),
                    "gold" => FigmaGold,
                    "ink" => FigmaInk,
                    _ => FigmaWhite
                };
                float fontRatio = compactWorldBadge ? height * .87f : Mathf.Min(label.size / uv.height, height * .84f);
                int size = Mathf.Max(6, Mathf.RoundToInt(bounds.height * fontRatio));
                bool fishingTitle = label.text is "Fish On!" or "Nice Catch!" || key == "Figma/screen8-empty" || key == "Figma/motion-title-8";
                Text text = FigmaText(bounds.width * x, bounds.height * y, bounds.width * width, bounds.height * height,
                    caption, size, heading ? "LilitaOne-Regular" : "Nunito-ExtraBold", color,
                    label.left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, container, outline: outlined,
                    alignByGeometry: fishingTitle || compactWorldBadge || rightAlignedArtwork,
                    outlineSize: compactWorldBadge ? .65f : 2f,
                    preferDesignFont: fishingTitle);
                text.fontStyle = fishingTitle && text.font != language.Font ? FontStyle.Normal : FontStyle.Bold;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                if (outlined)
                {
                    var outline = text.GetComponent<Outline>();
                    outline.effectColor = label.style == "wood" ? new Color32(104, 48, 17, 255) : FigmaInk;
                    float stroke = compactWorldBadge ? .65f : Mathf.Clamp(size * .055f, .5f, 4f);
                    outline.effectDistance = new Vector2(stroke, -stroke);
                }
                float fitWidth = bounds.width * width;
                float fitHeight = bounds.height * height;
                if (key == "Figma/motion-title-8")
                    fitHeight = Mathf.Min(fitHeight, label.style == "gold" ? 64f : 44f);
                if (key == "Figma/screen9-chrome" && label.text is "Total Fish:" or "New Species:" or "Play Time:")
                    fitWidth = Mathf.Min(fitWidth, 143f);
                if (rightAlignedArtwork || compactWorldBadge) text.fontSize = size;
                FitFigmaText(text, fitWidth, fitHeight, true);
            }
        }
    }
}
