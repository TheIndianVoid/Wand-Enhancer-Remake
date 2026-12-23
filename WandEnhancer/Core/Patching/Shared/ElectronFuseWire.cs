using System;
using System.IO;
using System.Text;

namespace WandEnhancer.Core.Patching.Shared
{
    /// <summary>
    /// Locates and validates the Electron v1 fuse wire embedded in Wand's Electron binary.
    /// </summary>
    internal static class ElectronFuseWire
    {
        // All Electron 20+ binaries share the same 13-byte sentinel prefix; the remaining 19 bytes
        // vary across Electron major versions (e.g. ...796Gj... vs ...796PbbjQWNKmHXBZaB9tsX in Wand 12.81).
        private static readonly byte[] SentinelPrefix = Encoding.ASCII.GetBytes("dL7pKGdnNz796");

        public const int SentinelLength = 32;
        public const int HeaderLength = 2; // [version=1][fuseCount]
        public const int FuseIndexAsarIntegrity = 4;
        public const int StateFromSentinel = SentinelLength + HeaderLength + FuseIndexAsarIntegrity; // 38
        public const int MinFuseCount = 6;
        public const int MaxFuseCount = 16;
        public const int MatchLength = SentinelLength + HeaderLength + 9; // 43

        public const byte StateDisabled = (byte)'0';
        public const byte StateEnabled = (byte)'1';
        public const byte StateRemoved = (byte)'r';

        public static bool BlockLooksValid(byte[] buffer, int sentinelOffset)
        {
            if (buffer == null || sentinelOffset < 0 || sentinelOffset + SentinelLength + HeaderLength + MinFuseCount > buffer.Length)
            {
                return false;
            }

            for (int i = 0; i < SentinelPrefix.Length; i++)
            {
                if (buffer[sentinelOffset + i] != SentinelPrefix[i])
                {
                    return false;
                }
            }

            for (int i = SentinelPrefix.Length; i < SentinelLength; i++)
            {
                byte b = buffer[sentinelOffset + i];
                if (b < 0x21 || b > 0x7E)
                {
                    return false;
                }
            }

            byte version = buffer[sentinelOffset + SentinelLength];
            byte count = buffer[sentinelOffset + SentinelLength + 1];
            if (version != 1 || count < MinFuseCount || count > MaxFuseCount)
            {
                return false;
            }

            int statesStart = sentinelOffset + SentinelLength + HeaderLength;
            int checkCount = Math.Min((int)count, buffer.Length - statesStart);
            if (checkCount <= FuseIndexAsarIntegrity)
            {
                return false;
            }

            for (int i = 0; i < checkCount; i++)
            {
                byte state = buffer[statesStart + i];
                if (state != StateDisabled && state != StateEnabled && state != StateRemoved)
                {
                    return false;
                }
            }

            return true;
        }

        public static long FindStateFileOffset(string exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            {
                return -1;
            }

            const int chunkSize = 4 * 1024 * 1024;
            const int overlap = 128;
            var buffer = new byte[chunkSize + overlap];

            using (var stream = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long filePos = 0;
                int carry = 0;

                while (true)
                {
                    int read = stream.Read(buffer, carry, chunkSize);
                    if (read <= 0)
                    {
                        break;
                    }

                    int validLen = carry + read;
                    int limit = validLen - (SentinelLength + HeaderLength + MinFuseCount);

                    for (int i = 0; i <= limit; i++)
                    {
                        if (buffer[i] == SentinelPrefix[0] && BlockLooksValid(buffer, i))
                        {
                            return filePos - carry + i + StateFromSentinel;
                        }
                    }

                    if (validLen > overlap)
                    {
                        Buffer.BlockCopy(buffer, validLen - overlap, buffer, 0, overlap);
                        carry = overlap;
                    }
                    else
                    {
                        carry = validLen;
                    }

                    filePos += read;
                }
            }

            return -1;
        }

        public static long FindStateRva(string exePath)
        {
            long fileOffset = FindStateFileOffset(exePath);
            if (fileOffset < 0)
            {
                return -1;
            }

            using (var stream = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                return PeImage.FileOffsetToRva(stream, fileOffset);
            }
        }
    }
}
