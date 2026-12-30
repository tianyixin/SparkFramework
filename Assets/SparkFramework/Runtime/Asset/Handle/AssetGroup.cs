using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using YooAsset;
using Object = UnityEngine.Object;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源组，并发加载一组地址并持有各成员的租约
    /// </summary>
    internal sealed class AssetGroup : DisposableObject, IAssetGroup
    {
        private readonly OrderedDictionary leases = new OrderedDictionary();
        private int succeededCount;

        private CancellationTokenSource cancellationSource;
        private UniTaskCompletionSource<EOperationStatus> tcs;

        private Action<(int succeeded, int total)> onProgress;
        private Action<EOperationStatus> onCompleted;

        public bool IsDone => Status != EOperationStatus.Processing;

        public event Action<(int succeeded, int total)> OnProgress
        {
            add
            {
                if (IsDisposed)
                {
                    Log.Error("[Spark.Asset]资源组已释放");
                    return;
                }

                onProgress += value;
                value.Invoke((succeededCount, leases.Count));
            }
            remove => onProgress -= value;
        }

        public event Action<EOperationStatus> OnCompleted
        {
            add
            {
                if (IsDisposed)
                {
                    Log.Error("[Spark.Asset]资源组已释放");
                    return;
                }

                if (IsDone)
                    value.Invoke(Status);
                else
                    onCompleted += value;
            }
            remove => onCompleted -= value;
        }

        public EOperationStatus Status { get; private set; } = EOperationStatus.Processing;

        public (int succeeded, int total) Progress => (succeededCount, leases.Count);

        public IReadOnlyList<Object> Assets
        {
            get
            {
                if (IsDisposed)
                {
                    Log.Error("[Spark.Asset]资源组已释放");
                    return Array.Empty<Object>();
                }

                return leases.Values.Cast<IAssetLease>().Where(lease => lease != null && lease.IsValid).Select(lease => lease.Asset).ToArray();
            }
        }

        internal AssetGroup(Func<string, CancellationToken, UniTask<IAssetLease>> loadAssetFunc, IList<string> locations)
        {
            foreach (var location in locations)
            {
                if (leases.Contains(location))
                {
                    Log.Error($"[Spark.Asset]资源组地址重复：{location}");
                    continue;
                }

                leases.Add(location, null);
            }

            if (leases.Count == 0)
            {
                Log.Error("[Spark.Asset]资源组地址列表为空");
                Status = EOperationStatus.Failed;
                return;
            }

            cancellationSource = new CancellationTokenSource();
            LoadAsync(loadAssetFunc, cancellationSource.Token).SafeForget();
        }

        public bool IsValid(string location)
        {
            return IsDisposed == false && leases[location] is IAssetLease { IsValid: true };
        }

        public Object GetAsset(string location)
        {
            if (IsDisposed)
            {
                Log.Error("[Spark.Asset]资源组已释放");
                return null;
            }

            if (leases.Contains(location) == false)
            {
                Log.Error($"[Spark.Asset]资源组未收录地址：{location}");
                return null;
            }

            var lease = (IAssetLease)leases[location];
            return lease != null && lease.IsValid ? lease.Asset : null;
        }

        public T GetAsset<T>(string location) where T : Object
        {
            return GetAsset(location) as T;
        }

        public UniTask<EOperationStatus> WaitForCompletionAsync(CancellationToken cancellationToken = default)
        {
            if (IsDone)
                return UniTask.FromResult(Status);

            tcs ??= new UniTaskCompletionSource<EOperationStatus>();
            return tcs.Task.AttachExternalCancellation(cancellationToken);
        }

        public void Cancel()
        {
            Dispose();
        }

        private async UniTask LoadAsync(Func<string, CancellationToken, UniTask<IAssetLease>> loadAssetFunc, CancellationToken cancellationToken)
        {
            try
            {
                await UniTask.WhenAll(leases.Keys.Cast<string>().ToArray().Select(LoadMemberAsync));
                if (IsDisposed)
                    return;
                Complete(succeededCount == leases.Count ? EOperationStatus.Succeeded : EOperationStatus.Failed);
            }
            finally
            {
                cancellationSource.Dispose();
                cancellationSource = null;
            }

            return;

            async UniTask LoadMemberAsync(string location)
            {
                try
                {
                    var lease = await loadAssetFunc.Invoke(location, cancellationToken);
                    if (IsDisposed || lease.IsValid == false)
                    {
                        lease.Dispose();
                        return;
                    }

                    leases[location] = lease;
                    succeededCount++;
                    onProgress?.Invoke((succeededCount, leases.Count));
                }
                catch (Exception exception)
                {
                    if (exception is not OperationCanceledException)
                        Log.Exception(exception);
                }
            }
        }

        protected override void OnDispose()
        {
            onProgress = null;
            cancellationSource?.Cancel();
            foreach (IAssetLease lease in leases.Values)
            {
                lease?.Dispose();
            }

            leases.Clear();

            if (IsDone == false)
                Complete(EOperationStatus.Failed);
        }

        private void Complete(EOperationStatus status)
        {
            Status = status;
            var source = tcs;
            var callback = onCompleted;
            tcs = null;
            onCompleted = null;
            try
            {
                callback?.Invoke(status);
            }
            finally
            {
                source?.TrySetResult(status);
            }
        }
    }
}