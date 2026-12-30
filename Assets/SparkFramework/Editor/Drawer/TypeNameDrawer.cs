using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Spark.Runtime;
using Spark.Runtime.Extensions;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Spark.Editor
{
    /// <summary>
    /// 在 Inspector 中选择类型。
    /// </summary>
    [CustomPropertyDrawer(typeof(TypeNameAttribute))]
    internal sealed class TypeNameDrawer : PropertyDrawer
    {
        private static readonly Dictionary<Type, Type[]> choicesByBaseType = new Dictionary<Type, Type[]>();
        private static BuildTarget cachedBuildTarget = BuildTarget.NoTarget;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var choices = GetChoices(((TypeNameAttribute)attribute).BaseType);
            var storedName = property.stringValue;
            var currentIndex = Array.FindIndex(choices, type => type.AssemblyQualifiedName == storedName) + 1;
            var labels = new List<string>(choices.Length + 2) { "None" };
            labels.AddRange(choices.Select(type => type.NiceFullName()));

            if (currentIndex == 0 && storedName.IsNullOrEmpty() == false)
            {
                currentIndex = labels.Count;
                labels.Add($"失效：{storedName}");
            }

            label = EditorGUI.BeginProperty(position, label, property);
            EditorGUI.BeginChangeCheck();
            var selectedIndex = EditorGUI.Popup(position, label, currentIndex, labels.Select(value => new GUIContent(value)).ToArray());
            if (EditorGUI.EndChangeCheck() && selectedIndex >= 0 && selectedIndex <= choices.Length)
                property.stringValue = selectedIndex == 0 ? string.Empty : choices[selectedIndex - 1].AssemblyQualifiedName;
            EditorGUI.EndProperty();
        }

        internal static Type[] GetChoices(Type baseType)
        {
            var buildTarget = EditorUserBuildSettings.activeBuildTarget;
            if (cachedBuildTarget != buildTarget)
            {
                choicesByBaseType.Clear();
                cachedBuildTarget = buildTarget;
            }

            if (choicesByBaseType.TryGetValue(baseType, out var choices))
                return choices;

            var playerAssemblyNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var assembly in CompilationPipeline.GetAssemblies(AssembliesType.Player))
            {
                playerAssemblyNames.Add(assembly.name);
                foreach (var reference in assembly.compiledAssemblyReferences)
                {
                    playerAssemblyNames.Add(Path.GetFileNameWithoutExtension(reference));
                }
            }

            choices = TypeCache.GetTypesDerivedFrom(baseType)
                .Where(type => type.IsClass && type.IsAbstract == false && type.ContainsGenericParameters == false
                    && type.GetConstructor(Type.EmptyTypes) != null && playerAssemblyNames.Contains(type.Assembly.GetName().Name))
                .OrderBy(type => type.NiceFullName(), StringComparer.Ordinal)
                .ThenBy(type => type.Assembly.FullName, StringComparer.Ordinal)
                .ToArray();
            choicesByBaseType.Add(baseType, choices);
            return choices;
        }
    }
}
