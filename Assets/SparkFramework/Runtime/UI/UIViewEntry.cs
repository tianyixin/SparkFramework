using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 一次界面打开到关闭期间的记录
    /// </summary>
    internal sealed class UIViewEntry
    {
        internal readonly Type ViewType;
        internal UIView View;
        internal object OpenData;
        internal bool OpenPlayAnimation;
        internal UniTaskCompletionSource<UIView> OpenTcs;
        internal UniTaskCompletionSource CloseTcs;
        internal CancellationTokenSource CancellationSource;

        internal UIViewEntry(Type viewType, object openData, bool openPlayAnimation)
        {
            ViewType = viewType;
            OpenData = openData;
            OpenPlayAnimation = openPlayAnimation;
            OpenTcs = new UniTaskCompletionSource<UIView>();
            CancellationSource = new CancellationTokenSource();
        }
    }
}
