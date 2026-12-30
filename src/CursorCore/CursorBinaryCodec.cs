using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CursorCore;

public sealed record CursorImageLayer(
    int Width,
    int Height,
    ushort HotspotX,
    ushort HotspotY,
    byte[] BgraPixels // Top-down BGRA32, length = Width * Height * 4
);

public sealed record CursorFrameInfo(
    int Width,
    int Height,
    ushort HotspotX,
    ushort HotspotY,
    BitmapSource Image
);

public sealed record ParsedCursorFile(
    bool IsAnimated,
    int JiffyRate, // 1/60s per frame
    IReadOnlyList<CursorFrameInfo> Frames,
    IReadOnlyList<int> AvailableSizes
);

/// <summary>
/// Spec-compliant Windows .CUR and .ANI encoder & decoder supporting multi-DPI (32/48/64/96) 32-bit BGRA layers.
/// </summary>
public static class CursorBinaryCodec
{
    public static readonly int[] StandardSizes = [32, 48, 64, 96];

    public static byte[] EncodeCur(IReadOnlyList<CursorImageLayer> layers)
    {
        if (layers.Count == 0)
            throw new ArgumentException("At least one cursor layer is required.", nameof(layers));

        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);

        // ICONDIR header (6 bytes)
        bw.Write((ushort)0); // Reserved
        bw.Write((ushort)2); // Type = 2 (CUR)
        bw.Write((ushort)layers.Count);

        var dibPayloads = new List<byte[]>(layers.Count);
        foreach (var layer in layers)
        {
            dibPayloads.Add(EncodeDib32WithMask(layer.Width, layer.Height, layer.BgraPixels));
        }

        uint currentOffset = (uint)(6 + layers.Count * 16);
        for (int i = 0; i < layers.Count; i++)
        {
            var layer = layers[i];
            var payload = dibPayloads[i];
            bw.Write((byte)(layer.Width >= 256 ? 0 : layer.Width));
            bw.Write((byte)(layer.Height >= 256 ? 0 : layer.Height));
            bw.Write((byte)0); // ColorCount
            bw.Write((byte)0); // Reserved
            bw.Write(layer.HotspotX);
            bw.Write(layer.HotspotY);
            bw.Write((uint)payload.Length);
            bw.Write(currentOffset);
            currentOffset += (uint)payload.Length;
        }

        foreach (var payload in dibPayloads)
        {
            bw.Write(payload);
        }

        bw.Flush();
        return ms.ToArray();
    }

    public static byte[] EncodeAni(IReadOnlyList<byte[]> curFrames, uint jiffyRate = 2)
    {
        if (curFrames.Count == 0)
            throw new ArgumentException("At least one frame is required.", nameof(curFrames));

        // Build LIST 'fram' payload first
        byte[] framPayload;
        using (var fms = new MemoryStream())
        using (var fbw = new BinaryWriter(fms, Encoding.ASCII, leaveOpen: true))
        {
            fbw.Write(Encoding.ASCII.GetBytes("fram"));
            foreach (var cur in curFrames)
            {
                fbw.Write(Encoding.ASCII.GetBytes("icon"));
                fbw.Write((uint)cur.Length);
                fbw.Write(cur);
                if ((cur.Length & 1) == 1)
                    fbw.Write((byte)0);
            }
            fbw.Flush();
            framPayload = fms.ToArray();
        }

        // Build RIFF ACON
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);

        // anih chunk = 8 + 36 = 44 bytes
        // LIST chunk = 8 + framPayload.Length (+ pad if odd)
        int listPad = framPayload.Length & 1;
        uint riffSize = (uint)(4 + 44 + 8 + framPayload.Length + listPad);

        bw.Write(Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(riffSize);
        bw.Write(Encoding.ASCII.GetBytes("ACON"));

        // anih chunk
        bw.Write(Encoding.ASCII.GetBytes("anih"));
        bw.Write((uint)36); // cbSize
        bw.Write((uint)36); // cbSizeOf
        bw.Write((uint)curFrames.Count); // cFrames
        bw.Write((uint)curFrames.Count); // cSteps
        bw.Write((uint)0); // cx
        bw.Write((uint)0); // cy
        bw.Write((uint)0); // cBitCount
        bw.Write((uint)0); // cPlanes
        bw.Write(jiffyRate); // JifRate (1/60s)
        bw.Write((uint)1); // flags: AF_ICON (0x01)

        // LIST fram chunk
        bw.Write(Encoding.ASCII.GetBytes("LIST"));
        bw.Write((uint)framPayload.Length);
        bw.Write(framPayload);
        if (listPad == 1)
            bw.Write((byte)0);

        bw.Flush();
        return ms.ToArray();
    }

    private static byte[] EncodeDib32WithMask(int width, int height, byte[] bgraTopDown)
    {
        int xorRowBytes = width * 4;
        int andRowBytes = ((width + 31) / 32) * 4;
        int xorSize = xorRowBytes * height;
        int andSize = andRowBytes * height;

        using var ms = new MemoryStream(40 + xorSize + andSize);
        using var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);

        // BITMAPINFOHEADER (40 bytes)
        bw.Write((uint)40); // biSize
        bw.Write(width); // biWidth
        bw.Write(height * 2); // biHeight (doubled for XOR + AND masks)
        bw.Write((ushort)1); // biPlanes
        bw.Write((ushort)32); // biBitCount
        bw.Write((uint)0); // biCompression = BI_RGB
        bw.Write((uint)(xorSize + andSize)); // biSizeImage
        bw.Write(0); // biXPelsPerMeter
        bw.Write(0); // biYPelsPerMeter
        bw.Write((uint)0); // biClrUsed
        bw.Write((uint)0); // biClrImportant

        // XOR bitmap (bottom-up BGRA32)
        for (int y = height - 1; y >= 0; y--)
        {
            bw.Write(bgraTopDown, y * xorRowBytes, xorRowBytes);
        }

        // AND mask (bottom-up 1bpp: 1 = transparent, 0 = opaque)
        var maskRow = new byte[andRowBytes];
        for (int y = height - 1; y >= 0; y--)
        {
            Array.Clear(maskRow, 0, maskRow.Length);
            int rowStart = y * xorRowBytes;
            for (int x = 0; x < width; x++)
            {
                byte alpha = bgraTopDown[rowStart + x * 4 + 3];
                if (alpha == 0)
                {
                    maskRow[x >> 3] |= (byte)(0x80 >> (x & 7));
                }
            }
            bw.Write(maskRow);
        }

        bw.Flush();
        return ms.ToArray();
    }

    public static ParsedCursorFile ReadCursorFile(string filePath, int preferredSize = 96)
    {
        var bytes = File.ReadAllBytes(filePath);
        if (bytes.Length >= 12 && Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" &&
            Encoding.ASCII.GetString(bytes, 8, 4) == "ACON")
        {
            return ParseAni(bytes, preferredSize);
        }

        var (frame, sizes) = ParseCurBestFrame(bytes, preferredSize);
        return new ParsedCursorFile(false, 0, [frame], sizes);
    }

    private static ParsedCursorFile ParseAni(byte[] bytes, int preferredSize)
    {
        int jiffyRate = 2;
        var rawIcons = new List<byte[]>();
        int[]? seq = null;

        int pos = 12;
        while (pos <= bytes.Length - 8)
        {
            string id = Encoding.ASCII.GetString(bytes, pos, 4);
            int sz = BitConverter.ToInt32(bytes, pos + 4);
            int dataStart = pos + 8;
            if (sz < 0 || dataStart + sz > bytes.Length)
                break;

            if (id == "anih" && sz >= 36)
            {
                jiffyRate = Math.Max(1, BitConverter.ToInt32(bytes, dataStart + 28));
            }
            else if (id == "seq " && sz >= 4)
            {
                int count = sz / 4;
                seq = new int[count];
                for (int i = 0; i < count; i++)
                    seq[i] = BitConverter.ToInt32(bytes, dataStart + i * 4);
            }
            else if (id == "LIST" && sz >= 4)
            {
                string listType = Encoding.ASCII.GetString(bytes, dataStart, 4);
                if (listType == "fram")
                {
                    int fp = dataStart + 4;
                    int listEnd = dataStart + sz;
                    while (fp <= listEnd - 8)
                    {
                        string fid = Encoding.ASCII.GetString(bytes, fp, 4);
                        int fsz = BitConverter.ToInt32(bytes, fp + 4);
                        if (fsz < 0 || fp + 8 + fsz > listEnd)
                            break;
                        if (fid == "icon")
                        {
                            var iconBytes = new byte[fsz];
                            Buffer.BlockCopy(bytes, fp + 8, iconBytes, 0, fsz);
                            rawIcons.Add(iconBytes);
                        }
                        fp += 8 + fsz + (fsz & 1);
                    }
                }
            }

            pos = dataStart + sz + (sz & 1);
        }

        var decodedIcons = new List<CursorFrameInfo>(rawIcons.Count);
        IReadOnlyList<int> sizes = [];
        for (int i = 0; i < rawIcons.Count; i++)
        {
            var (frame, layerSizes) = ParseCurBestFrame(rawIcons[i], preferredSize);
            if (i == 0) sizes = layerSizes;
            decodedIcons.Add(frame);
        }

        List<CursorFrameInfo> orderedFrames;
        if (seq != null && decodedIcons.Count > 0)
        {
            orderedFrames = new List<CursorFrameInfo>(seq.Length);
            foreach (var idx in seq)
            {
                if (idx >= 0 && idx < decodedIcons.Count)
                    orderedFrames.Add(decodedIcons[idx]);
            }
        }
        else
        {
            orderedFrames = decodedIcons;
        }

        return new ParsedCursorFile(true, jiffyRate, orderedFrames, sizes);
    }

    private static (CursorFrameInfo Frame, IReadOnlyList<int> Sizes) ParseCurBestFrame(byte[] bytes, int preferredSize)
    {
        ushort count = BitConverter.ToUInt16(bytes, 4);
        var entries = new List<(int Width, int Height, ushort Hx, ushort Hy, int Size, int Offset)>(count);
        for (int i = 0; i < count; i++)
        {
            int o = 6 + i * 16;
            int w = bytes[o] == 0 ? 256 : bytes[o];
            int h = bytes[o + 1] == 0 ? 256 : bytes[o + 1];
            ushort hx = BitConverter.ToUInt16(bytes, o + 4);
            ushort hy = BitConverter.ToUInt16(bytes, o + 6);
            int size = BitConverter.ToInt32(bytes, o + 8);
            int offset = BitConverter.ToInt32(bytes, o + 12);
            entries.Add((w, h, hx, hy, size, offset));
        }

        var sizes = entries.Select(e => e.Width).Distinct().OrderBy(s => s).ToArray();

        // Pick closest >= preferredSize, or largest available
        var best = entries
            .OrderBy(e => e.Width >= preferredSize ? 0 : 1)
            .ThenBy(e => Math.Abs(e.Width - preferredSize))
            .ThenByDescending(e => e.Width)
            .First();

        BitmapSource img = DecodeCurLayerImage(bytes, best.Offset, best.Size, best.Width, best.Height);
        img.Freeze();
        return (new CursorFrameInfo(best.Width, best.Height, best.Hx, best.Hy, img), sizes);
    }

    private static BitmapSource DecodeCurLayerImage(byte[] bytes, int offset, int size, int expectedW, int expectedH)
    {
        // Check PNG signature
        if (size >= 8 && bytes[offset] == 0x89 && bytes[offset + 1] == 0x50 &&
            bytes[offset + 2] == 0x4E && bytes[offset + 3] == 0x47)
        {
            using var ms = new MemoryStream(bytes, offset, size, writable: false);
            var dec = BitmapDecoder.Create(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var converted = new FormatConvertedBitmap(dec.Frames[0], PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            return converted;
        }

        // Standard DIB (BITMAPINFOHEADER)
        int headerSize = BitConverter.ToInt32(bytes, offset);
        int width = BitConverter.ToInt32(bytes, offset + 4);
        int biHeight = BitConverter.ToInt32(bytes, offset + 8);
        ushort bpp = BitConverter.ToUInt16(bytes, offset + 14);
        int height = Math.Abs(biHeight) / 2;
        if (width <= 0) width = expectedW;
        if (height <= 0) height = expectedH;

        var topDown = new byte[width * height * 4];
        int dataOffset = offset + headerSize;

        if (bpp == 32)
        {
            int rowBytes = width * 4;
            bool hasAlpha = false;
            for (int y = 0; y < height; y++)
            {
                int srcY = biHeight > 0 ? (height - 1 - y) : y;
                int srcPos = dataOffset + srcY * rowBytes;
                int dstPos = y * rowBytes;
                Buffer.BlockCopy(bytes, srcPos, topDown, dstPos, rowBytes);
                if (!hasAlpha)
                {
                    for (int x = 3; x < rowBytes; x += 4)
                    {
                        if (topDown[dstPos + x] != 0)
                        {
                            hasAlpha = true;
                            break;
                        }
                    }
                }
            }

            // Fallback to AND mask if all alpha bytes are 0
            if (!hasAlpha)
            {
                int andOffset = dataOffset + rowBytes * height;
                int andStride = ((width + 31) / 32) * 4;
                for (int y = 0; y < height; y++)
                {
                    int srcY = biHeight > 0 ? (height - 1 - y) : y;
                    for (int x = 0; x < width; x++)
                    {
                        int maskIdx = andOffset + srcY * andStride + (x >> 3);
                        bool transparent = maskIdx < offset + size && ((bytes[maskIdx] & (0x80 >> (x & 7))) != 0);
                        topDown[(y * width + x) * 4 + 3] = transparent ? (byte)0 : (byte)255;
                    }
                }
            }
        }
        else
        {
            // Handle 24-bit or paletted icons if ever encountered
            int clrUsed = BitConverter.ToInt32(bytes, offset + 32);
            int paletteEntries = bpp <= 8 ? (clrUsed > 0 ? clrUsed : (1 << bpp)) : 0;
            int paletteOffset = dataOffset;
            int pixelOffset = paletteOffset + paletteEntries * 4;
            int xorStride = ((width * bpp + 31) / 32) * 4;
            int andOffset = pixelOffset + xorStride * height;
            int andStride = ((width + 31) / 32) * 4;

            for (int y = 0; y < height; y++)
            {
                int srcY = biHeight > 0 ? (height - 1 - y) : y;
                for (int x = 0; x < width; x++)
                {
                    byte b = 0, g = 0, r = 0;
                    if (bpp == 24)
                    {
                        int p = pixelOffset + srcY * xorStride + x * 3;
                        b = bytes[p]; g = bytes[p + 1]; r = bytes[p + 2];
                    }
                    else if (bpp == 8)
                    {
                        int idx = bytes[pixelOffset + srcY * xorStride + x];
                        b = bytes[paletteOffset + idx * 4];
                        g = bytes[paletteOffset + idx * 4 + 1];
                        r = bytes[paletteOffset + idx * 4 + 2];
                    }
                    else if (bpp == 4)
                    {
                        byte bv = bytes[pixelOffset + srcY * xorStride + (x >> 1)];
                        int idx = (x & 1) == 0 ? (bv >> 4) : (bv & 0x0F);
                        b = bytes[paletteOffset + idx * 4];
                        g = bytes[paletteOffset + idx * 4 + 1];
                        r = bytes[paletteOffset + idx * 4 + 2];
                    }
                    else if (bpp == 1)
                    {
                        byte bv = bytes[pixelOffset + srcY * xorStride + (x >> 3)];
                        int idx = (bv & (0x80 >> (x & 7))) != 0 ? 1 : 0;
                        b = bytes[paletteOffset + idx * 4];
                        g = bytes[paletteOffset + idx * 4 + 1];
                        r = bytes[paletteOffset + idx * 4 + 2];
                    }

                    int maskIdx = andOffset + srcY * andStride + (x >> 3);
                    bool transparent = maskIdx < offset + size && ((bytes[maskIdx] & (0x80 >> (x & 7))) != 0);
                    int dst = (y * width + x) * 4;
                    topDown[dst] = b;
                    topDown[dst + 1] = g;
                    topDown[dst + 2] = r;
                    topDown[dst + 3] = transparent ? (byte)0 : (byte)255;
                }
            }
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, topDown, width * 4);
        bmp.Freeze();
        return bmp;
    }
}
