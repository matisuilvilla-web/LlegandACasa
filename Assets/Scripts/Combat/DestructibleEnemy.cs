using System;
using UnityEngine;

// Enemigo destructible por proyectiles del jugador, reciclable en Object Pool
public class DestructibleEnemy : MonoBehaviour, IDestructibleTarget, IPoolableEntity
{
    [Header("Reward Configuration")]
    // Referencia opcional al ScriptableObject de combate para leer la recompensa base
    [SerializeField] private CombatConfigSO _combatConfig;

    // Si es true y _combatConfig está asignado, usa DefaultMotochorroKillReward en lugar de _killReward
    [SerializeField] private bool _useCombatConfigReward;

    // Recompensa en CLP otorgada al neutralizar este enemigo (0 si no entrega dinero)
    [SerializeField] private int _killReward = 2000;

    [Header("Scene References")]
    [SerializeField] private GameManager _gameManager;

    private HazardEntity _hazardEntity;
    private bool _isNeutralized;
    private bool _hasCachedInitialState;
    private Vector3 _initialLocalPosition;
    private Quaternion _initialLocalRotation;
    private Vector3 _initialLocalScale;
    private Collider[] _colliders;

    // Evento desacoplado emitido al neutralizar a este enemigo
    public event Action<DestructibleEnemy> OnEnemyNeutralized;

    // Recompensa efectiva en CLP que otorga al ser neutralizado
    public int KillReward => _useCombatConfigReward && _combatConfig != null
        ? _combatConfig.DefaultMotochorroKillReward
        : _killReward;

    // Indica si el enemigo ya fue neutralizado en el ciclo actual
    public bool IsNeutralized => _isNeutralized;

    private void Awake()
    {
        CacheInitialStateIfNeeded();
        _hazardEntity = GetComponent<HazardEntity>();

        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }
    }

    private void OnEnable()
    {
        if (_hazardEntity != null)
        {
            _hazardEntity.OnNeutralized += HandleHazardNeutralized;
        }
    }

    private void OnDisable()
    {
        if (_hazardEntity != null)
        {
            _hazardEntity.OnNeutralized -= HandleHazardNeutralized;
        }
    }

    // Neutraliza la entidad sin Destroy, suma la recompensa configurada y registra el evento
    public void Neutralize()
    {
        if (_isNeutralized)
        {
            return;
        }

        _isNeutralized = true;

        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        int reward = KillReward;
        if (reward > 0)
        {
            _gameManager?.AddMoney(reward);
        }

        Debug.Log($"[DestructibleEnemy] '{name}' neutralizado por proyectil. Recompensa: +${reward} CLP.");
        OnEnemyNeutralized?.Invoke(this);
        gameObject.SetActive(false);
    }

    // Restablece el estado de neutralización, transformación local y colliders al reciclarse
    public void ResetEntity()
    {
        CacheInitialStateIfNeeded();

        _isNeutralized = false;
        transform.localPosition = _initialLocalPosition;
        transform.localRotation = _initialLocalRotation;
        transform.localScale = _initialLocalScale;
        gameObject.SetActive(true);

        if (_colliders != null)
        {
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = true;
                }
            }
        }
    }

    private void HandleHazardNeutralized(HazardEntity hazard)
    {
        // Garantiza recompensa y log aunque HazardEntity aparezca antes en el orden de componentes
        Neutralize();
    }

    private void CacheInitialStateIfNeeded()
    {
        if (_hasCachedInitialState)
        {
            return;
        }

        _initialLocalPosition = transform.localPosition;
        _initialLocalRotation = transform.localRotation;
        _initialLocalScale = transform.localScale;
        _colliders = GetComponentsInChildren<Collider>(true);
        _hasCachedInitialState = true;
    }
}
