using System;
using System.IO;
using Spark.Runtime.Asset;
using Spark.Runtime.Extensions;
using Spark.Runtime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 读取、校验和写入界面预制体配置。
    /// </summary>
    internal static class UIPrefabAssets
    {
        public static string GetDirectory()
        {
            var path = AssetDatabase.LoadAssetAtPath<SparkEditorSettings>(SparkEditorSettings.AssetPath)?.UIPrefabDirectory;
            return string.IsNullOrEmpty(path) == false && (path == "Assets" || path.StartsWith("Assets/", StringComparison.Ordinal))
                && AssetDatabase.IsValidFolder(path) ? path : null;
        }

        public static UIPrefabEntry Read(string guid, string directory)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (directory == null || path.StartsWith(directory + "/", StringComparison.Ordinal) == false
                || path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) == false)
                return null;

            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root == null)
                return null;

            var views = Array.FindAll(root.GetComponents<UIView>(), view => view != null);
            if (views.Length == 0)
                return null;

            var name = Path.GetFileNameWithoutExtension(path);
            var ambiguous = views.Length > 1;
            var selected = views[0];
            var pools = root.GetComponents<PrefabPoolConfig>();
            var pool = pools.Length == 1 ? pools[0] : null;
            using var settings = new SerializedObject(selected);
            var safeArea = EUIComponentState.NotApplicable;
            var animation = EUIComponentState.NotApplicable;
            var mask = EUIComponentState.NotApplicable;
            if (selected is UIWindow)
            {
                safeArea = GetState(settings, "enableSafeArea", root.GetComponent<SafeAreaAdapter>(), "target");
                var animationComponent = root.GetComponent<UIAnimation>();
                animation = GetState(settings, "enableAnimation", animationComponent, "target");
                if (animation == EUIComponentState.Valid && animationComponent.OpenAnimation == null && animationComponent.CloseAnimation == null)
                    animation = EUIComponentState.MissingAnimation;
            }
            if (selected is UIPopup)
                mask = GetState(settings, "enableMask", root.GetComponent<PopupMask>(), "maskObj");

            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(selected, out _, out long viewId);
            long poolId = 0;
            if (pool != null)
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(pool, out _, out poolId);
            return new UIPrefabEntry
            {
                Guid = guid, Path = path, Name = name, Kind = ambiguous ? "—" : selected is UIPopup ? "Popup" : selected is UIWindow ? "Window" : "View",
                ClassName = ambiguous ? string.Join("、", Array.ConvertAll(views, view => view.GetType().NiceFullName())) : selected.GetType().NiceFullName(),
                Script = ambiguous ? null : MonoScript.FromMonoBehaviour(selected), ViewId = viewId, PoolId = poolId, HasPool = pool != null,
                Ambiguous = ambiguous || pools.Length > 1, Layer = (EUILayer)settings.FindProperty("layer").intValue,
                Order = settings.FindProperty("order").intValue, Pooled = pool != null && pool.AutoPool,
                PreloadCount = pool != null ? pool.PrewarmCount : 0, MaxCount = pool != null ? pool.MaxCacheCount : 16,
                MinKeepCount = pool != null ? pool.MinReserveCount : 1, MinKeepPercent = pool != null ? pool.MinReservePercent : 10,
                AutoCleanup = pool == null || pool.AutoClean, AutoRelease = pool == null || pool.AutoRelease,
                SafeArea = safeArea, Animation = animation, Mask = mask,
                Issue = ambiguous ? "配置错误：Prefab 根节点只能挂载一个 UIView。请打开预制体修正。"
                    : pools.Length > 1 ? "根节点有多个 PrefabPoolConfig，无法确定编辑目标。"
                    : selected.GetType().NiceName() != name ? "文件名与界面类名不一致。" : string.Empty
            };
        }

        public static string Validate(UIPrefabEntry saved, UIPrefabEntry draft, string directory, int? maxPoolCount, out UIPrefabEntry actual)
        {
            actual = Read(saved.Guid, directory);
            if (actual == null)
                return "预制体已移除、移出扫描目录或失去根节点 UIView。";
            if (actual.Ambiguous || actual.Script != saved.Script || actual.ViewId != saved.ViewId || actual.PoolId != saved.PoolId || actual.HasPool != saved.HasPool)
                return "预制体的界面或池化组件已变更。请取消该条草稿后重新编辑。";
            if (actual.Layer != saved.Layer || actual.Order != saved.Order || PoolChanged(actual, saved))
                return "预制体配置已在面板外修改。请取消该条草稿后重新编辑。";
            if (PrefabStageUtility.GetCurrentPrefabStage()?.assetPath == actual.Path)
                return "请先退出该预制体的编辑模式。";
            if (AssetDatabase.IsOpenForEdit(actual.Path) == false)
                return "预制体不可写。";
            return ValidateFields(saved, draft, maxPoolCount);
        }

        private static string ValidateFields(UIPrefabEntry saved, UIPrefabEntry draft, int? maxPoolCount)
        {
            if (draft.Layer != saved.Layer && Enum.IsDefined(typeof(EUILayer), draft.Layer) == false)
                return "层级无效。";
            if (draft.Order != saved.Order && (draft.Order < -1000 || draft.Order > 1000))
                return "Order 必须在 -1000 到 1000 之间。";
            if (draft.Pooled && PoolChanged(draft, saved) &&
                (draft.MaxCount <= 0 || (maxPoolCount.HasValue && draft.MaxCount > maxPoolCount.Value)
                 || draft.PreloadCount < 0 || draft.PreloadCount > draft.MaxCount || draft.MinKeepCount < 0 || draft.MinKeepCount > draft.MaxCount
                 || draft.MinKeepPercent < 0 || draft.MinKeepPercent > 100))
                return "池化配置无效。请核对最大缓存、预热数量和最小保留设置。";

            return null;
        }

        public static UIPrefabEntry ApplyDraft(UIPrefabEntry actual, UIPrefabEntry saved, UIPrefabEntry draft)
        {
            return actual with
            {
                Layer = saved.Layer != draft.Layer ? draft.Layer : actual.Layer,
                Order = saved.Order != draft.Order ? draft.Order : actual.Order,
                Pooled = saved.Pooled != draft.Pooled ? draft.Pooled : actual.Pooled,
                PreloadCount = saved.PreloadCount != draft.PreloadCount ? draft.PreloadCount : actual.PreloadCount,
                MaxCount = saved.MaxCount != draft.MaxCount ? draft.MaxCount : actual.MaxCount,
                MinKeepCount = saved.MinKeepCount != draft.MinKeepCount ? draft.MinKeepCount : actual.MinKeepCount,
                MinKeepPercent = saved.MinKeepPercent != draft.MinKeepPercent ? draft.MinKeepPercent : actual.MinKeepPercent,
                AutoCleanup = saved.AutoCleanup != draft.AutoCleanup ? draft.AutoCleanup : actual.AutoCleanup,
                AutoRelease = saved.AutoRelease != draft.AutoRelease ? draft.AutoRelease : actual.AutoRelease
            };
        }

        public static string TryWrite(UIPrefabEntry actual, UIPrefabEntry draft, int? maxPoolCount)
        {
            var issue = ValidateFields(actual, draft, maxPoolCount);
            if (issue != null)
                return issue;
            if (draft == actual)
                return null;


            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(actual.Path);
                var view = Array.Find(root.GetComponents<UIView>(), item => item != null && MonoScript.FromMonoBehaviour(item) == actual.Script);
                if (view == null)
                    return "无法在预制体内容中找到对应的 UIView。";

                using var settings = new SerializedObject(view);
                if (actual.Layer != draft.Layer)
                    settings.FindProperty("layer").intValue = (int)draft.Layer;
                if (actual.Order != draft.Order)
                    settings.FindProperty("order").intValue = draft.Order;
                settings.ApplyModifiedPropertiesWithoutUndo();

                if (PoolChanged(actual, draft))
                {
                    var pool = root.GetComponent<PrefabPoolConfig>();
                    if (pool == null && draft.Pooled)
                        pool = root.AddComponent<PrefabPoolConfig>();
                    if (pool != null)
                    {
                        using var pooling = new SerializedObject(pool);
                        if (pool.AutoPool != draft.Pooled)
                            pooling.FindProperty(nameof(PrefabPoolConfig.AutoPool)).boolValue = draft.Pooled;
                        if (pool.PrewarmCount != draft.PreloadCount)
                            pooling.FindProperty(nameof(PrefabPoolConfig.PrewarmCount)).intValue = draft.PreloadCount;
                        if (pool.MaxCacheCount != draft.MaxCount)
                            pooling.FindProperty(nameof(PrefabPoolConfig.MaxCacheCount)).intValue = draft.MaxCount;
                        if (pool.MinReserveCount != draft.MinKeepCount)
                            pooling.FindProperty(nameof(PrefabPoolConfig.MinReserveCount)).intValue = draft.MinKeepCount;
                        if (pool.MinReservePercent != draft.MinKeepPercent)
                            pooling.FindProperty(nameof(PrefabPoolConfig.MinReservePercent)).intValue = draft.MinKeepPercent;
                        if (pool.AutoClean != draft.AutoCleanup)
                            pooling.FindProperty(nameof(PrefabPoolConfig.AutoClean)).boolValue = draft.AutoCleanup;
                        if (pool.AutoRelease != draft.AutoRelease)
                            pooling.FindProperty(nameof(PrefabPoolConfig.AutoRelease)).boolValue = draft.AutoRelease;
                        pooling.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, actual.Path, out var success);
                return success ? null : "无法写入预制体。";
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return "无法写入预制体，请检查控制台。";
            }
            finally
            {
                if (root != null)
                    PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool PoolChanged(UIPrefabEntry left, UIPrefabEntry right)
        {
            return left.Pooled != right.Pooled || left.PreloadCount != right.PreloadCount || left.MaxCount != right.MaxCount
                || left.MinKeepCount != right.MinKeepCount || left.MinKeepPercent != right.MinKeepPercent
                || left.AutoCleanup != right.AutoCleanup || left.AutoRelease != right.AutoRelease;
        }

        private static EUIComponentState GetState(SerializedObject settings, string toggle, Behaviour component, string target)
        {
            if (settings.FindProperty(toggle).boolValue == false)
                return EUIComponentState.Off;
            if (component == null)
                return EUIComponentState.MissingComponent;
            if (component.enabled == false)
                return EUIComponentState.Off;
            using var properties = new SerializedObject(component);
            return properties.FindProperty(target).objectReferenceValue != null ? EUIComponentState.Valid : EUIComponentState.Missing;
        }
    }
}
