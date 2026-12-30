using System;
using UnityEngine;

namespace Spark.Runtime.ScriptableObject
{
    /// <summary>
    /// 存档模块配置，包含存储键、存储目录和加密密钥
    /// </summary>
    [Serializable]
    public sealed class SaveSettings
    {
        [NonSerialized] private const string settingsPrefsKey = "Spark.Save.Settings";
        [NonSerialized] private const string slotIndexPrefsKey = "Spark.Save.SlotIndex";
        [NonSerialized] private const string slotPrefsKeyPrefix = "Spark.Save.Slot.";
        [NonSerialized] private const string slotFileExtension = ".sav";
        [SerializeField] private string slotDirectory = "Saves";
        [SerializeField] private string encryptionKey;

        public string SettingsPrefsKey => settingsPrefsKey;
        public string SlotIndexPrefsKey => slotIndexPrefsKey;
        public string SlotPrefsKeyPrefix => slotPrefsKeyPrefix;
        public string SlotFileExtension => slotFileExtension;
        public string SlotDirectory => slotDirectory;
        public string EncryptionKey => encryptionKey;
    }
}