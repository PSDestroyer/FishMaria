using UnityEngine;
using UnityEngine.UI;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private void DrawFinaleAward(Transform parent)
        {
            var fireworks = Box(parent, "Finale fireworks", new Rect(0, 0, 1280, 720))
                .gameObject.AddComponent<FinaleFireworks>();
            fireworks.raycastTarget = false;
            RawImage trophy = Art(new Rect(482, 122, 316, 250), "Finale/trophy", parent: parent);
            Reveal(trophy, Vector2.down * 32, .58f, 7f, .16f);
            FigmaText(326, 370, 628, 55, "Super Angler", 49, "LilitaOne-Regular",
                parent: parent, preferDesignFont: true);
            FigmaText(334, 425, 612, 59, "All 64 species discovered", 33, "Baloo2-Bold", parent: parent);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FinaleFireworks : MaskableGraphic
    {
        private const float BurstDuration = 1.72f;
        private const int SparksPerBurst = 24;

        private readonly struct Burst
        {
            public readonly Vector2 Centre;
            public readonly float Start;
            public readonly float Radius;
            public readonly Color Primary;
            public readonly Color Accent;

            public Burst(float x, float y, float start, float radius, Color32 primary, Color32 accent)
            {
                Centre = new Vector2(x, -y);
                Start = start;
                Radius = radius;
                Primary = primary;
                Accent = accent;
            }
        }

        private static readonly Burst[] Bursts =
        {
            new(227, 217, .17f, 154f, new(255, 69, 151, 255), new(255, 213, 65, 255)),
            new(1054, 211, .25f, 157f, new(166, 97, 255, 255), new(84, 255, 214, 255)),
            new(134, 186, .88f, 92f, new(84, 249, 255, 255), new(193, 132, 255, 255)),
            new(1141, 185, .98f, 98f, new(255, 127, 58, 255), new(255, 101, 201, 255)),
            new(218, 225, 1.64f, 145f, new(255, 194, 47, 255), new(255, 104, 220, 255)),
            new(1070, 221, 1.75f, 148f, new(255, 67, 142, 255), new(255, 224, 77, 255))
        };

        private float startedAt;

        protected override void OnEnable()
        {
            startedAt = Time.unscaledTime;
            base.OnEnable();
        }

        private void Update()
        {
            if (Time.unscaledTime - startedAt >= Bursts[Bursts.Length - 1].Start + BurstDuration)
            {
                enabled = false;
                return;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float elapsed = Time.unscaledTime - startedAt;
            foreach (Burst burst in Bursts)
            {
                float age = (elapsed - burst.Start) / BurstDuration;
                if (age < 0f || age >= 1f) continue;

                float opacity = Mathf.Clamp01(age * 13f) * (1f - Mathf.SmoothStep(0f, 1f, (age - .36f) / .64f));
                for (int i = 0; i < SparksPerBurst; i++)
                {
                    float angle = (i + .55f * burst.Start) * (2f * Mathf.PI / SparksPerBurst);
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    float reach = burst.Radius * (.65f + .35f * ((i * 7) % 13) / 12f);
                    Vector2 drift = direction * reach;
                    Vector2 head = ParticleAt(burst.Centre, drift, age);
                    Vector2 tail = ParticleAt(burst.Centre, drift, Mathf.Max(0f, age - .22f));
                    Vector2 travel = (head - tail).normalized;
                    var normal = new Vector2(-travel.y, travel.x);
                    float size = (i % 2 == 0 ? 5.3f : 3.7f) * (1f - .52f * age);

                    Color trail = i % 3 == 0 ? burst.Accent : burst.Primary;
                    trail.a = opacity;
                    Color rim = Color.Lerp(trail, new Color(.10f, .07f, .31f, opacity), .70f);
                    rim.a *= .8f;
                    Quad(mesh, tail - normal, head - normal * (size + 1.5f), head + normal * (size + 1.5f),
                        tail + normal, Color.clear, rim);
                    Quad(mesh, tail, head - normal * size, head + normal * size, tail, Color.clear, trail);

                    Color spark = Color.Lerp(trail, Color.white, .42f);
                    spark.a = opacity;
                    Quad(mesh, head + travel * size * 2f, head - normal * (size + .5f),
                        head - travel * size, head + normal * (size + .5f), spark, spark);

                    if (i % 3 != 0) continue;
                    Vector2 star = head + travel * 8f;
                    float starSize = size * 1.2f;
                    Quad(mesh, star + normal * starSize, star - travel * 1.5f,
                        star - normal * starSize, star + travel * 1.5f, spark, spark);
                    Quad(mesh, star + travel * starSize, star - normal * 1.5f,
                        star - travel * starSize, star + normal * 1.5f, spark, spark);
                }
            }
        }

        private static Vector2 ParticleAt(Vector2 centre, Vector2 drift, float age) =>
            centre + drift * (1f - (1f - age) * (1f - age)) + Vector2.down * (17f * age * age);

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color32 edge, Color32 centre)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(a, edge, Vector2.zero);
            mesh.AddVert(b, centre, Vector2.zero);
            mesh.AddVert(c, centre, Vector2.zero);
            mesh.AddVert(d, edge, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
