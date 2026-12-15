using System.Collections.Generic;
using UnityEngine;

// Tipo de bloque urbano que debe generar TrackPoolManager en el siguiente ciclo
public enum UrbanChunkSpawnKind
{
    NormalEmpty,
    NormalWithPattern,
    IntersectionA,
    IntersectionB
}

// Orquesta el Object Pool de patrones de encuentro, espejo en X, ritmo de intersecciones y avisos anticipados
public class EncounterDirector : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private ProgressionConfigSO _progressionConfig;

    [Header("Level 1 Pattern Prefabs")]
    [SerializeField] private EncounterPattern[] _patternPrefabs = new EncounterPattern[4];
    [SerializeField] private int _poolInstancesPerPattern = 2;

    [Header("Pacing Configuration")]
    // Chunks iniciales vacíos al iniciar la partida (2 chunks = 100 m de calentamiento seguro)
    [SerializeField] private int _warmupEmptyChunks = 2;

    // Cantidad de chunks urbanos normales antes de inyectar una intersección
    [SerializeField] private int _normalChunksPerIntersection = 4;

    // Anticipación en chunks para disparar el aviso de intersección (2 chunks = 100 m)
    [SerializeField] private int _intersectionWarningLeadChunks = 2;

    [Header("Debug Tools")]
    // -1 = aleatorio sin repetir el mismo índice dos veces seguidas; 0..3 = fuerza ese patrón
    [SerializeField] private int _debugForcePatternIndex = -1;

    private Queue<EncounterPattern>[] _patternPools;
    private readonly List<int> _candidateIndices = new List<int>(4);
    private bool _poolsInitialized;

    private int _spawnedInitialChunksCount;
    private int _normalChunksSinceIntersection;
    private bool _nextIntersectionIsB;
    private int _lastPatternIndex = -1;
    private UrbanChunkSpawnKind? _queuedDebugIntersection;

    public int DebugForcePatternIndex
    {
        get => _debugForcePatternIndex;
        set => _debugForcePatternIndex = value;
    }

    public int TotalPooledPatternsCount { get; private set; }

    private void Awake()
    {
        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        EnsurePoolsInitialized();
    }

    // Decide si el próximo chunk urbano es zona de calentamiento, patrón aleatorio o intersección A/B
    public UrbanChunkSpawnKind DecideNextUrbanChunkKind()
    {
        EnsurePoolsInitialized();

        if (_gameManager != null && _gameManager.CurrentPhase != GamePhase.UrbanCenter)
        {
            return UrbanChunkSpawnKind.NormalEmpty;
        }

        if (_spawnedInitialChunksCount < _warmupEmptyChunks)
        {
            _spawnedInitialChunksCount++;
            return UrbanChunkSpawnKind.NormalEmpty;
        }

        if (_queuedDebugIntersection.HasValue)
        {
            UrbanChunkSpawnKind queuedKind = _queuedDebugIntersection.Value;
            _queuedDebugIntersection = null;
            _normalChunksSinceIntersection = 0;
            Debug.Log($"[EncounterDirector] Inyectando intersección encolada manualmente: {queuedKind}.");
            return queuedKind;
        }

        if (_normalChunksSinceIntersection >= _normalChunksPerIntersection)
        {
            _normalChunksSinceIntersection = 0;
            UrbanChunkSpawnKind intersectionKind = _nextIntersectionIsB
                ? UrbanChunkSpawnKind.IntersectionB
                : UrbanChunkSpawnKind.IntersectionA;
            _nextIntersectionIsB = !_nextIntersectionIsB;
            Debug.Log($"[EncounterDirector] Spawneando {intersectionKind}.");
            return intersectionKind;
        }

        _normalChunksSinceIntersection++;

        // Exactamente 2 chunks antes de spawnear la intersección, emitir el aviso anticipado de 100 m
        int chunksUntilIntersection = (_normalChunksPerIntersection - _normalChunksSinceIntersection) + 1;
        if (chunksUntilIntersection == _intersectionWarningLeadChunks)
        {
            UrbanChunkSpawnKind upcomingKind = _nextIntersectionIsB
                ? UrbanChunkSpawnKind.IntersectionB
                : UrbanChunkSpawnKind.IntersectionA;
            EmitIntersectionWarning(upcomingKind);
        }

        return UrbanChunkSpawnKind.NormalWithPattern;
    }

    // Extrae un patrón del pool, lo reinicia con espejo X aleatorio y lo adjunta al chunk urbano
    public EncounterPattern AttachPatternToChunk(TrackChunk chunk)
    {
        EnsurePoolsInitialized();

        if (chunk == null || _patternPools == null || _patternPools.Length == 0)
        {
            return null;
        }

        if (_gameManager != null && _gameManager.CurrentPhase != GamePhase.UrbanCenter)
        {
            return null;
        }

        int patternIndex = SelectNextPatternIndex();
        if (patternIndex < 0)
        {
            return null;
        }

        EncounterPattern pattern = _patternPools[patternIndex].Dequeue();
        bool mirrorX = Random.value > 0.5f;

        pattern.transform.SetParent(chunk.transform, false);
        pattern.transform.localPosition = Vector3.zero;
        pattern.transform.localRotation = Quaternion.identity;
        pattern.transform.localScale = Vector3.one;
        pattern.PreparePattern(mirrorX);

        chunk.AttachedPattern = pattern;
        _lastPatternIndex = patternIndex;

        Debug.Log($"[EncounterDirector] Patrón #{patternIndex} ('{pattern.name}') adjunto a '{chunk.name}' (mirrorX={mirrorX}).");
        return pattern;
    }

    // Desactiva y devuelve al pool el patrón adjunto a un chunk al reciclarse
    public void ReleasePattern(TrackChunk chunk)
    {
        if (chunk == null || chunk.AttachedPattern == null)
        {
            return;
        }

        EncounterPattern pattern = chunk.AttachedPattern;
        chunk.AttachedPattern = null;

        pattern.DeactivatePattern();
        pattern.transform.SetParent(transform, false);
        pattern.transform.localPosition = Vector3.zero;
        pattern.transform.localRotation = Quaternion.identity;
        pattern.transform.localScale = Vector3.one;

        int index = pattern.PoolPatternIndex;
        if (_patternPools != null && index >= 0 && index < _patternPools.Length)
        {
            _patternPools[index].Enqueue(pattern);
        }
    }

    // Encola Intersección A para el siguiente chunk urbano (herramienta de testeo rápido)
    [ContextMenu("Debug: Queue Intersection A")]
    public void QueueIntersectionA()
    {
        _queuedDebugIntersection = UrbanChunkSpawnKind.IntersectionA;
        EmitIntersectionWarning(UrbanChunkSpawnKind.IntersectionA);
    }

    // Encola Intersección B para el siguiente chunk urbano (herramienta de testeo rápido)
    [ContextMenu("Debug: Queue Intersection B")]
    public void QueueIntersectionB()
    {
        _queuedDebugIntersection = UrbanChunkSpawnKind.IntersectionB;
        EmitIntersectionWarning(UrbanChunkSpawnKind.IntersectionB);
    }

    private void EnsurePoolsInitialized()
    {
        if (_poolsInitialized)
        {
            return;
        }

        _poolsInitialized = true;
        TotalPooledPatternsCount = 0;

        if (_patternPrefabs == null || _patternPrefabs.Length == 0)
        {
            _patternPools = new Queue<EncounterPattern>[0];
            return;
        }

        int countPerPattern = Mathf.Max(1, _poolInstancesPerPattern);
        _patternPools = new Queue<EncounterPattern>[_patternPrefabs.Length];

        for (int i = 0; i < _patternPrefabs.Length; i++)
        {
            _patternPools[i] = new Queue<EncounterPattern>(countPerPattern);
            EncounterPattern prefab = _patternPrefabs[i];
            if (prefab == null)
            {
                continue;
            }

            for (int j = 0; j < countPerPattern; j++)
            {
                EncounterPattern instance = Instantiate(prefab, transform);
                instance.name = $"{prefab.name}_Pool_{j}";
                instance.PoolPatternIndex = i;
                instance.DeactivatePattern();
                _patternPools[i].Enqueue(instance);
                TotalPooledPatternsCount++;
            }
        }
    }

    private int SelectNextPatternIndex()
    {
        if (_debugForcePatternIndex >= 0 && _debugForcePatternIndex < _patternPools.Length)
        {
            if (_patternPools[_debugForcePatternIndex].Count > 0)
            {
                return _debugForcePatternIndex;
            }

            Debug.LogWarning($"[EncounterDirector] Patrón forzado #{_debugForcePatternIndex} sin instancias libres en el pool en este frame.");
            return -1;
        }

        _candidateIndices.Clear();
        for (int i = 0; i < _patternPools.Length; i++)
        {
            if (i != _lastPatternIndex && _patternPools[i].Count > 0)
            {
                _candidateIndices.Add(i);
            }
        }

        if (_candidateIndices.Count > 0)
        {
            return _candidateIndices[Random.Range(0, _candidateIndices.Count)];
        }

        // Respaldo solo si únicamente queda disponible el último índice usado
        if (_lastPatternIndex >= 0 && _lastPatternIndex < _patternPools.Length && _patternPools[_lastPatternIndex].Count > 0)
        {
            return _lastPatternIndex;
        }

        return -1;
    }

    private void EmitIntersectionWarning(UrbanChunkSpawnKind upcomingKind)
    {
        float chunkLength = _progressionConfig != null ? _progressionConfig.ChunkLength : 50f;
        float warningDistance = _intersectionWarningLeadChunks * chunkLength;
        string intersectionLabel = upcomingKind == UrbanChunkSpawnKind.IntersectionB
            ? "Intersección B (Marcha/Peatones + Tráfico Cruzado)"
            : "Intersección A (Cruce de Camiones Altos)";

        Debug.Log($"[EncounterDirector] AVISO ANTICIPADO ({warningDistance:F0} m): se aproxima {intersectionLabel}.");
        _gameManager?.TriggerIntersectionWarning(warningDistance);
    }
}
