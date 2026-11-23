using UnityEngine;

namespace BugFighter
{
    /// <summary>Generates the two placeholder sprites (circle, square) so the project needs no art to run.</summary>
    public static class SpriteFactory
    {
        const int CircleResolution = 64;
        static Sprite circle;
        static Sprite square;
        static Sprite squareTopPivot;
        static Material spriteMaterial;
        static bool materialSearched;

        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = BuildCircle();
                return circle;
            }
        }

        public static Sprite Square
        {
            get
            {
                if (square == null) square = BuildSquare(new Vector2(0.5f, 0.5f));
                return square;
            }
        }

        /// <summary>Unit square that hangs from its top edge; used for legs and horns.</summary>
        public static Sprite SquareTopPivot
        {
            get
            {
                if (squareTopPivot == null) squareTopPivot = BuildSquare(new Vector2(0.5f, 1f));
                return squareTopPivot;
            }
        }

        /// <summary>Forces the unlit sprite shader so placeholders render the same with or without 2D lights.</summary>
        public static void ApplySpriteMaterial(SpriteRenderer renderer)
        {
            if (!materialSearched)
            {
                materialSearched = true;
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) spriteMaterial = new Material(shader);
            }
            if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
        }

        static Sprite BuildCircle()
        {
            Texture2D texture = new Texture2D(CircleResolution, CircleResolution, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[CircleResolution * CircleResolution];
            float radius = CircleResolution * 0.5f;
            for (int y = 0; y < CircleResolution; y++)
            {
                for (int x = 0; x < CircleResolution; x++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance);
                    pixels[y * CircleResolution + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, CircleResolution, CircleResolution), new Vector2(0.5f, 0.5f), CircleResolution);
        }

        static Sprite BuildSquare(Vector2 pivot)
        {
            Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 4, 4), pivot, 4);
        }
    }
}
