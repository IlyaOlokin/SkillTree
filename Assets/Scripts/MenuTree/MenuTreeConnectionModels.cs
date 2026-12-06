using System;
using UnityEngine;
using UnityEngine.Splines;

namespace MenuTree
{
    [Serializable]
    public struct MenuNodePair : IEquatable<MenuNodePair>
    {
        public MenuNode A;
        public MenuNode B;

        public MenuNodePair(MenuNode firstNode, MenuNode secondNode)
        {
            if (ReferenceEquals(firstNode, secondNode))
                throw new ArgumentException("Pair cannot contain the same node");

            if (firstNode.GetEntityId().CompareTo(secondNode.GetEntityId()) < 0)
            {
                A = firstNode;
                B = secondNode;
            }
            else
            {
                A = secondNode;
                B = firstNode;
            }
        }

        public bool Contains(MenuNode node)
        {
            return A == node || B == node;
        }

        public bool IsAllocated()
        {
            return A != null && B != null && A.IsAllocated && B.IsAllocated;
        }

        public bool IsValid => A != null && B != null && A != B;

        public bool Equals(MenuNodePair other)
        {
            return (ReferenceEquals(A, other.A) && ReferenceEquals(B, other.B)) ||
                   (ReferenceEquals(A, other.B) && ReferenceEquals(B, other.A));
        }

        public override bool Equals(object obj)
        {
            return obj is MenuNodePair other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (A != null ? A.GetEntityId().GetHashCode() : 0) ^
                   (B != null ? B.GetEntityId().GetHashCode() : 0);
        }
    }

    [Serializable]
    public class MenuNodeConnectionData
    {
        public MenuNodePair pair;
        public SplineContainer spline;

        // Keep knots and tangent modes so editing or rebuilding does not resample authored curves.
        [SerializeField] private Spline storedSpline;
        [SerializeField] private Vector3 splinePosition;
        [SerializeField] private Quaternion splineRotation = Quaternion.identity;
        [SerializeField] private Vector3 splineScale = Vector3.one;

        public Spline Shape => spline != null ? spline.Spline : storedSpline;

        public Matrix4x4 ShapeToRenderer(Transform renderer)
        {
            return spline != null
                ? renderer.worldToLocalMatrix * spline.transform.localToWorldMatrix
                : Matrix4x4.TRS(splinePosition, splineRotation, splineScale);
        }

#if UNITY_EDITOR
        public void StoreShape()
        {
            storedSpline = new Spline(spline.Spline);
            splinePosition = spline.transform.localPosition;
            splineRotation = spline.transform.localRotation;
            splineScale = spline.transform.localScale;
        }

        public void RestoreShape()
        {
            if (storedSpline == null || storedSpline.Count < 2)
                return;

            spline.transform.SetLocalPositionAndRotation(splinePosition, splineRotation);
            spline.transform.localScale = splineScale;
            spline.Spline.Copy(storedSpline);
        }
#endif
    }
}
