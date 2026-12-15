using UnityEngine;

// Configuración de balanceo del jugador y velocidad del mundo
[CreateAssetMenu(fileName = "PlayerConfig", menuName = "LlegandoACasa/PlayerConfig")]
public class PlayerConfigSO : ScriptableObject
{
    [Header("Lane Configuration (Phase 1)")]
    // Coordenadas exactas X de los 4 carriles en Fase 1
    [SerializeField] private float[] _phase1Lanes = new float[] { -6f, -2f, 2f, 6f };

    [Header("Lane Configuration (Phase 2)")]
    // Coordenadas exactas X de los 2 carriles en Fase 2 (Condominios Residenciales)
    [SerializeField] private float[] _phase2Lanes = new float[] { -2f, 2f };

    // Velocidad de interpolación lateral al cambiar de carril
    [SerializeField] private float _laneChangeSpeed = 15f;

    [Header("World Speed & Braking")]
    // Velocidad crucero base del mundo hacia -Z (en $0 CLP)
    [SerializeField] private float _baseWorldSpeed = 20f;
    // Velocidad base máxima al acercarse a la meta de $50.000 CLP
    [SerializeField] private float _maxWorldSpeed = 26f;
    // Desaceleración aplicada durante el freno táctico
    [SerializeField] private float _brakeDeceleration = 45f;
    // Aceleración suave al terminar el freno hasta recuperar la velocidad base
    [SerializeField] private float _accelerationAfterBrake = 15f;
    // Multiplicador de velocidad aplicado durante el freno táctico (50 %)
    [SerializeField] private float _brakeSpeedMultiplier = 0.5f;
    // Duración del freno táctico en segundos
    [SerializeField] private float _brakeDuration = 2.5f;
    // Tiempo de enfriamiento tras finalizar el freno en segundos
    [SerializeField] private float _brakeCooldown = 12f;

    [Header("Jump Configuration")]
    // Duración fija del salto de evasión en segundos
    [SerializeField] private float _jumpDuration = 0.6f;
    // Altura máxima de elevación de la malla visual en el eje Y
    [SerializeField] private float _jumpHeight = 2.0f;
    // Multiplicador de escala visual durante el pico del salto
    [SerializeField] private float _jumpScaleMultiplier = 1.15f;

    [Header("Combat Configuration")]
    // Tiempo de enfriamiento entre disparos de despeje
    [SerializeField] private float _shootCooldown = 0.5f;

    public float[] Phase1Lanes => _phase1Lanes;
    public float[] Phase2Lanes => _phase2Lanes;
    public float LaneChangeSpeed => _laneChangeSpeed;
    public float BaseWorldSpeed => _baseWorldSpeed;
    public float MaxWorldSpeed => _maxWorldSpeed;
    public float BrakeDeceleration => _brakeDeceleration;
    public float AccelerationAfterBrake => _accelerationAfterBrake;
    public float BrakeSpeedMultiplier => _brakeSpeedMultiplier;
    public float BrakeDuration => _brakeDuration;
    public float BrakeCooldown => _brakeCooldown;
    public float JumpDuration => _jumpDuration;
    public float JumpHeight => _jumpHeight;
    public float JumpScaleMultiplier => _jumpScaleMultiplier;
    public float ShootCooldown => _shootCooldown;
}
