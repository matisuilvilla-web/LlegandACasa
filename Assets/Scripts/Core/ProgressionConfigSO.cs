using UnityEngine;
using UnityEngine.Serialization;

// Configuración de umbrales de puntaje y parámetros de la pista modular
[CreateAssetMenu(fileName = "ProgressionConfig", menuName = "LlegandoACasa/ProgressionConfig")]
public class ProgressionConfigSO : ScriptableObject
{
    [Header("Score Thresholds")]
    // Puntaje requerido para pasar a Condominios Residenciales (Fase 2)
    [FormerlySerializedAs("residentialThreshold")]
    [SerializeField] private int _residentialThreshold = 1500;

    // Puntaje requerido para alcanzar la victoria
    [FormerlySerializedAs("victoryThreshold")]
    [SerializeField] private int _victoryThreshold = 3500;

    [Header("Track Pooling Configuration")]
    // Largo en metros (eje Z) de cada bloque modular de pista
    [FormerlySerializedAs("chunkLength")]
    [SerializeField] private float _chunkLength = 50f;

    // Cantidad de bloques activos simultáneamente en escena
    [FormerlySerializedAs("activeChunksCount")]
    [SerializeField] private int _activeChunksCount = 4;

    public int ResidentialThreshold => _residentialThreshold;
    public int VictoryThreshold => _victoryThreshold;
    public float ChunkLength => _chunkLength;
    public int ActiveChunksCount => _activeChunksCount;
}
