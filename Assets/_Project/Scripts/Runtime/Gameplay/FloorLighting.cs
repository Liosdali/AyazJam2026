using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    // The static lights are sampled once against the same geometry used for collisions.
    // Only player position and animation time change per frame.
    internal sealed class FloorLighting
    {
        const int SamplePixels = 4;
        readonly Level _level;
        readonly Texture2D _field, _motion;
        readonly Material _material;

        public FloorLighting(Level level, Shader shader)
        {
            _level = level;
            _field = NewMap(); _motion = NewMap();
            _material = new Material(shader);
            _material.SetTexture("_LightMap", _field);
            _material.SetTexture("_MotionMap", _motion);
            _material.SetFloat("_Ambient", level.Floor.ambientBrightness);
            var size = new Vector2(level.Map.WidthPx, level.Map.HeightPx);
            _material.SetVector("_FloorPixels", size);
            var renderer = Vis.Sprite(level.Root, "KilerLighting", PlaceholderArt.White, Order.Darkness, size * 0.5f);
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            renderer.sharedMaterial = _material;
            foreach (var light in level.Floor.lights)
            {
                if (light == null || light.coneWidth < 1 || light.radius < 1) continue;
                var shaft = PlaceholderArt.WindowShaft(Mathf.RoundToInt(light.coneWidth), Mathf.RoundToInt(light.radius));
                Vis.Sprite(level.Root, "WindowShaft", shaft, Order.Tile - 1, level.Map.TileCenter(light.tile.x, light.tile.y)).color = light.tint;
            }
            Bake();
        }

        Texture2D NewMap() => new Texture2D(_level.Map.Width * 4, _level.Map.Height * 4, TextureFormat.RGBA32, false, true)
        { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

        public void Bake()
        {
            int width = _field.width, height = _field.height;
            var colors = new Color32[width * height];
            var motion = new Color32[colors.Length];
            var intensity = new float[colors.Length];
            foreach (var light in _level.Floor.lights)
            {
                if (light == null || light.radius <= 0) continue;
                var origin = _level.Map.TileCenter(light.tile.x, light.tile.y);
                float reach = Mathf.Max(light.radius, light.coneWidth * 0.5f);
                int x0 = Mathf.Max(0, Mathf.FloorToInt((origin.x - reach) / SamplePixels));
                int x1 = Mathf.Min(width - 1, Mathf.CeilToInt((origin.x + reach) / SamplePixels));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((origin.y - reach) / SamplePixels));
                int y1 = Mathf.Min(height - 1, Mathf.CeilToInt((origin.y + reach) / SamplePixels));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var delta = new Vector2((x + 0.5f) * SamplePixels, (y + 0.5f) * SamplePixels) - origin;
                    float distance = delta.magnitude;
                    float falloff = 1f - distance / light.radius;
                    if (light.coneWidth > 0f)
                    {
                        if (delta.y > 0) continue;
                        float halfWidth = Mathf.Lerp(3f, light.coneWidth * 0.5f, -delta.y / light.radius);
                        falloff *= Mathf.Clamp01((halfWidth - Mathf.Abs(delta.x)) / SamplePixels);
                    }
                    float strength = light.intensity * falloff;
                    int i = y * width + x;
                    if (strength <= intensity[i]) continue;
                    _level.Map.Raycast(origin, delta, Mathf.Max(0, distance - SamplePixels), out bool blocked);
                    if (blocked) continue;
                    colors[i] = light.tint * strength;
                    motion[i] = new Color(light.modulation, Mathf.Clamp01(light.frequency / 16f), Mathf.Repeat(origin.x * 0.037f, 1f));
                    intensity[i] = strength;
                }
            }
            _field.SetPixels32(colors); _field.Apply();
            _motion.SetPixels32(motion); _motion.Apply();
        }

        public void Update(Vector2 center, float radius)
        {
            _material.SetVector("_PlayerLight", new Vector4(center.x, center.y, radius, _level.Time));
        }

        public void Destroy()
        {
            Object.Destroy(_field); Object.Destroy(_motion); Object.Destroy(_material);
        }
    }
}
