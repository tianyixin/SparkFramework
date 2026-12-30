using System;
using UnityEngine;

namespace Spark.Runtime.ScriptableObject
{
    /// <summary>
    /// UI 模块配置，包括 Camera 渲染模式参数和根 Canvas 的适配分辨率
    /// </summary>
    [Serializable]
    public sealed class UISettings
    {
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private float planeDistance = 100f;
        [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);
        [SerializeField, Range(0f, 1f)] private float matchWidthOrHeight = 0.5f;

        public string SortingLayer => sortingLayer;
        public float PlaneDistance => planeDistance;
        public Vector2 ReferenceResolution => referenceResolution;
        public float MatchWidthOrHeight => matchWidthOrHeight;
    }
}
