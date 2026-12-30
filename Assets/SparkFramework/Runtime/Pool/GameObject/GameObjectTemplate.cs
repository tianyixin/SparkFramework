using Spark.Runtime.Asset;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// GameObject 池的实例来源，可选择随池释放来源
    /// </summary>
    public sealed class GameObjectTemplate : DisposableObject
    {
        internal GameObject prefab;
        internal IAssetLease<GameObject> source;

        private readonly bool autoRelease;

        public GameObjectTemplate(GameObject prefab, bool autoRelease)
        {
            this.prefab = prefab;
            this.autoRelease = autoRelease;
        }

        public GameObjectTemplate(IAssetLease<GameObject> source, bool autoRelease)
        {
            this.source = source;
            prefab = source.Asset;
            this.autoRelease = autoRelease;
        }

        protected override void OnDispose()
        {
            if (autoRelease)
            {
                if (source != null)
                    source.Dispose();
                else
                    prefab.Destroy();
            }

            prefab = null;
            source = null;
        }
    }
}