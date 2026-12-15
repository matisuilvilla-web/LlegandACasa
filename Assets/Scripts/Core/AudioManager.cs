using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gestiona el audio en capas (BGM, motor modulado y SFX OneShot) de forma desacoplada vía eventos
public class AudioManager : MonoBehaviour
{
    private const int ProceduralSampleRate = 22050;
    private const float SilenceThreshold = 0.005f;
    private const float GameOverEngineMinPitch = 0.25f;

    [Header("Configuration")]
    [SerializeField] private AudioConfigSO _audioConfig;
    [SerializeField] private PlayerConfigSO _playerConfig;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource _musicSource;
    [SerializeField] private AudioSource _engineSource;
    [SerializeField] private AudioSource _sfxSource;
    [SerializeField] private AudioSource _sirenSource;

    [Header("Gameplay References")]
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private PlayerController _playerController;
    [SerializeField] private PlayerCombat _playerCombat;
    [SerializeField] private WorldSpeedController _worldSpeedController;

    private readonly List<AudioClip> _proceduralClips = new List<AudioClip>();

    private AudioClip _resolvedBgmLevel1;
    private AudioClip _resolvedEngineLoop;
    private AudioClip _resolvedSfxMoneyPickup;
    private AudioClip _resolvedSfxJump;
    private AudioClip _resolvedSfxShoot;
    private AudioClip _resolvedSfxBrakeActivate;
    private AudioClip _resolvedSfxDamage;
    private AudioClip _resolvedSfxIntersectionWarning;
    private AudioClip _resolvedSfxGameOver;
    private AudioClip _resolvedSfxLevelComplete;
    private AudioClip _resolvedSfxCooldownDeny;
    private AudioClip _resolvedSfxHorn;
    private AudioClip _resolvedSfxPoliceSiren;

    private bool _isSubscribed;
    private bool _isInMainMenu = true;
    private bool _isPaused;
    private bool _isGameOver;
    private float _runtimeMasterVolume = 1f;
    private int _lastMoney;
    private int _lastHealth;
    private float _lastShootCooldownRemaining;
    private float _cachedBaseWorldSpeed = 20f;
    private Coroutine _policeSirenCoroutine;
    private float _sirenFadeMultiplier;
    private bool _wasSirenPaused;

    public AudioSource MusicSource => _musicSource;
    public AudioSource EngineSource => _engineSource;
    public AudioSource SfxSource => _sfxSource;
    public AudioSource SirenSource => _sirenSource;
    public bool IsPoliceSirenPlaying => _sirenSource != null && _sirenSource.isPlaying;
    public float MasterVolume => _runtimeMasterVolume;
    public bool IsInitialized { get; private set; }
    public string LastPlayedSfxName { get; private set; }
    public int PlayedSfxCount { get; private set; }

    private void Awake()
    {
        _runtimeMasterVolume = _audioConfig != null ? Mathf.Clamp01(_audioConfig.MasterVolume) : 1f;
        ResolveReferences();
        EnsureAudioSources();
        ResolveAudioClips();
        SyncInitialState();
        InitializeLoopingLayers();
        IsInitialized = true;
    }

    private void OnEnable()
    {
        ResolveReferences();
        SyncInitialState();
        SubscribeEvents();
    }

    private void Start()
    {
        // Resincroniza tras Awake de todos los sistemas para capturar salud, dinero y velocidad inicial exactos
        SyncInitialState();
        InitializeLoopingLayers();
    }

    private void OnDisable()
    {
        StopPoliceSiren();
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < _proceduralClips.Count; i++)
        {
            if (_proceduralClips[i] != null)
            {
                Destroy(_proceduralClips[i]);
            }
        }

        _proceduralClips.Clear();
    }

    private void Update()
    {
        UpdateLoopingLayers(Time.deltaTime);
    }

    private void ResolveReferences()
    {
        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        if (_playerHealth == null)
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (_playerController == null)
        {
            _playerController = FindFirstObjectByType<PlayerController>();
        }

        if (_playerCombat == null)
        {
            _playerCombat = FindFirstObjectByType<PlayerCombat>();
        }

        if (_worldSpeedController == null)
        {
            _worldSpeedController = FindFirstObjectByType<WorldSpeedController>();
        }
    }

    private void EnsureAudioSources()
    {
        _musicSource = EnsureChildAudioSource(_musicSource, "MusicSource", loop: true);
        _engineSource = EnsureChildAudioSource(_engineSource, "EngineSource", loop: true);
        _sfxSource = EnsureChildAudioSource(_sfxSource, "SfxSource", loop: false);
        _sirenSource = EnsureChildAudioSource(_sirenSource, "SirenSource", loop: false);
    }

    private AudioSource EnsureChildAudioSource(AudioSource existingSource, string childName, bool loop)
    {
        AudioSource source = existingSource;
        if (source == null)
        {
            Transform child = transform.Find(childName);
            if (child == null)
            {
                GameObject childObject = new GameObject(childName);
                child = childObject.transform;
                child.SetParent(transform, false);
            }

            source = child.GetComponent<AudioSource>();
            if (source == null)
            {
                source = child.gameObject.AddComponent<AudioSource>();
            }
        }

        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    private void ResolveAudioClips()
    {
        bool useFallback = _audioConfig == null || _audioConfig.UseProceduralFallback;

        _resolvedBgmLevel1 = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.BgmLevel1 : null,
            useFallback,
            CreateProceduralBgmLoop);

        _resolvedEngineLoop = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.EngineLoop : null,
            useFallback,
            CreateProceduralEngineLoop);

        _resolvedSfxMoneyPickup = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.SfxMoneyPickup : null,
            useFallback,
            CreateProceduralMoneyPickup);

        _resolvedSfxJump = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.SfxJump : null,
            useFallback,
            CreateProceduralJump);

        _resolvedSfxShoot = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.SfxShoot : null,
            useFallback,
            CreateProceduralShoot);

        _resolvedSfxBrakeActivate = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.SfxBrakeActivate : null,
            useFallback,
            CreateProceduralBrakeActivate);

        _resolvedSfxDamage = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.SfxDamage : null,
            useFallback,
            CreateProceduralDamage);

        _resolvedSfxIntersectionWarning = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.SfxIntersectionWarning : null,
            useFallback,
            CreateProceduralIntersectionWarning);

        _resolvedSfxGameOver = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.SfxGameOver : null,
            useFallback,
            CreateProceduralGameOver);

        _resolvedSfxLevelComplete = ResolveOrSynthesize(
            _audioConfig != null ? _audioConfig.SfxLevelComplete : null,
            useFallback,
            CreateProceduralLevelComplete);

        _resolvedSfxCooldownDeny = _audioConfig != null ? _audioConfig.SfxCooldownDeny : null;
        _resolvedSfxHorn = _audioConfig != null ? _audioConfig.SfxHorn : null;
        _resolvedSfxPoliceSiren = _audioConfig != null ? _audioConfig.SfxPoliceSiren : null;
    }

    private AudioClip ResolveOrSynthesize(AudioClip configuredClip, bool useFallback, System.Func<AudioClip> factory)
    {
        if (configuredClip != null)
        {
            return configuredClip;
        }

        if (!useFallback || factory == null)
        {
            return null;
        }

        AudioClip generatedClip = factory();
        if (generatedClip != null)
        {
            _proceduralClips.Add(generatedClip);
        }

        return generatedClip;
    }

    private void SyncInitialState()
    {
        _lastMoney = _gameManager != null ? _gameManager.CurrentMoney : 0;
        _isInMainMenu = _gameManager != null && _gameManager.IsInMainMenu;
        _isPaused = _gameManager != null && _gameManager.IsPaused;
        _isGameOver = _gameManager != null && _gameManager.IsGameOver;

        if (_playerHealth != null)
        {
            _lastHealth = _playerHealth.CurrentHealth > 0
                ? _playerHealth.CurrentHealth
                : (_playerHealth.IsDead ? 0 : _playerHealth.MaxHealth);
        }
        else
        {
            _lastHealth = 3;
        }

        _lastShootCooldownRemaining = _playerCombat != null ? _playerCombat.ShootCooldownRemaining : 0f;

        if (_playerConfig != null && _playerConfig.BaseWorldSpeed > 0f)
        {
            _cachedBaseWorldSpeed = _playerConfig.BaseWorldSpeed;
        }
        else if (_worldSpeedController != null && _worldSpeedController.CurrentWorldSpeed > 0f)
        {
            _cachedBaseWorldSpeed = _worldSpeedController.CurrentWorldSpeed;
        }
    }

    private void InitializeLoopingLayers()
    {
        float masterVolume = GetMasterVolume();
        bool shouldSilenceAndStop = _isInMainMenu || _isGameOver;

        if (_musicSource != null)
        {
            _musicSource.loop = true;
            _musicSource.clip = _resolvedBgmLevel1;
            _musicSource.pitch = 1f;
            _musicSource.volume = shouldSilenceAndStop ? 0f : masterVolume * GetMusicVolume();

            if (shouldSilenceAndStop)
            {
                if (_musicSource.isPlaying)
                {
                    _musicSource.Stop();
                }
            }
            else if (_isPaused)
            {
                _musicSource.Pause();
            }
            else if (_musicSource.clip != null && !_musicSource.isPlaying)
            {
                _musicSource.Play();
            }
        }

        if (_engineSource != null)
        {
            _engineSource.loop = true;
            _engineSource.clip = _resolvedEngineLoop;
            _engineSource.pitch = _isGameOver ? GameOverEngineMinPitch : GetEngineBasePitch();
            _engineSource.volume = shouldSilenceAndStop ? 0f : masterVolume * GetEngineVolume();

            if (shouldSilenceAndStop)
            {
                if (_engineSource.isPlaying)
                {
                    _engineSource.Stop();
                }
            }
            else if (_isPaused)
            {
                _engineSource.Pause();
            }
            else if (_engineSource.clip != null && !_engineSource.isPlaying)
            {
                _engineSource.Play();
            }
        }

        if (_sfxSource != null)
        {
            _sfxSource.loop = false;
            _sfxSource.pitch = 1f;
            _sfxSource.volume = 1f;
        }

        if (_sirenSource != null)
        {
            _sirenSource.loop = false;
            _sirenSource.pitch = 1f;

            if (shouldSilenceAndStop)
            {
                StopPoliceSiren();
            }
            else if (_isPaused && _sirenSource.isPlaying)
            {
                _sirenSource.Pause();
                _wasSirenPaused = true;
            }
        }
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed)
        {
            return;
        }

        if (_gameManager != null)
        {
            _gameManager.OnGameStarted += HandleGameStarted;
            _gameManager.OnPauseStateChanged += HandlePauseStateChanged;
            _gameManager.OnMoneyChanged += HandleMoneyChanged;
            _gameManager.OnIntersectionWarning += HandleIntersectionWarning;
            _gameManager.OnGameOver += HandleGameOver;
            _gameManager.OnPhaseChanged += HandlePhaseChanged;
        }

        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged += HandleHealthChanged;
        }

        if (_playerController != null)
        {
            _playerController.OnJumpStateChanged += HandleJumpStateChanged;
        }

        if (_playerCombat != null)
        {
            _playerCombat.OnShootCooldownChanged += HandleShootCooldownChanged;
            _playerCombat.OnShootDenied += HandleShootDenied;
        }

        if (_worldSpeedController != null)
        {
            _worldSpeedController.OnBrakingStateChanged += HandleBrakingStateChanged;
        }

        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed)
        {
            return;
        }

        if (_gameManager != null)
        {
            _gameManager.OnGameStarted -= HandleGameStarted;
            _gameManager.OnPauseStateChanged -= HandlePauseStateChanged;
            _gameManager.OnMoneyChanged -= HandleMoneyChanged;
            _gameManager.OnIntersectionWarning -= HandleIntersectionWarning;
            _gameManager.OnGameOver -= HandleGameOver;
            _gameManager.OnPhaseChanged -= HandlePhaseChanged;
        }

        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged -= HandleHealthChanged;
        }

        if (_playerController != null)
        {
            _playerController.OnJumpStateChanged -= HandleJumpStateChanged;
        }

        if (_playerCombat != null)
        {
            _playerCombat.OnShootCooldownChanged -= HandleShootCooldownChanged;
            _playerCombat.OnShootDenied -= HandleShootDenied;
        }

        if (_worldSpeedController != null)
        {
            _worldSpeedController.OnBrakingStateChanged -= HandleBrakingStateChanged;
        }

        _isSubscribed = false;
    }

    // --- Control Público de Volumen y SFX Opcionales ---

    // Ajusta el volumen maestro en runtime (enlazado al slider de Menú y Pausa)
    public void SetMasterVolume(float volume)
    {
        _runtimeMasterVolume = Mathf.Clamp01(volume);

        if (_isGameOver)
        {
            return;
        }

        if (!_isInMainMenu)
        {
            if (_musicSource != null)
            {
                _musicSource.volume = _runtimeMasterVolume * GetMusicVolume();
            }

            if (_engineSource != null)
            {
                _engineSource.volume = _runtimeMasterVolume * GetEngineVolume();
            }

            if (_sirenSource != null && _sirenSource.isPlaying)
            {
                _sirenSource.volume = _runtimeMasterVolume * GetSfxVolume() * _sirenFadeMultiplier;
            }
        }
    }

    // Reproduce el SFX de acción denegada por cooldown (opcional)
    public void PlayCooldownDeny()
    {
        PlaySfx(_resolvedSfxCooldownDeny);
    }

    // Reproduce la bocina de vehículo (opcional)
    public void PlayHorn()
    {
        PlaySfx(_resolvedSfxHorn);
    }

    // Reproduce la sirena policial de Carabineros limitada a 3.5 s con fade-out suave sin superponer instancias
    public void PlayPoliceSiren()
    {
        if (_resolvedSfxPoliceSiren == null || _sirenSource == null || _isInMainMenu || _isGameOver)
        {
            return;
        }

        if (_policeSirenCoroutine != null)
        {
            StopCoroutine(_policeSirenCoroutine);
            _policeSirenCoroutine = null;
        }

        float maxDuration = GetPoliceSirenMaxDuration();
        _wasSirenPaused = false;
        _sirenFadeMultiplier = 1f;
        _sirenSource.loop = false;
        _sirenSource.pitch = 1f;
        _sirenSource.volume = GetMasterVolume() * GetSfxVolume();

        // Si ya está sonando con suficiente duración restante, reinicia el temporizador sin superponer ni cortar abruptamente
        bool canContinueCurrentPlayback = _sirenSource.isPlaying
            && _sirenSource.clip == _resolvedSfxPoliceSiren
            && (_resolvedSfxPoliceSiren.length - _sirenSource.time) >= maxDuration;

        if (!canContinueCurrentPlayback)
        {
            _sirenSource.Stop();
            _sirenSource.clip = _resolvedSfxPoliceSiren;
            _sirenSource.time = 0f;
            _sirenSource.Play();
        }

        if (_isPaused)
        {
            _sirenSource.Pause();
            _wasSirenPaused = true;
        }

        LastPlayedSfxName = _resolvedSfxPoliceSiren.name;
        PlayedSfxCount++;
        _policeSirenCoroutine = StartCoroutine(PoliceSirenRoutine());
    }

    // Detiene inmediatamente la sirena policial y cancela la corrutina de fade-out activa
    public void StopPoliceSiren()
    {
        if (_policeSirenCoroutine != null)
        {
            StopCoroutine(_policeSirenCoroutine);
            _policeSirenCoroutine = null;
        }

        _wasSirenPaused = false;
        _sirenFadeMultiplier = 0f;

        if (_sirenSource != null)
        {
            if (_sirenSource.isPlaying)
            {
                _sirenSource.Stop();
            }

            _sirenSource.volume = 0f;
        }
    }

    private IEnumerator PoliceSirenRoutine()
    {
        float maxDuration = GetPoliceSirenMaxDuration();
        float fadeOutDuration = Mathf.Clamp(GetPoliceSirenFadeOut(), 0f, maxDuration);
        float sustainDuration = Mathf.Max(0f, maxDuration - fadeOutDuration);

        // Fase inicial a volumen pleno antes del fade-out
        float elapsed = 0f;
        while (elapsed < sustainDuration)
        {
            if (_sirenSource == null || (!_sirenSource.isPlaying && !_wasSirenPaused))
            {
                break;
            }

            if (!_isPaused && Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;
                _sirenFadeMultiplier = 1f;
                _sirenSource.volume = GetMasterVolume() * GetSfxVolume();
            }

            yield return null;
        }

        // Fase de fade-out suave para detener SirenSource exactamente al alcanzar la duración máxima
        float fadeElapsed = 0f;
        while (fadeOutDuration > 0f && fadeElapsed < fadeOutDuration)
        {
            if (_sirenSource == null || (!_sirenSource.isPlaying && !_wasSirenPaused))
            {
                break;
            }

            if (!_isPaused && Time.timeScale > 0f)
            {
                fadeElapsed += Time.deltaTime;
                _sirenFadeMultiplier = 1f - Mathf.Clamp01(fadeElapsed / fadeOutDuration);
                _sirenSource.volume = GetMasterVolume() * GetSfxVolume() * _sirenFadeMultiplier;
            }

            yield return null;
        }

        _sirenFadeMultiplier = 0f;
        if (_sirenSource != null)
        {
            _sirenSource.volume = 0f;
            _sirenSource.Stop();
        }

        _wasSirenPaused = false;
        _policeSirenCoroutine = null;
    }

    // --- Manejadores de Eventos Desacoplados ---

    private void HandleGameStarted()
    {
        _isInMainMenu = false;
        _isPaused = false;
        _isGameOver = false;
        StopPoliceSiren();

        float masterVolume = GetMasterVolume();

        if (_musicSource != null)
        {
            _musicSource.loop = true;
            _musicSource.clip = _resolvedBgmLevel1;
            _musicSource.pitch = 1f;
            _musicSource.volume = masterVolume * GetMusicVolume();
            if (_musicSource.clip != null)
            {
                _musicSource.Play();
            }
        }

        if (_engineSource != null)
        {
            _engineSource.loop = true;
            _engineSource.clip = _resolvedEngineLoop;
            _engineSource.pitch = GetEngineBasePitch();
            _engineSource.volume = masterVolume * GetEngineVolume();
            if (_engineSource.clip != null)
            {
                _engineSource.Play();
            }
        }
    }

    private void HandlePauseStateChanged(bool isPaused)
    {
        _isPaused = isPaused;

        if (_isPaused)
        {
            _musicSource?.Pause();
            _engineSource?.Pause();
            if (_sirenSource != null && _sirenSource.isPlaying)
            {
                _sirenSource.Pause();
                _wasSirenPaused = true;
            }
            return;
        }

        if (_isInMainMenu || _isGameOver)
        {
            return;
        }

        _musicSource?.UnPause();
        _engineSource?.UnPause();
        if (_wasSirenPaused && _sirenSource != null && _policeSirenCoroutine != null)
        {
            _sirenSource.UnPause();
            _wasSirenPaused = false;
        }
    }

    private void HandleMoneyChanged(int currentMoney)
    {
        if (currentMoney > _lastMoney)
        {
            PlaySfx(_resolvedSfxMoneyPickup);
        }

        _lastMoney = currentMoney;
    }

    private void HandleIntersectionWarning(float distanceMeters)
    {
        PlaySfx(_resolvedSfxIntersectionWarning);
    }

    private void HandleGameOver()
    {
        _isGameOver = true;
        StopPoliceSiren();
        PlaySfx(_resolvedSfxGameOver);
    }

    private void HandlePhaseChanged(GamePhase newPhase)
    {
        if (newPhase == GamePhase.ResidentialCondos)
        {
            PlaySfx(_resolvedSfxLevelComplete);
        }
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        // Regla de 3.ª vida: reproducir daño únicamente mientras siga con vida (currentHealth > 0);
        // al perder la última vida (currentHealth == 0) suena exclusivamente sfxGameOver sin superponerse.
        if (currentHealth < _lastHealth && currentHealth > 0)
        {
            PlaySfx(_resolvedSfxDamage);
        }

        _lastHealth = currentHealth;
    }

    private void HandleJumpStateChanged(bool isJumping)
    {
        if (isJumping)
        {
            PlaySfx(_resolvedSfxJump);
        }
    }

    private void HandleShootCooldownChanged(float remainingSeconds, float totalDuration)
    {
        // El disparo real se detecta únicamente cuando el cooldown se reinicia al máximo tras ejecutar TryShoot
        bool shotExecuted = totalDuration <= 0f || remainingSeconds > _lastShootCooldownRemaining;
        _lastShootCooldownRemaining = remainingSeconds;

        if (shotExecuted)
        {
            PlaySfx(_resolvedSfxShoot);
        }
    }

    private void HandleShootDenied()
    {
        PlayCooldownDeny();
    }

    private void HandleBrakingStateChanged(bool isBraking)
    {
        if (isBraking)
        {
            PlaySfx(_resolvedSfxBrakeActivate);
        }
    }

    private void PlaySfx(AudioClip clip)
    {
        if (clip == null || _sfxSource == null)
        {
            return;
        }

        float volume = GetMasterVolume() * GetSfxVolume();
        _sfxSource.PlayOneShot(clip, volume);
        LastPlayedSfxName = clip.name;
        PlayedSfxCount++;
    }

    // --- Modulación Continua del Motor y Atenuación en Game Over ---

    private void UpdateLoopingLayers(float deltaTime)
    {
        bool inMainMenu = _isInMainMenu || (_gameManager != null && _gameManager.IsInMainMenu);
        if (inMainMenu)
        {
            if (_musicSource != null && _musicSource.isPlaying)
            {
                _musicSource.Stop();
            }

            if (_engineSource != null && _engineSource.isPlaying)
            {
                _engineSource.Stop();
            }

            if (_sirenSource != null && _sirenSource.isPlaying)
            {
                StopPoliceSiren();
            }

            return;
        }

        bool isPaused = _isPaused || (_gameManager != null && _gameManager.IsPaused);
        if (isPaused)
        {
            return;
        }

        float masterVolume = GetMasterVolume();
        float lerpSpeed = GetEnginePitchLerpSpeed();
        float lerpFactor = Mathf.Clamp01(lerpSpeed * deltaTime);

        bool isStoppedOrGameOver = _isGameOver
            || (_gameManager != null && _gameManager.IsGameOver)
            || (_worldSpeedController != null && _worldSpeedController.IsStopped);

        if (isStoppedOrGameOver)
        {
            if (_engineSource != null)
            {
                _engineSource.pitch = Mathf.Lerp(_engineSource.pitch, GameOverEngineMinPitch, lerpFactor);
                _engineSource.volume = Mathf.MoveTowards(_engineSource.volume, 0f, Mathf.Max(0.5f, lerpSpeed * 0.25f) * deltaTime);

                if (_engineSource.volume <= SilenceThreshold)
                {
                    _engineSource.volume = 0f;
                    if (_engineSource.isPlaying)
                    {
                        _engineSource.Stop();
                    }
                }
            }

            if (_musicSource != null)
            {
                _musicSource.volume = Mathf.MoveTowards(_musicSource.volume, 0f, Mathf.Max(0.4f, lerpSpeed * 0.2f) * deltaTime);

                if (_musicSource.volume <= SilenceThreshold)
                {
                    _musicSource.volume = 0f;
                    if (_musicSource.isPlaying)
                    {
                        _musicSource.Stop();
                    }
                }
            }

            return;
        }

        if (_engineSource != null)
        {
            float baseSpeed = GetBaseWorldSpeed();
            float brakeMultiplier = _playerConfig != null ? _playerConfig.BrakeSpeedMultiplier : 0.5f;
            float brakeSpeed = baseSpeed * Mathf.Clamp(brakeMultiplier, 0.1f, 0.95f);
            float currentSpeed = _worldSpeedController != null ? _worldSpeedController.CurrentWorldSpeed : baseSpeed;

            float basePitch = GetEngineBasePitch();
            float brakePitch = GetEngineBrakePitch();
            float targetPitch;

            if (currentSpeed >= brakeSpeed)
            {
                float speedRatio = Mathf.InverseLerp(brakeSpeed, baseSpeed, currentSpeed);
                targetPitch = Mathf.Lerp(brakePitch, basePitch, speedRatio);
            }
            else
            {
                float stopRatio = brakeSpeed > 0f ? Mathf.Clamp01(currentSpeed / brakeSpeed) : 0f;
                targetPitch = Mathf.Lerp(GameOverEngineMinPitch, brakePitch, stopRatio);
            }

            _engineSource.pitch = Mathf.Lerp(_engineSource.pitch, targetPitch, lerpFactor);
            _engineSource.volume = Mathf.Lerp(_engineSource.volume, masterVolume * GetEngineVolume(), lerpFactor);

            if (_engineSource.clip != null && !_engineSource.isPlaying)
            {
                _engineSource.Play();
            }
        }

        if (_musicSource != null)
        {
            _musicSource.volume = Mathf.Lerp(_musicSource.volume, masterVolume * GetMusicVolume(), lerpFactor);

            if (_musicSource.clip != null && !_musicSource.isPlaying)
            {
                _musicSource.Play();
            }
        }
    }

    // --- Helpers de Configuración ---

    private float GetMasterVolume() => _runtimeMasterVolume;
    private float GetMusicVolume() => _audioConfig != null ? _audioConfig.MusicVolume : 0.45f;
    private float GetEngineVolume() => _audioConfig != null ? _audioConfig.EngineVolume : 0.25f;
    private float GetSfxVolume() => _audioConfig != null ? _audioConfig.SfxVolume : 0.75f;
    private float GetEngineBasePitch() => _audioConfig != null ? _audioConfig.EngineBasePitch : 1.0f;
    private float GetEngineBrakePitch() => _audioConfig != null ? _audioConfig.EngineBrakePitch : 0.65f;
    private float GetEnginePitchLerpSpeed() => _audioConfig != null && _audioConfig.EnginePitchLerpSpeed > 0f ? _audioConfig.EnginePitchLerpSpeed : 5f;
    private float GetPoliceSirenMaxDuration() => _audioConfig != null && _audioConfig.PoliceSirenMaxDuration > 0f ? _audioConfig.PoliceSirenMaxDuration : 3.5f;
    private float GetPoliceSirenFadeOut() => _audioConfig != null && _audioConfig.PoliceSirenFadeOut >= 0f ? _audioConfig.PoliceSirenFadeOut : 0.5f;
    private float GetBaseWorldSpeed()
    {
        if (_worldSpeedController != null && _worldSpeedController.CurrentBaseWorldSpeed > 0f)
        {
            return _worldSpeedController.CurrentBaseWorldSpeed;
        }

        return _playerConfig != null && _playerConfig.BaseWorldSpeed > 0f
            ? _playerConfig.BaseWorldSpeed
            : Mathf.Max(1f, _cachedBaseWorldSpeed);
    }

    // --- Síntesis Procedural de Respaldo (AudioClip.Create) ---

    private static AudioClip CreateProceduralBgmLoop()
    {
        // Bucle musical urbano rítmico de 4 segundos con progresión suave sin cortes
        const float duration = 4.0f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];

        float[] bassNotes = { 110f, 110f, 130.81f, 146.83f, 130.81f, 130.81f, 164.81f, 146.83f };
        float[] padNotes = { 220f, 261.63f, 293.66f, 261.63f };
        float stepDuration = duration / bassNotes.Length;
        float padDuration = duration / padNotes.Length;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / ProceduralSampleRate;
            int stepIndex = Mathf.Min(bassNotes.Length - 1, Mathf.FloorToInt(t / stepDuration));
            float stepLocalT = t - (stepIndex * stepDuration);
            float stepNorm = stepLocalT / stepDuration;

            float bassFreq = bassNotes[stepIndex];
            float bassEnv = Mathf.Clamp01(stepNorm / 0.08f) * Mathf.Exp(-stepNorm * 3.2f);
            float bassWave = (Mathf.Sin(2f * Mathf.PI * bassFreq * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * bassFreq * t)) * bassEnv;

            int padIndex = Mathf.Min(padNotes.Length - 1, Mathf.FloorToInt(t / padDuration));
            float padFreq = padNotes[padIndex];
            float padLocalNorm = (t - (padIndex * padDuration)) / padDuration;
            float padEnv = Mathf.Sin(padLocalNorm * Mathf.PI);
            float padWave = (Mathf.Sin(2f * Mathf.PI * padFreq * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * (padFreq * 1.5f) * t)) * 0.25f * padEnv;

            samples[i] = Mathf.Clamp((bassWave * 0.28f) + (padWave * 0.18f), -0.6f, 0.6f);
        }

        return BuildAudioClip("Procedural_BGM_Level1", samples);
    }

    private static AudioClip CreateProceduralEngineLoop()
    {
        // Bucle continuo de 1 segundo con frecuencias enteras para evitar clics al repetir
        const float duration = 1.0f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / ProceduralSampleRate;
            float flutter = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 14f * t);
            float fundamental = Mathf.Sin(2f * Mathf.PI * 68f * t);
            float secondHarmonic = 0.45f * Mathf.Sin(2f * Mathf.PI * 136f * t);
            float thirdHarmonic = 0.2f * Mathf.Sin(2f * Mathf.PI * 204f * t);
            samples[i] = (fundamental + secondHarmonic + thirdHarmonic) * 0.22f * flutter;
        }

        return BuildAudioClip("Procedural_EngineLoop", samples);
    }

    private static AudioClip CreateProceduralMoneyPickup()
    {
        const float duration = 0.18f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / ProceduralSampleRate;
            float norm = t / duration;
            float freq = norm < 0.42f ? 987.77f : 1318.51f;
            float env = Mathf.Clamp01(norm / 0.04f) * Mathf.Exp(-norm * 4.5f);
            samples[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freq * t)) * 0.35f * env;
        }

        return BuildAudioClip("Procedural_SfxMoneyPickup", samples);
    }

    private static AudioClip CreateProceduralJump()
    {
        const float duration = 0.22f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float norm = (float)i / sampleCount;
            float freq = Mathf.Lerp(210f, 580f, norm);
            phase += 2f * Mathf.PI * freq / ProceduralSampleRate;
            float env = Mathf.Sin(norm * Mathf.PI) * Mathf.Exp(-norm * 1.4f);
            samples[i] = Mathf.Sin(phase) * 0.4f * env;
        }

        return BuildAudioClip("Procedural_SfxJump", samples);
    }

    private static AudioClip CreateProceduralShoot()
    {
        const float duration = 0.16f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;
        uint noiseState = 2463534242u;

        for (int i = 0; i < sampleCount; i++)
        {
            float norm = (float)i / sampleCount;
            float freq = Mathf.Lerp(740f, 150f, norm * norm);
            phase += 2f * Mathf.PI * freq / ProceduralSampleRate;
            float env = Mathf.Clamp01(norm / 0.03f) * Mathf.Exp(-norm * 6.0f);
            float noise = NextNoiseSample(ref noiseState) * 0.25f * Mathf.Exp(-norm * 10f);
            samples[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.45f + noise) * env, -0.8f, 0.8f);
        }

        return BuildAudioClip("Procedural_SfxShoot", samples);
    }

    private static AudioClip CreateProceduralBrakeActivate()
    {
        const float duration = 0.28f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;
        uint noiseState = 1357924680u;
        float filteredNoise = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float norm = (float)i / sampleCount;
            float freq = Mathf.Lerp(320f, 110f, norm);
            phase += 2f * Mathf.PI * freq / ProceduralSampleRate;
            float rawNoise = NextNoiseSample(ref noiseState);
            filteredNoise = Mathf.Lerp(filteredNoise, rawNoise, 0.22f);
            float env = Mathf.Clamp01(norm / 0.06f) * Mathf.Exp(-norm * 3.8f);
            samples[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.28f + filteredNoise * 0.32f) * env, -0.75f, 0.75f);
        }

        return BuildAudioClip("Procedural_SfxBrakeActivate", samples);
    }

    private static AudioClip CreateProceduralDamage()
    {
        const float duration = 0.28f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;
        uint noiseState = 987654321u;

        for (int i = 0; i < sampleCount; i++)
        {
            float norm = (float)i / sampleCount;
            float freq = Mathf.Lerp(185f, 55f, norm);
            phase += 2f * Mathf.PI * freq / ProceduralSampleRate;
            float env = Mathf.Clamp01(norm / 0.02f) * Mathf.Exp(-norm * 5.0f);
            float crunch = Mathf.Sign(Mathf.Sin(phase)) * 0.35f + NextNoiseSample(ref noiseState) * 0.28f;
            samples[i] = Mathf.Clamp(crunch * env, -0.8f, 0.8f);
        }

        return BuildAudioClip("Procedural_SfxDamage", samples);
    }

    private static AudioClip CreateProceduralIntersectionWarning()
    {
        const float duration = 0.44f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / ProceduralSampleRate;
            bool firstBeep = t < 0.16f;
            bool secondBeep = t >= 0.24f && t < 0.42f;

            if (!firstBeep && !secondBeep)
            {
                samples[i] = 0f;
                continue;
            }

            float localT = firstBeep ? t / 0.16f : (t - 0.24f) / 0.18f;
            float env = Mathf.Sin(localT * Mathf.PI);
            float freq = firstBeep ? 880f : 1046.5f;
            samples[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * freq * t)) * 0.35f * env;
        }

        return BuildAudioClip("Procedural_SfxIntersectionWarning", samples);
    }

    private static AudioClip CreateProceduralGameOver()
    {
        const float duration = 0.72f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];
        float[] notes = { 392f, 329.63f, 261.63f };
        float noteDuration = duration / notes.Length;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / ProceduralSampleRate;
            int noteIndex = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / noteDuration));
            float localNorm = (t - (noteIndex * noteDuration)) / noteDuration;
            float freq = notes[noteIndex];
            float env = Mathf.Clamp01(localNorm / 0.06f) * Mathf.Exp(-localNorm * 2.8f);
            samples[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freq * t)) * 0.38f * env;
        }

        return BuildAudioClip("Procedural_SfxGameOver", samples);
    }

    private static AudioClip CreateProceduralLevelComplete()
    {
        const float duration = 0.72f;
        int sampleCount = Mathf.RoundToInt(ProceduralSampleRate * duration);
        float[] samples = new float[sampleCount];
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        float noteDuration = duration / notes.Length;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / ProceduralSampleRate;
            int noteIndex = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / noteDuration));
            float localNorm = (t - (noteIndex * noteDuration)) / noteDuration;
            float freq = notes[noteIndex];
            float env = Mathf.Clamp01(localNorm / 0.05f) * Mathf.Exp(-localNorm * 2.5f);
            samples[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * freq * t)) * 0.38f * env;
        }

        return BuildAudioClip("Procedural_SfxLevelComplete", samples);
    }

    private static AudioClip BuildAudioClip(string clipName, float[] samples)
    {
        AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, ProceduralSampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float NextNoiseSample(ref uint state)
    {
        state = state * 1664525u + 1013904223u;
        return ((state >> 9) / 4194304f) - 1f;
    }
}
