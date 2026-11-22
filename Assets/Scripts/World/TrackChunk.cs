using UnityEngine;

// Representa un bloque modular de pista desplazable en el Object Pool
public class TrackChunk : MonoBehaviour
{
    [SerializeField] private GamePhase _chunkPhase = GamePhase.UrbanCenter;
    [SerializeField] private float _chunkLength = 50f;

    public GamePhase ChunkPhase => _chunkPhase;
    public float ChunkLength => _chunkLength;
}
