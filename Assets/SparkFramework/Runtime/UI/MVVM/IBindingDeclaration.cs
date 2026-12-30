using Spark.Runtime.Core;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 绑定声明，每次设置数据上下文时重新连接
    /// </summary>
    internal interface IBindingDeclaration<in TViewModel> where TViewModel : class
    {
        void Connect(TViewModel viewModel, IDisposableBag connections);
        void ResetTarget();
    }
}
