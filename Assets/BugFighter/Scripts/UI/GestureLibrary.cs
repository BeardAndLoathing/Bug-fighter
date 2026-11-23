using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Stroke templates for every GestureShape, drawn in a unit box (x right, y up, centred on 0).
    /// KeyPoints are the corners the on-screen guide numbers; Template is the resampled,
    /// normalised path the recogniser compares against.
    /// </summary>
    public static class GestureLibrary
    {
        public const int SampleCount = 32;
        const int ShapeCount = 10;

        static readonly Vector2[][] KeyPoints = new Vector2[ShapeCount][];
        static readonly Vector2[][] Templates = new Vector2[ShapeCount][];
        static readonly string[] Names =
        {
            "", "Quarter circle forward", "Quarter circle back", "Half circle", "Circle",
            "X", "T", "V", "Z", "Star"
        };
        static readonly string[] Hints =
        {
            "", "Down, then curve to the right", "Down, then curve to the left", "Left to right, over the top",
            "Full loop from the top", "Diagonal, up the side, diagonal back", "Across the top, back to the middle, down",
            "Down to the point, back up", "Across, diagonal, across", "Five-point star in one stroke"
        };

        static GestureLibrary()
        {
            KeyPoints[(int)GestureShape.None] = new Vector2[0];
            KeyPoints[(int)GestureShape.QuarterForward] = Arc(-90f, 0f, 5);
            KeyPoints[(int)GestureShape.QuarterBack] = Arc(-90f, -180f, 5);
            KeyPoints[(int)GestureShape.Semicircle] = Arc(180f, 0f, 7);
            KeyPoints[(int)GestureShape.Circle] = Arc(90f, -270f, 13);
            KeyPoints[(int)GestureShape.Cross] = new[]
            {
                new Vector2(-0.5f, 0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, -0.5f)
            };
            KeyPoints[(int)GestureShape.Tee] = new[]
            {
                new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, -0.5f)
            };
            KeyPoints[(int)GestureShape.Vee] = new[]
            {
                new Vector2(-0.5f, 0.5f), new Vector2(0f, -0.5f), new Vector2(0.5f, 0.5f)
            };
            KeyPoints[(int)GestureShape.Zed] = new[]
            {
                new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f)
            };
            Vector2[] star = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float angle = (90f - i * 144f) * Mathf.Deg2Rad;
                star[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.5f;
            }
            KeyPoints[(int)GestureShape.Star] = star;

            for (int i = 0; i < ShapeCount; i++)
            {
                Vector2[] template = new Vector2[SampleCount];
                Vector2[] source = KeyPoints[i];
                if (source.Length >= 2)
                {
                    GestureRecognizer.Resample(source, source.Length, template, SampleCount);
                    GestureRecognizer.Normalize(template, SampleCount);
                }
                Templates[i] = template;
            }
        }

        static Vector2[] Arc(float fromDegrees, float toDegrees, int points)
        {
            Vector2[] result = new Vector2[points];
            for (int i = 0; i < points; i++)
            {
                float angle = Mathf.Lerp(fromDegrees, toDegrees, i / (float)(points - 1)) * Mathf.Deg2Rad;
                result[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.5f;
            }
            return result;
        }

        public static Vector2[] GetKeyPoints(GestureShape shape)
        {
            return KeyPoints[(int)shape];
        }

        public static Vector2[] GetTemplate(GestureShape shape)
        {
            return Templates[(int)shape];
        }

        public static bool IsClosed(GestureShape shape)
        {
            return shape == GestureShape.Circle;
        }

        public static string GetName(GestureShape shape)
        {
            return Names[(int)shape];
        }

        public static string GetHint(GestureShape shape)
        {
            return Hints[(int)shape];
        }
    }
}
