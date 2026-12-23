using System;
using System.IO;

namespace WandEnhancer.Core.Patching.Shared
{
    /// <summary>
    /// Clears or restores the embedded ASAR integrity fuse directly in Wand's executable on disk.
    /// </summary>
    internal static class DiskFusePatch
    {
        public static bool Apply(string exePath, Action<string, ELogType> log)
        {
            long stateOffset = ElectronFuseWire.FindStateFileOffset(exePath);
            if (stateOffset < 0)
            {
                log?.Invoke($"[ENHANCER] Electron ASAR integrity fuse not found in {Path.GetFileName(exePath)}.", ELogType.Error);
                return false;
            }

            using (var stream = new FileStream(exePath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
            {
                stream.Position = stateOffset;
                int current = stream.ReadByte();
                if (current == ElectronFuseWire.StateRemoved || current == ElectronFuseWire.StateDisabled)
                {
                    log?.Invoke("[ENHANCER] ASAR integrity fuse already cleared on disk.", ELogType.Info);
                    return true;
                }

                stream.Position = stateOffset;
                stream.WriteByte(ElectronFuseWire.StateRemoved);
                stream.Flush();
            }

            log?.Invoke($"[ENHANCER] Cleared ASAR integrity fuse on disk (offset 0x{stateOffset:X}).", ELogType.Success);
            return true;
        }

        public static bool Remove(string exePath, Action<string, ELogType> log)
        {
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            {
                return false;
            }

            long stateOffset = ElectronFuseWire.FindStateFileOffset(exePath);
            if (stateOffset < 0)
            {
                return false;
            }

            using (var stream = new FileStream(exePath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
            {
                stream.Position = stateOffset;
                int current = stream.ReadByte();
                if (current == ElectronFuseWire.StateEnabled)
                {
                    return true;
                }

                stream.Position = stateOffset;
                stream.WriteByte(ElectronFuseWire.StateEnabled);
                stream.Flush();
            }

            log?.Invoke("[ENHANCER] Restored ASAR integrity fuse on disk.", ELogType.Info);
            return true;
        }
    }
}
