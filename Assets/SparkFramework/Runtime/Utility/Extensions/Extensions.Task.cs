using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Logger;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        #region Task

        public static void SafeForget(this ValueTask task, Action<Exception> exceptionHandler = null, bool handleExceptionOnMainThread = false)
        {
            task.AsUniTask().SafeForget(exceptionHandler, handleExceptionOnMainThread);
        }

        public static void SafeForget(this Task task, Action<Exception> exceptionHandler = null, bool handleExceptionOnMainThread = false)
        {
            task.AsUniTask(false).SafeForget(exceptionHandler, handleExceptionOnMainThread);
        }

        #endregion

        #region UniTask

        public static void SafeForget(this UniTask uniTask, Action<Exception> exceptionHandler = null, bool handleExceptionOnMainThread = true)
        {
            if (exceptionHandler == null)
            {
                uniTask.Forget(HandleException, handleExceptionOnMainThread);
                return;
            }

            uniTask.Forget(exception =>
            {
                if (exception is OperationCanceledException) return;
                exceptionHandler.Invoke(exception);
            }, handleExceptionOnMainThread);

            return;

            static void HandleException(Exception exception)
            {
                if (exception is OperationCanceledException) return;
                Log.Exception(exception);
            }
        }

        #endregion
    }
}