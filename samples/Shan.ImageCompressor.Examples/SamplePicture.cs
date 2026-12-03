namespace Shan.ImageCompressor.Examples;

/// <summary>A detailed, slightly noisy picture, written as a plain 24-bit BMP (one of the formats the library reads).</summary>
internal static class SamplePicture
{
    public static byte[] Bmp(int width, int height)
    {
        var rowBytes = (width * 3 + 3) / 4 * 4;
        var data = new byte[54 + rowBytes * height];
        data[0] = (byte)'B'; data[1] = (byte)'M';
        BitConverter.GetBytes(data.Length).CopyTo(data, 2);
        BitConverter.GetBytes(54).CopyTo(data, 10);
        BitConverter.GetBytes(40).CopyTo(data, 14);
        BitConverter.GetBytes(width).CopyTo(data, 18);
        BitConverter.GetBytes(height).CopyTo(data, 22);
        BitConverter.GetBytes((short)1).CopyTo(data, 26);
        BitConverter.GetBytes((short)24).CopyTo(data, 28);

        var random = new Random(42);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var o = 54 + y * rowBytes + x * 3;
                var ring = (int)(60 * Math.Sin(Math.Sqrt((x - width / 2.0) * (x - width / 2.0) + (y - height / 2.0) * (y - height / 2.0)) / 9));
                data[o] = (byte)Math.Clamp(y * 255 / height + ring + random.Next(-18, 18), 0, 255);
                data[o + 1] = (byte)Math.Clamp(x * 255 / width - ring + random.Next(-18, 18), 0, 255);
                data[o + 2] = (byte)Math.Clamp(128 + ring * 2 + random.Next(-18, 18), 0, 255);
            }
        return data;
    }
}
