namespace Spark.Runtime.Setting
{
    /// <summary>
    /// 设置模块，保存与槽位无关的全局设置
    /// </summary>
    public interface ISettingsModule
    {
        /// <summary>
        /// 读取整数，不存在或类型不符时返回默认值
        /// </summary>
        int GetInt(string key, int defaultValue = 0);

        /// <summary>
        /// 读取浮点数，不存在或类型不符时返回默认值
        /// </summary>
        float GetFloat(string key, float defaultValue = 0f);

        /// <summary>
        /// 读取字符串，不存在或类型不符时返回默认值
        /// </summary>
        string GetString(string key, string defaultValue = "");

        /// <summary>
        /// 写入整数，键已有其他类型的值时需强制写入
        /// </summary>
        void SetInt(string key, int value, bool force = false);

        /// <summary>
        /// 写入浮点数，键已有其他类型的值时需强制写入
        /// </summary>
        void SetFloat(string key, float value, bool force = false);

        /// <summary>
        /// 写入字符串，键已有其他类型的值时需强制写入
        /// </summary>
        void SetString(string key, string value, bool force = false);

        /// <summary>
        /// 是否存在指定键
        /// </summary>
        bool HasKey(string key);

        /// <summary>
        /// 将修改保存到本地
        /// </summary>
        void Save();

        /// <summary>
        /// 删除指定键
        /// </summary>
        void DeleteKey(string key);

        /// <summary>
        /// 删除全部键
        /// </summary>
        void DeleteAll();
    }
}
