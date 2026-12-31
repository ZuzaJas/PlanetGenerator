using UnityEngine;

public class Biome : MonoBehaviour
{
    [Header("Name")]
    [SerializeField]
    public string BiomeName = "empty";

    [Header("Temperature")]
    [Range(0f, 1f)]
    public float MinTemperature = 0f;

    [Range(0f, 1f)]
    public float MaxTemperature = 0f;

    [Header("Moisture")]
    [Range(0f, 1f)]
    public float MinMoist = 0f;

    [Range(0f, 1f)]
    public float MaxMoist = 0f;


    [Header("Terain Height")]
    [Range(0f, 5f)]
    public float TerrainHeight = 0f;

    [Header("Default Biome Color")]
    [SerializeField] public Color terrainColor = Color.green;
    [Header("Light Biome Color")]
    [SerializeField] public bool isLight = true;
    [SerializeField] public Color LightterrainColor = Color.green;
    [Header("Shadow Biome Color")]
    [SerializeField] public bool isShadow = true;
    [SerializeField] public Color ShadowterrainColor = Color.green;

}
