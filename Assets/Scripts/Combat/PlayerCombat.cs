using System;
using System.Collections.Generic;
using UnityEngine;

// Gestiona el disparo de despeje del jugador mediante un Object Pool interno y control de cooldown
public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private PlayerConfigSO _playerConfig;
    [SerializeField] private CombatConfigSO _combatConfig;
    [SerializeField] private PlayerController _playerController;
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private PlayerProjectile _projectilePrefab;
    [SerializeField] private Vector3 _muzzleOffset = new Vector3(0f, 0.9f, 2.2f);

    private readonly Queue<PlayerProjectile> _projectilePool = new Queue<PlayerProjectile>();
    private Transform _poolContainer;
    private float _ammoRechargeTimer;

    // Munición actual disponible en el cargador
    public int CurrentAmmo { get; private set; }

    // Capacidad máxima del cargador según CombatConfigSO
    public int MaxAmmo => _combatConfig != null && _combatConfig.MaxAmmo > 0 ? _combatConfig.MaxAmmo : 4;

    // Intervalo de recarga pasiva (segundos por bala) según CombatConfigSO
    public float AmmoRechargeInterval => _combatConfig != null && _combatConfig.AmmoRechargeInterval > 0f
        ? _combatConfig.AmmoRechargeInterval
        : 3.5f;

    // Progreso normalizado (0..1) hacia la siguiente bala recargada pasivamente
    public float AmmoRechargeProgress => CurrentAmmo >= MaxAmmo
        ? 1f
        : Mathf.Clamp01(_ammoRechargeTimer / Mathf.Max(0.01f, AmmoRechargeInterval));

    // Tiempo restante de enfriamiento del disparo en segundos
    public float ShootCooldownRemaining { get; private set; }

    // Duración total del enfriamiento de disparo según PlayerConfigSO
    public float ShootCooldownDuration => _playerConfig != null ? _playerConfig.ShootCooldown : 0.5f;

    // Indica si el disparo está actualmente en cooldown
    public bool IsShootOnCooldown => ShootCooldownRemaining > 0f;

    // Cantidad de proyectiles disponibles actualmente en el pool
    public int AvailableProjectilesCount => _projectilePool.Count;

    // Evento desacoplado de enfriamiento de disparo (restante, duración total)
    public event Action<float, float> OnShootCooldownChanged;

    // Evento desacoplado de cambio de munición (actual, máxima)
    public event Action<int, int> OnAmmoChanged;

    // Evento desacoplado cuando el jugador intenta disparar sin balas o en cooldown
    public event Action OnShootDenied;

    private void Awake()
    {
        if (_playerController == null)
        {
            _playerController = GetComponent<PlayerController>();
        }

        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        CurrentAmmo = MaxAmmo;
        _ammoRechargeTimer = 0f;

        PrewarmPool();
    }

    private void OnEnable()
    {
        if (_playerController != null)
        {
            _playerController.OnShootRequested += HandleShootRequested;
        }
    }

    private void OnDisable()
    {
        if (_playerController != null)
        {
            _playerController.OnShootRequested -= HandleShootRequested;
        }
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
        if (ShootCooldownRemaining > 0f)
        {
            ShootCooldownRemaining = Mathf.Max(0f, ShootCooldownRemaining - Time.deltaTime);
            OnShootCooldownChanged?.Invoke(ShootCooldownRemaining, ShootCooldownDuration);
        }

        UpdateAmmoPassiveRecharge();
    }

    // Intenta disparar un proyectil del pool validando estado, cooldown y munición
    public bool TryShoot()
    {
        if (_gameManager != null && (_gameManager.IsGameOver || _gameManager.IsInMainMenu || _gameManager.IsPaused))
        {
            return false;
        }

        if (IsShootOnCooldown || CurrentAmmo <= 0)
        {
            OnShootDenied?.Invoke();
            return false;
        }

        if (_projectilePool.Count == 0)
        {
            Debug.LogWarning("[PlayerCombat] No hay proyectiles disponibles en el pool.");
            OnShootDenied?.Invoke();
            return false;
        }

        float projectileSpeed = _combatConfig != null ? _combatConfig.ProjectileSpeed : 45f;
        float projectileRange = _combatConfig != null ? _combatConfig.ProjectileRange : 30f;

        PlayerProjectile projectile = _projectilePool.Dequeue();
        Vector3 spawnPosition = transform.position + _muzzleOffset;
        projectile.Launch(spawnPosition, projectileSpeed, projectileRange, ReturnProjectileToPool);

        CurrentAmmo = Mathf.Max(0, CurrentAmmo - 1);
        OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);

        ShootCooldownRemaining = ShootCooldownDuration;
        OnShootCooldownChanged?.Invoke(ShootCooldownRemaining, ShootCooldownDuration);

        Debug.Log($"[PlayerCombat] Proyectil disparado desde {spawnPosition} (velocidad: {projectileSpeed:F0} m/s, alcance: {projectileRange:F0} m). Munición: {CurrentAmmo}/{MaxAmmo}. Pool disponible: {_projectilePool.Count}.");
        return true;
    }

    private void UpdateAmmoPassiveRecharge()
    {
        if (_gameManager != null && (_gameManager.IsGameOver || _gameManager.IsInMainMenu || _gameManager.IsPaused))
        {
            return;
        }

        int maxAmmo = MaxAmmo;
        if (CurrentAmmo >= maxAmmo)
        {
            _ammoRechargeTimer = 0f;
            return;
        }

        float rechargeInterval = Mathf.Max(0.01f, AmmoRechargeInterval);
        _ammoRechargeTimer += Time.deltaTime;

        if (_ammoRechargeTimer >= rechargeInterval)
        {
            _ammoRechargeTimer -= rechargeInterval;
            CurrentAmmo = Mathf.Min(maxAmmo, CurrentAmmo + 1);

            if (CurrentAmmo >= maxAmmo)
            {
                _ammoRechargeTimer = 0f;
            }

            OnAmmoChanged?.Invoke(CurrentAmmo, maxAmmo);
            Debug.Log($"[PlayerCombat] Recarga pasiva completada. Munición: {CurrentAmmo}/{maxAmmo}.");
        }
    }

    private void HandleShootRequested()
    {
        TryShoot();
    }

    private void PrewarmPool()
    {
        if (_projectilePrefab == null)
        {
            Debug.LogWarning("[PlayerCombat] Falta asignar _projectilePrefab en el Inspector.");
            return;
        }

        int poolSize = _combatConfig != null && _combatConfig.ProjectilePoolSize > 0
            ? _combatConfig.ProjectilePoolSize
            : 6;

        // Contenedor en raíz del mundo para que los proyectiles no sigan los cambios de carril del jugador
        GameObject containerObject = new GameObject("PlayerProjectilePool");
        _poolContainer = containerObject.transform;

        for (int i = 0; i < poolSize; i++)
        {
            PlayerProjectile instance = Instantiate(_projectilePrefab, _poolContainer);
            instance.gameObject.SetActive(false);
            _projectilePool.Enqueue(instance);
        }
    }

    private void ReturnProjectileToPool(PlayerProjectile projectile)
    {
        if (projectile == null)
        {
            return;
        }

        _projectilePool.Enqueue(projectile);
    }

    [ContextMenu("Debug: Fire Projectile")]
    private void DebugFireProjectile()
    {
        TryShoot();
    }
}
