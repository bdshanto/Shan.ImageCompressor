using System.Text;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

/// <summary>
/// Minimal writers for the formats WPF has no encoder for (TGA, PNM, QOI), so the app can show
/// the library reading every format it supports. All take BGRA pixels.
/// </summary>
public static class RawEncoders
{
    /// <summary>Uncompressed 32-bit true-colour TGA, top-left origin.</summary>
    public static byte[] Tga(byte[] bgra, int w, int h)
    {
        var data = new byte[18 + bgra.Length];
        data[2] = 2;                                   // uncompressed true-colour
        data[12] = (byte)w; data[13] = (byte)(w >> 8);
        data[14] = (byte)h; data[15] = (byte)(h >> 8);
        data[16] = 32;                                 // bits per pixel
        data[17] = 0x28;                               // 8 alpha bits, top-left origin
        Buffer.BlockCopy(bgra, 0, data, 18, bgra.Length);
        return data;
    }

    /// <summary>Binary PPM (P6), 8-bit RGB.</summary>
    public static byte[] Ppm(byte[] bgra, int w, int h)
    {
        var header = Encoding.ASCII.GetBytes($"P6\n# Shan.ImageCompressor sample\n{w} {h}\n255\n");
        var data = new byte[header.Length + w * h * 3];
        header.CopyTo(data, 0);
        for (int s = 0, d = header.Length; s < bgra.Length; s += 4, d += 3)
        {
            data[d] = bgra[s + 2]; data[d + 1] = bgra[s + 1]; data[d + 2] = bgra[s];
        }
        return data;
    }

    /// <summary>QOI, 4 channels. Uses only QOI_OP_RGBA and runs: valid, simple, not the smallest.</summary>
    public static byte[] Qoi(byte[] bgra, int w, int h)
    {
        using var ms = new MemoryStream(14 + w * h * 5 + 8);
        ms.Write("qoif"u8);
        WriteBigEndian(ms, w); WriteBigEndian(ms, h);
        ms.WriteByte(4); ms.WriteByte(0);              // RGBA, sRGB

        int pr = 0, pg = 0, pb = 0, pa = 255, run = 0;
        for (int i = 0; i < bgra.Length; i += 4)
        {
            int r = bgra[i + 2], g = bgra[i + 1], b = bgra[i], a = bgra[i + 3];
            if (r == pr && g == pg && b == pb && a == pa)
            {
                if (++run == 62) { ms.WriteByte((byte)(0xC0 | (run - 1))); run = 0; }
                continue;
            }
            if (run > 0) { ms.WriteByte((byte)(0xC0 | (run - 1))); run = 0; }
            ms.WriteByte(0xFF); ms.WriteByte((byte)r); ms.WriteByte((byte)g); ms.WriteByte((byte)b); ms.WriteByte((byte)a);
            pr = r; pg = g; pb = b; pa = a;
        }
        if (run > 0) ms.WriteByte((byte)(0xC0 | (run - 1)));
        ms.Write([0, 0, 0, 0, 0, 0, 0, 1]);
        return ms.ToArray();
    }

    private static void WriteBigEndian(Stream s, int v)
    {
        s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v);
    }
}
