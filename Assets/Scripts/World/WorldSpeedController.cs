using System;
using UnityEngine;

// Controla la velocidad global de desplazamiento del mundo hacia -Z
public class WorldSpeedController : MonoBehaviour
{
    [SerializeField] private PlayerConfigSO _playerConfig;

    private float _brakeTimer;

    // Velocidad actual del mundo en unidades por segundo
    public float CurrentWorldSpeed { get; private set; }

    // Indica si el freno táctico está activo
    public bool IsBraking { get; private set; }

    // Indica si el freno táctico está en enfriamiento
    public bool IsBrakeOnCooldown => BrakeCooldownRemaining > 0f;

    // Tiempo restante de enfriamiento del freno en segundos
    public float BrakeCooldownRemaining { get; private set; }

    // Indica si el desplazamiento del mundo fue detenido (por ejemplo, en Game Over)
    public bool IsStopped { get; private set; }

    // Eventos desacoplados para notificar cambios de velocidad y estado del freno
    public event Action<float> OnWorldSpeedChanged;
    public event Action<bool> OnBrakingStateChanged;
    public event Action<float> OnBrakeCooldownChanged;

    private void Awake()
    {
        if (!IsStopped)
        {
            CurrentWorldSpeed = _playerConfig != null ? _playerConfig.BaseWorldSpeed : 20f;
        }
    }

    private void Update()
    {
        if (IsStopped)
        {
            return;
        }

        UpdateBrakeTimers();
        UpdateWorldSpeed();
    }

    // Detiene completamente la velocidad del mundo a 0
    public void StopWorld()
    {
        IsStopped = true;

        if (IsBraking)
        {
            IsBraking = false;
            _brakeTimer = 0f;
            OnBrakingStateChanged?.Invoke(false);
        }

        if (!Mathf.Approximately(CurrentWorldSpeed, 0f))
        {
            CurrentWorldSpeed = 0f;
            OnWorldSpeedChanged?.Invoke(0f);
        }
        else
        {
            CurrentWorldSpeed = 0f;
        }
    }

    // Reanuda el desplazamiento normal del mundo
    public void ResumeWorld()
    {
        IsStopped = false;
    }

    // Intenta activar el freno táctico si no está activo ni en cooldown
    public bool TryActivateBrake()
    {
        if (IsStopped || IsBraking || IsBrakeOnCooldown)
        {
            return false;
        }

        float duration = _playerConfig != null ? _playerConfig.BrakeDuration : 2.5f;
        float speedMultiplier = _playerConfig != null ? _playerConfig.BrakeSpeedMultiplier : 0.5f;

        IsBraking = true;
        _brakeTimer = duration;
        OnBrakingStateChanged?.Invoke(true);

        Debug.Log($"[WorldSpeedController] Freno táctico activado ({speedMultiplier * 100f:F0}% velocidad durante {duration:F1} s).");
        return true;
    }

    private void UpdateBrakeTimers()
    {
        if (IsBraking)
        {
            _brakeTimer -= Time.deltaTime;
            if (_brakeTimer <= 0f)
            {
                _brakeTimer = 0f;
                IsBraking = false;
                BrakeCooldownRemaining = _playerConfig != null ? _playerConfig.BrakeCooldown : 12f;

                OnBrakingStateChanged?.Invoke(false);
                OnBrakeCooldownChanged?.Invoke(BrakeCooldownRemaining);
            }
        }
        else if (BrakeCooldownRemaining > 0f)
        {
            BrakeCooldownRemaining = Mathf.Max(0f, BrakeCooldownRemaining - Time.deltaTime);
            OnBrakeCooldownChanged?.Invoke(BrakeCooldownRemaining);

            if (BrakeCooldownRemaining <= 0f)
            {
                Debug.Log("[WorldSpeedController] Cooldown de freno táctico terminado.");
            }
        }
    }

    private void UpdateWorldSpeed()
    {
        float baseSpeed = _playerConfig != null ? _playerConfig.BaseWorldSpeed : 20f;
        float brakeMultiplier = _playerConfig != null ? _playerConfig.BrakeSpeedMultiplier : 0.5f;
        float brakeDeceleration = _playerConfig != null ? _playerConfig.BrakeDeceleration : 45f;
        float acceleration = _playerConfig != null ? _playerConfig.AccelerationAfterBrake : 15f;

        float targetSpeed = IsBraking ? baseSpeed * brakeMultiplier : baseSpeed;
        float speedChangeRate = IsBraking ? brakeDeceleration : acceleration;

        float previousSpeed = CurrentWorldSpeed;
        CurrentWorldSpeed = Mathf.MoveTowards(CurrentWorldSpeed, targetSpeed, speedChangeRate * Time.deltaTime);

        if (!Mathf.Approximately(previousSpeed, CurrentWorldSpeed))
        {
            OnWorldSpeedChanged?.Invoke(CurrentWorldSpeed);
        }
    }
}
