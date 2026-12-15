using UnityEngine;

// Configuración de volúmenes, clips de audio, modulación del motor y síntesis procedural de respaldo
[CreateAssetMenu(fileName = "AudioConfig", menuName = "LlegandoACasa/AudioConfig")]
public class AudioConfigSO : ScriptableObject
{
    [Header("Global Volumes")]
    // Volumen maestro multiplicador de todas las capas de audio
    [Range(0f, 1f)]
    [SerializeField] private float _masterVolume = 1f;
    // Volumen base de la música de fondo (BGM)
    [Range(0f, 1f)]
    [SerializeField] private float _musicVolume = 0.45f;
    // Volumen base del motor en bucle
    [Range(0f, 1f)]
    [SerializeField] private float _engineVolume = 0.25f;
    // Volumen base de los efectos de sonido (OneShot)
    [Range(0f, 1f)]
    [SerializeField] private float _sfxVolume = 0.75f;

    [Header("Optional Audio Clips")]
    [SerializeField] private AudioClip _bgmLevel1;
    [SerializeField] private AudioClip _engineLoop;
    [SerializeField] private AudioClip _sfxMoneyPickup;
    [SerializeField] private AudioClip _sfxJump;
    [SerializeField] private AudioClip _sfxShoot;
    [SerializeField] private AudioClip _sfxBrakeActivate;
    [SerializeField] private AudioClip _sfxDamage;
    [SerializeField] private AudioClip _sfxIntersectionWarning;
    [SerializeField] private AudioClip _sfxGameOver;
    [SerializeField] private AudioClip _sfxLevelComplete;
    [SerializeField] private AudioClip _sfxCooldownDeny;
    [SerializeField] private AudioClip _sfxHorn;
    [SerializeField] private AudioClip _sfxPoliceSiren;

    [Header("Engine Pitch Modulation")]
    // Pitch base del motor a velocidad crucero
    [SerializeField] private float _engineBasePitch = 1.0f;
    // Pitch objetivo del motor durante el freno táctico
    [SerializeField] private float _engineBrakePitch = 0.65f;
    // Velocidad de interpolación suave del pitch del motor
    [SerializeField] private float _enginePitchLerpSpeed = 5f;

    [Header("Police Siren")]
    // Duración máxima total de la sirena policial antes de detenerse (segundos)
    [SerializeField] private float _policeSirenMaxDuration = 3.5f;
    // Duración del fade-out suave al finalizar la sirena policial (segundos)
    [SerializeField] private float _policeSirenFadeOut = 0.5f;

    [Header("Procedural Fallback")]
    // Sintetiza clips básicos en memoria únicamente cuando un slot de AudioClip es null
    [SerializeField] private bool _useProceduralFallback = true;

    public float MasterVolume => _masterVolume;
    public float MusicVolume => _musicVolume;
    public float EngineVolume => _engineVolume;
    public float SfxVolume => _sfxVolume;

    public AudioClip BgmLevel1 => _bgmLevel1;
    public AudioClip EngineLoop => _engineLoop;
    public AudioClip SfxMoneyPickup => _sfxMoneyPickup;
    public AudioClip SfxJump => _sfxJump;
    public AudioClip SfxShoot => _sfxShoot;
    public AudioClip SfxBrakeActivate => _sfxBrakeActivate;
    public AudioClip SfxDamage => _sfxDamage;
    public AudioClip SfxIntersectionWarning => _sfxIntersectionWarning;
    public AudioClip SfxGameOver => _sfxGameOver;
    public AudioClip SfxLevelComplete => _sfxLevelComplete;
    public AudioClip SfxCooldownDeny => _sfxCooldownDeny;
    public AudioClip SfxHorn => _sfxHorn;
    public AudioClip SfxPoliceSiren => _sfxPoliceSiren;

    public float EngineBasePitch => _engineBasePitch;
    public float EngineBrakePitch => _engineBrakePitch;
    public float EnginePitchLerpSpeed => _enginePitchLerpSpeed;
    public float PoliceSirenMaxDuration => _policeSirenMaxDuration;
    public float PoliceSirenFadeOut => _policeSirenFadeOut;
    public bool UseProceduralFallback => _useProceduralFallback;
}
