using System;
using UnityEngine;

// Fases de progresión de escenario según el dinero acumulado
public enum GamePhase
{
    UrbanCenter,
    ResidentialCondos
}

// Gestiona el dinero (CLP), la progresión de fases, el estado de Game Over y avisos de intersección
public class GameManager : MonoBehaviour
{
    [SerializeField] private ProgressionConfigSO _progressionConfig;
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private WorldSpeedController _worldSpeedController;
    [SerializeField] private PlayerController _playerController;

    // Dinero actual acumulado por el jugador (CLP)
    public int CurrentMoney { get; private set; }

    // Fase actual del escenario
    public GamePhase CurrentPhase { get; private set; } = GamePhase.UrbanCenter;

    // Indica si ya se alcanzó la condición de victoria
    public bool IsVictoryReached { get; private set; }

    // Indica si la partida terminó por muerte del jugador
    public bool IsGameOver { get; private set; }

    // Eventos de progresión y estado de partida desacoplados
    public event Action<int> OnMoneyChanged;
    public event Action<GamePhase> OnPhaseChanged;
    public event Action OnVictoryReached;
    public event Action OnGameOver;
    public event Action<float> OnIntersectionWarning;

    private void Awake()
    {
        if (_playerHealth == null)
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (_worldSpeedController == null)
        {
            _worldSpeedController = FindFirstObjectByType<WorldSpeedController>();
        }

        if (_playerController == null)
        {
            _playerController = FindFirstObjectByType<PlayerController>();
        }
    }

    private void OnEnable()
    {
        if (_playerHealth != null)
        {
            _playerHealth.OnPlayerDied += HandlePlayerDied;
        }
    }

    private void OnDisable()
    {
        if (_playerHealth != null)
        {
            _playerHealth.OnPlayerDied -= HandlePlayerDied;
        }
    }

    // Suma dinero (CLP) y evalúa cambios de fase o victoria
    public void AddMoney(int amount)
    {
        if (IsGameOver || amount <= 0)
        {
            return;
        }

        CurrentMoney += amount;
        OnMoneyChanged?.Invoke(CurrentMoney);
        Debug.Log($"[GameManager] +${amount} CLP. Total actual: ${CurrentMoney} CLP.");

        int residentialThreshold = _progressionConfig != null ? _progressionConfig.ResidentialThreshold : 50000;
        int victoryThreshold = _progressionConfig != null ? _progressionConfig.VictoryThreshold : 100000;

        if (CurrentPhase == GamePhase.UrbanCenter && CurrentMoney >= residentialThreshold)
        {
            CurrentPhase = GamePhase.ResidentialCondos;
            OnPhaseChanged?.Invoke(CurrentPhase);
            Debug.Log($"[GameManager] Umbral de ${residentialThreshold} CLP alcanzado -> Transición a Nivel 2 (Suburbios — En Desarrollo).");
        }

        if (victoryThreshold > residentialThreshold && !IsVictoryReached && CurrentMoney >= victoryThreshold)
        {
            IsVictoryReached = true;
            OnVictoryReached?.Invoke();
        }
    }

    // Descuenta dinero (CLP) asegurando que nunca baje de 0
    public void SubtractMoney(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int previousMoney = CurrentMoney;
        CurrentMoney = Mathf.Max(0, CurrentMoney - amount);

        if (CurrentMoney != previousMoney)
        {
            OnMoneyChanged?.Invoke(CurrentMoney);
            Debug.Log($"[GameManager] -${amount} CLP. Total actual: ${CurrentMoney} CLP.");
        }
    }

    // Emite el aviso anticipado de intersección (2-3 chunks antes) para gestionar el cooldown del freno
    public void TriggerIntersectionWarning(float distanceMeters)
    {
        if (IsGameOver)
        {
            return;
        }

        OnIntersectionWarning?.Invoke(distanceMeters);
        Debug.Log($"[GameManager] Aviso anticipado de intersección a {distanceMeters:F1} m.");
    }

    private void HandlePlayerDied()
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;
        _worldSpeedController?.StopWorld();
        _playerController?.SetControlLocked(true);

        Debug.Log("[GameManager] Game Over activado. Velocidad del mundo detenida a 0 y control del jugador bloqueado.");
        OnGameOver?.Invoke();
    }

    // Métodos de depuración para probar progresión y salud desde el Inspector en Play Mode
    [ContextMenu("Debug: Add 10000 CLP")]
    private void DebugAdd10000Clp()
    {
        AddMoney(10000);
    }

    [ContextMenu("Debug: Take 1 Damage")]
    private void DebugTake1Damage()
    {
        if (_playerHealth == null)
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        _playerHealth?.TakeDamage(1);
    }
}
