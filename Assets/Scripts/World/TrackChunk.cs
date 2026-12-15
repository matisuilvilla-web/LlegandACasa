using UnityEngine;

// Representa un bloque modular de pista desplazable en el Object Pool
public class TrackChunk : MonoBehaviour
{
    [SerializeField] private GamePhase _chunkPhase = GamePhase.UrbanCenter;
    [SerializeField] private float _chunkLength = 50f;
    [SerializeField] private bool _isIntersectionChunk;

    private IPoolableEntity[] _internalPoolableEntities;
    private bool _isCached;

    public GamePhase ChunkPhase => _chunkPhase;
    public float ChunkLength => _chunkLength;
    public bool IsIntersectionChunk => _isIntersectionChunk;

    // Patrón de encuentro adjunto temporalmente a este chunk (solo en chunks urbanos normales)
    public EncounterPattern AttachedPattern { get; set; }

    private void Awake()
    {
        CacheInternalEntitiesIfNeeded();
    }

    // Restablece todas las entidades reciclables internas del chunk (ej. tráfico cruzado y billetes en intersecciones)
    public void ResetChunkEntities()
    {
        CacheInternalEntitiesIfNeeded();

        if (_internalPoolableEntities == null)
        {
            return;
        }

        for (int i = 0; i < _internalPoolableEntities.Length; i++)
        {
            _internalPoolableEntities[i]?.ResetEntity();
        }
    }

    private void CacheInternalEntitiesIfNeeded()
    {
        if (_isCached)
        {
            return;
        }

        _internalPoolableEntities = GetComponentsInChildren<IPoolableEntity>(true);
        _isCached = true;
    }
}
