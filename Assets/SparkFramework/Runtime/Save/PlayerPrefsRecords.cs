using System;
using UnityEngine;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 批量写入 PlayerPrefs，失败时回滚本批写入
    /// </summary>
    internal static class PlayerPrefsRecords
    {
        internal static byte[] Read(string key)
        {
            var storedValue = ReadStored(key);
            return storedValue == null ? null : Convert.FromBase64String(storedValue);
        }

        internal static void Commit(params (string Key, byte[] Value)[] changes)
        {
            var previousValues = new string[changes.Length];
            for (var i = 0; i < changes.Length; i++)
            {
                previousValues[i] = ReadStored(changes[i].Key);
            }

            var attemptedCount = 0;
            try
            {
                while (attemptedCount < changes.Length)
                {
                    var change = changes[attemptedCount++];
                    Change(change.Key, change.Value == null ? null : Convert.ToBase64String(change.Value));
                }

                PlayerPrefs.Save();
            }
            catch
            {
                for (var i = attemptedCount - 1; i >= 0; i--)
                {
                    Change(changes[i].Key, previousValues[i]);
                }

                throw;
            }
        }

        private static string ReadStored(string key)
        {
            return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
        }

        private static void Change(string key, string value)
        {
            if (value == null)
                PlayerPrefs.DeleteKey(key);
            else
                PlayerPrefs.SetString(key, value);
        }
    }
}