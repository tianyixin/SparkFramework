using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// LoopList 持有绑定时使用的非泛型接口
    /// </summary>
    internal interface ILoopListBinding : IDisposable
    {
        void Flush();

        bool RefillIfDirty();

        void OnCellClicked(LoopListCell cell);

        void OnCellSizeChanged(LoopListCell cell);

        void JumpTo(int index, ELoopListAlign align, float offset);

        UniTask ScrollToAsync(int index, ELoopListAlign align, float duration, Ease ease, float offset, CancellationToken cancellationToken);

        void StopScroll();

        UniTask ScrollToNewestAsync(float duration, Ease ease, CancellationToken cancellationToken);
    }
}
