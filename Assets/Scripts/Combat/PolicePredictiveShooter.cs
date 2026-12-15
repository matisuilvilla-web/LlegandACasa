using System.Collections.Generic;
using UnityEngine;

// Controla la alerta táctica de peligro y disparo predictivo diagonal del Carabinero usando un pool interno sin Instantiate/Destroy en runtime
public class PolicePredictiveShooter : MonoBehaviour, IPoolableEntity
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private enum ShooterState
    {
        Idle,
        Aiming,
        Fired,
        Cancelled
    }

    [Header("Projectile & Visuals")]
    [SerializeField] private EnemyProjectile _projectilePrefab;
    // Duración del breve destello de fogonazo en el origen del disparo (sin revelar trayectoria)
    [SerializeField] private float _muzzleFlashDuration = 0.12f;

    [Header("Predictive Shot Configuration")]
    // Distancia en Z desde el jugador a la que el Carabinero activa la sirena y la alerta táctica
    [SerializeField] private float _triggerDistanceZ = 42f;
    // Tiempo tenso de advertencia táctica antes de soltar el proyectil predictivo (0.35 s - 0.40 s)
    [SerializeField] private float _aimDuration = 0.35f;
    // Velocidad extra hacia -Z sumada a WorldSpeedController.CurrentWorldSpeed (m/s)
    [SerializeField] private float _projectileExtraSpeed = 12f;
    // Umbral mínimo en X para aplicar offset lateral de origen que genere ángulo diagonal esquivable con freno S
    [SerializeField] private float _sameLaneThresholdX = 0.5f;
    // Desplazamiento lateral de origen (±1.6 m) cuando el jugador está alineado con la patrulla
    [SerializeField] private float _sameLaneOriginOffsetX = 1.6f;
    // Posición relativa inicial del disparo respecto a la patrulla
    [SerializeField] private Vector3 _muzzleOffset = new Vector3(0f, 0.85f, -1.4f);
    // Cantidad de proyectiles pre-instanciados en el pool interno
    [SerializeField] private int _poolSize = 2;

    private readonly Queue<EnemyProjectile> _availableProjectiles = new Queue<EnemyProjectile>();
    private readonly List<EnemyProjectile> _allPooledProjectiles = new List<EnemyProjectile>();

    private Transform _poolContainer;
    private bool _poolInitialized;

    private GameManager _gameManager;
    private WorldSpeedController _worldSpeedController;
    private AudioManager _audioManager;
    private PlayerController _playerController;
    private DestructibleEnemy _destructibleEnemy;
    private HazardEntity _hazardEntity;

    private ShooterState _state = ShooterState.Idle;
    private float _aimElapsed;
    private float _lockedTargetX;
    private float _appliedOriginOffsetX;

    private GameObject _muzzleFlashObject;
    private float _muzzleFlashTimer;

    public bool IsAiming => _state == ShooterState.Aiming;
    public bool HasFired => _state == ShooterState.Fired;
    public float LockedTargetX => _lockedTargetX;
    public float TriggerDistanceZ => _triggerDistanceZ;
    public float AimDuration => _aimDuration;
    public int AvailableProjectilesCount => _availableProjectiles.Count;
    public EnemyProjectile LastFiredProjectile { get; private set; }

    private void Awake()
    {
        ResolveReferences();
        DisableAnyLegacyLineRenderers();
        EnsurePoolInitialized();
        EnsureMuzzleFlashInitialized();
        HideMuzzleFlash();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (_destructibleEnemy != null)
        {
            _destructibleEnemy.OnEnemyNeutralized += HandleEnemyNeutralized;
        }

        if (_hazardEntity != null)
        {
            _hazardEntity.OnNeutralized += HandleHazardNeutralized;
        }
    }

    private void OnDisable()
    {
        if (_destructibleEnemy != null)
        {
            _destructibleEnemy.OnEnemyNeutralized -= HandleEnemyNeutralized;
        }

        if (_hazardEntity != null)
        {
            _hazardEntity.OnNeutralized -= HandleHazardNeutralized;
        }

        // Si el Carabinero se desactiva mientras apunta, cancela inmediatamente el disparo pendiente
        if (_state == ShooterState.Aiming)
        {
            _state = ShooterState.Cancelled;
        }

        HideMuzzleFlash();
    }

    private void OnDestroy()
    {
        if (_poolContainer != null)
        {
            Destroy(_poolContainer.gameObject);
        }
    }

    private void Update()
    {
        UpdateMuzzleFlash(Time.deltaTime);

        if (_state == ShooterState.Fired || _state == ShooterState.Cancelled)
        {
            return;
        }

        if (_gameManager != null && (_gameManager.IsInMainMenu || _gameManager.IsPaused || _gameManager.IsGameOver))
        {
            return;
        }

        if (IsNeutralizedOrKnockedBack())
        {
            CancelAim();
            return;
        }

        if (_state == ShooterState.Idle)
        {
            float currentZ = transform.position.z;
            if (currentZ <= _triggerDistanceZ && currentZ > 2f)
            {
                BeginAiming();
            }

            return;
        }

        if (_state == ShooterState.Aiming)
        {
            _aimElapsed += Time.deltaTime;

            if (_aimElapsed >= Mathf.Max(0.01f, _aimDuration))
            {
                FirePredictiveShot();
            }
        }
    }

    // Restablece el estado del tirador, oculta el destello y devuelve cualquier proyectil activo al pool
    public void ResetEntity()
    {
        ResolveReferences();
        DisableAnyLegacyLineRenderers();
        EnsurePoolInitialized();
        HideMuzzleFlash();
        ReturnAllProjectilesToPool();

        _state = ShooterState.Idle;
        _aimElapsed = 0f;
        _lockedTargetX = 0f;
        _appliedOriginOffsetX = 0f;
        LastFiredProjectile = null;
    }

    private void BeginAiming()
    {
        ResolveReferences();
        EnsurePoolInitialized();

        float warningDuration = Mathf.Max(0.05f, _aimDuration);
        _audioManager?.PlayPoliceSiren();
        _gameManager?.TriggerPoliceDangerWarning(warningDuration);

        _lockedTargetX = _playerController != null ? _playerController.transform.position.x : 0f;
        float baseStartX = transform.position.x + _muzzleOffset.x;

        // Si el jugador está alineado en el mismo carril, desplaza el origen ±1.6 m para generar ángulo diagonal esquivable con freno S
        if (Mathf.Abs(_lockedTargetX - baseStartX) < _sameLaneThresholdX)
        {
            float offsetSign = transform.position.x >= 0f ? -1f : 1f;
            _appliedOriginOffsetX = offsetSign * _sameLaneOriginOffsetX;
        }
        else
        {
            _appliedOriginOffsetX = 0f;
        }

        _aimElapsed = 0f;
        _state = ShooterState.Aiming;

        Debug.Log($"[PolicePredictiveShooter] '{name}' detectó a JugadorPepito en Z={transform.position.z:F1} m -> Sirena + alerta táctica ({warningDuration:F2} s) hacia targetX={_lockedTargetX:F2} (offsetX={_appliedOriginOffsetX:F2}).");
    }

    private void FirePredictiveShot()
    {
        if (IsNeutralizedOrKnockedBack() || !gameObject.activeInHierarchy)
        {
            _state = ShooterState.Cancelled;
            return;
        }

        _state = ShooterState.Fired;

        Vector3 startPos = GetMuzzleWorldPosition();
        float startZ = startPos.z;
        if (startZ <= 0.5f)
        {
            return;
        }

        float baseWorldSpeed = _worldSpeedController != null && _worldSpeedController.CurrentBaseWorldSpeed > 0f
            ? _worldSpeedController.CurrentBaseWorldSpeed
            : 20f;

        float tNormal = Mathf.Max(0.05f, startZ / (baseWorldSpeed + _projectileExtraSpeed));
        float vx = (_lockedTargetX - startPos.x) / tNormal;

        if (_availableProjectiles.Count == 0)
        {
            Debug.LogWarning($"[PolicePredictiveShooter] '{name}' no tiene proyectiles disponibles en su pool interno.");
            return;
        }

        EnemyProjectile projectile = _availableProjectiles.Dequeue();
        projectile.Launch(startPos, vx, _projectileExtraSpeed, _worldSpeedController, ReturnProjectileToPool);
        LastFiredProjectile = projectile;
        TriggerMuzzleFlash(startPos);

        Debug.Log($"[PolicePredictiveShooter] '{name}' disparó proyectil predictivo desde {startPos} hacia targetX={_lockedTargetX:F2} (vx={vx:F2} m/s, tNormal={tNormal:F2} s).");
    }

    private void CancelAim()
    {
        _state = ShooterState.Cancelled;
        HideMuzzleFlash();
    }

    private void HandleEnemyNeutralized(DestructibleEnemy enemy)
    {
        _audioManager?.StopPoliceSiren();

        if (_state == ShooterState.Aiming || _state == ShooterState.Idle)
        {
            CancelAim();
        }
    }

    private void HandleHazardNeutralized(HazardEntity hazard)
    {
        _audioManager?.StopPoliceSiren();

        if (_state == ShooterState.Aiming || _state == ShooterState.Idle)
        {
            CancelAim();
        }
    }

    private bool IsNeutralizedOrKnockedBack()
    {
        if (_destructibleEnemy != null && _destructibleEnemy.IsNeutralized)
        {
            return true;
        }

        if (_hazardEntity != null && _hazardEntity.IsKnockedBack)
        {
            return true;
        }

        return false;
    }

    private Vector3 GetMuzzleWorldPosition()
    {
        Vector3 worldPos = transform.position + _muzzleOffset;
        worldPos.x += _appliedOriginOffsetX;
        return worldPos;
    }

    private void DisableAnyLegacyLineRenderers()
    {
        LineRenderer[] renderers = GetComponentsInChildren<LineRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = false;
            }
        }
    }

    private void EnsureMuzzleFlashInitialized()
    {
        if (_muzzleFlashObject != null)
        {
            return;
        }

        _muzzleFlashObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _muzzleFlashObject.name = "MuzzleFlash";
        _muzzleFlashObject.transform.SetParent(transform, false);
        _muzzleFlashObject.transform.localScale = Vector3.one * 0.42f;

        Collider flashCollider = _muzzleFlashObject.GetComponent<Collider>();
        if (flashCollider != null)
        {
            Destroy(flashCollider);
        }

        Renderer flashRenderer = _muzzleFlashObject.GetComponent<Renderer>();
        if (flashRenderer != null)
        {
            // Reutiliza el material URP del proyectil si existe para garantizar compatibilidad de shader
            Renderer projectileRenderer = _projectilePrefab != null
                ? _projectilePrefab.GetComponentInChildren<Renderer>(true)
                : null;
            if (projectileRenderer != null && projectileRenderer.sharedMaterial != null)
            {
                flashRenderer.sharedMaterial = projectileRenderer.sharedMaterial;
            }

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            flashRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(1f, 0.78f, 0.22f, 1f));
            block.SetColor(EmissionColorId, new Color(4.2f, 2.2f, 0.45f, 1f));
            flashRenderer.SetPropertyBlock(block);
            flashRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flashRenderer.receiveShadows = false;
        }

        _muzzleFlashObject.SetActive(false);
    }

    private void TriggerMuzzleFlash(Vector3 worldPos)
    {
        EnsureMuzzleFlashInitialized();
        if (_muzzleFlashObject == null)
        {
            return;
        }

        _muzzleFlashTimer = Mathf.Max(0.04f, _muzzleFlashDuration);
        _muzzleFlashObject.transform.position = worldPos;
        _muzzleFlashObject.transform.localScale = Vector3.one * 0.48f;
        _muzzleFlashObject.SetActive(true);
    }

    private void UpdateMuzzleFlash(float deltaTime)
    {
        if (_muzzleFlashTimer <= 0f || _muzzleFlashObject == null)
        {
            return;
        }

        _muzzleFlashTimer -= deltaTime;
        if (_muzzleFlashTimer <= 0f)
        {
            HideMuzzleFlash();
            return;
        }

        float normalized = Mathf.Clamp01(_muzzleFlashTimer / Mathf.Max(0.04f, _muzzleFlashDuration));
        float scale = Mathf.Lerp(0.12f, 0.48f, normalized);
        _muzzleFlashObject.transform.localScale = Vector3.one * scale;
    }

    private void HideMuzzleFlash()
    {
        _muzzleFlashTimer = 0f;
        if (_muzzleFlashObject != null && _muzzleFlashObject.activeSelf)
        {
            _muzzleFlashObject.SetActive(false);
        }
    }

    private void ResolveReferences()
    {
        if (_destructibleEnemy == null)
        {
            _destructibleEnemy = GetComponent<DestructibleEnemy>();
        }

        if (_hazardEntity == null)
        {
            _hazardEntity = GetComponent<HazardEntity>();
        }

        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        if (_worldSpeedController == null)
        {
            _worldSpeedController = FindFirstObjectByType<WorldSpeedController>();
        }

        if (_audioManager == null)
        {
            _audioManager = FindFirstObjectByType<AudioManager>();
        }

        if (_playerController == null)
        {
            _playerController = FindFirstObjectByType<PlayerController>();
        }
    }

    private void EnsurePoolInitialized()
    {
        if (_poolInitialized || _projectilePrefab == null)
        {
            return;
        }

        _poolInitialized = true;
        int count = Mathf.Max(1, _poolSize);

        GameObject containerObj = new GameObject($"EnemyProjectilePool_{name}_{GetInstanceID()}");
        _poolContainer = containerObj.transform;

        for (int i = 0; i < count; i++)
        {
            EnemyProjectile instance = Instantiate(_projectilePrefab, _poolContainer);
            instance.name = $"{_projectilePrefab.name}_Pool_{i}";
            instance.gameObject.SetActive(false);
            _allPooledProjectiles.Add(instance);
            _availableProjectiles.Enqueue(instance);
        }
    }

    private void ReturnProjectileToPool(EnemyProjectile projectile)
    {
        if (projectile == null)
        {
            return;
        }

        if (!_availableProjectiles.Contains(projectile))
        {
            _availableProjectiles.Enqueue(projectile);
        }
    }

    private void ReturnAllProjectilesToPool()
    {
        for (int i = 0; i < _allPooledProjectiles.Count; i++)
        {
            EnemyProjectile projectile = _allPooledProjectiles[i];
            if (projectile != null)
            {
                projectile.ForceReturnToPool();
                if (!_availableProjectiles.Contains(projectile))
                {
                    _availableProjectiles.Enqueue(projectile);
                }
            }
        }
    }
}
