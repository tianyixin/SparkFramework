namespace Spark.Runtime.Utility
{
    /// <summary>
    /// 按泛型缓存类型之间的可赋值关系
    /// </summary>
    public static class IsAssignableFromCache<TTarget, TSource>
    {
        public static readonly bool IsAssignableFrom = typeof(TTarget).IsAssignableFrom(typeof(TSource));
    }
}