using System;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RawCopy.App;

internal static class TestImageGenerator
{
    private const int BufferSize = 1048576 /*0x100000*/;
    private const int SectorSize = 512 /*0x0200*/;

    public static async Task CreateAsync(
      string path,
      long sizeBytes,
      CliTestImageLayout layout,
      int seed,
      CancellationToken cancellationToken)
    {
        if (sizeBytes < 0L)
            throw new ArgumentOutOfRangeException(nameof(sizeBytes));
        string directoryName = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrWhiteSpace(directoryName))
            Directory.CreateDirectory(directoryName);
        FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1048576 /*0x100000*/, FileOptions.SequentialScan);
        object obj = (object)null;
        int num = 0;
        byte[] buffer;
        Random random;
        buffer = GC.AllocateUninitializedArray<byte>(1048576 /*0x100000*/);
        random = new Random(seed);
        long chunkIndex = 0;
        long written = 0;
        while (written < sizeBytes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int length = (int)Math.Min((long)buffer.Length, sizeBytes - written);
            TestImageGenerator.FillBuffer(buffer.AsSpan<byte>(0, length), layout, chunkIndex, written, random, seed);
            await stream.WriteAsync((ReadOnlyMemory<byte>)buffer.AsMemory<byte>(0, length), cancellationToken).ConfigureAwait(false);
            written += (long)length;
            ++chunkIndex;
        }
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        num = 1;
    }

    private static void FillBuffer(
      Span<byte> buffer,
      CliTestImageLayout layout,
      long chunkIndex,
      long absoluteOffsetBytes,
      Random random,
      int seed)
    {
        switch (layout)
        {
            case CliTestImageLayout.Zero:
                buffer.Clear();
                break;
            case CliTestImageLayout.Ff:
                buffer.Fill(byte.MaxValue);
                break;
            case CliTestImageLayout.Random:
                random.NextBytes(buffer);
                break;
            case CliTestImageLayout.Patterned:
                TestImageGenerator.FillPattern(buffer, chunkIndex, seed);
                break;
            case CliTestImageLayout.SectorText:
                TestImageGenerator.FillSectorText(buffer, absoluteOffsetBytes, seed);
                break;
            default:
                TestImageGenerator.FillMixed(buffer, chunkIndex, random, seed);
                break;
        }
    }

    private static void FillSectorText(Span<byte> buffer, long absoluteOffsetBytes, int seed)
    {
        long num1 = absoluteOffsetBytes / 512L /*0x0200*/;
        int num2 = buffer.Length / 512 /*0x0200*/;
        for (int index = 0; index < num2; ++index)
            TestImageGenerator.FillSector(buffer.Slice(index * 512 /*0x0200*/, 512 /*0x0200*/), num1 + (long)index, seed);
        int length = buffer.Length % 512 /*0x0200*/;
        if (length <= 0)
            return;
        Span<byte> sector = stackalloc byte[512 /*0x0200*/];
        TestImageGenerator.FillSector(sector, num1 + (long)num2, seed);
        Span<byte> span = sector.Slice(0, length);
        ref Span<byte> local1 = ref span;
        ref Span<byte> local2 = ref buffer;
        int start = num2 * 512 /*0x0200*/;
        Span<byte> destination = local2.Slice(start, local2.Length - start);
        local1.CopyTo(destination);
    }

    private static void FillSector(Span<byte> sector, long sectorIndex, int seed)
    {
        sector.Fill((byte)32 /*0x20*/);
        byte[] bytes = Encoding.ASCII.GetBytes($"SECTOR {sectorIndex:D12} OFFSET {sectorIndex * 512L /*0x0200*/:D16} SEED {seed:D10} ");
        bytes.AsSpan<byte>(0, Math.Min(bytes.Length, sector.Length)).CopyTo(sector);
        ulong num1 = (ulong)((long)seed << 32 /*0x20*/ ^ sectorIndex ^ -7046029254386353131L);
        for (int length = bytes.Length; length < sector.Length; ++length)
        {
            ulong num2 = num1 ^ num1 << 13;
            ulong num3 = num2 ^ num2 >> 7;
            num1 = num3 ^ num3 << 17;
            byte num4 = (byte)(num1 & 63UL /*0x3F*/);
            int index = length;
            byte num5 = num4 < (byte)10 ? (byte)(48U /*0x30*/ + (uint)num4) : (num4 < (byte)36 ? (byte)(65 + ((int)num4 - 10)) : (byte)(97 + ((int)num4 - 36)));
            sector[index] = num5;
        }
    }

    private static void FillPattern(Span<byte> buffer, long chunkIndex, int seed)
    {
        byte[] array = new byte[4096 /*0x1000*/];
        for (int index = 0; index < array.Length; ++index)
            array[index] = (byte)((index + seed + (int)(chunkIndex % 251L)) % 251);
        int length;
        for (int index = 0; index < buffer.Length; index += length)
        {
            length = Math.Min(array.Length, buffer.Length - index);
            Span<byte> span = array.AsSpan<byte>(0, length);
            ref Span<byte> local1 = ref span;
            ref Span<byte> local2 = ref buffer;
            int start = index;
            Span<byte> destination = local2.Slice(start, local2.Length - start);
            local1.CopyTo(destination);
        }
    }

    private static void FillMixed(Span<byte> buffer, long chunkIndex, Random random, int seed)
    {
        switch (chunkIndex % 8L)
        {
            case 0:
            case 4:
                buffer.Clear();
                break;
            case 1:
            case 6:
                buffer.Fill(byte.MaxValue);
                break;
            case 2:
            case 5:
                TestImageGenerator.FillPattern(buffer, chunkIndex, seed);
                break;
            case 3:
            case 7:
                random.NextBytes(buffer);
                break;
        }
    }
}
