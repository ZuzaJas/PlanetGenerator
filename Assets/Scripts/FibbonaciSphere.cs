using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Color = UnityEngine.Color;
using Vector3 = UnityEngine.Vector3;
using Vector2 = UnityEngine.Vector2;
using System;

public class FibbonaciSphere : MonoBehaviour
{
    [Range(10, 10000)]
    public int numPoints = 100;

    [Range(1f, 200f)]
    public float radius = 1f;

    [SerializeField] protected float TerrainInfluance;
    [Header("UI")]
    [SerializeField] private NoiseGenerator noiseFunc;

    [Header("Noise Settings")]

    [Min(4)]
    [SerializeField] protected int vectorCount = 10;

    [SerializeField] private int seed = 42;


    [Header("List of Biomes")]
    [SerializeField] protected List<Biome> biomesList = new List<Biome>();

    [SerializeField]
    Biome DefaultBiome = null;

    // [FIX] Cache mesha i materiału – budowane raz, nie co klatkę.
    private Mesh cachedMesh;
    private Material cachedMaterial;

    private bool meshDirty = true;

    [ContextMenu("Generate Points")]
    private void GeneratePointsEditor()
    {
        GeneratePoints();
    }
    List<float> vektora = new List<float>();

    private List<Vector3> points = new List<Vector3>();

    private List<(Vector3 A, Vector3 B, Vector3 C)> triangles = new List<(Vector3 A, Vector3 B, Vector3 C)>();
    private List<(int A, int B, int C)> trianglesINT = new List<(int A, int B, int C)>();

    // biome list values
    List<float> TemperatureValue = new List<float>();
    private int TemperatureVectorCount =>
    Mathf.Max(1, Mathf.RoundToInt(vectorCount / 100f)); // musiałam tak zapisać, inaczej nie zadziałało
    List<float>  MoistureValue = new List<float>();
    private int MoistureVectorCount =>
    Mathf.Max(1, Mathf.RoundToInt(vectorCount / 20f));

    protected List<Color> BiomeOnPoint = new List<Color>();

    


    private void GeneratePoints()
    {
        points.Clear();
        triangles.Clear();
        trianglesINT.Clear();

        vektora.Clear();

        TemperatureValue.Clear();
        MoistureValue.Clear();

        BiomeOnPoint.Clear();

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
        //szum dla wysokości
        noiseFunc.GenerateNoise(
        vectorCount,
        seed,
        points,
        vektora,
        triangles
        );
        // szum temperatury
        noiseFunc.GenerateNoise(
        TemperatureVectorCount,
        seed,
        points,
        TemperatureValue,
        triangles
        );
        // szum wilgoci
        noiseFunc.GenerateNoise(
        MoistureVectorCount,
        seed,
        points,
        MoistureValue,
        triangles
        );
        SafeTrangleIDX();
        
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 direction = points[i].normalized;
            Biome current = FindRightBiome(i);



            float height = current.TerrainHeight * (1f - vektora[i]) * radius/TerrainInfluance;
            Color curColor = current.terrainColor;
            
            if (current.isLight && vektora[i]>=0.75f){curColor = current.LightterrainColor;}
            if (current.isShadow && vektora[i]<=0.25f){curColor = current.ShadowterrainColor;}
            BiomeOnPoint.Add(curColor);
            
            if (current==DefaultBiome){
                Debug.Log(
                $"Asset: {current.name} | " +
                $"BiomeName: '{current.BiomeName}' | " +
                $"Height: {current.TerrainHeight} | " +
                $"Temperature: {TemperatureValue[i]:F2} |" +
                $"Moist: {MoistureValue[i]:F2}"
                );
            }

            points[i] += direction * height;
        }
        
        // [FIX] Zbuduj mesh od razu po generacji – nie w OnDrawGizmos.
        meshDirty = true;
        EnsureMesh();

        // [FIX] Wymuś odświeżenie widoku sceny, żeby gizma i mesh były widoczne.
        #if UNITY_EDITOR
                UnityEditor.SceneView.RepaintAll();
        #endif
            }

        private void EnsureMesh()
        {
        if (!meshDirty) return;
        meshDirty = false;
        cachedMaterial = null; // zapewnia zmiane materiału

        if (cachedMesh == null)
            cachedMesh = new Mesh();
        else
            cachedMesh.Clear();

        var vertices      = new List<Vector3>(triangles.Count * 3);
        var meshTriangles = new List<int>(triangles.Count * 3);
        var normals       = new List<Vector3>(triangles.Count * 3);
        var uvs           = new List<Vector2>(triangles.Count * 3);
        var triangleColors = new List<Color>(triangles.Count * 3);

        for (int i = 0; i < triangles.Count; i++)
        {
            int idxA = trianglesINT[i].A; 
            int idxB = trianglesINT[i].B;
            int idxC = trianglesINT[i].C;

            Vector3 A = points[idxA];
            Vector3 B = points[idxB];
            Vector3 C = points[idxC];
            
            vertices.Add(A);
            vertices.Add(B);
            vertices.Add(C);

            triangleColors.Add(BiomeOnPoint[idxA]);
            triangleColors.Add(BiomeOnPoint[idxB]);
            triangleColors.Add(BiomeOnPoint[idxC]);

            int baseIndex = i * 3;
            meshTriangles.Add(baseIndex);
            meshTriangles.Add(baseIndex + 1);
            meshTriangles.Add(baseIndex + 2);

            Vector3 normal = Vector3.Cross(B - A, C - A).normalized;
            normals.Add(normal);
            normals.Add(normal);
            normals.Add(normal);

            uvs.Add(new Vector2(0, 0));
            uvs.Add(new Vector2(1, 0));
            uvs.Add(new Vector2(0, 1));
        }

        if (vertices.Count > 65535)
            cachedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        cachedMesh.SetVertices(vertices);
        cachedMesh.SetTriangles(meshTriangles, 0);
        cachedMesh.SetNormals(normals);
        cachedMesh.SetUVs(0, uvs);
        cachedMesh.RecalculateBounds();
        cachedMesh.SetColors(triangleColors);

        MeshFilter meshFilter = gameObject.GetComponent<MeshFilter>();
        if (meshFilter == null)
            meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = cachedMesh;   // [FIX] sharedMesh zamiast mesh

        MeshRenderer meshRenderer = gameObject.GetComponent<MeshRenderer>();
        if (meshRenderer == null)
            meshRenderer = gameObject.AddComponent<MeshRenderer>();

        // [FIX] Materiał tworzymy tylko raz, nie co klatkę.
        if (cachedMaterial == null)
        {
            Shader shader = Shader.Find("Custom/VertexColorUnlit");

            if (shader == null)
            {
                Debug.LogError("Nie znaleziono tekstury!");
            }
            else
            {
                if (cachedMaterial == null || cachedMaterial.shader != shader)
                {
                    cachedMaterial = new Material(shader);
                }

                meshRenderer.sharedMaterial = cachedMaterial;
            }
        }
        if (cachedMaterial != null)
            meshRenderer.sharedMaterial = cachedMaterial; // [FIX] sharedMaterial
    }

    private void OnDrawGizmos()
    {
        bool activeEdgestru = false; //kontrolka do przełączania
        bool activeMeshtru = true; //kontrolka do przełączania
        bool activeOrbs = false; //kontrolka do wizuzalizacji poprzez kulki
        // [FIX] Bezpieczny limit - vektora może jeszcze nie być wypełnione.
        int drawCount = Mathf.Min(points.Count, vektora.Count);


        if (activeOrbs){ //kontrolka zastosowanie
        for (int index = 0; index < drawCount; index++)
        {
            float gray = vektora[index];

            Gizmos.color = new Color(gray, gray, gray, 1f);
            
            Gizmos.DrawSphere(
                transform.position + points[index],
                0.25f
            );
            }
        }
        
        if (activeEdgestru) //kontrolka zastosowanie
        {
            //na rysowanie brzegów
            Gizmos.color = new Color(0f, 0f, 0f, 0.25f);
            for (int i = 0; i < triangles.Count; i++)
            {
                
                Vector3 A = points[trianglesINT[i].A];
                Vector3 B = points[trianglesINT[i].B];
                Vector3 C = points[trianglesINT[i].C];
                Gizmos.DrawLine(transform.position + A, transform.position + B);
                Gizmos.DrawLine(transform.position + B, transform.position + C);
                Gizmos.DrawLine(transform.position + A, transform.position + C);
            }
        }

        if (activeMeshtru) // kontrolka zastosowanie
        {
            // [FIX] Mesh buduje się tylko raz (po GeneratePoints).
            // Tutaj zwykle jest to zwykłe sprawdzenie if(!meshDirty) return;.
            EnsureMesh();
        }
    }

    private Biome FindRightBiome(int idx) {
        Biome lookout = null;
        List<Biome> BiomeNomenees = new List<Biome>();
        if (biomesList == null) {
            throw new System.Exception("Lista biomów pusta");
        }

        float moist = MoistureValue[idx];
        float temperature = TemperatureValue[idx];


        foreach (Biome element in biomesList) {
            if (element.MinMoist < moist && element.MaxMoist > moist) {
                if (element.MinTemperature < temperature && element.MaxTemperature > temperature) {
                    BiomeNomenees.Add(element);
                }
            }
            
        }
        if (BiomeNomenees.Count == 0) {
            
            return DefaultBiome;
        }
        if (BiomeNomenees.Count == 1) {
         lookout = BiomeNomenees[0];
        }
        else { // jeżeli będzie ileś nadających się biomó
            string biomeNames = string.Join(", ",
            BiomeNomenees.Select(b => b.BiomeName)
            );

            string errorMessage =
                $"Pokrywające się biomy: {biomeNames}, " +
                $"Temperatura={temperature:F2}, " +
                $"Wilgotność={moist:F2}";

            throw new System.Exception(errorMessage);
                
            
    }
        
        return lookout;
    }
    private void GenerateEdges(){
        // CONVEX HULL 3D
        triangles.Clear();
        trianglesINT.Clear();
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

    private void SafeTrangleIDX()
    {
        trianglesINT.Clear();
        foreach(var tri in triangles)
        {
            trianglesINT.Add((points.IndexOf(tri.A), points.IndexOf(tri.B), points.IndexOf(tri.C)));
        }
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
    List<(Vector3 A, Vector3 B)> activeEdgez =
        new List<(Vector3 A, Vector3 B)>();

    foreach (var edge in EdgesBefore)
    {
        if (!activeEdgez.Contains(edge))
        {
            activeEdgez.Add(edge);
        }
    }

    return activeEdgez;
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