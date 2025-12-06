using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace MLImageApp.Core;

public static class ImageProcessor
{
    public static Image<Rgba32> Load(string path)
    {
        return Image.Load<Rgba32>(path);
    }

    public static Image<Rgba32> Clone(Image<Rgba32> source)
    {
        return source.Clone();
    }

    public static Image<Rgba32> Grayscale(Image<Rgba32> source)
    {
        var img = source.Clone();
        img.Mutate(ctx => ctx.Grayscale());
        return img;
    }

    public static Image<Rgba32> GaussianBlur(Image<Rgba32> source, float sigma = 1.5f)
    {
        var img = source.Clone();
        img.Mutate(ctx => ctx.GaussianBlur(sigma));
        return img;
    }

    public static Image<Rgba32> KMeansSegment(Image<Rgba32> source, int k = 3, int maxIterations = 10)
    {
        if (k < 2) k = 2;
        var img = source.Clone();
        int width = img.Width;
        int height = img.Height;

        var pixels = new (float R, float G, float B)[width * height];
        int idx = 0;
        img.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < width; x++)
                {
                    var p = row[x];
                    pixels[idx++] = (p.R, p.G, p.B);
                }
            }
        });

        var rand = new Random(42);
        var centroids = new (float R, float G, float B)[k];
        for (int i = 0; i < k; i++)
        {
            var (r, g, b) = pixels[rand.Next(pixels.Length)];
            centroids[i] = (r, g, b);
        }

        var assignments = new int[pixels.Length];

        for (int iter = 0; iter < maxIterations; iter++)
        {
            bool changed = false;
            for (int i = 0; i < pixels.Length; i++)
            {
                int bestC = 0;
                float bestD = float.MaxValue;
                for (int c = 0; c < k; c++)
                {
                    var d = SquaredDistance(pixels[i], centroids[c]);
                    if (d < bestD)
                    {
                        bestD = d;
                        bestC = c;
                    }
                }
                if (assignments[i] != bestC)
                {
                    assignments[i] = bestC;
                    changed = true;
                }
            }

            var sums = new (double R, double G, double B)[k];
            var counts = new int[k];
            for (int i = 0; i < pixels.Length; i++)
            {
                int c = assignments[i];
                var (r, g, b) = pixels[i];
                sums[c].R += r;
                sums[c].G += g;
                sums[c].B += b;
                counts[c]++;
            }

            for (int c = 0; c < k; c++)
            {
                if (counts[c] > 0)
                {
                    centroids[c] = ((float)(sums[c].R / counts[c]), (float)(sums[c].G / counts[c]), (float)(sums[c].B / counts[c]));
                }
            }

            if (!changed) break;
        }

        idx = 0;
        img.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < width; x++)
                {
                    int c = assignments[idx++];
                    var (r, g, b) = centroids[c];
                    row[x] = new Rgba32((byte)r, (byte)g, (byte)b, 255);
                }
            }
        });

        return img;
    }

    private static float SquaredDistance((float R, float G, float B) a, (float R, float G, float B) b)
    {
        float dr = a.R - b.R;
        float dg = a.G - b.G;
        float db = a.B - b.B;
        return dr * dr + dg * dg + db * db;
    }
}

