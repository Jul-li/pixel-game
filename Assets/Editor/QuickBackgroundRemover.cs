using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class QuickBackgroundRemover
{
    private const string MenuRoot = "Tools/Image Cutout";
    private const float DefaultTolerance = 0.12f;
    private const int DefaultEdgeFeather = 1;

    [MenuItem(MenuRoot + "/Remove Background From Selected Texture")]
    public static void RemoveBackgroundFromSelectedTexture()
    {
        string sourcePath = GetSelectedTexturePath();
        if (string.IsNullOrEmpty(sourcePath))
        {
            EditorUtility.DisplayDialog(
                "Quick Background Remover",
                "请先在 Project 面板选中一张 PNG 或 JPG 图片。",
                "OK");
            return;
        }

        string outputPath = CreateCutout(sourcePath, DefaultTolerance, DefaultEdgeFeather);
        if (string.IsNullOrEmpty(outputPath))
        {
            return;
        }

        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Texture2D>(outputPath);
        EditorUtility.DisplayDialog(
            "Quick Background Remover",
            $"抠图完成：\n{outputPath}",
            "OK");
    }

    [MenuItem(MenuRoot + "/Remove Background From Selected Texture", true)]
    private static bool CanRemoveBackgroundFromSelectedTexture()
    {
        return !string.IsNullOrEmpty(GetSelectedTexturePath());
    }

    [MenuItem("Assets/Quick Remove Background", false, 2100)]
    public static void RemoveBackgroundFromSelectedAsset()
    {
        RemoveBackgroundFromSelectedTexture();
    }

    [MenuItem("Assets/Quick Remove Background", true)]
    private static bool CanRemoveBackgroundFromSelectedAsset()
    {
        return !string.IsNullOrEmpty(GetSelectedTexturePath());
    }

    public static string CreateCutout(string sourcePath, float tolerance = DefaultTolerance, int edgeFeather = DefaultEdgeFeather)
    {
        if (!File.Exists(sourcePath))
        {
            Debug.LogError($"Source image does not exist: {sourcePath}");
            return null;
        }

        Texture2D source = LoadTexture(sourcePath);
        if (source == null)
        {
            return null;
        }

        Color32[] pixels = source.GetPixels32();
        bool[] backgroundMask = BuildBackgroundMask(pixels, source.width, source.height, Mathf.Clamp01(tolerance));
        Color32[] cutoutPixels = ApplyMask(pixels, backgroundMask, source.width, source.height, Mathf.Max(0, edgeFeather));

        Texture2D output = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        output.SetPixels32(cutoutPixels);
        output.Apply(false, false);

        string outputPath = GetUniqueOutputPath(sourcePath);
        File.WriteAllBytes(outputPath, output.EncodeToPNG());

        Object.DestroyImmediate(source);
        Object.DestroyImmediate(output);

        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
        ConfigureTextureImporter(outputPath);
        AssetDatabase.Refresh();

        Debug.Log($"Quick background removal complete: {outputPath}");
        return outputPath;
    }

    private static Texture2D LoadTexture(string path)
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(File.ReadAllBytes(path)))
        {
            Object.DestroyImmediate(texture);
            Debug.LogError($"Could not load image: {path}");
            return null;
        }

        return texture;
    }

    private static bool[] BuildBackgroundMask(Color32[] pixels, int width, int height, float tolerance)
    {
        bool[] visited = new bool[pixels.Length];
        Queue<int> queue = new Queue<int>();
        List<Color32> backgroundSamples = CollectBorderSamples(pixels, width, height);
        float toleranceSquared = tolerance * tolerance * 3f;

        for (int x = 0; x < width; x++)
        {
            TryEnqueueBackgroundPixel(x, 0, width, pixels, visited, queue, backgroundSamples, toleranceSquared);
            TryEnqueueBackgroundPixel(x, height - 1, width, pixels, visited, queue, backgroundSamples, toleranceSquared);
        }

        for (int y = 1; y < height - 1; y++)
        {
            TryEnqueueBackgroundPixel(0, y, width, pixels, visited, queue, backgroundSamples, toleranceSquared);
            TryEnqueueBackgroundPixel(width - 1, y, width, pixels, visited, queue, backgroundSamples, toleranceSquared);
        }

        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            int x = index % width;
            int y = index / width;

            if (x > 0)
            {
                TryEnqueueBackgroundPixel(x - 1, y, width, pixels, visited, queue, backgroundSamples, toleranceSquared);
            }

            if (x < width - 1)
            {
                TryEnqueueBackgroundPixel(x + 1, y, width, pixels, visited, queue, backgroundSamples, toleranceSquared);
            }

            if (y > 0)
            {
                TryEnqueueBackgroundPixel(x, y - 1, width, pixels, visited, queue, backgroundSamples, toleranceSquared);
            }

            if (y < height - 1)
            {
                TryEnqueueBackgroundPixel(x, y + 1, width, pixels, visited, queue, backgroundSamples, toleranceSquared);
            }
        }

        return visited;
    }

    private static List<Color32> CollectBorderSamples(Color32[] pixels, int width, int height)
    {
        Dictionary<int, ColorAccumulator> buckets = new Dictionary<int, ColorAccumulator>();
        int step = Mathf.Max(1, Mathf.Min(width, height) / 32);

        for (int x = 0; x < width; x += step)
        {
            AddOpaqueSample(buckets, pixels[x]);
            AddOpaqueSample(buckets, pixels[(height - 1) * width + x]);
        }

        for (int y = 0; y < height; y += step)
        {
            AddOpaqueSample(buckets, pixels[y * width]);
            AddOpaqueSample(buckets, pixels[y * width + width - 1]);
        }

        List<ColorAccumulator> rankedBuckets = new List<ColorAccumulator>(buckets.Values);
        rankedBuckets.Sort((left, right) => right.Count.CompareTo(left.Count));

        List<Color32> samples = new List<Color32>();
        int minimumCount = rankedBuckets.Count > 0
            ? Mathf.Max(2, Mathf.RoundToInt(rankedBuckets[0].Count * 0.25f))
            : 0;

        for (int i = 0; i < rankedBuckets.Count && samples.Count < 4; i++)
        {
            ColorAccumulator bucket = rankedBuckets[i];
            if (bucket.Count < minimumCount)
            {
                break;
            }

            samples.Add(bucket.Average);
        }

        if (samples.Count == 0)
        {
            samples.Add(new Color32(0, 0, 0, 255));
        }

        return samples;
    }

    private static void AddOpaqueSample(Dictionary<int, ColorAccumulator> buckets, Color32 pixel)
    {
        if (pixel.a <= 8)
        {
            return;
        }

        int key = QuantizeColor(pixel);
        ColorAccumulator accumulator;
        buckets.TryGetValue(key, out accumulator);
        accumulator.Add(pixel);
        buckets[key] = accumulator;
    }

    private static int QuantizeColor(Color32 pixel)
    {
        return (pixel.r / 16) << 8 | (pixel.g / 16) << 4 | pixel.b / 16;
    }

    private struct ColorAccumulator
    {
        private int red;
        private int green;
        private int blue;

        public int Count { get; private set; }

        public Color32 Average
        {
            get
            {
                return Count == 0
                    ? new Color32(0, 0, 0, 255)
                    : new Color32((byte)(red / Count), (byte)(green / Count), (byte)(blue / Count), 255);
            }
        }

        public void Add(Color32 pixel)
        {
            red += pixel.r;
            green += pixel.g;
            blue += pixel.b;
            Count++;
        }
    }

    private static void TryEnqueueBackgroundPixel(
        int x,
        int y,
        int width,
        Color32[] pixels,
        bool[] visited,
        Queue<int> queue,
        List<Color32> backgroundSamples,
        float toleranceSquared)
    {
        int index = y * width + x;
        if (visited[index])
        {
            return;
        }

        Color32 pixel = pixels[index];
        if (pixel.a <= 8 || IsCloseToAnySample(pixel, backgroundSamples, toleranceSquared))
        {
            visited[index] = true;
            queue.Enqueue(index);
        }
    }

    private static bool IsCloseToAnySample(Color32 pixel, List<Color32> samples, float toleranceSquared)
    {
        float red = pixel.r / 255f;
        float green = pixel.g / 255f;
        float blue = pixel.b / 255f;

        for (int i = 0; i < samples.Count; i++)
        {
            Color32 sample = samples[i];
            float redDiff = red - sample.r / 255f;
            float greenDiff = green - sample.g / 255f;
            float blueDiff = blue - sample.b / 255f;
            float distanceSquared = redDiff * redDiff + greenDiff * greenDiff + blueDiff * blueDiff;
            if (distanceSquared <= toleranceSquared)
            {
                return true;
            }
        }

        return false;
    }

    private static Color32[] ApplyMask(Color32[] pixels, bool[] backgroundMask, int width, int height, int edgeFeather)
    {
        Color32[] output = new Color32[pixels.Length];

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 pixel = pixels[i];
            if (backgroundMask[i])
            {
                pixel.a = 0;
            }
            else if (edgeFeather > 0)
            {
                int x = i % width;
                int y = i / width;
                float edgeDistance = DistanceToBackground(x, y, width, height, backgroundMask, edgeFeather);
                if (edgeDistance <= edgeFeather)
                {
                    float alphaScale = Mathf.Clamp01(edgeDistance / (edgeFeather + 1f));
                    pixel.a = (byte)Mathf.RoundToInt(pixel.a * alphaScale);
                }
            }

            output[i] = pixel;
        }

        return output;
    }

    private static float DistanceToBackground(int x, int y, int width, int height, bool[] backgroundMask, int radius)
    {
        float closestDistanceSquared = float.MaxValue;

        for (int offsetY = -radius; offsetY <= radius; offsetY++)
        {
            int sampleY = y + offsetY;
            if (sampleY < 0 || sampleY >= height)
            {
                continue;
            }

            for (int offsetX = -radius; offsetX <= radius; offsetX++)
            {
                int sampleX = x + offsetX;
                if (sampleX < 0 || sampleX >= width)
                {
                    continue;
                }

                if (!backgroundMask[sampleY * width + sampleX])
                {
                    continue;
                }

                float distanceSquared = offsetX * offsetX + offsetY * offsetY;
                closestDistanceSquared = Mathf.Min(closestDistanceSquared, distanceSquared);
            }
        }

        return closestDistanceSquared == float.MaxValue
            ? radius + 1f
            : Mathf.Sqrt(closestDistanceSquared);
    }

    private static string GetSelectedTexturePath()
    {
        Texture2D texture = Selection.activeObject as Texture2D;
        if (texture == null)
        {
            return null;
        }

        string path = AssetDatabase.GetAssetPath(texture);
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return extension == ".png" || extension == ".jpg" || extension == ".jpeg"
            ? path
            : null;
    }

    private static string GetUniqueOutputPath(string sourcePath)
    {
        string directory = Path.GetDirectoryName(sourcePath);
        string fileName = Path.GetFileNameWithoutExtension(sourcePath);
        string outputPath = Path.Combine(directory, fileName + "_Cutout.png").Replace("\\", "/");
        return AssetDatabase.GenerateUniqueAssetPath(outputPath);
    }

    private static void ConfigureTextureImporter(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }
}
