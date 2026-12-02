using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private const float CatchCelebrationDelay = .12f;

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

        private void DrawCatchCelebration(Rect fishBounds, Transform parent)
        {
            if (IsMaster)
            {
                DrawMasterSplash(fishBounds, parent);
                return;
            }
            if (!IsFirstCatch) return;

            float width = fishBounds.width * 1.17f;
            float height = fishBounds.height * .91f;
            var bounds = new Rect(fishBounds.center.x - width * .5f, fishBounds.center.y - height * .61f, width, height);
            RawImage rays = Art(bounds, "Motion/catch-rays", parent: parent, preserveAspect: false);
            StartCoroutine(AnimateArt(rays, Vector2.zero, .92f, 5f, true, CatchCelebrationDelay, expand: true));
        }

        private void DrawMasterSplash(Rect fishBounds, Transform parent)
        {
            RectTransform splash = Box(parent, "Master Fish splash", new Rect(fishBounds.center, Vector2.zero));
            var spread = new Vector2(fishBounds.width / 550f, fishBounds.height / 287f);
            for (int i = 0; i < 12; i++)
            {
                int pair = i / 2;
                float side = i % 2 == 0 ? -1f : 1f;
                float size = (29f + 6f * (pair % 3)) * spread.y;
                Vector2 start = Vector2.Scale(new Vector2(side * (65f + pair * 10f), -30f), spread);
                Vector2 velocity = Vector2.Scale(new Vector2(side * (155f + pair * 45f), 510f - pair * 31f), spread);
                Rect uv = side < 0f ? new Rect(1f, 0f, -1f, 1f) : ArtFull;
                RawImage drop = Art(new Rect(0f, 0f, size, size), "Motion/catch-drop", uv, splash, false);
                drop.rectTransform.pivot = new Vector2(.5f, .5f);
                StartCoroutine(AnimateSplashDrop(drop, start, velocity, side, spread.y,
                    CatchCelebrationDelay + pair * .022f + (side > 0f ? .018f : 0f)));
            }
            Destroy(splash.gameObject, 1.2f);
        }

        private IEnumerator AnimateSplashDrop(RawImage drop, Vector2 start, Vector2 velocity,
            float side, float verticalScale, float delay)
        {
            RectTransform rect = drop.rectTransform;
            const float duration = .72f;
            float startTime = Time.unscaledTime + delay;
            while (drop && drop.gameObject.activeInHierarchy)
            {
                float age = Mathf.Clamp(Time.unscaledTime - startTime, 0f, duration);
                rect.anchoredPosition = start + velocity * age + Vector2.down * (410f * verticalScale * age * age);
                rect.localRotation = Quaternion.Euler(0f, 0f, side * (34f - 140f * age));
                rect.localScale = Vector3.one * Mathf.Lerp(.72f, 1f, Mathf.Clamp01(age / .17f));
                float alpha = Mathf.Clamp01(age * 22f) * Mathf.Clamp01((duration - age) * 6f);
                drop.color = new Color(1f, 1f, 1f, alpha);
                if (age >= duration) break;
                yield return null;
            }
            if (drop) Destroy(drop.gameObject);
        }

        private void Glint(float x, float y, float delay = 0) =>
            Accent("shine", new Rect(x, y, 30, 30), Vector2.up * 12, .36f, delay);
    }
}
