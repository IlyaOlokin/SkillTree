using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class LocationMapBackgroundPalette : ScriptableObject
{
    [Serializable]
    public struct Transition
    {
        [SerializeField, ColorUsage(false)] private Color colorAbove;

        [SerializeField, Min(0f), Tooltip("Distance from the top of the scroll Content to the center of the transition, in map units.")]
        private float distanceFromTop;

        [SerializeField, Min(0f), Tooltip("Full transition height in map units. Zero makes a sharp boundary.")]
        private float height;

        [SerializeField, Range(0f, 1f), Tooltip("Horizontal phase of the repeating transition mask.")]
        private float maskOffset;

        public float DistanceFromTop => distanceFromTop;
        public float Height => height;
        public Color ColorAbove => colorAbove;
        public float MaskOffset => maskOffset;
    }

    [SerializeField, ColorUsage(false), Tooltip("Tint below all transitions. Black shows the original texture color.")]
    private Color bottomColor = Color.black;

    [SerializeField, Tooltip("Transitions are applied by position, from the bottom of the map upward.")]
    private Transition[] transitions = Array.Empty<Transition>();

    public Color BottomColor => bottomColor;
    public IReadOnlyList<Transition> Transitions => transitions;

#if UNITY_EDITOR
    public int Revision { get; private set; }

    private void OnValidate() => Revision++;
#endif
}
