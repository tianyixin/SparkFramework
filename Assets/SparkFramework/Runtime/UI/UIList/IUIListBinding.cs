using System;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 简易列表绑定的非泛型接口，供列表和 Cell 访问
    /// </summary>
    internal interface IUIListBinding : IDisposable
    {
        void OnCellClicked(UIListCell cell);
    }
}
