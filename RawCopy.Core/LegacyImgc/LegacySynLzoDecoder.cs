// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.LegacyImgc.LegacySynLzoDecoder
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Buffers.Binary;
using System.IO;

#nullable enable
namespace RawCopy.Core.LegacyImgc;

public static class LegacySynLzoDecoder
{
  private const int M2Marker = 64 /*0x40*/;
  private const int M4Marker = 16 /*0x10*/;
  private const int M3Marker = 32 /*0x20*/;
  private const int M3MaxOffset = 16384 /*0x4000*/;
  private const int M4OffBits = 11;

  public static byte[] Decompress(ReadOnlySpan<byte> input, Action<string>? trace = null)
  {
    int decompressedLength = LegacySynLzoDecoder.GetDecompressedLength(input);
    if (decompressedLength == 0)
      return Array.Empty<byte>();
    byte[] output = GC.AllocateUninitializedArray<byte>(decompressedLength);
    int num = LegacySynLzoDecoder.Decompress(input, output, trace);
    if (num != decompressedLength)
      throw new InvalidDataException($"Legacy SynLZO block decompressed to {num} bytes instead of the declared {decompressedLength} bytes.");
    return output;
  }

  public static int GetDecompressedLength(ReadOnlySpan<byte> input)
  {
    ushort decompressedLength = input.Length >= 2 ? BinaryPrimitives.ReadUInt16LittleEndian(input) : throw new InvalidDataException("Legacy SynLZO block is too short to contain a length header.");
    if (((int) decompressedLength & 32768 /*0x8000*/) == 0)
      return (int) decompressedLength;
    if (input.Length < 4)
      throw new InvalidDataException("Legacy SynLZO block is too short to contain the extended length header.");
    int num1 = (int) decompressedLength & (int) short.MaxValue;
    ref ReadOnlySpan<byte> local = ref input;
    int num2 = (int) BinaryPrimitives.ReadUInt16LittleEndian(local.Slice(2, local.Length - 2)) << 15;
    return num1 | num2;
  }

  private static int Decompress(ReadOnlySpan<byte> input, byte[] output, Action<string>? trace)
  {
    int num1 = 0;
    int num2 = (int) BinaryPrimitives.ReadUInt16LittleEndian(input);
    if (num2 == 0)
      return 0;
    int num3 = num1 + 2;
    if ((num2 & 32768 /*0x8000*/) != 0)
    {
      LegacySynLzoDecoder.EnsureAvailable(input, num3, 2, "extended length header");
      int num4 = num2 & (int) short.MaxValue;
      ref ReadOnlySpan<byte> local = ref input;
      int start = num3;
      int num5 = (int) BinaryPrimitives.ReadUInt16LittleEndian(local.Slice(start, local.Length - start)) << 15;
      num2 = num4 | num5;
      num3 += 2;
    }
    if (num2 > output.Length)
      throw new InvalidDataException("Legacy SynLZO output buffer is too small for the declared decompressed size.");
    int outEnd = num2;
    int outPos = 0;
    int length = input.Length;
    if (trace != null)
      trace($"length={num2} inputBytes={input.Length} startInPos={num3}");
    if (num3 >= length)
      return num2;
    int num6 = (int) input[num3];
    int token;
    if (num6 > 17)
    {
      int count = num6 - 17;
      ++num3;
      if (trace != null)
        trace($"initial literal t={count} inPos={num3} outPos={outPos}");
      LegacySynLzoDecoder.CopyLiteral(input, ref num3, output, ref outPos, count);
      if (num3 >= length)
        return num2;
      token = (int) LegacySynLzoDecoder.ReadByte(input, ref num3, "next match marker");
      if (num3 >= length || !LegacySynLzoDecoder.ProcessMatchLoop(input, ref num3, output, ref outPos, ref token, outEnd, length, trace))
        return num2;
    }
    while (num3 < length)
    {
      token = (int) LegacySynLzoDecoder.ReadByte(input, ref num3, "literal run or match marker");
      if (trace != null)
        trace($"outer marker token=0x{token:X2} inPos={num3} outPos={outPos}");
      if (token >= 16 /*0x10*/)
      {
        if (!LegacySynLzoDecoder.ProcessMatchLoop(input, ref num3, output, ref outPos, ref token, outEnd, length, trace))
          break;
      }
      else
      {
        if (token == 0)
        {
          for (; LegacySynLzoDecoder.PeekByte(input, num3, "literal extension") == (byte) 0; ++num3)
            token += (int) byte.MaxValue;
          token += 15 + (int) LegacySynLzoDecoder.ReadByte(input, ref num3, "literal extension tail");
        }
        token += 3;
        if (trace != null)
          trace($"literal count={token} inPos={num3} outPos={outPos}");
        LegacySynLzoDecoder.CopyLiteral(input, ref num3, output, ref outPos, token);
        if (num3 < length)
        {
          token = (int) LegacySynLzoDecoder.ReadByte(input, ref num3, "next match marker");
          if (num3 >= length || !LegacySynLzoDecoder.ProcessMatchLoop(input, ref num3, output, ref outPos, ref token, outEnd, length, trace))
            break;
        }
        else
          break;
      }
    }
    return num2;
  }

  private static bool ProcessMatchLoop(
    ReadOnlySpan<byte> input,
    ref int inPos,
    byte[] output,
    ref int outPos,
    ref int token,
    int outEnd,
    int ipEnd,
    Action<string>? trace)
  {
    do
    {
      LegacySynLzoDecoder.DecodeMatchToken(input, ref inPos, output, ref outPos, ref token, outEnd, trace);
      if (inPos >= ipEnd)
        return false;
      LegacySynLzoDecoder.EnsureAvailable(input, inPos - 2, 1, "post-match literal count");
      token = (int) input[inPos - 2] & 3;
      if (trace != null)
        trace($"post-match trailing={token} inPos={inPos} outPos={outPos}");
      if (token == 0)
        return true;
      LegacySynLzoDecoder.CopyLiteral(input, ref inPos, output, ref outPos, token);
      if (inPos >= ipEnd)
        return false;
      token = (int) LegacySynLzoDecoder.ReadByte(input, ref inPos, "next match marker");
    }
    while (inPos < ipEnd);
    return false;
  }

  private static void DecodeMatchToken(
    ReadOnlySpan<byte> input,
    ref int inPos,
    byte[] output,
    ref int outPos,
    ref int token,
    int outEnd,
    Action<string>? trace)
  {
    int tokenStart = inPos - 1;
    int token1 = token;
    if (token >= 64 /*0x40*/)
    {
      byte num = LegacySynLzoDecoder.ReadByte(input, ref inPos, "M2 offset byte");
      int matchPos = outPos - 1 - (token >> 2 & 7) - ((int) num << 3);
      token = (token >> 5) + 1;
      if (outPos + token > outEnd)
        token = outEnd - outPos;
      if (trace != null)
        trace($"M2 token=0x{token1:X2} next=0x{num:X2} matchPos={matchPos} count={token} outPos={outPos}");
      LegacySynLzoDecoder.CopyMatch(output, ref outPos, matchPos, token, tokenStart, inPos, token1);
    }
    else
    {
      int matchPos;
      if (token >= 32 /*0x20*/)
      {
        token &= 31 /*0x1F*/;
        if (token == 0)
        {
          while (LegacySynLzoDecoder.PeekByte(input, inPos, "M3 length extension") == (byte) 0)
          {
            token += (int) byte.MaxValue;
            ++inPos;
          }
          token += 31 /*0x1F*/ + (int) LegacySynLzoDecoder.ReadByte(input, ref inPos, "M3 length tail");
        }
        ushort num = LegacySynLzoDecoder.ReadUInt16(input, ref inPos, "M3 offset");
        matchPos = outPos - 1 - ((int) num >> 2);
        if (trace != null)
          trace($"M3 token=0x{token1:X2} word=0x{num:X4} baseCount={token} matchPos={matchPos} outPos={outPos}");
      }
      else if (token >= 16 /*0x10*/)
      {
        int num1 = outPos - ((token & 8) << 11) - 16384 /*0x4000*/;
        token &= 7;
        if (token == 0)
        {
          while (LegacySynLzoDecoder.PeekByte(input, inPos, "M4 length extension") == (byte) 0)
          {
            token += (int) byte.MaxValue;
            ++inPos;
          }
          token += 7 + (int) LegacySynLzoDecoder.ReadByte(input, ref inPos, "M4 length tail");
        }
        ushort num2 = LegacySynLzoDecoder.ReadUInt16(input, ref inPos, "M4 offset");
        matchPos = num1 - ((int) num2 >> 2);
        if (trace != null)
          trace($"M4 token=0x{token1:X2} word=0x{num2:X4} baseCount={token} matchPos={matchPos} outPos={outPos}");
      }
      else
        throw new InvalidDataException($"Unsupported legacy SynLZO match marker 0x{token:X2} at input offset {tokenStart} with output position {outPos}.");
      token += 2;
      if (outPos + token > outEnd)
        token = outEnd - outPos;
      LegacySynLzoDecoder.CopyMatch(output, ref outPos, matchPos, token, tokenStart, inPos, token1);
    }
  }

  private static void CopyLiteral(
    ReadOnlySpan<byte> input,
    ref int inPos,
    byte[] output,
    ref int outPos,
    int count)
  {
    LegacySynLzoDecoder.EnsureAvailable(input, inPos, count, "literal bytes");
    LegacySynLzoDecoder.EnsureOutput(output, outPos, count, "literal bytes");
    input.Slice(inPos, count).CopyTo(output.AsSpan<byte>(outPos, count));
    inPos += count;
    outPos += count;
  }

  private static void CopyMatch(
    byte[] output,
    ref int outPos,
    int matchPos,
    int count,
    int tokenStart,
    int inPos,
    int token)
  {
    if (count < 0)
      throw new InvalidDataException("Legacy SynLZO requested a negative match length.");
    if (matchPos < 0 || matchPos >= outPos)
      throw new InvalidDataException($"Legacy SynLZO produced an invalid backward match offset at token 0x{token:X2} (tokenStart={tokenStart}, inputPos={inPos}, outputPos={outPos}, matchPos={matchPos}, count={count}).");
    LegacySynLzoDecoder.EnsureOutput(output, outPos, count, "match bytes");
    if (count >= 6 && outPos - matchPos >= count)
    {
      output.AsSpan<byte>(matchPos, count).CopyTo(output.AsSpan<byte>(outPos, count));
      outPos += count;
    }
    else
    {
      for (int index = 0; index < count; ++index)
        output[outPos++] = output[matchPos + index];
    }
  }

  private static byte ReadByte(ReadOnlySpan<byte> input, ref int offset, string label)
  {
    LegacySynLzoDecoder.EnsureAvailable(input, offset, 1, label);
    return input[offset++];
  }

  private static byte PeekByte(ReadOnlySpan<byte> input, int offset, string label)
  {
    LegacySynLzoDecoder.EnsureAvailable(input, offset, 1, label);
    return input[offset];
  }

  private static ushort ReadUInt16(ReadOnlySpan<byte> input, ref int offset, string label)
  {
    LegacySynLzoDecoder.EnsureAvailable(input, offset, 2, label);
    ref ReadOnlySpan<byte> local = ref input;
    int start = offset;
    int num = (int) BinaryPrimitives.ReadUInt16LittleEndian(local.Slice(start, local.Length - start));
    offset += 2;
    return (ushort) num;
  }

  private static void EnsureAvailable(
    ReadOnlySpan<byte> input,
    int offset,
    int count,
    string label)
  {
    if (count < 0 || offset < 0 || offset > input.Length - count)
      throw new InvalidDataException($"Legacy SynLZO input ended while reading {label}.");
  }

  private static void EnsureOutput(byte[] output, int offset, int count, string label)
  {
    if (count < 0 || offset < 0 || offset > output.Length - count)
      throw new InvalidDataException($"Legacy SynLZO output overflow while writing {label}.");
  }
}
