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

public class NoiseGenerator : MonoBehaviour
{
    private List<(int PointsIDX, Vector3 GradientVector)> VektorActivePoints = new List<(int PointsIDX, Vector3 GradientVector)>();
    public void GenerateNoise(
        int unitPerFrame,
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
  
private ActivePoint FindTriangleABC(
    List<(Vector3 A, Vector3 B, Vector3 C)> triangles,
    Vector3 P,
    List<Vector3> points)
{
    int Afunc = -1;
    int Bfunc = -1;
    int Cfunc = -1;

    // 1. Budowanie grafu sąsiedztwa
    List<Dictionary<int, float>> graph =
        new List<Dictionary<int, float>>();

    for (int i = 0; i < points.Count; i++)
        graph.Add(new Dictionary<int, float>());

    foreach (var tri in triangles)
    {
        int a = FindPointIndex(tri.A, points);
        int b = FindPointIndex(tri.B, points);
        int c = FindPointIndex(tri.C, points);

        if (a < 0 || b < 0 || c < 0)
            continue;

        AddGraphEdge(graph, points, a, b);
        AddGraphEdge(graph, points, b, c);
        AddGraphEdge(graph, points, c, a);
    }

    // 2. Znajdowanie najbliższego wierzchołka grafu do P
    int start = -1;
    float minDistance = float.PositiveInfinity;

    for (int i = 0; i < points.Count; i++)
    {
        if (graph[i].Count == 0)
            continue;

        float distance = (points[i] - P).sqrMagnitude;

        if (distance < minDistance)
        {
            minDistance = distance;
            start = i;
        }
    }

    if (start == -1)
        return new ActivePoint { A = -1, B = -1, C = -1 };

    // 3. Algorytm Dijkstry
    float[] distances = new float[points.Count];

    for (int i = 0; i < distances.Length; i++)
        distances[i] = float.PositiveInfinity;

    distances[start] = 0f;

    // Kolejka priorytetowa uporządkowana po odległości
    SortedSet<(float distance, int node)> queue =
        new SortedSet<(float distance, int node)>();

    queue.Add((0f, start));

    while (queue.Count > 0)
    {
        var current = queue.Min;
        queue.Remove(current);

        int currentNode = current.node;

        if (current.distance > distances[currentNode])
            continue;

        foreach (var neighbor in graph[currentNode])
        {
            int neighborIndex = neighbor.Key;
            float edgeWeight = neighbor.Value;

            float newDistance =
                distances[currentNode] + edgeWeight;

            if (newDistance < distances[neighborIndex])
            {
                queue.Remove((
                    distances[neighborIndex],
                    neighborIndex
                ));

                distances[neighborIndex] = newDistance;

                queue.Add((newDistance, neighborIndex));
            }
        }
    }

    // 4. Zbieranie aktywnych punktów z wyliczonymi odległościami
    List<(int activeIndex, int pointIndex, float distance)> candidates =
        new List<(int, int, float)>();

    for (int i = 0; i < VektorActivePoints.Count; i++)
    {
        int pointIndex = VektorActivePoints[i].PointsIDX;

        if (pointIndex < 0 || pointIndex >= points.Count)
            continue;

        float distance = distances[pointIndex];

        if (float.IsInfinity(distance))
            continue;

        candidates.Add((i, pointIndex, distance));
    }

    // 5. Sortowanie od najbliższego punktu
    candidates.Sort((x, y) =>
        x.distance.CompareTo(y.distance));

    // 6. Wybieramy 3 różne punkty
    HashSet<int> selectedPoints = new HashSet<int>();

    foreach (var candidate in candidates)
    {
        // Nie wybieramy dwa razy tego samego punktu
        if (!selectedPoints.Add(candidate.pointIndex))
            continue;

        if (Afunc == -1)
            Afunc = candidate.activeIndex;
        else if (Bfunc == -1)
            Bfunc = candidate.activeIndex;
        else if (Cfunc == -1)
        {
            Cfunc = candidate.activeIndex;
            break;
        }
    }

    return new ActivePoint
    {
        A = Afunc,
        B = Bfunc,
        C = Cfunc
    };
}

private int FindPointIndex(
    Vector3 position,
    List<Vector3> points)
{
    float tolerance = 0.001f;
    float bestDistance = tolerance * tolerance;

    int bestIndex = -1;

    for (int i = 0; i < points.Count; i++)
    {
        float distance =
            (points[i] - position).sqrMagnitude;

        if (distance <= bestDistance)
        {
            bestDistance = distance;
            bestIndex = i;
        }
    }

    return bestIndex;
}

private void AddGraphEdge(
    List<Dictionary<int, float>> graph,
    List<Vector3> points,
    int a,
    int b)
{
    if (a == b)
        return;

    float distance =
        Vector3.Distance(points[a], points[b]);

    if (!graph[a].ContainsKey(b) ||
        distance < graph[a][b])
    {
        graph[a][b] = distance;
        graph[b][a] = distance;
    }
}

    
}


