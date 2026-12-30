using System;
using UnityEngine;

namespace Spark.Runtime
{
    /// <summary>
    /// 在 Inspector 中将字符串字段显示为类型选择框
    /// </summary>
    public sealed class TypeNameAttribute : PropertyAttribute
    {
        /// <summary>
        /// 可选类型的基类
        /// </summary>
        public Type BaseType { get; }

        public TypeNameAttribute(Type baseType)
        {
            BaseType = baseType;
        }
    }
}
