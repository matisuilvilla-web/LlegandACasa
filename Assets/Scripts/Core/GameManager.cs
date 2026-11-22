using System;
using UnityEngine;

// Fases de progresión de escenario según el dinero acumulado
public enum GamePhase
{
    UrbanCenter,
    ResidentialCondos
}

// Gestiona el dinero/puntaje del jugador y la progresión de fases del escenario
public class GameManager : MonoBehaviour
{
    [SerializeField] private ProgressionConfigSO _progressionConfig;

    // Dinero o puntaje actual acumulado por el jugador
    public int CurrentMoney { get; private set; }

    // Fase actual del escenario
    public GamePhase CurrentPhase { get; private set; } = GamePhase.UrbanCenter;

    // Indica si ya se alcanzó la condición de victoria
    public bool IsVictoryReached { get; private set; }

    // Eventos de progresión desacoplados
    public event Action<int> OnMoneyChanged;
    public event Action<GamePhase> OnPhaseChanged;
    public event Action OnVictoryReached;

    // Suma dinero/puntos y evalúa cambios de fase o victoria
    public void AddMoney(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        CurrentMoney += amount;
        OnMoneyChanged?.Invoke(CurrentMoney);

        int residentialThreshold = _progressionConfig != null ? _progressionConfig.ResidentialThreshold : 1500;
        int victoryThreshold = _progressionConfig != null ? _progressionConfig.VictoryThreshold : 3500;

        if (CurrentPhase == GamePhase.UrbanCenter && CurrentMoney >= residentialThreshold)
        {
            CurrentPhase = GamePhase.ResidentialCondos;
            OnPhaseChanged?.Invoke(CurrentPhase);
        }

        if (!IsVictoryReached && CurrentMoney >= victoryThreshold)
        {
            IsVictoryReached = true;
            OnVictoryReached?.Invoke();
        }
    }

    // Método de depuración para probar la transición desde el Inspector en Play Mode
    [ContextMenu("Debug: Add 500 Points")]
    private void DebugAdd500Points()
    {
        AddMoney(500);
    }
}
