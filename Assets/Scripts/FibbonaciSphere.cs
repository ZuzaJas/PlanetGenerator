using System.Collections.Generic;
using UnityEngine;

public class FibbonaciSphere : MonoBehaviour
{
    [Range(10, 1000)]
    public int numPoints = 100;

    [Range(1f, 10f)]
    public float radius = 1f;
    [Header("UI")]
    [SerializeField] private NoiseGenerator noiseFunc;

     [Header("Noise Settings")]
    [Min(1)]
    [SerializeField] private int noiseWidth = 100;

    [Min(1)]
    [SerializeField] private int noiseHeight = 100;

    [Min(1)]
    [SerializeField] private int unitPerFrame = 10;


    [Min(4)]
    [SerializeField] private int vectorCount = 10;

    [SerializeField] private int seed = 42;
    
    [ContextMenu("Generate Points")]
    private void GeneratePointsEditor()
    {
        GeneratePoints();
    }
    List<float> vektora = new List<float>();

    
    

    private List<Vector3> points = new List<Vector3>();

    private List<(int A, int B, int trianglesCount)> activeEdges
    = new List<(int A, int B, int trianglesCount)>(); //Minindex with Maxindex

    private List<(Vector3 A, Vector3 B, Vector3 C)> triangles = new List<(Vector3 A, Vector3 B, Vector3 C)>();

    private List<int> TempActiveVertecies = new List<int>();   

    private void GeneratePoints()
    {
        points.Clear();
        activeEdges.Clear();
        TempActiveVertecies.Clear();
        triangles.Clear();

        // Złota proporcja
        float goldenRatio = (1f + Mathf.Sqrt(5f)) / 2f;

        // Kąt złoty
        float angleIncrement = Mathf.PI * (3f - Mathf.Sqrt(5f));

        for (int i = 0; i < numPoints; i++)
        {
            float t = (float)i / numPoints;

            float angle1 = Mathf.Acos(1f - 2f * t);
            float angle2 = angleIncrement * i;

            float x = Mathf.Sin(angle1) * Mathf.Cos(angle2);
            float y = Mathf.Sin(angle1) * Mathf.Sin(angle2);
            float z = Mathf.Cos(angle1);

            Vector3 pointOnSphere = new Vector3(x, y, z);

            // Zmiana sfery jednostkowej na sferę o zadanym promieniu
            pointOnSphere *= radius;

            points.Add(pointOnSphere);
            

        }
        // połączenia czyli sąsiedzi między punktami
        GenerateEdges();
        //szum
        noiseFunc.GenerateNoise(
        unitPerFrame,
        vectorCount,
        seed,
        points,
        vektora, 
        triangles
        );
    }

    private void OnDrawGizmos()
    {
        bool activeEdgestru = false; //kontrolka do przełączania
        bool activeMeshtru = false; //kontrolka do przełączania

        for (int index = 0; index < points.Count; index++)
    {
        
            // Pozostałe punkty – gradient od białego do czarnego
            float t = points.Count > 1
                ? (float)index / (points.Count - 1)
                : 0f;

            float gray = vektora[index];

            Gizmos.color = new Color(gray, gray, gray, 1f);
        

        // Rysowanie sfery na pozycji punktu
        Gizmos.DrawSphere(
            transform.position + points[index],
            0.25f
        );
}
        
        if (activeEdgestru){
        //na rysowanie brzegów
        for(int i = 0; i < triangles.Count; i++)
           {
            Vector3 A = triangles[i].A;
            Vector3 B = triangles[i].B;
            Vector3 C = triangles[i].C;
            Gizmos.color = new Color(0f, 0f, 0f, 0.25f);
            Gizmos.DrawLine(transform.position+A, transform.position + B);
            Gizmos.DrawLine(transform.position+B, transform.position + C);
            Gizmos.DrawLine(transform.position+A, transform.position + C);
         }
        }
        if (activeMeshtru){
        //na rysowanie trójkątów - mesh
        var vertices = new List<Vector3>();
        var meshTriangles = new List<int>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        

        // --- Pętla, o którą pytasz ---
        for (int i = 0; i < triangles.Count; i++)
        {
            Vector3 A = triangles[i].A;
            Vector3 B = triangles[i].B;
            Vector3 C = triangles[i].C;

            // 1. Dodaj wierzchołki
            vertices.Add(A);
            vertices.Add(B);
            vertices.Add(C);

            // 2. Dodaj indeksy (kolejność zgodna z dodanymi wierzchołkami)
            int baseIndex = i * 3;
            meshTriangles.Add(baseIndex);
            meshTriangles.Add(baseIndex + 1);
            meshTriangles.Add(baseIndex + 2);

            // 3. Opcjonalnie: normalne i UV
            Vector3 normal = Vector3.Cross(B - A, C - A).normalized;
            normals.Add(normal);
            normals.Add(normal);
            normals.Add(normal);

            // Przykładowe UV (możesz pominąć, jeśli nie używasz tekstur)
            uvs.Add(new Vector2(0, 0));
            uvs.Add(new Vector2(1, 0));
            uvs.Add(new Vector2(0, 1));
        }

        // --- Utworzenie mesha ---
        Mesh mesh = new Mesh();

        // Format indeksów musi być ustawiony przed SetTriangles
        if (vertices.Count > 65535)
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetTriangles(meshTriangles, 0);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.RecalculateBounds();

        // --- Przypisanie do obiektu ---
        MeshFilter meshFilter = gameObject.GetComponent<MeshFilter>();
        if (meshFilter == null)
            meshFilter = gameObject.AddComponent<MeshFilter>();

        meshFilter.mesh = mesh;

        MeshRenderer meshRenderer = gameObject.GetComponent<MeshRenderer>();
        if (meshRenderer == null)
            meshRenderer = gameObject.AddComponent<MeshRenderer>();


        // ===== TEST: SZARY MATERIAŁ BEZ WPŁYWU ŚWIATŁA =====
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");

        if (shader == null)
        {
            Debug.LogError("Nie znaleziono shadera URP Unlit!");
        }
        else
        {
            Material mat = new Material(shader);

            // Kolor szary
            mat.SetColor("_BaseColor", new Color(0.6f, 0.6f, 0.6f, 1f));

            meshRenderer.material = mat;
        }
        }

    }

    private void GenerateEdges(){
        // CONVEX HULL 3D
        triangles.Clear();
        // 1) szukanie czworościwnu ABCD
        Vector3 AMin;
        Vector3 BMax;
        (AMin, BMax) = FindFirstX();
        Vector3 CTri = FindFirstC(AMin, BMax);
        Vector3 DTri = FindFirstD(AMin, BMax, CTri);
        Vector3 interiorPoint = (AMin + BMax + CTri + DTri) / 4f;
        triangles.Add(MakeOrientedTriangle(
        AMin, BMax, CTri, interiorPoint));

        triangles.Add(MakeOrientedTriangle(
            AMin, BMax, DTri, interiorPoint));

        triangles.Add(MakeOrientedTriangle(
            AMin, CTri, DTri, interiorPoint));

        triangles.Add(MakeOrientedTriangle(
            BMax, CTri, DTri, interiorPoint));

        List<Vector3> TempPoints = new List<Vector3>(points);

        //usunięcie punktów startowych
        TempPoints.RemoveAll(p => p == AMin || p == BMax || p == CTri || p == DTri);

        while (TempPoints.Count > 0) //do odznaczenia jak czuje, że działa
        {
            //for (int i=0; i < 30; i++) // dla testów
            //{
                Vector3 CurPoint = TempPoints[0];
                TempPoints.RemoveAt(0);
                List<(Vector3 A, Vector3 B, Vector3 C)> activeTriangles = ReturnTriangles(CurPoint);
                if (activeTriangles.Count == 0) {continue;} //gdyby naprawde zdarzyl się przypadek, ze nie wyszlony ani jednego trojkata, ale mala szansa

                Dictionary<(Vector3 A, Vector3 B), int> edgeCounts = new Dictionary<(Vector3 A, Vector3 B), int>();

                foreach (var tri in activeTriangles)
                {
                    CountEdge(edgeCounts, tri.A, tri.B);
                    CountEdge(edgeCounts, tri.A, tri.C);
                    CountEdge(edgeCounts, tri.B, tri.C);
                    triangles.Remove(tri);
                }

                
                foreach (var edge in edgeCounts)
                {
                    // Krawędź występująca w dwóch widocznych
                    // trójkątach jest wewnętrzna, więc ją pomijamy.
                    if (edge.Value != 1)
                        continue;

                    Vector3 edgeA = edge.Key.A;
                    Vector3 edgeB = edge.Key.B;

                    triangles.Add(MakeOrientedTriangle(
                        edgeA,
                        edgeB,
                        CurPoint,
                        interiorPoint
                    ));
                }
        }
     
        //}
    }

    private (Vector3, Vector3)  FindFirstX(){
        //musi byc inicjalizacja jakis wartosci poczatkowych
        float minValue = float.PositiveInfinity; 
        float maxValue = float.NegativeInfinity; 

        Vector3 MinVector = points[0]; // musiały być przypisane jakiekolwiek wartosci bo program mial inaczej problem
        Vector3 MaxVector = points[0];
        foreach (Vector3 point in points)
        {
            if (point.x < minValue) 
            {
                MinVector = point;
                minValue = point.x;
            }
            if (point.x > maxValue) 
            {
                MaxVector = point;
                maxValue = point.x;
            }
        }
    return (MinVector, MaxVector); 
    }
    private Vector3 FindFirstC(Vector3 Mymin, Vector3 Mymax)
    {
        Vector3 MainVector = Mymax-Mymin;

        Vector3 MaxDistanceVector = points[0];
        float maxOdleglosc = float.NegativeInfinity;
        foreach (Vector3 point in points)
        {
            Vector3 PointVector = point-Mymin;
            Vector3 wynik = Vector3.Cross(MainVector, PointVector);
            float odleglosc = wynik.magnitude / MainVector.magnitude;

            if (odleglosc > maxOdleglosc)
            {
                maxOdleglosc = odleglosc;
                MaxDistanceVector = point;
            }


        }
        return MaxDistanceVector;
    }

    private Vector3 FindFirstD(Vector3 A, Vector3 B, Vector3 C)
    {
    Vector3 AB = B - A;
    Vector3 AC = C - A;
    Vector3 norm = Vector3.Cross(AB, AC);

    if (norm.sqrMagnitude < 1e-12f)
        throw new System.InvalidOperationException(
            "Punkty A, B, C są współliniowe."
        );

    norm.Normalize();

    float maxDistance = -1f;
    Vector3 maxDistancePoint = Vector3.zero;
    bool found = false;

    foreach (Vector3 point in points)
    {
        if (point == A || point == B || point == C)
            continue;

        float signedDistance = Vector3.Dot(norm, point - A);
        float distance = Mathf.Abs(signedDistance);

        if (distance > maxDistance)
        {
            maxDistance = distance;
            maxDistancePoint = point;
            found = true;
        }
    }

    if (!found || maxDistance < 1e-6f)
        throw new System.InvalidOperationException(
            "Nie znaleziono punktu poza płaszczyzną ABC."
        );

    return maxDistancePoint;
    }


    // 1. Nagłówek funkcji z odpowiednim typem zwracanym
    public List<(Vector3 A, Vector3 B, Vector3 C)> ReturnTriangles(Vector3 CurPoint)
    {
        List<(Vector3 A, Vector3 B, Vector3 C)> Temptriangles = new List<(Vector3 A, Vector3 B, Vector3 C)>();
        float epsilon = Mathf.Max(1e-6f, radius * 1e-5f);
        foreach (var tri in triangles)
        {
            Vector3 AB = tri.B - tri.A;
            Vector3 AC = tri.C - tri.A;
            Vector3 norm = Vector3.Cross(AB, AC);
            
            // Zabezpieczenie przed zdegenerowanym trójkątem.
            if (norm.sqrMagnitude < 1e-12f)
            {
                Debug.LogWarning("Zdegenerowany trójkąt w siatce.");
                continue;
            }

            norm.Normalize();

            
            float d = Vector3.Dot(norm, CurPoint - tri.A);
            if (d > epsilon)
            {
                Temptriangles.Add(tri);
            }
        }

        return Temptriangles;
    }

    Vector3 MinVector(Vector3 a, Vector3 b)
    {
        return CompareVectors(a, b) <= 0 ? a : b;
    }

    Vector3 MaxVector(Vector3 a, Vector3 b)
    {
        return CompareVectors(a, b) >= 0 ? a : b;
    }

    int CompareVectors(Vector3 a, Vector3 b)
    {
        int result = a.x.CompareTo(b.x);

        if (result != 0)
            return result;

        result = a.y.CompareTo(b.y);

        if (result != 0)
            return result;

        return a.z.CompareTo(b.z);
    }

    public List<(Vector3 A, Vector3 B)> ReturnDistinctEdges(
    List<(Vector3 A, Vector3 B)> EdgesBefore)
    {
    List<(Vector3 A, Vector3 B)> activeEdges =
        new List<(Vector3 A, Vector3 B)>();

    foreach (var edge in EdgesBefore)
    {
        if (!activeEdges.Contains(edge))
        {
            activeEdges.Add(edge);
        }
    }

    return activeEdges;
    }

    //Funkcja by zawsze był ten sam porządek trójkąta wpisanego w liste inaczej wychodzą błędnę obliczenia
    private (Vector3 A, Vector3 B, Vector3 C)MakeOrientedTriangle(
        Vector3 A,
        Vector3 B,
        Vector3 C,
        Vector3 interiorPoint)
{
    Vector3 normal = Vector3.Cross(B - A, C - A);

    if (normal.sqrMagnitude < 1e-12f)
    {
        throw new System.InvalidOperationException(
            "Próba utworzenia zdegenerowanego trójkąta."
        );
    }

    // Wnętrze bryły ma znajdować się po ujemnej
    // stronie płaszczyzny każdej ściany.
    if (Vector3.Dot(normal, interiorPoint - A) > 0f)
    {
        (B, C) = (C, B);
    }

    return (A, B, C);
}

private void CountEdge(
    Dictionary<(Vector3 A, Vector3 B), int> edgeCounts,
    Vector3 A,
    Vector3 B)
{
    var edge = (
        A: MinVector(A, B),
        B: MaxVector(A, B)
    );

    int count;

    if (edgeCounts.TryGetValue(edge, out count))
    {
        edgeCounts[edge] = count + 1;
    }
    else
    {
        edgeCounts.Add(edge, 1);
    }
}
    }

    
