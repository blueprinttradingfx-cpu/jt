using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Creates a small reusable rounded-square sprite with a soft upper highlight
    /// and lower shadow. Image tint supplies the piece/target palette color.
    /// This is a procedural fallback; production art can replace it via sprites.
    /// </summary>
    public static class RoundedCellSpriteFactory
    {
        private const int TextureSize = 128;
        private static Sprite _sprite;

        public static Sprite GetSprite()
        {
            if (_sprite != null) return _sprite;

            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                name = "JT_ProceduralRoundedCell",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[TextureSize * TextureSize];
            float half = TextureSize * 0.5f;
            float radius = 23f;
            float cornerHalf = half - radius;

            for (int y = 0; y < TextureSize; y++)
            {
                float normalizedY = (y + 0.5f) / TextureSize;
                for (int x = 0; x < TextureSize; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half) - cornerHalf;
                    float py = Mathf.Abs((y + 0.5f) - half) - cornerHalf;
                    float outsideX = Mathf.Max(px, 0f);
                    float outsideY = Mathf.Max(py, 0f);
                    float distance = Mathf.Min(Mathf.Max(px, py), 0f) +
                                     Mathf.Sqrt((outsideX * outsideX) + (outsideY * outsideY)) - radius;

                    float alpha = 1f - SmoothStep(0f, 1.5f, distance);
                    if (alpha <= 0f)
                    {
                        pixels[(y * TextureSize) + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    float shade = Mathf.Lerp(0.76f, 1f, normalizedY);
                    float upperSheen = SmoothStep(0.68f, 0.96f, normalizedY) * 0.07f;
                    float lowerShade = (1f - SmoothStep(0.02f, 0.24f, normalizedY)) * 0.12f;
                    shade = Mathf.Clamp01(shade + upperSheen - lowerShade);

                    byte channel = (byte)Mathf.RoundToInt(shade * 255f);
                    byte opacity = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[(y * TextureSize) + x] = new Color32(channel, channel, channel, opacity);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _sprite = Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize),
                new Vector2(0.5f, 0.5f), TextureSize, 0, SpriteMeshType.FullRect,
                new Vector4(30f, 30f, 30f, 30f));
            _sprite.name = "JT_ProceduralRoundedCellSprite";
            return _sprite;
        }

        private static float SmoothStep(float edge0, float edge1, float value)
        {
            float t = Mathf.Clamp01((value - edge0) / (edge1 - edge0));
            return t * t * (3f - (2f * t));
        }
    }
}
