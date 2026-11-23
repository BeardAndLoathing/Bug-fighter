using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Single-stroke shape matcher (resample, centre, scale, compare point by point).
    /// Direction matters, so "quarter circle forward" and "quarter circle back" are different
    /// moves. Uses static scratch buffers: no allocation per swipe.
    /// </summary>
    public static class GestureRecognizer
    {
        /// <summary>Average point distance (in units of the stroke's size) under which a trace counts.</summary>
        public const float MatchThreshold = 0.24f;

        static readonly Vector2[] Scratch = new Vector2[GestureLibrary.SampleCount];

        /// <summary>Returns the best matching shape among the candidates, or None.</summary>
        public static GestureShape Recognize(Vector2[] points, int count, GestureShape a, GestureShape b, GestureShape c, out float score)
        {
            score = float.MaxValue;
            if (count < 4) return GestureShape.None;

            Resample(points, count, Scratch, GestureLibrary.SampleCount);
            Normalize(Scratch, GestureLibrary.SampleCount);

            GestureShape best = GestureShape.None;
            Consider(a, ref best, ref score);
            Consider(b, ref best, ref score);
            Consider(c, ref best, ref score);
            return score <= MatchThreshold ? best : GestureShape.None;
        }

        static void Consider(GestureShape shape, ref GestureShape best, ref float bestScore)
        {
            if (shape == GestureShape.None) return;
            Vector2[] template = GestureLibrary.GetTemplate(shape);
            float distance = PathDistance(Scratch, template, 0, false);

            if (GestureLibrary.IsClosed(shape))
            {
                // A loop can start anywhere and go either way round.
                for (int shift = 0; shift < GestureLibrary.SampleCount; shift += 4)
                {
                    distance = Mathf.Min(distance, PathDistance(Scratch, template, shift, false));
                    distance = Mathf.Min(distance, PathDistance(Scratch, template, shift, true));
                }
            }

            if (distance < bestScore)
            {
                bestScore = distance;
                best = shape;
            }
        }

        static float PathDistance(Vector2[] candidate, Vector2[] template, int shift, bool reversed)
        {
            int n = GestureLibrary.SampleCount;
            float total = 0f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + shift) % n;
                if (reversed) j = n - 1 - j;
                total += Vector2.Distance(candidate[i], template[j]);
            }
            return total / n;
        }

        /// <summary>Resamples a polyline into evenly spaced points along its length.</summary>
        public static void Resample(Vector2[] source, int sourceCount, Vector2[] destination, int count)
        {
            float length = 0f;
            for (int i = 1; i < sourceCount; i++) length += Vector2.Distance(source[i - 1], source[i]);

            if (length <= 0.0001f)
            {
                for (int i = 0; i < count; i++) destination[i] = source[0];
                return;
            }

            float step = length / (count - 1);
            float accumulated = 0f;
            int written = 0;
            destination[written++] = source[0];
            Vector2 previous = source[0];
            int index = 1;

            while (index < sourceCount && written < count)
            {
                Vector2 current = source[index];
                float segment = Vector2.Distance(previous, current);
                if (segment > 0f && accumulated + segment >= step)
                {
                    float t = (step - accumulated) / segment;
                    Vector2 point = Vector2.Lerp(previous, current, t);
                    destination[written++] = point;
                    previous = point;
                    accumulated = 0f;
                }
                else
                {
                    accumulated += segment;
                    previous = current;
                    index++;
                }
            }

            Vector2 last = source[sourceCount - 1];
            while (written < count) destination[written++] = last;
        }

        /// <summary>Centres the points on their centroid and scales the larger side of their bounds to 1.</summary>
        public static void Normalize(Vector2[] points, int count)
        {
            Vector2 min = points[0];
            Vector2 max = points[0];
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = points[i];
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
                sum += p;
            }
            Vector2 centroid = sum / count;
            float extent = Mathf.Max(max.x - min.x, max.y - min.y);
            float scale = extent > 0.0001f ? 1f / extent : 1f;
            for (int i = 0; i < count; i++)
            {
                points[i] = (points[i] - centroid) * scale;
            }
        }
    }
}
