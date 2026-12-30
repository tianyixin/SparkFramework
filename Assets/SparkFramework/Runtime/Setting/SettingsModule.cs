using System;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using Spark.Runtime.Save;

namespace Spark.Runtime.Setting
{
    /// <summary>
    /// 设置模块，将全局设置编码后保存在 PlayerPrefs
    /// </summary>
    internal sealed class SettingsModule : Module, ISettingsModule
    {
        private Settings settings;

        protected override void OnInit()
        {
            settings = Load();
        }

        protected override void OnDispose()
        {
            settings = null;
        }

        public int GetInt(string key, int defaultValue = default)
        {
            return settings.GetInt(key, defaultValue);
        }

        public float GetFloat(string key, float defaultValue = default)
        {
            return settings.GetFloat(key, defaultValue);
        }

        public string GetString(string key, string defaultValue = "")
        {
            return settings.GetString(key, defaultValue);
        }

        public void SetInt(string key, int value, bool force = false)
        {
            settings.SetInt(key, value, force);
        }

        public void SetFloat(string key, float value, bool force = false)
        {
            settings.SetFloat(key, value, force);
        }

        public void SetString(string key, string value, bool force = false)
        {
            settings.SetString(key, value, force);
        }

        public bool HasKey(string key)
        {
            return settings.HasKey(key);
        }

        public void Save()
        {
            Commit(settings);
            Log.Info("[Spark.Setting]保存设置");
        }

        public void DeleteKey(string key)
        {
            settings.DeleteKey(key);
        }

        public void DeleteAll()
        {
            settings.DeleteAll();
            Log.Info("[Spark.Setting]清空设置");
        }

        internal static Settings Load()
        {
            try
            {
                var record = PlayerPrefsRecords.Read(Framework.Settings.Save.SettingsPrefsKey);
                if (record == null)
                    return new Settings();

                return SaveRecordCodec.Decode<SettingsRecord>(record).ToSettings();
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
                return new Settings();
            }
        }

        internal static void Commit(Settings settings)
        {
            var record = SaveRecordCodec.Encode(SettingsRecord.FromSettings(settings));
            PlayerPrefsRecords.Commit((Framework.Settings.Save.SettingsPrefsKey, record));
        }
    }
}