using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kervansaray.EditorTools
{
    // Called by GameCI (buildMethod). Sets up URP, bakes the ground, makes materials, nature prefabs, characters and the scene, then builds.
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string Art = "Assets/Kervansaray/Art/";
        const string Tex = "Assets/Kervansaray/Art/Tex/";
        const string Gen = "Assets/Kervansaray/Generated/";
        const string Res = "Assets/Kervansaray/Resources/";

        static string Arg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return fallback;
        }

        static void Dir(string p) { Directory.CreateDirectory(p); }

        public static readonly string[][] Kilims = {
            new[] { "#a3312b", "#1f2e57", "#efe2c4", "#d6a33a" }, new[] { "#1d6a6e", "#a3312b", "#efe2c4", "#e0b04a" },
            new[] { "#6b2a4a", "#d9a441", "#f1e6cc", "#2c3f6b" }, new[] { "#b5562a", "#26394f", "#f0e0bd", "#3e8a7a" },
            new[] { "#2c3f6b", "#c0392b", "#f1e6cc", "#d9a441" }, new[] { "#7a3b1f", "#e0b04a", "#f3e7cf", "#1d6a6e" } };

        // ---------------- URP ----------------
        static void SetupURP()
        {
            Dir("Assets/Kervansaray/Settings");
            var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            var ppd = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (ppd != null) rd.postProcessData = ppd;
            AssetDatabase.CreateAsset(rd, "Assets/Kervansaray/Settings/Renderer.asset");
            var pa = UniversalRenderPipelineAsset.Create(rd);
            AssetDatabase.CreateAsset(pa, "Assets/Kervansaray/Settings/URP.asset");
            var so = new SerializedObject(pa);
            void SetB(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
            void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }
            void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }
            SetB("m_SupportsHDR", true);
            SetI("m_MSAA", 4);
            SetF("m_ShadowDistance", 70f);
            SetI("m_ShadowCascadeCount", 2);
            SetB("m_MainLightShadowsSupported", true);
            SetI("m_MainLightShadowmapResolution", 2048);
            SetI("m_AdditionalLightsRenderingMode", 1);
            SetI("m_AdditionalLightsPerObjectLimit", 4);
            SetB("m_AdditionalLightShadowsSupported", false);
            SetB("m_SoftShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pa;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pa;
            }
            QualitySettings.SetQualityLevel(cur, false);
            EditorUtility.SetDirty(pa);
        }

        static void SetupVolume()
        {
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, Res + "Look.asset");
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var ca = prof.Add<ColorAdjustments>(true); ca.saturation.Override(10f); ca.contrast.Override(14f); ca.postExposure.Override(0.35f);
            var bl = prof.Add<Bloom>(true); bl.intensity.Override(0.55f); bl.threshold.Override(1.0f); bl.scatter.Override(0.65f);
            var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.24f); vg.smoothness.Override(0.5f);
            var wb = prof.Add<WhiteBalance>(true); wb.temperature.Override(7f); wb.tint.Override(2f);
            var smh = prof.Add<ShadowsMidtonesHighlights>(true); smh.shadows.Override(new Vector4(0.95f, 0.98f, 1.08f, 0f)); smh.highlights.Override(new Vector4(1.06f, 1.02f, 0.94f, 0f));
            foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
            EditorUtility.SetDirty(prof);
        }

        // ---------------- textures ----------------
        static Texture2D LoadFile(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        static void SaveJpg(string path, int n, Func<int, int, Color> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGB24, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var c = f(x, y); c.a = 1; px[y * n + x] = c; }
            t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(path, t.EncodeToJPG(92));
            AssetDatabase.ImportAsset(path);
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // Stone tile floor: real sandstone detail inside each tile, warm grout lines.
        static void BakeFloor()
        {
            var sand = LoadFile(Tex + "sandstone_cracks_diff.jpg");
            var rnd = new System.Random(7);
            var tint = new Color[16]; for (int i = 0; i < 16; i++) { float v = (float)rnd.NextDouble() * 0.12f - 0.06f; tint[i] = new Color(0.97f + v, 0.89f + v, 0.76f + v); }
            SaveJpg(Gen + "floor.jpg", 1024, (x, y) =>
            {
                int tx = x / 256, ty = y / 256; float fx = (x % 256) / 255f, fy = (y % 256) / 255f;
                float edge = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
                Color d = sand.GetPixelBilinear(x / 700f + tx * 0.37f, y / 700f + ty * 0.21f);
                float l = (d.r * 0.3f + d.g * 0.59f + d.b * 0.11f) / 0.55f;
                Color c = tint[(ty % 4) * 4 + tx % 4] * Mathf.Clamp(0.62f + 0.42f * l, 0.5f, 1.15f);
                if (edge < 0.018f) c = new Color(0.52f, 0.4f, 0.29f);
                else if (edge < 0.035f) c *= 0.86f;
                return c;
            });
            // courtyard: darker worn stone
            SaveJpg(Gen + "court.jpg", 512, (x, y) =>
            {
                int row = y / 64; int off = row % 2 == 0 ? 0 : 48; float fx = ((x + off) % 96) / 95f, fy = (y % 64) / 63f;
                float edge = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
                Color d = sand.GetPixelBilinear(x / 300f, y / 300f);
                float l = (d.r * 0.3f + d.g * 0.59f + d.b * 0.11f) / 0.55f;
                Color c = new Color(0.78f, 0.66f, 0.52f) * Mathf.Clamp(0.6f + 0.45f * l, 0.5f, 1.15f);
                if (edge < 0.05f) c = new Color(0.42f, 0.33f, 0.25f);
                return c;
            });
        }

        // Anatolian kilim: border bands, hooked edge motifs and stacked lozenges.
        static void BakeKilim(string name, string[] pal, int rows)
        {
            Color c0 = Hex(pal[0]), c1 = Hex(pal[1]), c2 = Hex(pal[2]), c3 = Hex(pal[3]);
            const int W = 256, H = 512;
            var rnd = new System.Random(name.Length * 31);
            float Dia(float x, float y, float cx, float cy, float rx, float ry) => Mathf.Abs(x - cx) / rx + Mathf.Abs(y - cy) / ry;
            var t = new Texture2D(W, H, TextureFormat.RGB24, false);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = c0;
                    if (y < 26 || y > H - 27 || x < 24 || x > W - 25) c = c1;
                    float ey = (y % 22) - 11f;
                    if (Dia(x, ey, 12, 0, 7, 8) < 1 || Dia(x, ey, W - 12, 0, 7, 8) < 1) c = c3;
                    for (int i = 0; i < rows; i++)
                    {
                        float cy = H * (i + 0.5f) / rows, ry = H / (float)rows * 0.42f;
                        if (Dia(x, y, W / 2f, cy, W * 0.34f, ry) < 1) c = c1;
                        if (Dia(x, y, W / 2f, cy, W * 0.25f, ry * 0.72f) < 1) c = c2;
                        if (Dia(x, y, W / 2f, cy, W * 0.15f, ry * 0.44f) < 1) c = c3;
                        if (Dia(x, y, W / 2f, cy, W * 0.06f, ry * 0.18f) < 1) c = c0;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            if (Dia(x, y, W / 2f + s * W * 0.34f, cy, 14, 16) < 1) c = c2;
                            if (Dia(x, y, W / 2f + s * W * 0.34f, cy, 6, 7) < 1) c = c1;
                        }
                    }
                    // woven grain
                    float g = 0.93f + 0.07f * Mathf.PerlinNoise(x * 0.9f, y * 0.25f) + (((x + y) & 1) == 0 ? 0.02f : -0.02f);
                    c *= g; c.a = 1; px[y * W + x] = c;
                }
            t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(Gen + name + ".jpg", t.EncodeToJPG(92));
            AssetDatabase.ImportAsset(Gen + name + ".jpg");
        }

        static void SavePng(string path, int n, Func<int, int, Color> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, f(x, y));
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
        }

        static void MakeGeneratedTextures()
        {
            Dir(Gen);
            // building plot marker: dark fill, white corner brackets, dashed inner frame
            SavePng(Gen + "pad.png", 256, (x, y) =>
            {
                float u = x / 255f, v = y / 255f;
                float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                Color c = new Color(0.05f, 0.08f, 0.03f, edge > 0.04f ? 0.5f : 0f);
                bool nearCorner = (u < 0.3f || u > 0.7f) && (v < 0.3f || v > 0.7f);
                if (nearCorner && edge > 0.025f && edge < 0.085f) c = new Color(1, 1, 1, 0.95f);
                bool dash = edge > 0.15f && edge < 0.175f && ((int)((u + v) * 16) % 2 == 0);
                if (dash) c = new Color(1, 1, 1, 0.45f);
                return c;
            });
            SavePng(Gen + "fx_soft.png", 128, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64, 64)) / 64f;
                float a = Mathf.Clamp01(1 - d); a = a * a;
                return new Color(1, 1, 1, a);
            });
            Dir(Res + "UI");
            SavePng(Res + "UI/ui_round.png", 64, (x, y) =>
            {
                float rx = Mathf.Max(0, Mathf.Max(22 - x, x - 41)), ry = Mathf.Max(0, Mathf.Max(22 - y, y - 41));
                float d = Mathf.Sqrt(rx * rx + ry * ry);
                return new Color(1, 1, 1, Mathf.Clamp01(22.5f - d));
            });
            SavePng(Res + "UI/ui_circle.png", 128, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64, 64));
                return new Color(1, 1, 1, Mathf.Clamp01(62f - d));
            });
            SavePng(Res + "UI/ui_sq.png", 32, (x, y) =>
            {
                float rx = Mathf.Max(0, Mathf.Max(6 - x, x - 25)), ry = Mathf.Max(0, Mathf.Max(6 - y, y - 25));
                float d = Mathf.Sqrt(rx * rx + ry * ry);
                return new Color(1, 1, 1, Mathf.Clamp01(6.5f - d));
            });
            SavePng(Res + "UI/ui_ring.png", 256, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(128, 128));
                return new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(d - 92f, 122f - d)));
            });
            SavePng(Res + "UI/ui_grad.png", 64, (x, y) => { float k = y / 63f; return new Color(1, 1, 1, 1) * Mathf.Lerp(0.72f, 1.08f, k); });
            // speech bubble: white disc with a tail
            SavePng(Gen + "bubble.png", 128, (x, y) =>
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Vector2.Distance(p, new Vector2(64, 72));
                float a = Mathf.Clamp01(52f - d);
                if (y < 30 && y > 6 && Mathf.Abs(x - 64) < (y - 6) * 0.55f) a = 1;
                float rim = Mathf.Clamp01(Mathf.Min(d - 48f, 53f - d));
                return Color.Lerp(new Color(1, 1, 1, a), new Color(0.75f, 0.7f, 0.62f, a), rim * 0.6f);
            });
            SavePng(Gen + "ic_key.png", 128, (x, y) =>
            {
                var p = new Vector2(x + 0.5f, y + 0.5f); Color g = new Color(0.86f, 0.6f, 0.13f, 1), n = new Color(0, 0, 0, 0);
                float d = Vector2.Distance(p, new Vector2(38, 64));
                if (d < 24 && d > 12) return g;
                if (x > 56 && x < 108 && y > 58 && y < 70) return g;
                if ((x > 88 && x < 96 || x > 74 && x < 82) && y > 42 && y < 64) return g;
                return n;
            });
            SavePng(Gen + "ic_tea.png", 128, (x, y) =>
            {
                Color n = new Color(0, 0, 0, 0);
                if (y > 10 && y < 18 && Mathf.Abs(x - 64) < 34) return new Color(0.92f, 0.92f, 0.94f, 1);
                if (y >= 18 && y <= 108)
                {
                    float k = (y - 18) / 90f; // 0 bottom .. 1 top
                    float w = 15f + 8f * Mathf.Cos(k * Mathf.PI * 2f) + k * 6f; // tulip waist
                    float dx = Mathf.Abs(x - 64);
                    if (dx < w - 3 && k < 0.88f) return Color.Lerp(new Color(0.62f, 0.15f, 0.06f, 1), new Color(0.85f, 0.3f, 0.1f, 1), k);
                    if (dx < w + 1) return new Color(0.75f, 0.85f, 0.95f, 0.9f);
                }
                return n;
            });
            SavePng(Gen + "ic_bal.png", 128, (x, y) =>
            {
                var p = new Vector2(x + 0.5f, y + 0.5f); Color n = new Color(0, 0, 0, 0);
                float e = Mathf.Pow((p.x - 64) / 32f, 2) + Mathf.Pow((p.y - 76) / 38f, 2);
                if (e < 1) return Mathf.Abs(p.y - 74) < 7 ? new Color(0.98f, 0.78f, 0.2f, 1) : ((int)((p.x - 30) / 11f) % 2 == 0 ? new Color(0.84f, 0.22f, 0.18f, 1) : new Color(0.12f, 0.6f, 0.62f, 1));
                if (y > 14 && y < 28 && Mathf.Abs(x - 64) < 9) return new Color(0.55f, 0.35f, 0.18f, 1);
                if (y >= 28 && y < 42 && (Mathf.Abs(x - 57) < 1.5f || Mathf.Abs(x - 71) < 1.5f)) return new Color(0.3f, 0.2f, 0.1f, 1);
                return n;
            });
            SavePng(Gen + "ic_happy.png", 128, (x, y) =>
            {
                var p = new Vector2(x + 0.5f, y + 0.5f); Color n = new Color(0, 0, 0, 0);
                float d = Vector2.Distance(p, new Vector2(64, 64));
                if (d > 34) return n;
                Color f = new Color(0.98f, 0.76f, 0.2f, 1), k = new Color(0.35f, 0.2f, 0.02f, 1);
                if (Vector2.Distance(p, new Vector2(52, 74)) < 5 || Vector2.Distance(p, new Vector2(76, 74)) < 5) return k;
                float m = Vector2.Distance(p, new Vector2(64, 62));
                if (m > 14 && m < 19 && p.y < 58) return k;
                return f;
            });
            // breakfast plate: white plate with tomato, cucumber, cheese, olives and a simit
            SavePng(Gen + "ic_plate.png", 128, (x, y) =>
            {
                var p = new Vector2(x + 0.5f, y + 0.5f); Color n = new Color(0, 0, 0, 0);
                float d = Vector2.Distance(p, new Vector2(64, 64));
                if (d > 40) return n;
                if (d > 37) return new Color(0.75f, 0.78f, 0.82f, 1);
                if (Vector2.Distance(p, new Vector2(50, 76)) < 9) return new Color(0.85f, 0.15f, 0.1f, 1);
                if (Vector2.Distance(p, new Vector2(76, 78)) < 8) return new Color(0.35f, 0.62f, 0.25f, 1);
                if (Mathf.Abs(p.x - 62) < 11 && Mathf.Abs(p.y - 52) < 7) return new Color(0.98f, 0.96f, 0.86f, 1);
                if (Vector2.Distance(p, new Vector2(80, 54)) < 4 || Vector2.Distance(p, new Vector2(86, 62)) < 4) return new Color(0.12f, 0.1f, 0.1f, 1);
                float sd = Vector2.Distance(p, new Vector2(42, 50)); if (sd < 10 && sd > 5) return new Color(0.78f, 0.5f, 0.2f, 1);
                return new Color(0.98f, 0.98f, 0.97f, 1);
            });
            SavePng(Gen + "bill.png", 128, (x, y) =>
            {
                Color c = new Color(0.55f, 0.78f, 0.66f, 1);
                if (x < 6 || x > 121 || y < 6 || y > 121) c = new Color(0.2f, 0.46f, 0.36f, 1);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
                if (d < 26 && d > 20) c = new Color(0.2f, 0.46f, 0.36f, 1);
                if (Mathf.Abs(x - 60) < 3 && y > 46 && y < 82) c = new Color(0.2f, 0.46f, 0.36f, 1);
                return c;
            });
            SavePng(Res + "UI/ui_coin.png", 128, (x, y) =>
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) - new Vector2(64, 64); float d = p.magnitude;
                float a = Mathf.Clamp01(60f - d);
                Color rim = new Color(0.55f, 0.33f, 0.05f), face = new Color(0.98f, 0.76f, 0.24f), hi = new Color(1f, 0.95f, 0.7f);
                Color c = d > 48 ? rim : Color.Lerp(face, hi, Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(-16, 18)) / 34f));
                if (d < 30 && d > 25) c = rim * 1.2f;
                c.a = a; return c;
            });
        }

        // ---------------- materials ----------------
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        static Material MakeMat(string name, string baseTex, string normalTex, Color tint, float smooth = 0.2f, float metal = 0f)
        {
            var m = new Material(Lit);
            if (baseTex != null)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(baseTex);
                if (t != null) m.SetTexture("_BaseMap", t); else Debug.LogWarning("KS missing texture " + baseTex);
            }
            if (normalTex != null)
            {
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normalTex);
                if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            AssetDatabase.CreateAsset(m, Res + "Mats/" + name + ".mat");
            return m;
        }

        static void Transparent(Material m, bool additive = false)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
            m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        static void AlphaClip(Material m, float cut)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", cut); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f); m.doubleSidedGI = true;
        }

        static void SetupMats()
        {
            Dir(Res + "Mats");
            string T(string n) => Tex + n;

            MakeMat("Flat", null, null, Color.white, 0.3f);
            MakeMat("Stone", T("castle_brick_07_diff.jpg"), T("castle_brick_07_nor.jpg"), new Color(0.95f, 0.9f, 0.82f), 0.12f);
            MakeMat("Plaster", T("white_plaster_02_diff.jpg"), T("white_plaster_02_nor.jpg"), new Color(1f, 0.97f, 0.9f), 0.1f);
            MakeMat("Cloth", null, T("fabric_pattern_05_nor.jpg"), new Color(0.95f, 0.9f, 0.78f), 0.15f);
            MakeMat("ClothRed", null, T("fabric_pattern_05_nor.jpg"), new Color(0.62f, 0.08f, 0.09f), 0.22f);
            MakeMat("ClothTq", null, T("fabric_pattern_05_nor.jpg"), new Color(0.1f, 0.55f, 0.55f), 0.2f);
            MakeMat("RoofTq", T("roof_tiles_diff.jpg"), T("roof_tiles_nor.jpg"), new Color(0.35f, 0.85f, 0.82f), 0.35f);
            MakeMat("Thatch", T("thatch_roof_angled_diff.jpg"), T("thatch_roof_angled_nor.jpg"), new Color(1f, 0.92f, 0.8f), 0.05f);
            MakeMat("Wood", T("medieval_wood_diff.jpg"), T("medieval_wood_nor.jpg"), Color.white, 0.2f);
            MakeMat("Planks", T("weathered_planks_diff.jpg"), T("weathered_planks_nor.jpg"), new Color(1f, 0.9f, 0.78f), 0.15f);
            MakeMat("Tuff", T("sandstone_cracks_diff.jpg"), T("sandstone_cracks_nor.jpg"), new Color(1.05f, 0.95f, 0.82f), 0.08f);
            MakeMat("TuffCap", T("rock_boulder_dry_diff.jpg"), T("rock_boulder_dry_nor.jpg"), new Color(0.55f, 0.42f, 0.32f), 0.1f);
            MakeMat("Rock", T("rock_boulder_dry_diff.jpg"), T("rock_boulder_dry_nor.jpg"), new Color(0.85f, 0.82f, 0.78f), 0.12f);
            MakeMat("Bark", T("bark_diff.jpg"), null, new Color(0.7f, 0.6f, 0.5f), 0.1f);
            MakeMat("Needles", T("sparse_grass_diff.jpg"), T("sparse_grass_nor.jpg"), new Color(0.75f, 1.25f, 0.62f), 0.12f);
            MakeMat("NeedlesDark", T("sparse_grass_diff.jpg"), T("sparse_grass_nor.jpg"), new Color(0.55f, 0.95f, 0.5f), 0.12f);
            var gold = MakeMat("Gold", null, null, new Color(1f, 0.78f, 0.3f), 0.75f, 0.55f);
            gold.EnableKeyword("_EMISSION"); gold.SetColor("_EmissionColor", new Color(0.45f, 0.28f, 0.04f)); gold.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            MakeMat("Iron", null, null, new Color(0.55f, 0.56f, 0.6f), 0.7f, 0.9f);
            MakeMat("Hair", null, null, new Color(0.08f, 0.06f, 0.05f), 0.3f);
            var glow = MakeMat("Glow", null, null, new Color(1f, 0.55f, 0.2f), 0.5f);
            glow.EnableKeyword("_EMISSION"); glow.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.12f) * 3f); glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            var water = MakeMat("Water", null, T("sparse_grass_nor.jpg"), new Color(0.12f, 0.42f, 0.5f, 0.82f), 0.96f);
            water.SetTextureScale("_BaseMap", new Vector2(5, 5)); Transparent(water);
            var pad = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            pad.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "pad.png")); pad.SetColor("_BaseColor", Color.white); Transparent(pad);
            AssetDatabase.CreateAsset(pad, Res + "Mats/Pad.mat");
            var padFill = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            padFill.SetColor("_BaseColor", new Color(1f, 0.78f, 0.25f, 0.55f)); Transparent(padFill);
            AssetDatabase.CreateAsset(padFill, Res + "Mats/PadFill.mat");
            var soft = AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "fx_soft.png");
            var ps = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var fx = new Material(ps); fx.SetTexture("_BaseMap", soft); fx.SetColor("_BaseColor", Color.white); Transparent(fx);
            AssetDatabase.CreateAsset(fx, Res + "Mats/FxAlpha.mat");
            var fxa = new Material(ps); fxa.SetTexture("_BaseMap", soft); fxa.SetColor("_BaseColor", Color.white); Transparent(fxa, true);
            AssetDatabase.CreateAsset(fxa, Res + "Mats/FxAdd.mat");
            MakeMat("Floor", Gen + "floor.jpg", T("sandstone_cracks_nor.jpg"), Color.white, 0.32f);
            MakeMat("Court", Gen + "court.jpg", T("sandstone_cracks_nor.jpg"), Color.white, 0.12f);
            MakeMat("TuffGround", T("sandstone_cracks_diff.jpg"), T("sandstone_cracks_nor.jpg"), new Color(0.9f, 0.82f, 0.72f), 0.05f);
            MakeMat("Wall", T("white_plaster_02_diff.jpg"), T("white_plaster_02_nor.jpg"), new Color(0.98f, 0.86f, 0.68f), 0.08f);
            MakeMat("WallCap", T("sandstone_cracks_diff.jpg"), T("sandstone_cracks_nor.jpg"), new Color(1.05f, 0.95f, 0.82f), 0.1f);
            MakeMat("Marble", null, null, new Color(0.95f, 0.93f, 0.88f), 0.78f);
            // Pamukkale: white travertine, whitewashed walls, turquoise thermal water
            MakeMat("Travertine", T("sandstone_cracks_diff.jpg"), T("sandstone_cracks_nor.jpg"), new Color(1.12f, 1.1f, 1.06f), 0.35f);
            MakeMat("WallWhite", T("white_plaster_02_diff.jpg"), T("white_plaster_02_nor.jpg"), new Color(1.02f, 1.0f, 0.97f), 0.1f);
            var pool = MakeMat("Pool", null, T("sparse_grass_nor.jpg"), new Color(0.35f, 0.85f, 0.88f, 0.78f), 0.97f); Transparent(pool);
            pool.SetTextureScale("_BumpMap", new Vector2(4, 4));
            MakeMat("ClothBlue", null, T("fabric_pattern_05_nor.jpg"), new Color(0.12f, 0.32f, 0.7f), 0.2f);
            MakeMat("ClothYel", null, T("fabric_pattern_05_nor.jpg"), new Color(0.98f, 0.72f, 0.12f), 0.2f);
            MakeMat("Linen", null, T("fabric_pattern_05_nor.jpg"), new Color(0.97f, 0.95f, 0.9f), 0.15f);
            MakeMat("Copper", null, null, new Color(0.85f, 0.45f, 0.25f), 0.7f, 0.85f);
            MakeMat("Brass", null, null, new Color(0.95f, 0.72f, 0.3f), 0.72f, 0.9f);
            MakeMat("Tea", null, null, new Color(0.6f, 0.13f, 0.04f), 0.85f);
            var glass = MakeMat("Glass", null, null, new Color(0.85f, 0.92f, 1f, 0.35f), 0.95f); Transparent(glass);
            var lamp = MakeMat("Lamp", null, null, new Color(1f, 0.78f, 0.45f), 0.4f);
            lamp.EnableKeyword("_EMISSION"); lamp.SetColor("_EmissionColor", new Color(1f, 0.62f, 0.25f) * 2.6f); lamp.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            var bill = MakeMat("Bill", Gen + "bill.png", null, Color.white, 0.2f);
            for (int i = 0; i < Kilims.Length; i++) MakeMat("Kilim" + i, Gen + "kilim" + i + ".jpg", T("fabric_pattern_05_nor.jpg"), Color.white, 0.08f);
            foreach (var n in new[] { "bubble", "ic_key", "ic_tea", "ic_bal", "ic_happy", "ic_plate" })
            {
                var u = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                u.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + n + ".png")); u.SetColor("_BaseColor", Color.white); Transparent(u);
                u.renderQueue = 3100; u.SetFloat("_Cull", 0f);
                AssetDatabase.CreateAsset(u, Res + "Mats/U_" + n + ".mat");
            }
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.035f); sky.SetFloat("_AtmosphereThickness", 0.9f); sky.SetFloat("_Exposure", 1.15f);
            sky.SetColor("_SkyTint", new Color(0.62f, 0.6f, 0.72f)); sky.SetColor("_GroundColor", new Color(0.62f, 0.48f, 0.36f));
            AssetDatabase.CreateAsset(sky, Res + "Mats/Sky.mat");
        }

        // ---------------- nature prefabs (Poly Haven) ----------------
        static readonly Dictionary<string, Material> natMats = new Dictionary<string, Material>();

        static Material NatureMat(string model, string matName, string[] files)
        {
            var diffs = files.Where(f => f.Contains("_diffa_")).ToList();
            bool alpha = diffs.Count > 0;
            if (!alpha) diffs = files.Where(f => f.Contains("_diff_")).ToList();
            string KeyOf(string f) => Path.GetFileNameWithoutExtension(f).Replace(model + "_", "").Replace("_diffa_1k", "").Replace("_diff_1k", "");
            string pick = diffs.FirstOrDefault(f => { var k = KeyOf(f); return k.Length > 0 && k != model && matName.ToLowerInvariant().Contains(k.ToLowerInvariant()); }) ?? diffs.FirstOrDefault();
            if (pick == null) return AssetDatabase.LoadAssetAtPath<Material>(Res + "Mats/Rock.mat");
            string stem = Path.GetFileName(pick).Split(new[] { "_diff" }, StringSplitOptions.None)[0];
            string nor = files.FirstOrDefault(f => f.Contains("_nor_gl") && Path.GetFileName(f).StartsWith(stem));
            string key = model + "|" + stem;
            if (natMats.TryGetValue(key, out var m)) return m;
            m = MakeMat("N_" + stem, pick, nor, Color.white, 0.12f);
            if (alpha) AlphaClip(m, 0.42f);
            natMats[key] = m;
            return m;
        }

        static void BuildNature()
        {
            Dir(Res + "Nature");
            foreach (var dirFull in Directory.GetDirectories(Art + "Nature"))
            {
                string dir = dirFull.Replace('\\', '/');
                string name = Path.GetFileName(dir);
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/" + name + ".fbx");
                if (fbx == null) { Debug.LogWarning("KS missing model " + name); continue; }
                var files = Directory.GetFiles(dir).Where(f => !f.EndsWith(".meta")).Select(f => f.Replace('\\', '/')).ToArray();
                var inst = (GameObject)UnityEngine.Object.Instantiate(fbx);
                inst.name = name;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = r.sharedMaterials.Select(x => NatureMat(name, x == null ? "" : x.name, files)).ToArray();
                    r.shadowCastingMode = ShadowCastingMode.On;
                }
                PrefabUtility.SaveAsPrefabAsset(inst, Res + "Nature/" + name + ".prefab");
                UnityEngine.Object.DestroyImmediate(inst);
            }
        }

        // ---------------- animator ----------------
        static readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();

        static void LoadClips(string path)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var c = o as AnimationClip;
                if (c == null || c.name.StartsWith("__preview")) continue;
                string n = c.name; int bar = n.LastIndexOf('|'); if (bar >= 0) n = n.Substring(bar + 1);
                if (!clips.ContainsKey(n)) clips[n] = c;
            }
        }

        static AnimationClip Clip(params string[] names)
        {
            foreach (var n in names) if (clips.TryGetValue(n, out var c)) return c;
            foreach (var n in names) foreach (var kv in clips) if (kv.Key.Contains(n)) return kv.Value;
            Debug.LogWarning("KS missing clip " + string.Join("/", names));
            return clips.Values.FirstOrDefault();
        }

        static AvatarMask UpperMask()
        {
            var m = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) m.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            AssetDatabase.CreateAsset(m, Res + "UpperBody.mask");
            return m;
        }

        static AnimatorController BuildAnimator()
        {
            LoadClips(Art + "Anim/UAL1_Standard.fbx");
            LoadClips(Art + "Anim/UAL2_Standard.fbx");
            Debug.Log("KS clips: " + string.Join(", ", clips.Keys.OrderBy(k => k)));
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(Res + "Unit.controller");
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Work", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Talk", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Cheer", AnimatorControllerParameterType.Trigger);
            var sm = ctrl.layers[0].stateMachine;
            var loco = ctrl.CreateBlendTreeInController("Loco", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle_Loop"), 0f);
            tree.AddChild(Clip("Walk_Loop"), 1.5f);
            tree.AddChild(Clip("Jog_Fwd_Loop"), 3.6f);
            tree.AddChild(Clip("Sprint_Loop"), 6.5f);
            sm.defaultState = loco;
            var work = sm.AddState("Work"); work.motion = Clip("Fixing_Kneeling", "Farm_Harvest", "Interact");
            var tw = loco.AddTransition(work); tw.AddCondition(AnimatorConditionMode.If, 0, "Work"); tw.duration = 0.12f; tw.hasExitTime = false;
            var tw2 = work.AddTransition(loco); tw2.AddCondition(AnimatorConditionMode.IfNot, 0, "Work"); tw2.duration = 0.15f; tw2.hasExitTime = false;
            var talk = sm.AddState("Talk"); talk.motion = Clip("Idle_Talking_Loop", "Idle_Loop");
            var tt = loco.AddTransition(talk); tt.AddCondition(AnimatorConditionMode.If, 0, "Talk"); tt.AddCondition(AnimatorConditionMode.Less, 0.3f, "Speed"); tt.duration = 0.15f; tt.hasExitTime = false;
            var tt2 = talk.AddTransition(loco); tt2.AddCondition(AnimatorConditionMode.IfNot, 0, "Talk"); tt2.duration = 0.15f; tt2.hasExitTime = false;
            var tt3 = talk.AddTransition(loco); tt3.AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed"); tt3.duration = 0.12f; tt3.hasExitTime = false;
            var cheer = sm.AddState("Cheer"); cheer.motion = Clip("Dance_Loop", "Interact");
            var tc = sm.AddAnyStateTransition(cheer); tc.AddCondition(AnimatorConditionMode.If, 0, "Cheer"); tc.duration = 0.1f; tc.canTransitionToSelf = false;
            var tc2 = cheer.AddTransition(loco); tc2.hasExitTime = true; tc2.exitTime = 0.6f; tc2.duration = 0.2f;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        // ---------------- characters (Quaternius CC0) ----------------
        static Material skinMat, eyeMat;
        static readonly Dictionary<string, Material> outfitMats = new Dictionary<string, Material>();

        static Material OutfitMat(string kind, Color tint)
        {
            string key = kind + ColorUtility.ToHtmlStringRGB(tint);
            if (outfitMats.TryGetValue(key, out var m)) return m;
            string tex = kind == "Ranger" ? "T_Ranger" : "T_Peasant";
            m = MakeMat("Outfit_" + key, Art + "Textures/" + tex + "_BaseColor.png", Art + "Textures/" + tex + "_Normal.png", tint, 0.28f);
            outfitMats[key] = m;
            return m;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r != null) return r; }
            return null;
        }

        static Mesh TrimBody(Mesh src, float keepFrac)
        {
            var b = src.bounds; float cut = b.min.y + b.size.y * keepFrac;
            var v = src.vertices;
            var m = UnityEngine.Object.Instantiate(src);
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var tri = src.GetTriangles(s); var keep = new List<int>();
                for (int i = 0; i < tri.Length; i += 3)
                    if (v[tri[i]].y > cut || v[tri[i + 1]].y > cut || v[tri[i + 2]].y > cut) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
                m.SetTriangles(keep, s);
            }
            m.name = src.name + "_head";
            return m;
        }

        static void AttachPart(GameObject root, string fbx, Func<string, Material> mat, string[] skipMeshes)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Characters/" + fbx + ".fbx");
            if (src == null) { Debug.LogWarning("KS missing part " + fbx); return; }
            var inst = UnityEngine.Object.Instantiate(src);
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skipMeshes != null && skipMeshes.Any(s => smr.name.Contains(s))) continue;
                var bones = new Transform[smr.bones.Length];
                bool ok = true;
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i] = smr.bones[i] == null ? null : FindDeep(root.transform, smr.bones[i].name);
                    if (smr.bones[i] != null && bones[i] == null) ok = false;
                }
                if (!ok) { Debug.LogWarning("KS bone mismatch in " + fbx + "/" + smr.name); continue; }
                var go = new GameObject(smr.name); go.transform.SetParent(root.transform, false);
                var n = go.AddComponent<SkinnedMeshRenderer>();
                n.sharedMesh = smr.sharedMesh; n.bones = bones;
                n.rootBone = smr.rootBone == null ? null : FindDeep(root.transform, smr.rootBone.name);
                n.sharedMaterials = smr.sharedMaterials.Select(x => mat(x == null ? "" : x.name)).ToArray();
                n.updateWhenOffscreen = true;
            }
            UnityEngine.Object.DestroyImmediate(inst);
        }

        static void BuildCharacter(string id, string outfit, Color outfitTint, string hair, Color hairTint, bool beard, string[] skip, AnimatorController ctrl)
        {
            bool female = outfit.StartsWith("Female_");
            var baseFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Characters/" + (female ? "Superhero_Female_FullBody" : "Superhero_Male_FullBody") + ".fbx");
            if (baseFbx == null) { Debug.LogWarning("KS missing base for " + id); return; }
            var root = (GameObject)UnityEngine.Object.Instantiate(baseFbx);
            root.name = id;
            var anim = root.GetComponent<Animator>();
            if (anim == null) anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var hairM = MakeMat("Hair_" + id, Art + "Textures/T_Hair_1_BaseColor.png", null, hairTint, 0.25f);
            Material Pick(string n)
            {
                if (n.Contains("Ranger")) return OutfitMat("Ranger", outfitTint);
                if (n.Contains("Peasant")) return OutfitMat("Peasant", outfitTint);
                if (n.Contains("Hair") || n.Contains("Brow")) return hairM;
                if (n.Contains("Eye")) return eyeMat;
                return skinMat;
            }
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var trimmed = TrimBody(smr.sharedMesh, female ? 0.86f : 0.855f);
                AssetDatabase.CreateAsset(trimmed, Res + "Chars/" + id + "_" + smr.name + "_head.asset");
                smr.sharedMesh = trimmed;
                smr.sharedMaterials = smr.sharedMaterials.Select(x => Pick(x == null ? "" : x.name)).ToArray();
                smr.updateWhenOffscreen = true;
            }
            AttachPart(root, outfit, Pick, skip);
            if (hair != null) AttachPart(root, hair, Pick, null);
            if (beard) AttachPart(root, "Hair_Beard", Pick, null);
            AttachPart(root, female ? "Eyebrows_Female" : "Eyebrows_Regular", Pick, null);
            PrefabUtility.SaveAsPrefabAsset(root, Res + "Chars/" + id + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }

        static void BuildCharacters(AnimatorController ctrl)
        {
            Dir(Res + "Chars");
            skinMat = MakeMat("Skin", null, null, new Color(0.86f, 0.64f, 0.5f), 0.32f);
            eyeMat = MakeMat("Eye", null, null, new Color(0.06f, 0.05f, 0.04f), 0.8f);
            var dark = new Color(0.1f, 0.07f, 0.05f);
            // staff: the innkeeper (player), the receptionist and the housekeeper
            BuildCharacter("hanci", "Male_Ranger", new Color(0.72f, 0.14f, 0.13f), "Hair_SimpleParted", dark, false, new[] { "Acc_", "Pauldron" }, ctrl);
            BuildCharacter("resepsiyon", "Male_Ranger", new Color(0.1f, 0.45f, 0.47f), "Hair_SimpleParted", new Color(0.25f, 0.15f, 0.08f), false, new[] { "Acc_", "Pauldron" }, ctrl);
            BuildCharacter("katgorevlisi", "Male_Peasant", new Color(0.45f, 0.58f, 0.75f), "Hair_Buzzed", dark, false, null, ctrl);
            // guests: travellers from everywhere
            BuildCharacter("misafir0", "Female_Peasant", new Color(1.0f, 0.55f, 0.2f), "Hair_Long", new Color(0.45f, 0.28f, 0.12f), false, null, ctrl);
            BuildCharacter("misafir1", "Male_Ranger", new Color(0.25f, 0.7f, 0.35f), "Hair_Buzzed", dark, true, new[] { "Acc_", "Pauldron" }, ctrl);
            BuildCharacter("misafir2", "Female_Ranger", new Color(0.62f, 0.38f, 0.92f), "Hair_Buns", new Color(0.62f, 0.3f, 0.14f), false, new[] { "Acc_", "Pauldron", "Hood" }, ctrl);
            BuildCharacter("misafir3", "Male_Peasant", new Color(1.0f, 0.85f, 0.3f), "Hair_SimpleParted", dark, true, null, ctrl);
            BuildCharacter("misafir4", "Female_Peasant", new Color(0.2f, 0.62f, 0.95f), "Hair_Buns", dark, false, null, ctrl);
            BuildCharacter("misafir5", "Female_Ranger", new Color(0.95f, 0.3f, 0.5f), "Hair_Long", new Color(0.75f, 0.6f, 0.3f), false, new[] { "Acc_", "Pauldron", "Hood" }, ctrl);
        }

        // ---------------- scene + build ----------------
        public static void PrepareAll()
        {
            // feedback address comes from the repo variable FEEDBACK_MAIL at build time; the public repo holds no address
            Directory.CreateDirectory(Res); File.WriteAllText(Res + "contact.txt", Arg("-feedbackMail", "").Trim());
            Dir("Assets/Scenes");
            Dir(Res); Dir(Res + "Mats"); Dir(Res + "UI"); Dir(Res + "Nature"); Dir(Res + "Chars"); Dir(Gen);
            AssetDatabase.Refresh();
            SetupURP();
            SetupVolume();
            MakeGeneratedTextures();
            BakeFloor();
            for (int i = 0; i < Kilims.Length; i++) BakeKilim("kilim" + i, Kilims[i], i % 2 == 0 ? 3 : 2);
            AssetDatabase.Refresh();
            SetupMats();
            BuildNature();
            var ctrl = BuildAnimator();
            BuildCharacters(ctrl);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Game").AddComponent<Kervansaray.Game>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Mr. Anduv!";
            PlayerSettings.productName = "Kervansaray";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.anduv.kervansaray");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.anduv.kervansaray");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
        }

        static void Finish(UnityEditor.Build.Reporting.BuildReport report)
        {
            Debug.Log("KS BUILD RESULT: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void StoreSettings()
        {
            PlayerSettings.bundleVersion = Arg("-versionName", "1.0.0");
            PlayerSettings.iOS.buildNumber = Arg("-buildNumber", "1");
            int.TryParse(Arg("-buildNumber", "1"), out int code); PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, code);
        }

        // iOS: Xcode project; signing and upload happen on the macOS runner (App Store Connect API key)
        public static void BuildIOS()
        {
            PrepareAll(); StoreSettings();
            PlayerSettings.iOS.appleDeveloperTeamID = "4UFRQ97N4C";
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.requiresFullScreen = true;
            Finish(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = Arg("-customBuildPath", "build/iOS/Kervansaray"), target = BuildTarget.iOS, options = BuildOptions.None }));
        }

        // Android: Play App Bundle (.aab), ARM64, IL2CPP
        public static void BuildAndroid()
        {
            PrepareAll(); StoreSettings();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            EditorUserBuildSettings.buildAppBundle = true;
            Finish(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = Arg("-customBuildPath", "build/Android/Kervansaray.aab"), target = BuildTarget.Android, options = BuildOptions.None }));
        }

        public static void BuildWebGL()
        {
            PrepareAll();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.memorySize = 512;
            string path = Arg("-customBuildPath", "build/WebGL/Kervansaray");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            Debug.Log("KS BUILD RESULT: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
