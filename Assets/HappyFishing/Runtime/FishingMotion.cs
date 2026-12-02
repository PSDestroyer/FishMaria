using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        // Only artwork moves. Buttons retain their normal position and navigation state.
        private void Reveal(Graphic art, Vector2 offset, float seconds = .22f, float tilt = 0f, float delay = 0f)
        {
            if (art) StartCoroutine(AnimateArt(art, offset, seconds, tilt, false, delay));
        }

        private IEnumerator AnimateArt(Graphic art, Vector2 offset, float duration, float tilt, bool transient, float delay, bool expand = false)
        {
            RectTransform rect = art.rectTransform;
            Vector2 origin = rect.anchoredPosition;
            Color color = art.color;
            Transform artworkText = art.transform.Find(ArtworkTextLayer);
            CanvasGroup textFade = artworkText ? artworkText.GetComponent<CanvasGroup>() : null;
            float start = Time.unscaledTime + delay;
            while (art && art.gameObject.activeInHierarchy)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3);
                float travel = transient ? t : 1f - ease;
                float hop = transient ? Mathf.Sin(t * Mathf.PI) * 9 : 0;
                rect.anchoredPosition = origin + offset * travel + Vector2.up * hop;
                rect.localRotation = Quaternion.Euler(0, 0, tilt * Mathf.Sin(t * Mathf.PI * 2) * (1 - t));
                if (expand)
                {
                    float scale = Mathf.Lerp(.45f, 1.2f, ease);
                    rect.localScale = Vector3.one * scale;
                    rect.anchoredPosition += Vector2.Scale(rect.sizeDelta, new Vector2(.5f, -.5f)) * (1 - scale);
                }
                float opacity = transient ? Mathf.Clamp01(Mathf.Min(t * 9, (1 - t) * 4)) : Mathf.Lerp(.45f, 1, ease);
                if (Time.unscaledTime < start) opacity = 0;
                art.color = new Color(color.r, color.g, color.b, color.a * opacity);
                if (textFade) textFade.alpha = opacity;
                if (t >= 1) break;
                yield return null;
            }
            if (transient && art) Destroy(art.gameObject);
        }

        // Scale and rotate around the illustration's centre while keeping its Figma layout intact.
        private static void PoseFish(RectTransform rect, Vector2 centre, float scale, float angle)
        {
            rect.localScale = Vector3.one * scale;
            rect.localRotation = Quaternion.Euler(0, 0, angle);
            Vector2 pivotToCentre = Vector2.Scale(rect.sizeDelta, new Vector2(.5f, -.5f));
            rect.anchoredPosition = centre - (Vector2)(rect.localRotation * (pivotToCentre * scale));
        }

        private IEnumerator LeapIntoCatch(RawImage fish)
        {
            RectTransform rect = fish.rectTransform;
            Vector2 origin = rect.anchoredPosition;
            Vector2 centre = origin + Vector2.Scale(rect.sizeDelta, new Vector2(.5f, -.5f));
            Color tint = fish.color;
            float start = Time.unscaledTime;
            while (fish && fish.gameObject.activeInHierarchy)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - start - .09f) / .59f);
                float rise = 1f - (1f - t) * (1f - t);
                float arc = Mathf.Sin(t * Mathf.PI);
                Vector2 offset = new Vector2(-28 * (1 - rise), -93 * (1 - rise) + 54 * arc);
                PoseFish(rect, centre + offset, Mathf.Lerp(.43f, 1f, rise) + .10f * arc, -13 * (1 - rise) + 5 * arc);
                fish.color = new Color(tint.r, tint.g, tint.b, tint.a * Mathf.Clamp01(t * 5));
                if (t >= 1) break;
                yield return null;
            }
        }

        private IEnumerator DiveAway(RawImage fish)
        {
            RectTransform rect = fish.rectTransform;
            Vector2 centre = rect.anchoredPosition + Vector2.Scale(rect.sizeDelta, new Vector2(.5f, -.5f));
            Color tint = fish.color;
            float start = Time.unscaledTime;
            while (fish && fish.gameObject.activeInHierarchy)
            {
                float age = Time.unscaledTime - start;
                float coil = Mathf.SmoothStep(0, 1, age / .25f);
                float dive = Mathf.SmoothStep(0, 1, (age - .25f) / .45f);
                float arc = Mathf.Sin(dive * Mathf.PI);
                Vector2 offset = new Vector2(18 * coil - 264 * dive, 7 * coil + 23 * arc - 78 * dive);
                PoseFish(rect, centre + offset, 1 - .72f * dive, 6 * coil - 19 * arc);
                float alpha = Mathf.Clamp01(age * 13) * Mathf.Clamp01((1 - dive) * 3);
                fish.color = new Color(tint.r, tint.g, tint.b, tint.a * alpha);
                if (dive >= 1) break;
                yield return null;
            }
            if (fish) Destroy(fish.gameObject);
        }

        private void Accent(string key, Rect bounds, Vector2 drift, float duration, float delay = 0, Transform parent = null)
        {
            var art = Art(bounds, "Motion/" + key, parent: parent ? parent : figmaLive, preserveAspect: false);
            StartCoroutine(AnimateArt(art, drift, duration, 0, true, delay, key == "ring"));
        }

        private void WaterDrops(float x, float y, Transform parent = null, float delay = 0)
        {
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                float size = 13 + 4 * i;
                Accent("bubble", new Rect(x + side * (30 + i * 8), y, size, size),
                    new Vector2(side * (20 + i * 10), 28 + i * 8), .46f, delay + i * .035f, parent);
            }
        }

        private void Glint(float x, float y, float delay = 0) =>
            Accent("shine", new Rect(x, y, 30, 30), Vector2.up * 12, .36f, delay);
    }
}
