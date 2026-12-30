using Spark.Runtime.Core;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 绑定作用域基类
    /// </summary>
    public abstract class BindingScope : DisposableObject
    {
        internal abstract void ClearDataContext();
    }
}
