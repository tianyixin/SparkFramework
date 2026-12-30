using System;
using System.Collections.Generic;
using System.IO;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System.Runtime.InteropServices;
#endif
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 以文件保存槽位
    /// </summary>
    internal sealed class NativeSlotStore : SlotStore
    {
        private static readonly char[] InvalidSlotIdChars = Path.GetInvalidFileNameChars();

        private readonly string directory;

        internal NativeSlotStore()
        {
            var slotDirectory = Framework.Settings.Save.SlotDirectory;
            directory = Path.Combine(Application.persistentDataPath, slotDirectory);
            Log.Info($"[Spark.Save]存档文件目录：{directory}");
        }

        internal override IReadOnlyList<string> GetSlotIds()
        {
            var extension = Framework.Settings.Save.SlotFileExtension;
            string[] paths;
            try
            {
                paths = Directory.GetFiles(directory, "*" + extension, SearchOption.TopDirectoryOnly);
            }
            catch (DirectoryNotFoundException)
            {
                return Array.Empty<string>();
            }

            var slotIds = new List<string>(paths.Length);
            foreach (var path in paths)
            {
                var name = Path.GetFileName(path);
                if (name.Length > extension.Length && name.EndsWith(extension, StringComparison.Ordinal))
                    slotIds.Add(Path.GetFileNameWithoutExtension(name));
            }

            return slotIds;
        }

        internal override byte[] Read(string slotId)
        {
            return File.ReadAllBytes(GetSlotPath(slotId));
        }

        internal override void Delete(string slotId)
        {
            File.Delete(GetSlotPath(slotId));
        }

        internal override void Commit(string slotId, byte[] record, bool overwrite)
        {
            var path = GetSlotPath(slotId);
            Directory.CreateDirectory(directory);

            var temporaryPath = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
            var temporaryFile = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (temporaryFile)
                {
                    temporaryFile.Write(record, 0, record.Length);
                }

                if (overwrite)
                    ReplaceFile(temporaryPath, path);
                else
                    File.Move(temporaryPath, path);
            }
            catch
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    Log.Exception(exception);
                }

                throw;
            }
        }

        private string GetSlotPath(string slotId)
        {
            if (slotId.IsNullOrEmpty() || slotId.IndexOfAny(InvalidSlotIdChars) >= 0)
                throw new ArgumentException("[Spark.Save]槽位 ID 为空或包含非法文件名字符", nameof(slotId));

            return Path.Combine(directory, slotId + Framework.Settings.Save.SlotFileExtension);
        }

        private static void ReplaceFile(string source, string destination)
        {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            if (MoveFileEx(source, destination, MoveReplaceExisting) == false)
                throw new IOException($"[Spark.Save]无法替换槽位文件，系统错误码 {Marshal.GetLastWin32Error()}");
#else
            File.Replace(source, destination, null);
#endif
        }

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        private const uint MoveReplaceExisting = 1;

        [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MoveFileEx(string source, string destination, uint flags);
#endif
    }
}
