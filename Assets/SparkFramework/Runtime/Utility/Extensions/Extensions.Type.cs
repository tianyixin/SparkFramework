using System;
using System.Collections.Generic;
using System.Text;
using Spark.Runtime.Utility;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        #region NiceName

#if !UNITY_WEBGL
        private static readonly object locker = new object();
#endif
        private static readonly StringBuilder sb = new StringBuilder(128);
        private static readonly Dictionary<(Type, bool), string> niceNameCache = new Dictionary<(Type, bool), string>(32);

        public static string NiceName(this Type type, bool full = false)
        {
            if (type == null) return string.Empty;

            var key = (type, full);
#if !UNITY_WEBGL
            lock (locker)
#endif
            {
                if (niceNameCache.TryGetValue(key, out var name))
                    return name;

                try
                {
                    AppendTypeName(sb, type, full);
                    name = sb.ToString();
                }
                finally
                {
                    sb.Clear();
                }

                niceNameCache[key] = name;
                return name;
            }
        }

        public static string NiceFullName(this Type type)
        {
            return type.NiceName(true);
        }

        private static void AppendTypeName(StringBuilder builder, Type type, bool withNamespace)
        {
            var alias = GetAlias(type);
            if (alias != null)
            {
                builder.Append(alias);
                return;
            }

            if (type.IsByRef)
            {
                AppendTypeName(builder, type.GetElementType(), withNamespace);
                builder.Append('&');
                return;
            }

            if (type.IsPointer)
            {
                AppendTypeName(builder, type.GetElementType(), withNamespace);
                builder.Append('*');
                return;
            }

            if (type.IsArray)
            {
                var elementType = type.GetElementType();
                AppendTypeName(builder, elementType, withNamespace);
                AppendArraySuffix(builder, type, elementType);
                return;
            }

            if (type.IsGenericParameter)
            {
                builder.Append(type.Name);
                return;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                AppendTypeName(builder, type.GetGenericArguments()[0], withNamespace);
                builder.Append('?');
                return;
            }

            AppendNamedType(builder, type, withNamespace);
            return;

            static string GetAlias(Type type)
            {
                if (type.IsEnum) return null;
                if (type == typeof(object)) return "object";
                if (type == typeof(void)) return "void";
                if (type == typeof(IntPtr)) return "nint";
                if (type == typeof(UIntPtr)) return "nuint";

                var typeCode = Type.GetTypeCode(type);
                var alias = typeCode switch
                {
                    TypeCode.Int32 => "int",
                    TypeCode.Int64 => "long",
                    TypeCode.Single => "float",
                    TypeCode.Double => "double",
                    TypeCode.String => "string",
                    TypeCode.Boolean => "bool",
                    TypeCode.UInt32 => "uint",
                    TypeCode.Byte => "byte",
                    TypeCode.SByte => "sbyte",
                    TypeCode.Int16 => "short",
                    TypeCode.UInt16 => "ushort",
                    TypeCode.UInt64 => "ulong",
                    TypeCode.Decimal => "decimal",
                    TypeCode.Char => "char",
                    _ => null
                };

                return alias;
            }

            static void AppendArraySuffix(StringBuilder builder, Type arrayType, Type elementType)
            {
                var rank = arrayType.GetArrayRank();
                if (rank == 1)
                {
                    builder.Append(arrayType == elementType.MakeArrayType() ? "[]" : "[*]");
                    return;
                }

                builder.Append('[');
                for (var i = 1; i < rank; i++)
                    builder.Append(',');
                builder.Append(']');
            }
        }

        private static void AppendNamedType(StringBuilder builder, Type type, bool withNamespace)
        {
            var args = type.IsGenericType ? type.GetGenericArguments() : Type.EmptyTypes;
            var argIndex = 0;
            AppendNamedType(builder, type, withNamespace, args, ref argIndex);
        }

        private static void AppendNamedType(StringBuilder builder, Type type, bool withNamespace, Type[] genericArgs, ref int argIndex)
        {
            if (type.IsNested)
            {
                AppendNamedType(builder, type.DeclaringType, withNamespace, genericArgs, ref argIndex);
                builder.Append('.');
            }
            else if (withNamespace && type.Namespace.IsNullOrEmpty() == false)
            {
                builder.Append(type.Namespace);
                builder.Append('.');
            }

            var name = type.Name;
            AppendTypeBaseName(builder, name);

            var arity = GetGenericArity(name);
            if (arity <= 0)
                return;

            builder.Append('<');
            for (var i = 0; i < arity; i++)
            {
                AppendTypeName(builder, genericArgs[argIndex++], withNamespace);
                if (i < arity - 1)
                    builder.Append(',');
            }

            builder.Append('>');
            return;

            static void AppendTypeBaseName(StringBuilder builder, string name)
            {
                var tickIndex = name.IndexOf('`');
                if (tickIndex >= 0)
                {
                    builder.Append(name, 0, tickIndex);
                    return;
                }

                builder.Append(name);
            }

            static int GetGenericArity(string name)
            {
                var tickIndex = name.IndexOf('`');
                if (tickIndex < 0)
                    return 0;

                var arity = 0;
                for (var i = tickIndex + 1; i < name.Length; i++)
                {
                    var c = name[i];
                    if (c < '0' || c > '9')
                        break;

                    arity = arity * 10 + (c - '0');
                }

                return arity;
            }
        }

        #endregion

        public static Attribute CustomAttribute(this Type type, Type attributeType, bool inherit = false)
        {
            return AttributesCache.CustomAttribute(type, attributeType, inherit);
        }

        public static IReadOnlyList<Attribute> CustomAttributes(this Type type, Type attributeType, bool inherit = false)
        {
            return AttributesCache.CustomAttributes(type, attributeType, inherit);
        }

        public static T CustomAttribute<T>(this Type type, bool inherit = false) where T : Attribute
        {
            return AttributesCache.CustomAttribute<T>(type, inherit);
        }

        public static IReadOnlyList<T> CustomAttributes<T>(this Type type, bool inherit = false) where T : Attribute
        {
            return AttributesCache.CustomAttributes<T>(type, inherit);
        }
    }
}