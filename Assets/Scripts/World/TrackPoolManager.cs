using System.Collections.Generic;
using UnityEngine;

// Gestiona el Object Pool de bloques de pista modulares y su desplazamiento hacia -Z
public class TrackPoolManager : MonoBehaviour
{
    [SerializeField] private ProgressionConfigSO _progressionConfig;
    [SerializeField] private WorldSpeedController _worldSpeedController;
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private EncounterDirector _encounterDirector;
    [SerializeField] private TrackChunk _urbanChunkPrefab;
    [SerializeField] private TrackChunk _urbanIntersectionAPrefab;
    [SerializeField] private TrackChunk _urbanIntersectionBPrefab;
    [SerializeField] private TrackChunk _residentialChunkPrefab;
    [SerializeField] private int _intersectionPoolSizePerType = 2;

    private readonly Queue<TrackChunk> _urbanPool = new Queue<TrackChunk>();
    private readonly Queue<TrackChunk> _intersectionAPool = new Queue<TrackChunk>();
    private readonly Queue<TrackChunk> _intersectionBPool = new Queue<TrackChunk>();
    private readonly Queue<TrackChunk> _residentialPool = new Queue<TrackChunk>();
    private readonly Dictionary<TrackChunk, Queue<TrackChunk>> _chunkOriginPools = new Dictionary<TrackChunk, Queue<TrackChunk>>();
    private readonly List<TrackChunk> _activeChunks = new List<TrackChunk>();

    private void Awake()
    {
        if (_worldSpeedController == null)
        {
            _worldSpeedController = FindFirstObjectByType<WorldSpeedController>();
        }

        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        if (_encounterDirector == null)
        {
            _encounterDirector = FindFirstObjectByType<EncounterDirector>();
        }

        PrewarmPools();
    }

    private void Start()
    {
        InitializeTrack();
    }

    private void Update()
    {
        if (_activeChunks.Count == 0)
        {
            return;
        }

        float speed = _worldSpeedController != null ? _worldSpeedController.CurrentWorldSpeed : 0f;
        float deltaZ = speed * Time.deltaTime;

        for (int i = 0; i < _activeChunks.Count; i++)
        {
            _activeChunks[i].transform.Translate(0f, 0f, -deltaZ, Space.World);
        }

        RecycleOutOfBoundsChunks();
    }

    // Pre-instancia los bloques de ambos biomas e intersecciones para evitar Instantiate/Destroy en runtime
    private void PrewarmPools()
    {
        int activeCount = GetActiveChunksCount();
        int poolSizePerType = Mathf.Max(activeCount + 2, 6);
        int intersectionPoolSize = Mathf.Max(1, _intersectionPoolSizePerType);

        FillPool(_urbanChunkPrefab, _urbanPool, poolSizePerType);
        FillPool(_urbanIntersectionAPrefab, _intersectionAPool, intersectionPoolSize);
        FillPool(_urbanIntersectionBPrefab, _intersectionBPool, intersectionPoolSize);
        FillPool(_residentialChunkPrefab, _residentialPool, poolSizePerType);
    }

    private void FillPool(TrackChunk prefab, Queue<TrackChunk> pool, int count)
    {
        if (prefab == null)
        {
            return;
        }

        for (int i = 0; i < count; i++)
        {
            TrackChunk instance = Instantiate(prefab, transform);
            instance.name = $"{prefab.name}_Pool_{i}";
            instance.gameObject.SetActive(false);
            pool.Enqueue(instance);
            _chunkOriginPools[instance] = pool;
        }
    }

    // Coloca los bloques iniciales consecutivos desde Z = 0 hacia +Z
    private void InitializeTrack()
    {
        int activeCount = GetActiveChunksCount();
        float chunkLength = GetChunkLength();
        GamePhase initialPhase = _gameManager != null ? _gameManager.CurrentPhase : GamePhase.UrbanCenter;

        for (int i = 0; i < activeCount; i++)
        {
            float spawnZ = i * chunkLength;
            TrackChunk chunk = SpawnChunkFromPool(initialPhase, spawnZ);
            if (chunk != null)
            {
                _activeChunks.Add(chunk);
            }
        }
    }

    private void RecycleOutOfBoundsChunks()
    {
        float chunkLength = GetChunkLength();

        for (int i = _activeChunks.Count - 1; i >= 0; i--)
        {
            TrackChunk chunk = _activeChunks[i];
            if (chunk.transform.position.z <= -chunkLength)
            {
                float maxZ = GetMaxActiveZ();
                _activeChunks.RemoveAt(i);
                ReturnChunkToPool(chunk);

                GamePhase targetPhase = _gameManager != null ? _gameManager.CurrentPhase : GamePhase.UrbanCenter;
                TrackChunk recycled = SpawnChunkFromPool(targetPhase, maxZ + chunkLength);
                if (recycled != null)
                {
                    _activeChunks.Add(recycled);
                }
            }
        }
    }

    private TrackChunk SpawnChunkFromPool(GamePhase phase, float zPosition)
    {
        if (phase == GamePhase.ResidentialCondos)
        {
            return ActivateChunkFromPool(_residentialPool, zPosition, false);
        }

        UrbanChunkSpawnKind spawnKind = _encounterDirector != null
            ? _encounterDirector.DecideNextUrbanChunkKind()
            : UrbanChunkSpawnKind.NormalEmpty;

        switch (spawnKind)
        {
            case UrbanChunkSpawnKind.IntersectionA:
                if (_intersectionAPool.Count > 0)
                {
                    return ActivateChunkFromPool(_intersectionAPool, zPosition, false);
                }
                return ActivateChunkFromPool(_urbanPool, zPosition, false);

            case UrbanChunkSpawnKind.IntersectionB:
                if (_intersectionBPool.Count > 0)
                {
                    return ActivateChunkFromPool(_intersectionBPool, zPosition, false);
                }
                return ActivateChunkFromPool(_urbanPool, zPosition, false);

            case UrbanChunkSpawnKind.NormalWithPattern:
                return ActivateChunkFromPool(_urbanPool, zPosition, true);

            default:
                return ActivateChunkFromPool(_urbanPool, zPosition, false);
        }
    }

    private TrackChunk ActivateChunkFromPool(Queue<TrackChunk> pool, float zPosition, bool attachPattern)
    {
        if (pool == null || pool.Count == 0)
        {
            return null;
        }

        TrackChunk chunk = pool.Dequeue();
        chunk.transform.position = new Vector3(0f, 0f, zPosition);

        if (chunk.IsIntersectionChunk)
        {
            chunk.ResetChunkEntities();
        }
        else if (attachPattern && _encounterDirector != null)
        {
            _encounterDirector.AttachPatternToChunk(chunk);
        }

        chunk.gameObject.SetActive(true);
        return chunk;
    }

    private void ReturnChunkToPool(TrackChunk chunk)
    {
        if (chunk == null)
        {
            return;
        }

        if (chunk.AttachedPattern != null)
        {
            _encounterDirector?.ReleasePattern(chunk);
        }

        chunk.gameObject.SetActive(false);

        if (_chunkOriginPools.TryGetValue(chunk, out Queue<TrackChunk> originPool))
        {
            originPool.Enqueue(chunk);
            return;
        }

        if (chunk.ChunkPhase == GamePhase.ResidentialCondos)
        {
            _residentialPool.Enqueue(chunk);
        }
        else
        {
            _urbanPool.Enqueue(chunk);
        }
    }

    private float GetMaxActiveZ()
    {
        float maxZ = float.MinValue;
        for (int i = 0; i < _activeChunks.Count; i++)
        {
            float z = _activeChunks[i].transform.position.z;
            if (z > maxZ)
            {
                maxZ = z;
            }
        }

        return maxZ == float.MinValue ? 0f : maxZ;
    }

    private float GetChunkLength()
    {
        return _progressionConfig != null ? _progressionConfig.ChunkLength : 50f;
    }

    private int GetActiveChunksCount()
    {
        return _progressionConfig != null ? _progressionConfig.ActiveChunksCount : 4;
    }
}
