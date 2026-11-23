using UnityEngine;

namespace BugFighter
{
    /// <summary>Builds a placeholder garden arena from generated sprites.</summary>
    public static class StageBuilder
    {
        public static readonly Color SkyColor = new Color(0.56f, 0.78f, 0.62f);

        public static Transform Build(Transform parent)
        {
            Transform root = new GameObject("Stage").transform;
            root.SetParent(parent, false);

            // Distant leaves.
            for (int i = 0; i < 7; i++)
            {
                float x = -9f + i * 3f;
                float scale = 3.2f + (i % 3) * 0.9f;
                Color leaf = new Color(0.36f + (i % 2) * 0.05f, 0.62f, 0.4f);
                AddSprite(root, "Leaf", SpriteFactory.Circle, new Vector3(x, 0.4f + (i % 2) * 0.5f, 0f), new Vector3(scale, scale * 1.3f, 1f), leaf, -20);
            }

            // Soil.
            AddSprite(root, "Ground", SpriteFactory.Square, new Vector3(0f, -3f, 0f), new Vector3(40f, 6f, 1f), new Color(0.42f, 0.3f, 0.2f), -10);
            AddSprite(root, "GroundTop", SpriteFactory.Square, new Vector3(0f, -0.06f, 0f), new Vector3(40f, 0.12f, 1f), new Color(0.3f, 0.5f, 0.24f), -9);

            // Grass blades and pebbles, placed by a fixed pattern so the stage is identical every run.
            for (int i = 0; i < 26; i++)
            {
                float x = -12f + i * 0.95f + ((i * 37) % 10) * 0.03f;
                float height = 0.35f + ((i * 53) % 7) * 0.09f;
                SpriteRenderer blade = AddSprite(root, "Grass", SpriteFactory.SquareTopPivot, new Vector3(x, height, 0f), new Vector3(0.07f, height, 1f), new Color(0.27f, 0.55f, 0.27f), -8);
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, -12f + ((i * 29) % 9) * 3f);
                if (i % 4 == 0)
                {
                    AddSprite(root, "Pebble", SpriteFactory.Circle, new Vector3(x + 0.4f, -0.3f - (i % 3) * 0.25f, 0f), new Vector3(0.3f, 0.18f, 1f), new Color(0.52f, 0.42f, 0.32f), -7);
                }
            }

            // Stage edge markers (twigs) so the player can read the walls.
            AddSprite(root, "TwigLeft", SpriteFactory.SquareTopPivot, new Vector3(-FightManager.StageHalfWidth - 0.75f, 1.6f, 0f), new Vector3(0.16f, 1.6f, 1f), new Color(0.35f, 0.24f, 0.15f), -6);
            AddSprite(root, "TwigRight", SpriteFactory.SquareTopPivot, new Vector3(FightManager.StageHalfWidth + 0.75f, 1.6f, 0f), new Vector3(0.16f, 1.6f, 1f), new Color(0.35f, 0.24f, 0.15f), -6);
            return root;
        }

        static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Vector3 position, Vector3 scale, Color color, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            SpriteFactory.ApplySpriteMaterial(renderer);
            return renderer;
        }
    }
}
