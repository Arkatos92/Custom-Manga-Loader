using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(CustomMangaLoader.Core), "Custom Manga Loader", "1.3.2", "Rasiell92")]
[assembly: MelonGame()]

namespace CustomMangaLoader
{
    public class Core : MelonMod
    {
        // =========================================================================================
        // FEINEINSTELLUNG TEMPLATE-KOORDINATEN (Pixel auf 1024x1024 Basis)
        // =========================================================================================

        // Front-Cover Grenzen
        public static float FRONT_X_MAX = 512f;
        public static float FRONT_Y_MIN = 0f;
        public static float FRONT_Y_MAX = 665f; // Exakt unter dem Buchrücken (verhindert Überlappung)

        // Buchrücken (Spine) Grenzen
        public static float SPINE_X_MIN = 0f;
        public static float SPINE_X_MAX = 654f;
        public static float SPINE_Y_MIN = 675f;
        public static float SPINE_Y_MAX = 735f;

        // =========================================================================================

        private string customFolder = string.Empty;
        private readonly Dictionary<string, byte[]> mangaTextures = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<int> processedTextureIds = new();

        private float lastScanTime = 0f;
        private const float SCAN_INTERVAL = 1.5f;

        public override void OnInitializeMelon()
        {
            customFolder = Path.Combine(Directory.GetCurrentDirectory(), "UserData", "CustomManga");
            if (!Directory.Exists(customFolder))
            {
                Directory.CreateDirectory(customFolder);
            }
            LoadImageBytes();
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            processedTextureIds.Clear();
            LoadImageBytes();
            ReplaceTexturesInMemory();
        }

        public override void OnUpdate()
        {
            if (Time.time - lastScanTime >= SCAN_INTERVAL)
            {
                lastScanTime = Time.time;
                ReplaceTexturesInMemory();
            }
        }

        private void LoadImageBytes()
        {
            mangaTextures.Clear();
            if (!Directory.Exists(customFolder)) return;

            string[] files = Directory.GetFiles(customFolder, "*.png");
            foreach (var file in files)
            {
                string key = Path.GetFileNameWithoutExtension(file);
                key = CleanNamePrefixes(key);

                if (!string.IsNullOrEmpty(key))
                {
                    mangaTextures[key] = File.ReadAllBytes(file);
                    MelonLogger.Msg($"[Manga Loader] '{Path.GetFileName(file)}' geladen (Key: {key})");
                }
            }
        }

        private void ReplaceTexturesInMemory()
        {
            if (mangaTextures.Count == 0) return;

            var allTextures = Resources.FindObjectsOfTypeAll<Texture2D>();
            var sortedKeys = mangaTextures.Keys.OrderByDescending(k => k.Length);

            foreach (var tex in allTextures)
            {
                if (tex == null) continue;
                int id = tex.GetInstanceID();
                if (processedTextureIds.Contains(id)) continue;

                string tName = tex.name;
                if (string.IsNullOrEmpty(tName)) continue;

                foreach (var key in sortedKeys)
                {
                    byte[] bytes = mangaTextures[key];

                    if (IsMatchingName(tName, key))
                    {
                        bool isIcon = false;

                        if (tName.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            tName.IndexOf("thumb", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            isIcon = true;
                        }
                        else if (tName.StartsWith("coverManga_", StringComparison.OrdinalIgnoreCase) ||
                                 tName.StartsWith("cover_", StringComparison.OrdinalIgnoreCase))
                        {
                            if (tex.width <= 512 && tex.height <= 512 && tex.mipmapCount <= 1)
                            {
                                isIcon = true;
                            }
                        }

                        if (isIcon)
                        {
                            ApplyMangaIconAuto(tex, bytes, id, tName);
                        }
                        else
                        {
                            ApplyRawTexture(tex, bytes, id, tName);
                        }
                        break;
                    }
                }
            }
        }

        private bool IsMatchingName(string textureName, string key)
        {
            if (textureName.IndexOf("_normal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                textureName.IndexOf("_bump", StringComparison.OrdinalIgnoreCase) >= 0 ||
                textureName.IndexOf("_specular", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            string sub = CleanNamePrefixes(textureName);
            if (sub.Equals(key, StringComparison.OrdinalIgnoreCase)) return true;

            if (sub.StartsWith(key, StringComparison.OrdinalIgnoreCase))
            {
                int keyLen = key.Length;
                if (sub.Length > keyLen && char.IsLetterOrDigit(sub[keyLen]))
                {
                    return false;
                }
                return true;
            }

            return false;
        }

        private string CleanNamePrefixes(string name)
        {
            string cleaned = name;
            int cloneIdx = cleaned.IndexOf("(Clone)", StringComparison.OrdinalIgnoreCase);
            if (cloneIdx >= 0) cleaned = cleaned.Substring(0, cloneIdx).Trim();

            if (cleaned.StartsWith("coverManga_", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned.Substring("coverManga_".Length);
            else if (cleaned.StartsWith("cover_", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned.Substring("cover_".Length);
            else if (cleaned.StartsWith("iconManga_", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned.Substring("iconManga_".Length);
            else if (cleaned.StartsWith("icon_", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned.Substring("icon_".Length);

            return cleaned.TrimStart('_', ' ');
        }

        private void ApplyRawTexture(Texture2D targetTex, byte[] data, int id, string name)
        {
            if (ImageConversion.LoadImage(targetTex, data))
            {
                targetTex.wrapMode = TextureWrapMode.Clamp;
                targetTex.filterMode = FilterMode.Bilinear;

                if (targetTex.isReadable)
                {
                    targetTex.Apply(true, false);
                }

                processedTextureIds.Add(id);
            }
        }

        private void ApplyMangaIconAuto(Texture2D targetTex, byte[] rawBytes, int id, string name)
        {
            Texture2D? sourceTex = null;
            Texture2D? tempTex = null;
            try
            {
                sourceTex = new Texture2D(2, 2);
                if (!ImageConversion.LoadImage(sourceTex, rawBytes)) return;

                int tw = targetTex.width > 0 ? targetTex.width : 512;
                int th = targetTex.height > 0 ? targetTex.height : 512;

                Color[] pixels = new Color[tw * th];

                Color bgColor = new Color(0.93f, 0.91f, 0.86f, 1f);
                Color shadowColor = new Color(0.15f, 0.15f, 0.15f, 0.4f);

                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = bgColor;
                }

                float srcW = sourceTex.width;
                float srcH = sourceTex.height;

                for (int y = 0; y < th; y++)
                {
                    for (int x = 0; x < tw; x++)
                    {
                        // 1. BUCHRÜCKEN (X: 105 bis 165)
                        if (x >= 105 && x <= 165)
                        {
                            float tx = (x - 105f) / 60f;
                            float yTop = Mathf.Lerp(450f, 465f, tx);
                            float yBot = Mathf.Lerp(80f, 65f, tx);

                            if (y >= yBot && y <= yTop)
                            {
                                float ty = (y - yBot) / (yTop - yBot);

                                float u = Mathf.Lerp(SPINE_X_MIN / srcW, SPINE_X_MAX / srcW, ty);
                                float v = Mathf.Lerp(SPINE_Y_MAX / srcH, SPINE_Y_MIN / srcH, tx);

                                Color imgColor = sourceTex.GetPixelBilinear(u, v);
                                imgColor.r *= 0.85f;
                                imgColor.g *= 0.85f;
                                imgColor.b *= 0.85f;

                                pixels[y * tw + x] = imgColor;
                                continue;
                            }
                        }

                        // 2. FRONT COVER (X: 165 bis 415)
                        if (x >= 165 && x <= 415)
                        {
                            float tx = (x - 165f) / 250f;
                            float yTop = Mathf.Lerp(465f, 410f, tx);
                            float yBot = Mathf.Lerp(65f, 35f, tx);

                            if (y >= yBot && y <= yTop)
                            {
                                float ty = (y - yBot) / (yTop - yBot);

                                float u = Mathf.Lerp(0f, FRONT_X_MAX / srcW, tx);
                                float v = Mathf.Lerp(FRONT_Y_MIN / srcH, FRONT_Y_MAX / srcH, ty);

                                Color imgColor = sourceTex.GetPixelBilinear(u, v);

                                float light = 0.92f + 0.08f * ty;
                                imgColor.r *= light;
                                imgColor.g *= light;
                                imgColor.b *= light;

                                pixels[y * tw + x] = imgColor;
                                continue;
                            }
                        }

                        // 3. SCHLAGSCHATTEN
                        int sx = x - 10;
                        int sy = y + 10;

                        bool inSpineShadow = false;
                        if (sx >= 105 && sx <= 165)
                        {
                            float tx = (sx - 105f) / 60f;
                            float yTop = Mathf.Lerp(450f, 465f, tx);
                            float yBot = Mathf.Lerp(80f, 65f, tx);
                            if (sy >= yBot && sy <= yTop) inSpineShadow = true;
                        }

                        bool inCoverShadow = false;
                        if (!inSpineShadow && sx >= 165 && sx <= 415)
                        {
                            float tx = (sx - 165f) / 250f;
                            float yTop = Mathf.Lerp(465f, 410f, tx);
                            float yBot = Mathf.Lerp(65f, 35f, tx);
                            if (sy >= yBot && sy <= yTop) inCoverShadow = true;
                        }

                        if (inSpineShadow || inCoverShadow)
                        {
                            pixels[y * tw + x] = Color.Lerp(bgColor, shadowColor, 0.35f);
                        }
                    }
                }

                tempTex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
                tempTex.SetPixels(pixels);
                tempTex.Apply();

                byte[] generatedBytes = tempTex.EncodeToPNG();
                if (ImageConversion.LoadImage(targetTex, generatedBytes))
                {
                    targetTex.wrapMode = TextureWrapMode.Clamp;
                    targetTex.filterMode = FilterMode.Bilinear;

                    if (targetTex.isReadable)
                    {
                        targetTex.Apply(true, false);
                    }

                    processedTextureIds.Add(id);
                }


            }
            catch (Exception ex)
            {
                processedTextureIds.Add(id);
                MelonLogger.Error($"[Manga Loader] Fehler beim Erstellen des Icons '{name}': {ex.Message}");
            }
            finally
            {
                if (sourceTex != null) UnityEngine.Object.Destroy(sourceTex);
                if (tempTex != null) UnityEngine.Object.Destroy(tempTex);
            }
        }
    }
}