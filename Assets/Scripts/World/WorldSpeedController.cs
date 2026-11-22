using System;
using UnityEngine;

// Controla la velocidad global de desplazamiento del mundo hacia -Z
public class WorldSpeedController : MonoBehaviour
{
    [SerializeField] private PlayerConfigSO _playerConfig;

    // Velocidad actual del mundo en unidades por segundo
    public float CurrentWorldSpeed { get; private set; }

    // Indica si el freno táctico está activo
    public bool IsBraking { get; private set; }

    // Evento emitido cuando cambia la velocidad del mundo
    public event Action<float> OnWorldSpeedChanged;

    private void Awake()
    {
        CurrentWorldSpeed = _playerConfig != null ? _playerConfig.BaseWorldSpeed : 20f;
    }

    private void Update()
    {
        float baseSpeed = _playerConfig != null ? _playerConfig.BaseWorldSpeed : 20f;
        float brakeDeceleration = _playerConfig != null ? _playerConfig.BrakeDeceleration : 45f;
        float acceleration = _playerConfig != null ? _playerConfig.AccelerationAfterBrake : 15f;

        float targetSpeed = IsBraking ? 0f : baseSpeed;
        float speedChangeRate = IsBraking ? brakeDeceleration : acceleration;

        float previousSpeed = CurrentWorldSpeed;
        CurrentWorldSpeed = Mathf.MoveTowards(CurrentWorldSpeed, targetSpeed, speedChangeRate * Time.deltaTime);

        if (!Mathf.Approximately(previousSpeed, CurrentWorldSpeed))
        {
            OnWorldSpeedChanged?.Invoke(CurrentWorldSpeed);
        }
    }

    // Actualiza el estado del freno táctico desde el controlador del jugador
    public void SetBraking(bool isBraking)
    {
        IsBraking = isBraking;
    }
}
