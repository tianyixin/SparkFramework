using System.IO;
using UnityEditor;
using UnityEngine;

namespace Spark.Editor
{
    /// <summary>
    /// 编辑器菜单：清除本地 PlayerPrefs 与 PersistentData 数据。
    /// </summary>
    internal static class SaveDataCleaner
    {
        private const string Menu = EditorTools.MenuRoot + "清除数据/";

        [MenuItem(Menu + "清除 PlayerPrefs", false, 980)]
        private static void ClearPlayerPrefs()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[Spark.Editor]已清除 PlayerPrefs");
        }

        [MenuItem(Menu + "清除 PersistentData", false, 981)]
        private static void ClearPersistentData()
        {
            var path = Application.persistentDataPath;
            if (Directory.Exists(path))
                Directory.Delete(path, true);

            Directory.CreateDirectory(path);
            Debug.Log($"[Spark.Editor]已清除 PersistentData：{path}");
        }

        [MenuItem(Menu + "清除所有数据", false, 982)]
        private static void ClearAll()
        {
            ClearPlayerPrefs();
            ClearPersistentData();
        }
    }
}
