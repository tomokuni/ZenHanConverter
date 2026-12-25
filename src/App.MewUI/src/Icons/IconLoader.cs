using Aprillz.MewUI;
using EsUtil.Platform.Core.Caching;
using EsUtil.Platform.Core.Svg;
using EsUtil.ZenHanConverter.App.Core.Icons;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace EsUtil.ZenHanConverter.App.MewUI.Icons;

/// <summary>共有 SVG アイコンを MewUI の画像とウィンドウアイコンへ生成します。</summary>
internal static class IconLoader
{
    private const int CacheCapacity = 48;

    private static readonly CapacityLimitedCache<(string File, int Size, uint Argb), ImageSource> s_cache =
        new(static key => RasterizeToImage(key.File, key.Size, key.Argb), CacheCapacity);

    /// <summary>指定 SVG を指定サイズ・指定色で画像へ展開します。</summary>
    internal static ImageSource LoadImage(string fileName, int size, Color color)
    {
        var length = Math.Max(1, size);
        return s_cache.GetOrAdd((fileName, length, color.ToArgb()));
    }

    /// <summary>指定 SVG を複数サイズの ICO としてウィンドウアイコンへ渡せるバイト列へします。</summary>
    internal static IconSource LoadWindowIcon(string fileName, int size, Color color)
    {
        var sizes = new[] { 16, 24, 32, 48, 64, size }
            .Distinct()
            .Where(static value => value > 0)
            .OrderBy(static value => value)
            .ToArray();

        return IconSource.FromBytes(BuildIco(
            [.. sizes.Select(value => (value, Rasterize(fileName, value, color.ToArgb())))]));
    }

    private static ImageSource RasterizeToImage(string fileName, int size, uint argb)
    {
        var pixels = Rasterize(fileName, size, argb);
        return ImageSource.FromBgraPixels(size, size, pixels, hasAlpha: true);
    }

    private static byte[] Rasterize(string fileName, int size, uint argb)
    {
        var icon = FluentIconData.Source.Load(fileName);
        if (icon.PathData.Count == 0)
        {
            return new byte[size * size * 4];
        }

        var figures = new List<SvgPathFigure>();
        foreach (var pathData in icon.PathData)
        {
            figures.AddRange(SvgPathParser.Parse(pathData));
        }

        return figures.Count == 0
            ? new byte[size * size * 4]
            : SvgPathRasterizer.Rasterize(figures, size, argb);
    }

    private static byte[] BuildIco(IReadOnlyList<(int Size, byte[] Bgra)> images)
    {
        const int DirectorySize = 6;
        const int EntrySize = 16;

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)images.Count);

        var offset = DirectorySize + (EntrySize * images.Count);
        var payloads = new List<byte[]>(images.Count);
        foreach (var (size, bgra) in images)
        {
            var payload = BuildDib(size, bgra);
            payloads.Add(payload);

            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(payload.Length);
            writer.Write(offset);
            offset += payload.Length;
        }

        foreach (var payload in payloads)
        {
            writer.Write(payload);
        }

        writer.Flush();
        return stream.ToArray();
    }

    private static byte[] BuildDib(int size, byte[] bgra)
    {
        const int HeaderSize = 40;
        var maskStride = ((size + 31) / 32) * 4;
        var maskSize = maskStride * size;
        var payload = new byte[HeaderSize + (size * size * 4) + maskSize];

        BitConverter.GetBytes(HeaderSize).CopyTo(payload, 0);
        BitConverter.GetBytes(size).CopyTo(payload, 4);
        BitConverter.GetBytes(size * 2).CopyTo(payload, 8);
        BitConverter.GetBytes((ushort)1).CopyTo(payload, 12);
        BitConverter.GetBytes((ushort)32).CopyTo(payload, 14);
        BitConverter.GetBytes(size * size * 4).CopyTo(payload, 20);

        for (var y = 0; y < size; y++)
        {
            Array.Copy(
                bgra,
                y * size * 4,
                payload,
                HeaderSize + ((size - 1 - y) * size * 4),
                size * 4);
        }

        return payload;
    }
}
