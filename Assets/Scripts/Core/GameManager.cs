using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Fases de progresión de escenario según el dinero acumulado
public enum GamePhase
{
    UrbanCenter,
    ResidentialCondos
}

// Gestiona el menú principal, pausa, dinero (CLP), progresión de fases, Game Over y avisos de intersección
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

    // Indica si el juego se encuentra en el Menú Principal esperando pulsar JUGAR
    public bool IsInMainMenu { get; private set; } = true;

    // Indica si la partida está pausada
    public bool IsPaused { get; private set; }

    // Indica si ya se alcanzó la condición de victoria
    public bool IsVictoryReached { get; private set; }

    // Indica si la partida terminó por muerte del jugador
    public bool IsGameOver { get; private set; }

    // Eventos de progresión y estado de partida desacoplados
    public event Action OnGameStarted;
    public event Action<bool> OnPauseStateChanged;
    public event Action<int> OnMoneyChanged;
    public event Action<GamePhase> OnPhaseChanged;
    public event Action OnVictoryReached;
    public event Action OnGameOver;
    public event Action<float> OnIntersectionWarning;
    public event Action<float> OnPoliceDangerWarning;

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

        // Arranca siempre en Menú Principal con el mundo visible detenido y controles bloqueados
        Time.timeScale = 1f;
        IsInMainMenu = true;
        IsPaused = false;
        _worldSpeedController?.StopWorld();
        _playerController?.SetControlLocked(true);
    }

    private void Start()
    {
        // Reafirma el estado detenido tras el Awake de todos los sistemas
        if (IsInMainMenu)
        {
            _worldSpeedController?.StopWorld();
            _playerController?.SetControlLocked(true);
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

    private void OnDestroy()
    {
        if (IsPaused)
        {
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        if (IsInMainMenu || IsGameOver)
        {
            return;
        }

        // Detección de tecla Escape exclusivamente mediante el New Input System
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    // Inicia la partida desde el Menú Principal, desbloqueando el movimiento y controles
    public void StartGame()
    {
        if (!IsInMainMenu || IsGameOver)
        {
            return;
        }

        IsInMainMenu = false;
        IsPaused = false;
        Time.timeScale = 1f;

        _worldSpeedController?.ResumeWorld();
        _playerController?.SetControlLocked(false);

        Debug.Log("[GameManager] Partida iniciada desde el Menú Principal.");
        OnGameStarted?.Invoke();
    }

    // Alterna el estado de pausa durante la partida activa
    public void TogglePause()
    {
        if (IsInMainMenu || IsGameOver)
        {
            return;
        }

        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0f : 1f;
        _playerController?.SetControlLocked(IsPaused);

        Debug.Log(IsPaused ? "[GameManager] Partida pausada (Time.timeScale = 0)." : "[GameManager] Partida reanudada (Time.timeScale = 1).");
        OnPauseStateChanged?.Invoke(IsPaused);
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
        if (IsGameOver || IsInMainMenu)
        {
            return;
        }

        OnIntersectionWarning?.Invoke(distanceMeters);
        Debug.Log($"[GameManager] Aviso anticipado de intersección a {distanceMeters:F1} m.");
    }

    // Emite la alerta táctica de peligro cuando un Carabinero fija disparo predictivo
    public void TriggerPoliceDangerWarning(float duration)
    {
        if (IsGameOver || IsInMainMenu)
        {
            return;
        }

        float safeDuration = Mathf.Max(0.1f, duration);
        OnPoliceDangerWarning?.Invoke(safeDuration);
        Debug.Log($"[GameManager] Alerta táctica de disparo policial activada ({safeDuration:F2} s).");
    }

    private void HandlePlayerDied()
    {
        if (IsGameOver)
        {
            return;
        }

        if (IsPaused)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            OnPauseStateChanged?.Invoke(false);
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
