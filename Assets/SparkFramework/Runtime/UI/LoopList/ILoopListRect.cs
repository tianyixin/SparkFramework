using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// LoopList 访问插件滚动组件的统一入口，屏蔽纵向与横向差异
    /// </summary>
    internal interface ILoopListRect
    {
        RectTransform Content { get; }

        bool IsVertical { get; }

        RectTransform ViewRect { get; }

        int ConstraintCount { get; }

        float Spacing { get; }

        float PaddingStart { get; }

        float PaddingEnd { get; }

        bool Unrestricted { get; }

        bool Reverse { get; }

        int TotalCount { get; set; }

        int ItemStart { get; }

        int ItemEnd { get; }

        void SetSource(LoopScrollPrefabSource prefabSource, LoopScrollMultiDataSource dataSource, LoopScrollSizeHelper sizeHelper);

        void RefillCells(int startItem, float contentOffset);

        void ClearCells();

        void ScrollBy(float delta);
    }
}
