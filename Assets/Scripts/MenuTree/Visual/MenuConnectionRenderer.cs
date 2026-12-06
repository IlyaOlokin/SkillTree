using System;
using System.Collections.Generic;
using ConnectionRendering;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;
#if UNITY_EDITOR
using Unity.Mathematics;
using UnityEditor;
#endif

namespace MenuTree
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [ExecuteAlways]
    public class MenuConnectionRenderer : MonoBehaviour
    {
        [SerializeField] private MenuTreeController menuTree;
        [SerializeField] private MenuNode rootNode;
        [SerializeField] private List<MenuNodeConnectionData> nodeConnections = new();
        [SerializeField] private SplineContainer connectionPrefab;
        [SerializeField] private float segmentsPerUnit = 4f;
        [SerializeField] private int minSegmentsPerSpline = 6;
        [SerializeField] private int maxSegmentsPerSpline = 120;
        [SerializeField] private int maxVerticesPerChunk = 60000;
        [SerializeField] private float allocatedLineWidth = 0.15f;
        [SerializeField] private float defaultLineWidth = 0.08f;
        [SerializeField] private Color allocatedColor;
        [SerializeField] private Color defaultColor;
        [SerializeField] private float connectionGrowSpeed = 6f;
        [SerializeField] [Range(0.001f, 0.25f)] private float frontWidth = 0.04f;
        [SerializeField] [Range(0f, 2f)] private float frontThicknessBoost = 0.35f;
        [SerializeField] [Range(0.001f, 0.25f)] private float frontThicknessWidth = 0.08f;
        [SerializeField] [ColorUsage(true, true)] private Color frontGlowColor = Color.white;
        [SerializeField] [Range(0.001f, 0.25f)] private float frontGlowWidth = 0.06f;
        [SerializeField] [Min(0f)] private float frontGlowIntensity = 1f;
        [SerializeField] [Min(0f)] private float baseWidth;

        private const string ChunkObjectPrefix = "__MenuConnectionChunk_";
        private Texture2D _stateTexture;
        private Texture2D _progressTexture;
        private MaterialPropertyBlock _properties;
        private MenuConnectionVisualState[] _connectionStates = Array.Empty<MenuConnectionVisualState>();
        private float[] _connectionLengths = Array.Empty<float>();
        private bool _texturesDirty;
        private bool _previewDirty;
        private bool _started;

        private void OnEnable()
        {
            if (Application.IsPlaying(gameObject))
            {
                if (menuTree != null)
                    menuTree.OnAnyNodeChanged += ChangeNodeConnection;

                if (_started)
                    BuildMesh();
            }
            else
            {
                RefreshPresentation();
            }
        }

        private void Start()
        {
            if (!Application.IsPlaying(gameObject))
                return;

            _started = true;
            BuildMesh();
        }

        private void OnValidate() => _previewDirty = true;

        private void OnDisable()
        {
            if (menuTree != null)
                menuTree.OnAnyNodeChanged -= ChangeNodeConnection;

            foreach (MenuConnectionVisualState state in _connectionStates)
                state.Tween?.Kill();

            _connectionStates = Array.Empty<MenuConnectionVisualState>();
            SetChunkProperties(null);
            ConnectionRendererUtility.ReleaseTexture(_stateTexture);
            ConnectionRendererUtility.ReleaseTexture(_progressTexture);
            _stateTexture = null;
            _progressTexture = null;
            _texturesDirty = false;
        }

        private void LateUpdate()
        {
            if (_previewDirty)
            {
                _previewDirty = false;
                if (!Application.IsPlaying(gameObject))
                    RefreshPresentation();
            }

            if (_texturesDirty)
                UploadTextures();
        }

#if UNITY_EDITOR
        public void RebuildConnectionsFullPipeline()
        {
            if (!TryResolveRoot() || !HasSplinePrefab())
                return;

            ConstructNodeConnections();
            int removedEmpty = RemoveEmptyNodeConnections();
            int removedDuplicates = RemoveDuplicateNodeConnections();
            int stripped = StripSplines();
            int removedChildren = RemoveUnreferencedConnectionChildren();
            BuildMesh();

            Debug.Log($"Rebuilt {nodeConnections.Count} menu connections. Removed empty: {removedEmpty}, " +
                      $"duplicates: {removedDuplicates}, unused splines: {removedChildren}, stripped: {stripped}.", this);
        }

        public void ConstructNodeConnections()
        {
            if (!TryResolveRoot() || !HasSplinePrefab())
                return;

            List<MenuNodePair> pairs = MenuTreeGraphTraversalService.CollectUniquePairs(rootNode);
            var expected = new HashSet<MenuNodePair>(pairs);
            Undo.RecordObject(this, "Synchronize Menu Connections");

            for (int i = nodeConnections.Count - 1; i >= 0; i--)
            {
                MenuNodeConnectionData connection = nodeConnections[i];
                if (connection?.pair.IsValid == true && expected.Contains(connection.pair))
                    continue;

                nodeConnections.RemoveAt(i);
            }

            foreach (MenuNodePair pair in pairs)
            {
                MenuNodeConnectionData connection = nodeConnections.Find(candidate => candidate.pair.Equals(pair));
                if (connection == null)
                {
                    connection = new MenuNodeConnectionData { pair = pair };
                    nodeConnections.Add(connection);
                }

                if (connection.spline == null)
                    CreateSpline(connection);

                SyncSplineEndpoints(connection);
            }

            RemoveUnreferencedConnectionChildren();
            MarkConnectionsDirty();
        }

        public int RemoveEmptyNodeConnections()
        {
            Undo.RecordObject(this, "Remove Empty Menu Connections");
            int removed = nodeConnections.RemoveAll(connection => connection?.pair.IsValid != true);
            if (removed > 0)
            {
                RemoveUnreferencedConnectionChildren();
                MarkConnectionsDirty();
            }

            return removed;
        }

        public int RemoveDuplicateNodeConnections()
        {
            Undo.RecordObject(this, "Remove Duplicate Menu Connections");
            var unique = new HashSet<MenuNodePair>();
            int removed = nodeConnections.RemoveAll(connection =>
                connection?.pair.IsValid == true && !unique.Add(connection.pair));
            if (removed > 0)
            {
                RemoveUnreferencedConnectionChildren();
                MarkConnectionsDirty();
            }

            return removed;
        }

        public int RemoveUnreferencedConnectionChildren()
        {
            var referenced = new HashSet<SplineContainer>();
            foreach (MenuNodeConnectionData connection in nodeConnections)
            {
                if (connection?.spline != null)
                    referenced.Add(connection.spline);
            }

            int removed = 0;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (transform.GetChild(i).TryGetComponent(out SplineContainer spline) && !referenced.Contains(spline))
                {
                    Undo.DestroyObjectImmediate(spline.gameObject);
                    removed++;
                }
            }

            return removed;
        }

        public int StripSplineConnectionObjects()
        {
            int removed = StripSplines();
            BuildMesh();
            return removed;
        }

        private int StripSplines()
        {
            Undo.RecordObject(this, "Strip Menu Connection Splines");
            int count = 0;
            foreach (MenuNodeConnectionData connection in nodeConnections)
            {
                if (connection?.spline == null)
                    continue;

                SyncSplineEndpoints(connection);
                connection.StoreShape();
                SplineContainer spline = connection.spline;
                connection.spline = null;
                if (!nodeConnections.Exists(other => other?.spline == spline))
                    Undo.DestroyObjectImmediate(spline.gameObject);
                count++;
            }

            MarkConnectionsDirty();
            return count;
        }

        public int ForceCreateSplineConnectionObjects()
        {
            if (!HasSplinePrefab())
                return 0;

            StripSplines();
            Undo.RecordObject(this, "Create Menu Connection Splines");
            int count = 0;
            foreach (MenuNodeConnectionData connection in nodeConnections)
            {
                if (connection?.pair.IsValid != true)
                    continue;

                CreateSpline(connection);
                SyncSplineEndpoints(connection);
                count++;
            }

            MarkConnectionsDirty();
            BuildMesh();
            return count;
        }

        private void CreateSpline(MenuNodeConnectionData connection)
        {
            connection.spline = (SplineContainer)PrefabUtility.InstantiatePrefab(connectionPrefab, transform);
            Undo.RegisterCreatedObjectUndo(connection.spline.gameObject, "Create Menu Connection Spline");
            connection.RestoreShape();
        }

        private static void SyncSplineEndpoints(MenuNodeConnectionData connection)
        {
            if (!connection.pair.IsValid)
                return;

            SplineContainer container = connection.spline;
            Spline spline = container.Spline;
            float3 start = container.transform.InverseTransformPoint(connection.pair.A.transform.position);
            float3 end = container.transform.InverseTransformPoint(connection.pair.B.transform.position);
            if (spline.Count >= 2 && math.distancesq(spline[0].Position, start) < 1e-12f &&
                math.distancesq(spline[^1].Position, end) < 1e-12f)
                return;

            Undo.RecordObject(container, "Move Menu Connection Spline");
            if (spline.Count < 2)
            {
                spline.Clear();
                spline.Add(new BezierKnot(start), TangentMode.Linear);
                spline.Add(new BezierKnot(end), TangentMode.Linear);
            }
            else
            {
                BezierKnot first = spline[0];
                BezierKnot last = spline[^1];
                first.Position = start;
                last.Position = end;
                spline[0] = first;
                spline[^1] = last;
            }

            PrefabUtility.RecordPrefabInstancePropertyModifications(container);
        }

        private bool TryResolveRoot()
        {
            if (rootNode == null && menuTree != null)
            {
                Undo.RecordObject(this, "Assign Menu Connection Root");
                rootNode = menuTree.Root;
            }

            if (rootNode != null && (menuTree == null || rootNode == menuTree.Root))
                return true;

            Debug.LogWarning("Assign the root of this menu tree before synchronizing its connections.", this);
            return false;
        }

        private bool HasSplinePrefab()
        {
            if (connectionPrefab != null)
                return true;

            Debug.LogWarning("Assign a connection spline prefab before creating menu connection objects.", this);
            return false;
        }

        private void MarkConnectionsDirty()
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(this);
            EditorUtility.SetDirty(this);
        }
#endif

        public void BuildMesh()
        {
            GetComponent<MeshFilter>().sharedMesh = null;
            _connectionLengths = new float[nodeConnections.Count];

            int maxVerts = Mathf.Clamp(maxVerticesPerChunk, 4, 65535);
            var vertices = new List<Vector3>(maxVerts);
            var triangles = new List<int>(maxVerts * 3 / 2);
            var normals = new List<Vector3>(maxVerts);
            var uvs = new List<Vector2>(maxVerts);
            var uv2s = new List<Vector2>(maxVerts);
            int chunkIndex = 0;

            void FlushChunk()
            {
                if (vertices.Count == 0)
                    return;

                Mesh chunkMesh = GetOrCreateChunkMesh(chunkIndex++);
#if UNITY_EDITOR
                if (!Application.IsPlaying(gameObject))
                    Undo.RegisterCompleteObjectUndo(chunkMesh, "Build Menu Connection Mesh");
#endif
                chunkMesh.Clear();
                chunkMesh.indexFormat = IndexFormat.UInt16;
                chunkMesh.SetVertices(vertices);
                chunkMesh.SetTriangles(triangles, 0);
                chunkMesh.SetUVs(0, uvs);
                chunkMesh.SetUVs(1, uv2s);
                chunkMesh.SetNormals(normals);
                chunkMesh.RecalculateBounds();
#if UNITY_EDITOR
                if (!Application.IsPlaying(gameObject))
                    EditorUtility.SetDirty(chunkMesh);
#endif
                vertices.Clear();
                triangles.Clear();
                normals.Clear();
                uvs.Clear();
                uv2s.Clear();
            }

            if (segmentsPerUnit > 0f && maxSegmentsPerSpline >= 2)
            {
                for (int connectionId = 0; connectionId < nodeConnections.Count; connectionId++)
                {
                    MenuNodeConnectionData connection = nodeConnections[connectionId];
                    if (connection?.pair.IsValid != true)
                        continue;

                    Vector3 start = transform.InverseTransformPoint(connection.pair.A.transform.position);
                    Vector3 end = transform.InverseTransformPoint(connection.pair.B.transform.position);
                    Spline shape = connection.Shape;
                    Matrix4x4 shapeToRenderer = connection.ShapeToRenderer(transform);
                    bool hasShape = shape != null && shape.Count >= 2;
                    Vector3 startOffset = hasShape
                        ? start - shapeToRenderer.MultiplyPoint3x4((Vector3)shape.EvaluatePosition(0f))
                        : Vector3.zero;
                    Vector3 endOffset = hasShape
                        ? end - shapeToRenderer.MultiplyPoint3x4((Vector3)shape.EvaluatePosition(1f))
                        : Vector3.zero;

                    float length = Vector3.Distance(start, end);
                    if (hasShape)
                        length = Mathf.Max(length, shape.GetLength() * shapeToRenderer.lossyScale.magnitude / Mathf.Sqrt(3f));

                    int sampleCount = ConnectionRendererUtility.GetSegmentCountForLength(
                        length, segmentsPerUnit, minSegmentsPerSpline, maxSegmentsPerSpline);
                    Vector3 previous = start;
                    float distance = 0f;
                    for (int step = 1; step < sampleCount; step++)
                    {
                        if (vertices.Count + 4 > maxVerts)
                            FlushChunk();

                        float t = step / (float)(sampleCount - 1);
                        float previousT = (step - 1) / (float)(sampleCount - 1);
                        Vector3 current = hasShape
                            ? shapeToRenderer.MultiplyPoint3x4((Vector3)shape.EvaluatePosition(t)) +
                              Vector3.Lerp(startOffset, endOffset, t)
                            : Vector3.Lerp(start, end, t);
                        Vector3 normal = Vector3.Cross(Vector3.forward, (current - previous).normalized);
                        float nextDistance = distance + Vector3.Distance(previous, current);
                        int first = vertices.Count;

                        vertices.Add(previous);
                        vertices.Add(previous);
                        vertices.Add(current);
                        vertices.Add(current);
                        for (int vertex = 0; vertex < 4; vertex++)
                            normals.Add(normal);

                        triangles.Add(first);
                        triangles.Add(first + 2);
                        triangles.Add(first + 1);
                        triangles.Add(first + 2);
                        triangles.Add(first + 3);
                        triangles.Add(first + 1);

                        uvs.Add(new Vector2(previousT, 1));
                        uvs.Add(new Vector2(previousT, -1));
                        uvs.Add(new Vector2(t, 1));
                        uvs.Add(new Vector2(t, -1));
                        uv2s.Add(new Vector2(connectionId, distance));
                        uv2s.Add(new Vector2(connectionId, distance));
                        uv2s.Add(new Vector2(connectionId, nextDistance));
                        uv2s.Add(new Vector2(connectionId, nextDistance));

                        previous = current;
                        distance = nextDistance;
                    }

                    _connectionLengths[connectionId] = distance;
                }
            }

            FlushChunk();
            RemoveUnusedChunkObjects(chunkIndex);
            RefreshPresentation();
        }

        private Mesh GetOrCreateChunkMesh(int chunkIndex)
        {
            Transform chunk = transform.Find($"{ChunkObjectPrefix}{chunkIndex}");
            if (chunk == null)
            {
                GameObject chunkObject = new($"{ChunkObjectPrefix}{chunkIndex}", typeof(MeshFilter), typeof(MeshRenderer));
                chunkObject.transform.SetParent(transform, false);
                chunkObject.layer = gameObject.layer;
                chunk = chunkObject.transform;
#if UNITY_EDITOR
                if (!Application.IsPlaying(gameObject))
                    Undo.RegisterCreatedObjectUndo(chunkObject, "Create Menu Connection Mesh");
#endif
            }

#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject))
                Undo.RecordObject(chunk, "Position Menu Connection Mesh");
#endif
            chunk.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            chunk.localScale = Vector3.one;

            MeshRenderer renderer = chunk.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GetComponent<MeshRenderer>().sharedMaterial;

            MeshFilter filter = chunk.GetComponent<MeshFilter>();
            if (filter.sharedMesh == null)
            {
#if UNITY_EDITOR
                if (!Application.IsPlaying(gameObject))
                    Undo.RecordObject(filter, "Assign Menu Connection Mesh");
#endif
                filter.sharedMesh = new Mesh { name = $"MenuTreeLines_Chunk_{chunkIndex}" };
            }

            return filter.sharedMesh;
        }

        private void RemoveUnusedChunkObjects(int usedChunks)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (!child.name.StartsWith(ChunkObjectPrefix, StringComparison.Ordinal) ||
                    !int.TryParse(child.name.Substring(ChunkObjectPrefix.Length), out int index) ||
                    index < usedChunks)
                    continue;

#if UNITY_EDITOR
                if (!Application.IsPlaying(gameObject))
                    Undo.DestroyObjectImmediate(child.gameObject);
                else
#endif
                    Destroy(child.gameObject);
            }
        }

        private void RefreshPresentation()
        {
            foreach (MenuConnectionVisualState state in _connectionStates)
                state.Tween?.Kill();

            ConnectionRendererUtility.ReleaseTexture(_stateTexture);
            ConnectionRendererUtility.ReleaseTexture(_progressTexture);

            int width = Mathf.Max(1, nodeConnections.Count);
            _stateTexture = ConnectionRendererUtility.CreateRuntimeTexture(width);
            _progressTexture = ConnectionRendererUtility.CreateRuntimeTexture(width);
            _connectionStates = new MenuConnectionVisualState[nodeConnections.Count];

            for (int i = 0; i < nodeConnections.Count; i++)
            {
                bool allocated = nodeConnections[i]?.pair.IsAllocated() == true;
                var state = new MenuConnectionVisualState { Allocated = allocated, Progress = allocated ? 1f : 0f };
                _connectionStates[i] = state;
                WriteConnection(i, state, false);
            }

            UploadTextures();

            _properties ??= new MaterialPropertyBlock();
            _properties.Clear();
            Material material = GetComponent<MeshRenderer>().sharedMaterial;
            if (material == null)
                return;

            if (baseWidth > 0f)
                _properties.SetFloat("_BaseWidth", baseWidth);
            _properties.SetColor("_DefaultColor", defaultColor.gamma);
            _properties.SetFloat("_DefaultWidth", defaultLineWidth);
            _properties.SetFloat("_AllocatedWidth", allocatedLineWidth);
            _properties.SetFloat("_FrontWidth", frontWidth);
            _properties.SetFloat("_FrontThicknessBoost", frontThicknessBoost);
            _properties.SetFloat("_FrontThicknessWidth", frontThicknessWidth);
            _properties.SetColor("_FrontGlowColor", frontGlowColor);
            _properties.SetFloat("_FrontGlowWidth", frontGlowWidth);
            _properties.SetFloat("_FrontGlowIntensity", frontGlowIntensity);
            _properties.SetTexture("_StateTex", _stateTexture);
            _properties.SetTexture("_ProgressTex", _progressTexture);
            _properties.SetFloat("_StateTexWidth", width);
            SetChunkProperties(_properties);
        }

        private void SetChunkProperties(MaterialPropertyBlock properties)
        {
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith(ChunkObjectPrefix, StringComparison.Ordinal) &&
                    child.TryGetComponent(out MeshRenderer renderer))
                    renderer.SetPropertyBlock(properties);
            }
        }

        private void ChangeNodeConnection(MenuNode node)
        {
            if (_connectionStates.Length != nodeConnections.Count)
                return;

            for (int i = 0; i < nodeConnections.Count; i++)
            {
                MenuNodeConnectionData connection = nodeConnections[i];
                if (connection?.pair.Contains(node) != true)
                    continue;

                bool allocated = connection.pair.IsAllocated();
                MenuConnectionVisualState state = _connectionStates[i];
                MenuNode other = connection.pair.A == node ? connection.pair.B : connection.pair.A;
                if (state.Allocated == allocated)
                {
                    if (!allocated && state.Tween != null && other != null && !other.IsAllocated)
                    {
                        state.Tween.Kill();
                        FinishTransition(i, state);
                    }
                    continue;
                }

                state.Tween?.Kill();
                state.Allocated = allocated;
                state.Reverse = other == connection.pair.B;

                float target = allocated ? 1f : 0f;
                float length = i < _connectionLengths.Length ? _connectionLengths[i] : 0f;
                float duration = length * Mathf.Abs(target - state.Progress) / Mathf.Max(0.0001f, connectionGrowSpeed);
                if (duration <= 0f || other == null || !other.IsAllocated)
                {
                    FinishTransition(i, state);
                    continue;
                }

                int id = i;
                state.Tween = DOTween.To(() => state.Progress, progress =>
                    {
                        state.Progress = progress;
                        WriteConnection(id, state, true);
                    }, target, duration)
                    .SetEase(Ease.Linear)
                    .OnComplete(() => FinishTransition(id, state));
                WriteConnection(id, state, true);
            }
        }

        private void FinishTransition(int id, MenuConnectionVisualState state)
        {
            state.Tween = null;
            state.Progress = state.Allocated ? 1f : 0f;
            WriteConnection(id, state, false);
        }

        private void WriteConnection(int id, MenuConnectionVisualState state, bool moving)
        {
            bool lit = state.Allocated || moving;
            Color color = ConnectionRendererUtility.GetShaderColor(lit ? allocatedColor : defaultColor);
            _stateTexture.SetPixel(id, 0, new Color(lit ? allocatedLineWidth : defaultLineWidth, color.r, color.g, color.b));
            _progressTexture.SetPixel(id, 0, new Color(state.Progress, state.Reverse ? 1f : 0f, moving ? 1f : 0f, 0f));
            _texturesDirty = true;
        }

        private void UploadTextures()
        {
            _stateTexture.Apply(false);
            _progressTexture.Apply(false);
            _texturesDirty = false;
        }

        private sealed class MenuConnectionVisualState
        {
            public bool Allocated;
            public bool Reverse;
            public float Progress;
            public Tween Tween;
        }
    }
}
