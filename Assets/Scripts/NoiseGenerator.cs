using UnityEngine;
using System;
using System.Collections.Generic;

[System.Serializable] // Dzięki temu zobaczysz tę listę w Inspektorze Unity!
public class ActivePoint
{
    public int A;               
    public int B;           
    public int C;             
}
public struct TriangleGraphEdge
{
    public int Node;
    public float Cost;

    public TriangleGraphEdge(int node, float cost)
    {
        Node = node;
        Cost = cost;
    }
}


// Element kolejki priorytetowej Dijkstry
public struct DijkstraHeapNode
{
    public int Node;
    public float Distance;

    public DijkstraHeapNode(int node, float distance)
    {
        Node = node;
        Distance = distance;
    }
}

public class NoiseGenerator : MonoBehaviour
{
    private List<(int PointsIDX, Vector3 GradientVector)> VektorActivePoints = new List<(int PointsIDX, Vector3 GradientVector)>();
    public void GenerateNoise(
        int VectorPoints,
        int seed,
        List<Vector3> points,
        List<float> gradientValues, //wartości szumu punktów
        List<(Vector3 A, Vector3 B, Vector3 C)> triangles
    )
    {
        
        gradientValues.Clear();
        VektorActivePoints.Clear();


        System.Random random = new System.Random(seed);
        int CountVectorPoints = Mathf.CeilToInt(
            (float)points.Count / (float)VectorPoints
        );
        // wyznaczanie wektorów odniesienia
        for (int i=0; i < points.Count ; )
        {
           VektorActivePoints.Add((i, new Vector3(0, 0, 0)));
           i += CountVectorPoints;
           if (i > points.Count)
            {
                VektorActivePoints.Add((points.Count-1, new Vector3(0, 0, 0)));}
        }
        
        //Nadaje pseudo-losowych kierunków 3D
        for (int i = 0; i < VektorActivePoints.Count; i++)
        {
            // Nasze y z zakresu [0, 2Pi]
            float angleXY = (float)(
                    random.NextDouble() * Math.PI * 2.0
                );
            // Nasze u z przedziału [-1, 1]
            float angleZ = (float)(random.NextDouble() * 2.0 - 1.0);
            
            //pseudo losowy wektor w 3D
            float x = Mathf.Sqrt(1f - angleZ * angleZ) * Mathf.Cos(angleXY);
            float y = Mathf.Sqrt(1f - angleZ * angleZ) * Mathf.Sin(angleXY);
            
            int currentId = VektorActivePoints[i].PointsIDX;
            Vector3 newVector = new Vector3(x, y, angleZ);

            VektorActivePoints[i] = (currentId, newVector);
         }


        
        for (int i = 0; i < points.Count; i++){
            ActivePoint TriangleABC = FindTriangleABC(triangles, points[i], points);
        
            Vector3 V1 = VektorActivePoints[TriangleABC.A].GradientVector;
            Vector3 V2 = VektorActivePoints[TriangleABC.B].GradientVector;
            Vector3 V3 = VektorActivePoints[TriangleABC.C].GradientVector;
            
            //posiadanie dystansu w liczbie nie wartości Vektora3
            float d1 = Vector3.Distance(points[i], V1);
            float d2 = Vector3.Distance(points[i], V2);
            float d3 = Vector3.Distance(points[i], V3);

            //wyznaczanie wag
            float w1 = 1/d1;
            float w2 = 1/d2;
            float w3 = 1/d3;

            //wzór na kolor
            Vector3 VColor = (V1 * w1 + V2 * w2 + V3 * w3) / (w1 + w2 + w3);
            float kolor = VColor.magnitude;
            if (i==100){Debug.Log("color= "+kolor);}
            gradientValues.Add(kolor);

            
        }
         
    }

    
// ==========================================
// CACHE I POLA POMOCNICZE
// ==========================================

private const float PointTolerance = 0.001f;

private List<(Vector3 A, Vector3 B, Vector3 C)> _cachedTriangles;
private List<Vector3> _cachedPoints;

private Vector3[] _graphPoints;
private TriangleGraphEdge[][] _graph;

private float[] _distances;
private int[] _distanceStamp;
private int _distanceVersion;

private int[] _activeIndex;
private int[] _activeStamp;
private int _activeVersion;

private DijkstraHeapNode[] _heap = new DijkstraHeapNode[64];
private int _heapCount;


    // ==========================================
    // GŁÓWNA FUNKCJA
    // ==========================================

    private ActivePoint FindTriangleABC(
        List<(Vector3 A, Vector3 B, Vector3 C)> triangles,
        Vector3 P,
        List<Vector3> points)
    {
        EnsureTriangleGraphBuilt(triangles, points);

        int count = _graph.Length;

        if (count == 0)
            return new ActivePoint { A = -1, B = -1, C = -1 };


        // Mapowanie aktywnych punktów
        int activeVersion = NextActiveVersion();

        for (int i = 0; i < VektorActivePoints.Count; i++)
        {
            int idx = VektorActivePoints[i].PointsIDX;

            if (idx < 0 || idx >= count)
                continue;

            if (_activeStamp[idx] != activeVersion)
            {
                _activeStamp[idx] = activeVersion;
                _activeIndex[idx] = i;
            }
        }


        // Znalezienie najbliższego wierzchołka startowego
        int start = -1;
        float minDist = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            if (_graph[i].Length == 0)
                continue;

            float d = (_graphPoints[i] - P).sqrMagnitude;

            if (d < minDist)
            {
                minDist = d;
                start = i;
            }
        }

        if (start == -1)
            return new ActivePoint { A = -1, B = -1, C = -1 };


        // Dijkstra
        int version = NextDistanceVersion();

        _heapCount = 0;
        _distances[start] = 0f;
        _distanceStamp[start] = version;

        HeapPush(start, 0f);

        int Afunc = -1;
        int Bfunc = -1;
        int Cfunc = -1;
        int found = 0;

        while (_heapCount > 0)
        {
            DijkstraHeapNode current = HeapPop();

            int node = current.Node;
            float currentDistance = current.Distance;

            if (_distanceStamp[node] != version ||
                currentDistance > _distances[node])
                continue;


            // Sprawdzenie, czy znaleziony punkt jest aktywny
            if (_activeStamp[node] == activeVersion)
            {
                int active = _activeIndex[node];

                if (found == 0)
                {
                    Afunc = active;
                    found = 1;
                }
                else if (found == 1)
                {
                    Bfunc = active;
                    found = 2;
                }
                else
                {
                    Cfunc = active;
                    break;
                }
            }


            // Przechodzenie po sąsiadach
            TriangleGraphEdge[] neighbors = _graph[node];

            for (int i = 0; i < neighbors.Length; i++)
            {
                int next = neighbors[i].Node;
                float newDist = currentDistance + neighbors[i].Cost;

                if (_distanceStamp[next] != version ||
                    newDist < _distances[next])
                {
                    _distances[next] = newDist;
                    _distanceStamp[next] = version;

                    HeapPush(next, newDist);
                }
            }
        }

        return new ActivePoint
        {
            A = Afunc,
            B = Bfunc,
            C = Cfunc
        };
    }


    // ==========================================
    // BUDOWANIE GRAFU TYLKO RAZ
    // ==========================================

    private void EnsureTriangleGraphBuilt(
        List<(Vector3 A, Vector3 B, Vector3 C)> triangles,
        List<Vector3> points)
    {
        if (_graph != null &&
            ReferenceEquals(_cachedTriangles, triangles) &&
            ReferenceEquals(_cachedPoints, points))
            return;

        int count = points.Count;
        _graphPoints = points.ToArray();


        // Indeks przestrzenny
        Dictionary<Vector3Int, List<int>> spatialMap =
            new Dictionary<Vector3Int, List<int>>(count);

        for (int i = 0; i < count; i++)
        {
            Vector3 p = _graphPoints[i];

            Vector3Int cell = new Vector3Int(
                Mathf.FloorToInt(p.x / PointTolerance),
                Mathf.FloorToInt(p.y / PointTolerance),
                Mathf.FloorToInt(p.z / PointTolerance)
            );

            if (!spatialMap.TryGetValue(cell, out var bucket))
            {
                bucket = new List<int>();
                spatialMap.Add(cell, bucket);
            }

            bucket.Add(i);
        }


        // Tworzenie grafu
        Dictionary<int, float>[] adjacency =
            new Dictionary<int, float>[count];

        for (int i = 0; i < count; i++)
            adjacency[i] = new Dictionary<int, float>();

        foreach (var tri in triangles)
        {
            int a = FindPointIndexSpatial(tri.A, spatialMap);
            int b = FindPointIndexSpatial(tri.B, spatialMap);
            int c = FindPointIndexSpatial(tri.C, spatialMap);

            if (a < 0 || b < 0 || c < 0)
                continue;

            AddGraphEdge(adjacency, a, b);
            AddGraphEdge(adjacency, b, c);
            AddGraphEdge(adjacency, c, a);
        }


        // Konwersja do tablic sąsiedztwa
        _graph = new TriangleGraphEdge[count][];

        for (int i = 0; i < count; i++)
        {
            var edges = new TriangleGraphEdge[adjacency[i].Count];
            int j = 0;

            foreach (var edge in adjacency[i])
                edges[j++] = new TriangleGraphEdge(edge.Key, edge.Value);

            _graph[i] = edges;
        }


        // Tablice robocze Dijkstry
        _distances = new float[count];
        _distanceStamp = new int[count];

        _activeIndex = new int[count];
        _activeStamp = new int[count];

        _distanceVersion = 0;
        _activeVersion = 0;
        _heapCount = 0;

        _cachedTriangles = triangles;
        _cachedPoints = points;
    }


    // ==========================================
    // INDEKS PRZESTRZENNY
    // ==========================================

    private int FindPointIndexSpatial(
        Vector3 position,
        Dictionary<Vector3Int, List<int>> spatialMap)
    {
        Vector3Int center = new Vector3Int(
            Mathf.FloorToInt(position.x / PointTolerance),
            Mathf.FloorToInt(position.y / PointTolerance),
            Mathf.FloorToInt(position.z / PointTolerance)
        );

        float bestDistance = PointTolerance * PointTolerance;
        int bestIndex = -1;

        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        for (int z = -1; z <= 1; z++)
        {
            Vector3Int cell = new Vector3Int(
                center.x + x,
                center.y + y,
                center.z + z
            );

            if (!spatialMap.TryGetValue(cell, out var bucket))
                continue;

            for (int i = 0; i < bucket.Count; i++)
            {
                int idx = bucket[i];

                float d = (_graphPoints[idx] - position).sqrMagnitude;

                if (d < bestDistance ||
                    (d == bestDistance && idx > bestIndex))
                {
                    bestDistance = d;
                    bestIndex = idx;
                }
            }
        }

        return bestIndex;
    }


    // ==========================================
    // KRAWĘDZIE GRAFU
    // ==========================================

    private void AddGraphEdge(
        Dictionary<int, float>[] graph,
        int a,
        int b)
    {
        if (a == b)
            return;

        float distance =
            Vector3.Distance(_graphPoints[a], _graphPoints[b]);

        if (!graph[a].TryGetValue(b, out float oldDistance) ||
            distance < oldDistance)
        {
            graph[a][b] = distance;
            graph[b][a] = distance;
        }
    }


    // ==========================================
    // KOPIEC BINARNY
    // ==========================================

    private void HeapPush(int node, float distance)
    {
        if (_heapCount == _heap.Length)
            Array.Resize(ref _heap, _heap.Length * 2);

        DijkstraHeapNode item = new DijkstraHeapNode(node, distance);
        int index = _heapCount++;

        while (index > 0)
        {
            int parent = (index - 1) / 2;

            if (!HeapNodeLess(item, _heap[parent]))
                break;

            _heap[index] = _heap[parent];
            index = parent;
        }

        _heap[index] = item;
    }


    private DijkstraHeapNode HeapPop()
    {
        DijkstraHeapNode result = _heap[0];
        DijkstraHeapNode last = _heap[--_heapCount];

        if (_heapCount == 0)
            return result;

        int index = 0;

        while (true)
        {
            int left = index * 2 + 1;
            int right = left + 1;

            if (left >= _heapCount)
                break;

            int smallest = left;

            if (right < _heapCount &&
                HeapNodeLess(_heap[right], _heap[left]))
                smallest = right;

            if (!HeapNodeLess(_heap[smallest], last))
                break;

            _heap[index] = _heap[smallest];
            index = smallest;
        }

        _heap[index] = last;
        return result;
    }


    private static bool HeapNodeLess(
        DijkstraHeapNode a,
        DijkstraHeapNode b)
    {
        if (a.Distance != b.Distance)
            return a.Distance < b.Distance;

        return a.Node < b.Node;
    }


    // ==========================================
    // WERSJONOWANIE TABLIC
    // ==========================================

    private int NextDistanceVersion()
    {
        if (_distanceVersion == int.MaxValue)
        {
            Array.Clear(_distanceStamp, 0, _distanceStamp.Length);
            _distanceVersion = 1;
        }
        else
            _distanceVersion++;

        return _distanceVersion;
    }


    private int NextActiveVersion()
    {
        if (_activeVersion == int.MaxValue)
        {
            Array.Clear(_activeStamp, 0, _activeStamp.Length);
            _activeVersion = 1;
        }
        else
            _activeVersion++;

        return _activeVersion;
    }


    // ==========================================
    // RESET CACHE PO ZMIANIE SIATKI
    // ==========================================

    private void InvalidateTriangleGraphCache()
    {
        _graph = null;
        _graphPoints = null;

        _cachedTriangles = null;
        _cachedPoints = null;
    }

  
}