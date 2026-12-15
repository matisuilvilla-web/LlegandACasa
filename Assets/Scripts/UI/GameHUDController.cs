using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// Controla la interfaz completa del HUD, Menú Principal y Pausa en UI Toolkit suscribiéndose a eventos desacoplados
[RequireComponent(typeof(UIDocument))]
public class GameHUDController : MonoBehaviour
{
    private const string HiddenClass = "hidden";

    private const string HealthSlotHighClass = "health-slot--high";
    private const string HealthSlotMediumClass = "health-slot--medium";
    private const string HealthSlotLowClass = "health-slot--low";
    private const string HealthSlotEmptyClass = "health-slot--empty";

    private const string HealthPanelMediumClass = "health-panel--medium";
    private const string HealthPanelLowClass = "health-panel--low";

    private const string ProgressFillCompleteClass = "progress-bar-fill--complete";
    private const string MoneyDeltaPositiveClass = "money-delta--positive";
    private const string MoneyDeltaNegativeClass = "money-delta--negative";

    private const string AbilityCardReadyClass = "ability-card--ready";
    private const string AbilityCardActiveClass = "ability-card--active";
    private const string AbilityCardCooldownClass = "ability-card--cooldown";

    private const string AbilityStatusReadyClass = "ability-status--ready";
    private const string AbilityStatusActiveClass = "ability-status--active";
    private const string AbilityStatusCooldownClass = "ability-status--cooldown";

    private const string AbilityBarReadyClass = "ability-bar-fill--ready";
    private const string AbilityBarActiveClass = "ability-bar-fill--active";
    private const string AbilityBarCooldownClass = "ability-bar-fill--cooldown";

    private const string AmmoSlotFilledClass = "ammo-slot--filled";
    private const string AmmoSlotEmptyClass = "ammo-slot--empty";
    private const string PoliceDangerBadgeBelowBannerClass = "police-danger-badge--below-banner";

    private static readonly NumberFormatInfo ClpNumberFormat = new NumberFormatInfo
    {
        NumberGroupSeparator = ".",
        NumberDecimalDigits = 0
    };

    [Header("UI Document")]
    [SerializeField] private UIDocument _uiDocument;

    [Header("Gameplay References")]
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private WorldSpeedController _worldSpeedController;
    [SerializeField] private PlayerCombat _playerCombat;
    [SerializeField] private AudioManager _audioManager;

    [Header("Optional Config References")]
    [SerializeField] private ProgressionConfigSO _progressionConfig;
    [SerializeField] private PlayerConfigSO _playerConfig;

    [Header("HUD Timings")]
    [SerializeField] private float _intersectionWarningDuration = 3.0f;
    [SerializeField] private float _damageFlashDuration = 0.25f;
    [SerializeField] private float _moneyDeltaDuration = 0.8f;

    // Contenedores de HUD en partida
    private VisualElement _topBar;
    private VisualElement _abilitiesContainer;

    // Elementos visuales cacheados del árbol UXML
    private VisualElement _healthPanel;
    private Label _healthValueLabel;
    private readonly VisualElement[] _healthSlots = new VisualElement[3];

    private Label _phaseLabel;
    private Label _progressPercentLabel;
    private Label _moneyLabel;
    private Label _moneyDeltaLabel;
    private VisualElement _progressBarFill;

    private VisualElement _intersectionWarningBanner;
    private Label _intersectionWarningDistanceLabel;

    private VisualElement _brakeCard;
    private Label _brakeStatusLabel;
    private VisualElement _brakeBarFill;

    private VisualElement _shootCard;
    private Label _shootStatusLabel;
    private VisualElement _shootBarFill;
    private readonly VisualElement[] _ammoSlots = new VisualElement[4];

    private VisualElement _damageFlashOverlay;
    private VisualElement _policeDangerOverlay;
    private VisualElement _policeDangerBadge;
    private Label _policeDangerLabel;

    // Overlays de Menú Principal y Pausa
    private VisualElement _mainMenuOverlay;
    private Button _playButton;
    private Slider _menuVolumeSlider;
    private Label _menuVolumeValueLabel;

    private VisualElement _pauseOverlay;
    private Button _resumeButton;
    private Button _pauseCloseButton;
    private Button _pauseRestartButton;
    private Slider _pauseVolumeSlider;
    private Label _pauseVolumeValueLabel;

    // Paneles de Progresión y Game Over
    private VisualElement _level2Panel;
    private Button _continueFreeButton;
    private Button _level2CloseButton;
    private Button _restartLevel1Button;

    private VisualElement _gameOverOverlay;
    private Label _gameOverMoneyLabel;
    private Button _retryButton;

    private float _intersectionWarningTimer;
    private float _damageFlashTimer;
    private float _policeDangerTimer;
    private float _policeDangerDuration;
    private float _moneyDeltaTimer;
    private int _lastKnownHealth = -1;
    private int _lastKnownMoney;
    private float _brakeActiveRemaining;
    private float _brakeCooldownTotal;
    private float _shootDeniedFlashTimer;
    private bool _isSubscribed;
    private bool _callbacksBound;

    public bool IsPoliceDangerOverlayVisible => _policeDangerOverlay != null && !_policeDangerOverlay.ClassListContains(HiddenClass);

    private void Awake()
    {
        ResolveReferences();
        _brakeCooldownTotal = GetConfiguredBrakeCooldown();
    }

    private void OnEnable()
    {
        ResolveReferences();
        BindVisualElements();
        SubscribeEvents();
        RefreshAllViews();
    }

    private void Start()
    {
        // Sincroniza nuevamente tras el Awake de los demás sistemas para reflejar salud y estado inicial exactos
        RefreshAllViews();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        UnbindInteractiveCallbacks();
    }

    private void Update()
    {
        UpdateIntersectionWarningPulse();
        UpdateDamageFlash();
        UpdatePoliceDangerOverlay();
        UpdateMoneyDeltaAnimation();
        UpdateActiveBrakeBar();
        UpdateShootAmmoBar();
    }

    private void ResolveReferences()
    {
        if (_uiDocument == null)
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        if (_playerHealth == null)
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (_worldSpeedController == null)
        {
            _worldSpeedController = FindFirstObjectByType<WorldSpeedController>();
        }

        if (_playerCombat == null)
        {
            _playerCombat = FindFirstObjectByType<PlayerCombat>();
        }

        if (_audioManager == null)
        {
            _audioManager = FindFirstObjectByType<AudioManager>();
        }
    }

    private void BindVisualElements()
    {
        if (_uiDocument == null)
        {
            return;
        }

        VisualElement root = _uiDocument.rootVisualElement;
        if (root == null)
        {
            return;
        }

        UnbindInteractiveCallbacks();

        _topBar = root.Q<VisualElement>("top-bar");
        _abilitiesContainer = root.Q<VisualElement>("abilities-container");

        _healthPanel = root.Q<VisualElement>("health-panel");
        _healthValueLabel = root.Q<Label>("health-value-label");
        _healthSlots[0] = root.Q<VisualElement>("health-slot-0");
        _healthSlots[1] = root.Q<VisualElement>("health-slot-1");
        _healthSlots[2] = root.Q<VisualElement>("health-slot-2");

        _phaseLabel = root.Q<Label>("phase-label");
        _progressPercentLabel = root.Q<Label>("progress-percent-label");
        _moneyLabel = root.Q<Label>("money-label");
        _moneyDeltaLabel = root.Q<Label>("money-delta-label");
        _progressBarFill = root.Q<VisualElement>("progress-bar-fill");

        _intersectionWarningBanner = root.Q<VisualElement>("intersection-warning-banner");
        _intersectionWarningDistanceLabel = root.Q<Label>("intersection-warning-distance");

        _brakeCard = root.Q<VisualElement>("brake-card");
        _brakeStatusLabel = root.Q<Label>("brake-status-label");
        _brakeBarFill = root.Q<VisualElement>("brake-bar-fill");

        _shootCard = root.Q<VisualElement>("shoot-card");
        _shootStatusLabel = root.Q<Label>("shoot-status-label");
        _shootBarFill = root.Q<VisualElement>("shoot-bar-fill");
        _ammoSlots[0] = root.Q<VisualElement>("ammo-slot-0");
        _ammoSlots[1] = root.Q<VisualElement>("ammo-slot-1");
        _ammoSlots[2] = root.Q<VisualElement>("ammo-slot-2");
        _ammoSlots[3] = root.Q<VisualElement>("ammo-slot-3");

        _damageFlashOverlay = root.Q<VisualElement>("damage-flash");
        _policeDangerOverlay = root.Q<VisualElement>("police-danger-overlay");
        _policeDangerBadge = root.Q<VisualElement>("police-danger-badge");
        _policeDangerLabel = root.Q<Label>("police-danger-label");

        _mainMenuOverlay = root.Q<VisualElement>("main-menu-overlay");
        _playButton = root.Q<Button>("btn-play");
        _menuVolumeSlider = root.Q<Slider>("menu-volume-slider");
        _menuVolumeValueLabel = root.Q<Label>("menu-volume-value");

        _pauseOverlay = root.Q<VisualElement>("pause-overlay");
        _resumeButton = root.Q<Button>("btn-resume");
        _pauseCloseButton = root.Q<Button>("btn-pause-close");
        _pauseRestartButton = root.Q<Button>("btn-pause-restart");
        _pauseVolumeSlider = root.Q<Slider>("pause-volume-slider");
        _pauseVolumeValueLabel = root.Q<Label>("pause-volume-value");

        _level2Panel = root.Q<VisualElement>("level2-panel");
        _continueFreeButton = root.Q<Button>("btn-continue-free");
        _level2CloseButton = root.Q<Button>("btn-level2-close");
        _restartLevel1Button = root.Q<Button>("btn-restart-level1");

        _gameOverOverlay = root.Q<VisualElement>("game-over-overlay");
        _gameOverMoneyLabel = root.Q<Label>("game-over-money-label");
        _retryButton = root.Q<Button>("btn-retry");

        if (_playButton != null)
        {
            _playButton.clicked += HandlePlayClicked;
        }

        if (_resumeButton != null)
        {
            _resumeButton.clicked += HandleResumeClicked;
        }

        if (_pauseCloseButton != null)
        {
            _pauseCloseButton.clicked += HandleResumeClicked;
        }

        if (_pauseRestartButton != null)
        {
            _pauseRestartButton.clicked += HandleRestartClicked;
        }

        if (_menuVolumeSlider != null)
        {
            _menuVolumeSlider.RegisterValueChangedCallback(HandleVolumeSliderChanged);
        }

        if (_pauseVolumeSlider != null)
        {
            _pauseVolumeSlider.RegisterValueChangedCallback(HandleVolumeSliderChanged);
        }

        if (_continueFreeButton != null)
        {
            _continueFreeButton.clicked += HandleContinueFreeClicked;
        }

        if (_level2CloseButton != null)
        {
            _level2CloseButton.clicked += HandleContinueFreeClicked;
        }

        if (_restartLevel1Button != null)
        {
            _restartLevel1Button.clicked += HandleRestartClicked;
        }

        if (_retryButton != null)
        {
            _retryButton.clicked += HandleRestartClicked;
        }

        _callbacksBound = true;
    }

    private void UnbindInteractiveCallbacks()
    {
        if (!_callbacksBound)
        {
            return;
        }

        if (_playButton != null)
        {
            _playButton.clicked -= HandlePlayClicked;
        }

        if (_resumeButton != null)
        {
            _resumeButton.clicked -= HandleResumeClicked;
        }

        if (_pauseCloseButton != null)
        {
            _pauseCloseButton.clicked -= HandleResumeClicked;
        }

        if (_pauseRestartButton != null)
        {
            _pauseRestartButton.clicked -= HandleRestartClicked;
        }

        if (_menuVolumeSlider != null)
        {
            _menuVolumeSlider.UnregisterValueChangedCallback(HandleVolumeSliderChanged);
        }

        if (_pauseVolumeSlider != null)
        {
            _pauseVolumeSlider.UnregisterValueChangedCallback(HandleVolumeSliderChanged);
        }

        if (_continueFreeButton != null)
        {
            _continueFreeButton.clicked -= HandleContinueFreeClicked;
        }

        if (_level2CloseButton != null)
        {
            _level2CloseButton.clicked -= HandleContinueFreeClicked;
        }

        if (_restartLevel1Button != null)
        {
            _restartLevel1Button.clicked -= HandleRestartClicked;
        }

        if (_retryButton != null)
        {
            _retryButton.clicked -= HandleRestartClicked;
        }

        _callbacksBound = false;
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
            _gameManager.OnPhaseChanged += HandlePhaseChanged;
            _gameManager.OnGameOver += HandleGameOver;
            _gameManager.OnIntersectionWarning += HandleIntersectionWarning;
            _gameManager.OnPoliceDangerWarning += HandlePoliceDangerWarning;
        }

        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged += HandleHealthChanged;
        }

        if (_worldSpeedController != null)
        {
            _worldSpeedController.OnBrakingStateChanged += HandleBrakingStateChanged;
            _worldSpeedController.OnBrakeCooldownChanged += HandleBrakeCooldownChanged;
        }

        if (_playerCombat != null)
        {
            _playerCombat.OnShootCooldownChanged += HandleShootCooldownChanged;
            _playerCombat.OnAmmoChanged += HandleAmmoChanged;
            _playerCombat.OnShootDenied += HandleShootDenied;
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
            _gameManager.OnPhaseChanged -= HandlePhaseChanged;
            _gameManager.OnGameOver -= HandleGameOver;
            _gameManager.OnIntersectionWarning -= HandleIntersectionWarning;
            _gameManager.OnPoliceDangerWarning -= HandlePoliceDangerWarning;
        }

        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged -= HandleHealthChanged;
        }

        if (_worldSpeedController != null)
        {
            _worldSpeedController.OnBrakingStateChanged -= HandleBrakingStateChanged;
            _worldSpeedController.OnBrakeCooldownChanged -= HandleBrakeCooldownChanged;
        }

        if (_playerCombat != null)
        {
            _playerCombat.OnShootCooldownChanged -= HandleShootCooldownChanged;
            _playerCombat.OnAmmoChanged -= HandleAmmoChanged;
            _playerCombat.OnShootDenied -= HandleShootDenied;
        }

        _isSubscribed = false;
    }

    private void RefreshAllViews()
    {
        int maxHealth = _playerHealth != null ? _playerHealth.MaxHealth : 3;
        int currentHealth = _playerHealth != null && _playerHealth.CurrentHealth > 0
            ? _playerHealth.CurrentHealth
            : (_playerHealth != null && _playerHealth.IsDead ? 0 : maxHealth);
        _lastKnownHealth = currentHealth;
        UpdateHealthView(currentHealth, maxHealth);
        HideDamageFlash();
        HidePoliceDangerOverlay();

        int currentMoney = _gameManager != null ? _gameManager.CurrentMoney : 0;
        _lastKnownMoney = currentMoney;
        UpdateMoneyView(currentMoney);
        HideMoneyDelta();

        GamePhase currentPhase = _gameManager != null ? _gameManager.CurrentPhase : GamePhase.UrbanCenter;
        UpdatePhaseHeader(currentPhase);

        if (_worldSpeedController != null)
        {
            if (_worldSpeedController.IsBraking)
            {
                _brakeActiveRemaining = GetConfiguredBrakeDuration();
                SetBrakeActiveVisual(1f);
            }
            else if (_worldSpeedController.IsBrakeOnCooldown)
            {
                HandleBrakeCooldownChanged(_worldSpeedController.BrakeCooldownRemaining);
            }
            else
            {
                SetBrakeReadyVisual();
            }
        }
        else
        {
            SetBrakeReadyVisual();
        }

        RefreshShootAmmoView();

        HideIntersectionWarning();

        float initialVolume = _audioManager != null ? _audioManager.MasterVolume : 1f;
        SyncVolumeSliders(initialVolume);

        bool inMainMenu = _gameManager != null && _gameManager.IsInMainMenu;
        bool isPaused = _gameManager != null && _gameManager.IsPaused;
        bool isGameOver = _gameManager != null && _gameManager.IsGameOver;

        SetGameplayHudVisible(!inMainMenu);

        if (inMainMenu)
        {
            _mainMenuOverlay?.RemoveFromClassList(HiddenClass);
            _pauseOverlay?.AddToClassList(HiddenClass);
            _gameOverOverlay?.AddToClassList(HiddenClass);
            _level2Panel?.AddToClassList(HiddenClass);
            return;
        }

        _mainMenuOverlay?.AddToClassList(HiddenClass);

        if (isGameOver)
        {
            _pauseOverlay?.AddToClassList(HiddenClass);
            HandleGameOver();
            return;
        }

        _gameOverOverlay?.AddToClassList(HiddenClass);

        if (isPaused)
        {
            _pauseOverlay?.RemoveFromClassList(HiddenClass);
        }
        else
        {
            _pauseOverlay?.AddToClassList(HiddenClass);
        }

        if (currentPhase == GamePhase.ResidentialCondos)
        {
            _level2Panel?.RemoveFromClassList(HiddenClass);
        }
        else
        {
            _level2Panel?.AddToClassList(HiddenClass);
        }
    }

    // --- Manejadores de Eventos ---

    private void HandleGameStarted()
    {
        _mainMenuOverlay?.AddToClassList(HiddenClass);
        _pauseOverlay?.AddToClassList(HiddenClass);
        SetGameplayHudVisible(true);
    }

    private void HandlePauseStateChanged(bool isPaused)
    {
        if (isPaused)
        {
            float currentVolume = _audioManager != null ? _audioManager.MasterVolume : 1f;
            SyncVolumeSliders(currentVolume);
            _pauseOverlay?.RemoveFromClassList(HiddenClass);
        }
        else
        {
            _pauseOverlay?.AddToClassList(HiddenClass);
        }
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        bool healthDecreased = _lastKnownHealth >= 0 && currentHealth < _lastKnownHealth;
        _lastKnownHealth = currentHealth;

        if (healthDecreased)
        {
            TriggerDamageFlash();
        }

        UpdateHealthView(currentHealth, maxHealth);
    }

    private void HandleMoneyChanged(int currentMoney)
    {
        int delta = currentMoney - _lastKnownMoney;
        _lastKnownMoney = currentMoney;

        UpdateMoneyView(currentMoney);

        if (delta != 0)
        {
            TriggerMoneyDelta(delta);
        }
    }

    private void HandlePhaseChanged(GamePhase newPhase)
    {
        UpdatePhaseHeader(newPhase);

        if (newPhase == GamePhase.ResidentialCondos && (_gameManager == null || !_gameManager.IsGameOver))
        {
            _level2Panel?.RemoveFromClassList(HiddenClass);
        }
    }

    private void HandleGameOver()
    {
        HideIntersectionWarning();
        HidePoliceDangerOverlay();
        _mainMenuOverlay?.AddToClassList(HiddenClass);
        _pauseOverlay?.AddToClassList(HiddenClass);
        _level2Panel?.AddToClassList(HiddenClass);

        int finalMoney = _gameManager != null ? _gameManager.CurrentMoney : 0;
        if (_gameOverMoneyLabel != null)
        {
            _gameOverMoneyLabel.text = $"Dinero final recaudado: {FormatClp(finalMoney)} CLP";
        }

        _gameOverOverlay?.RemoveFromClassList(HiddenClass);
    }

    private void HandleIntersectionWarning(float distanceMeters)
    {
        if (_intersectionWarningBanner == null)
        {
            return;
        }

        _intersectionWarningTimer = _intersectionWarningDuration;
        _intersectionWarningBanner.RemoveFromClassList(HiddenClass);
        _intersectionWarningBanner.style.opacity = 1f;
        _intersectionWarningBanner.style.scale = new Scale(Vector2.one);

        if (_intersectionWarningDistanceLabel != null)
        {
            _intersectionWarningDistanceLabel.text = distanceMeters > 0f
                ? $"A {distanceMeters:F0} M — PREPARA EL FRENO TÁCTICO"
                : "PREPARA EL FRENO TÁCTICO";
        }
    }

    private void HandlePoliceDangerWarning(float duration)
    {
        if (_policeDangerOverlay == null)
        {
            return;
        }

        if (_gameManager != null && (_gameManager.IsInMainMenu || _gameManager.IsGameOver))
        {
            return;
        }

        _policeDangerDuration = Mathf.Max(0.1f, duration);
        _policeDangerTimer = _policeDangerDuration;
        _policeDangerOverlay.RemoveFromClassList(HiddenClass);
        _policeDangerOverlay.style.opacity = 1f;

        if (_policeDangerLabel != null)
        {
            _policeDangerLabel.text = "¡DISPARO!";
        }

        UpdatePoliceDangerBadgePosition();
    }

    private void HandleBrakingStateChanged(bool isBraking)
    {
        if (isBraking)
        {
            _brakeActiveRemaining = GetConfiguredBrakeDuration();
            SetBrakeActiveVisual(1f);
            return;
        }

        _brakeActiveRemaining = 0f;

        if (_worldSpeedController != null && _worldSpeedController.IsBrakeOnCooldown)
        {
            HandleBrakeCooldownChanged(_worldSpeedController.BrakeCooldownRemaining);
        }
        else
        {
            SetBrakeReadyVisual();
        }
    }

    private void HandleBrakeCooldownChanged(float remainingSeconds)
    {
        if (_worldSpeedController != null && _worldSpeedController.IsBraking)
        {
            return;
        }

        if (remainingSeconds <= 0.01f)
        {
            _brakeCooldownTotal = GetConfiguredBrakeCooldown();
            SetBrakeReadyVisual();
            return;
        }

        if (remainingSeconds > _brakeCooldownTotal)
        {
            _brakeCooldownTotal = remainingSeconds;
        }

        float total = Mathf.Max(0.1f, _brakeCooldownTotal);
        float fillPercent = (1f - Mathf.Clamp01(remainingSeconds / total)) * 100f;

        ApplyAbilityStateClasses(
            _brakeCard,
            _brakeStatusLabel,
            _brakeBarFill,
            AbilityCardCooldownClass,
            AbilityStatusCooldownClass,
            AbilityBarCooldownClass);

        if (_brakeStatusLabel != null)
        {
            _brakeStatusLabel.text = remainingSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";
        }

        if (_brakeBarFill != null)
        {
            _brakeBarFill.style.width = Length.Percent(fillPercent);
        }
    }

    private void HandleShootCooldownChanged(float remainingSeconds, float totalDuration)
    {
        RefreshShootAmmoView();
    }

    private void HandleAmmoChanged(int currentAmmo, int maxAmmo)
    {
        RefreshShootAmmoView();
    }

    private void HandleShootDenied()
    {
        _shootDeniedFlashTimer = 0.22f;
        RefreshShootAmmoView();
    }

    // --- Botones y Controles Interactivos ---

    private void HandlePlayClicked()
    {
        _gameManager?.StartGame();
    }

    private void HandleResumeClicked()
    {
        if (_gameManager != null && _gameManager.IsPaused)
        {
            _gameManager.TogglePause();
        }
    }

    private void HandleVolumeSliderChanged(ChangeEvent<float> evt)
    {
        float clampedVolume = Mathf.Clamp01(evt.newValue);
        _audioManager?.SetMasterVolume(clampedVolume);
        SyncVolumeSliders(clampedVolume);
    }

    private void SyncVolumeSliders(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        string percentText = $"{Mathf.RoundToInt(clamped * 100f)}%";

        _menuVolumeSlider?.SetValueWithoutNotify(clamped);
        _pauseVolumeSlider?.SetValueWithoutNotify(clamped);

        if (_menuVolumeValueLabel != null)
        {
            _menuVolumeValueLabel.text = percentText;
        }

        if (_pauseVolumeValueLabel != null)
        {
            _pauseVolumeValueLabel.text = percentText;
        }
    }

    private void HandleContinueFreeClicked()
    {
        _level2Panel?.AddToClassList(HiddenClass);
    }

    private void HandleRestartClicked()
    {
        RestartActiveScene();
    }

    private void RestartActiveScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // --- Actualización Visual ---

    private void SetGameplayHudVisible(bool visible)
    {
        if (visible)
        {
            _topBar?.RemoveFromClassList(HiddenClass);
            _abilitiesContainer?.RemoveFromClassList(HiddenClass);
        }
        else
        {
            _topBar?.AddToClassList(HiddenClass);
            _abilitiesContainer?.AddToClassList(HiddenClass);
            HidePoliceDangerOverlay();
        }
    }

    private void UpdateHealthView(int currentHealth, int maxHealth)
    {
        int clampedHealth = Mathf.Clamp(currentHealth, 0, Mathf.Max(1, maxHealth));

        if (_healthValueLabel != null)
        {
            _healthValueLabel.text = $"{clampedHealth} / {maxHealth}";
        }

        string activeSlotClass;
        if (clampedHealth >= 3 || (maxHealth > 0 && clampedHealth == maxHealth))
        {
            activeSlotClass = HealthSlotHighClass;
        }
        else if (clampedHealth == 2)
        {
            activeSlotClass = HealthSlotMediumClass;
        }
        else
        {
            activeSlotClass = HealthSlotLowClass;
        }

        if (_healthPanel != null)
        {
            _healthPanel.RemoveFromClassList(HealthPanelMediumClass);
            _healthPanel.RemoveFromClassList(HealthPanelLowClass);

            if (activeSlotClass == HealthSlotMediumClass)
            {
                _healthPanel.AddToClassList(HealthPanelMediumClass);
            }
            else if (activeSlotClass == HealthSlotLowClass)
            {
                _healthPanel.AddToClassList(HealthPanelLowClass);
            }
        }

        for (int i = 0; i < _healthSlots.Length; i++)
        {
            VisualElement slot = _healthSlots[i];
            if (slot == null)
            {
                continue;
            }

            slot.RemoveFromClassList(HealthSlotHighClass);
            slot.RemoveFromClassList(HealthSlotMediumClass);
            slot.RemoveFromClassList(HealthSlotLowClass);
            slot.RemoveFromClassList(HealthSlotEmptyClass);

            slot.AddToClassList(i < clampedHealth ? activeSlotClass : HealthSlotEmptyClass);
        }
    }

    private void UpdateMoneyView(int currentMoney)
    {
        int targetMoney = GetLevel2Threshold();
        float progress = targetMoney > 0 ? Mathf.Clamp01((float)currentMoney / targetMoney) : 1f;
        float percent = progress * 100f;

        if (_moneyLabel != null)
        {
            _moneyLabel.text = $"{FormatClp(currentMoney)} / {FormatClp(targetMoney)} CLP";
        }

        if (_progressPercentLabel != null)
        {
            _progressPercentLabel.text = $"{Mathf.RoundToInt(percent)}%";
        }

        if (_progressBarFill != null)
        {
            _progressBarFill.style.width = Length.Percent(percent);

            if (progress >= 1f)
            {
                _progressBarFill.AddToClassList(ProgressFillCompleteClass);
            }
            else
            {
                _progressBarFill.RemoveFromClassList(ProgressFillCompleteClass);
            }
        }
    }

    private void TriggerMoneyDelta(int delta)
    {
        if (_moneyDeltaLabel == null)
        {
            return;
        }

        _moneyDeltaTimer = Mathf.Max(0.1f, _moneyDeltaDuration);
        _moneyDeltaLabel.text = delta > 0
            ? $"+{FormatClp(delta)}"
            : $"-{FormatClp(-delta)}";

        _moneyDeltaLabel.RemoveFromClassList(MoneyDeltaPositiveClass);
        _moneyDeltaLabel.RemoveFromClassList(MoneyDeltaNegativeClass);
        _moneyDeltaLabel.AddToClassList(delta > 0 ? MoneyDeltaPositiveClass : MoneyDeltaNegativeClass);

        _moneyDeltaLabel.RemoveFromClassList(HiddenClass);
        _moneyDeltaLabel.style.opacity = 1f;
        _moneyDeltaLabel.style.translate = new Translate(0f, 0f, 0f);
    }

    private void UpdateMoneyDeltaAnimation()
    {
        if (_moneyDeltaTimer <= 0f || _moneyDeltaLabel == null)
        {
            return;
        }

        _moneyDeltaTimer -= Time.deltaTime;
        if (_moneyDeltaTimer <= 0f)
        {
            HideMoneyDelta();
            return;
        }

        float duration = Mathf.Max(0.1f, _moneyDeltaDuration);
        float normalizedRemaining = Mathf.Clamp01(_moneyDeltaTimer / duration);
        float elapsedProgress = 1f - normalizedRemaining;

        _moneyDeltaLabel.style.opacity = normalizedRemaining;
        _moneyDeltaLabel.style.translate = new Translate(0f, -12f * elapsedProgress, 0f);
    }

    private void HideMoneyDelta()
    {
        _moneyDeltaTimer = 0f;
        if (_moneyDeltaLabel != null)
        {
            _moneyDeltaLabel.style.opacity = 0f;
            _moneyDeltaLabel.style.translate = new Translate(0f, 0f, 0f);
            _moneyDeltaLabel.AddToClassList(HiddenClass);
        }
    }

    private void UpdatePhaseHeader(GamePhase phase)
    {
        if (_phaseLabel == null)
        {
            return;
        }

        _phaseLabel.text = phase == GamePhase.ResidentialCondos
            ? "NIVEL 2 · SUBURBIOS (MODO LIBRE)"
            : "NIVEL 1 · CENTRO URBANO";
    }

    private void UpdateIntersectionWarningPulse()
    {
        if (_intersectionWarningTimer <= 0f || _intersectionWarningBanner == null)
        {
            return;
        }

        _intersectionWarningTimer -= Time.deltaTime;
        if (_intersectionWarningTimer <= 0f)
        {
            HideIntersectionWarning();
            return;
        }

        float elapsed = _intersectionWarningDuration - _intersectionWarningTimer;
        float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 9f);
        _intersectionWarningBanner.style.opacity = Mathf.Lerp(0.76f, 1.0f, pulse);
        float scaleFactor = Mathf.Lerp(0.985f, 1.035f, pulse);
        _intersectionWarningBanner.style.scale = new Scale(new Vector2(scaleFactor, scaleFactor));
    }

    private void HideIntersectionWarning()
    {
        _intersectionWarningTimer = 0f;
        if (_intersectionWarningBanner != null)
        {
            _intersectionWarningBanner.AddToClassList(HiddenClass);
            _intersectionWarningBanner.style.opacity = 1f;
            _intersectionWarningBanner.style.scale = new Scale(Vector2.one);
        }
    }

    private void TriggerDamageFlash()
    {
        if (_damageFlashOverlay == null)
        {
            return;
        }

        _damageFlashTimer = Mathf.Max(0.01f, _damageFlashDuration);
        _damageFlashOverlay.RemoveFromClassList(HiddenClass);
        _damageFlashOverlay.style.opacity = 1f;
    }

    private void UpdateDamageFlash()
    {
        if (_damageFlashTimer <= 0f || _damageFlashOverlay == null)
        {
            return;
        }

        _damageFlashTimer -= Time.deltaTime;
        if (_damageFlashTimer <= 0f)
        {
            HideDamageFlash();
            return;
        }

        float normalizedRemaining = Mathf.Clamp01(_damageFlashTimer / Mathf.Max(0.01f, _damageFlashDuration));
        _damageFlashOverlay.style.opacity = normalizedRemaining;
    }

    private void HideDamageFlash()
    {
        _damageFlashTimer = 0f;
        if (_damageFlashOverlay != null)
        {
            _damageFlashOverlay.style.opacity = 0f;
            _damageFlashOverlay.AddToClassList(HiddenClass);
        }
    }

    private void UpdatePoliceDangerOverlay()
    {
        if (_policeDangerTimer <= 0f || _policeDangerOverlay == null)
        {
            return;
        }

        _policeDangerTimer -= Time.deltaTime;
        if (_policeDangerTimer <= 0f)
        {
            HidePoliceDangerOverlay();
            return;
        }

        float elapsed = Mathf.Max(0f, _policeDangerDuration - _policeDangerTimer);
        float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 28f);
        _policeDangerOverlay.style.opacity = Mathf.Lerp(0.55f, 1.0f, pulse);
        UpdatePoliceDangerBadgePosition();
    }

    private void UpdatePoliceDangerBadgePosition()
    {
        if (_policeDangerBadge == null)
        {
            return;
        }

        bool bannerVisible = _intersectionWarningTimer > 0f
            && _intersectionWarningBanner != null
            && !_intersectionWarningBanner.ClassListContains(HiddenClass);

        if (bannerVisible)
        {
            _policeDangerBadge.AddToClassList(PoliceDangerBadgeBelowBannerClass);
        }
        else
        {
            _policeDangerBadge.RemoveFromClassList(PoliceDangerBadgeBelowBannerClass);
        }
    }

    private void HidePoliceDangerOverlay()
    {
        _policeDangerTimer = 0f;
        _policeDangerDuration = 0f;
        if (_policeDangerOverlay != null)
        {
            _policeDangerOverlay.style.opacity = 0f;
            _policeDangerOverlay.AddToClassList(HiddenClass);
        }
    }

    private void UpdateActiveBrakeBar()
    {
        if (_worldSpeedController == null || !_worldSpeedController.IsBraking)
        {
            return;
        }

        float totalDuration = GetConfiguredBrakeDuration();
        _brakeActiveRemaining = Mathf.Max(0f, _brakeActiveRemaining - Time.deltaTime);
        float normalizedRemaining = totalDuration > 0f ? Mathf.Clamp01(_brakeActiveRemaining / totalDuration) : 0f;
        SetBrakeActiveVisual(normalizedRemaining);
    }

    private void SetBrakeReadyVisual()
    {
        ApplyAbilityStateClasses(
            _brakeCard,
            _brakeStatusLabel,
            _brakeBarFill,
            AbilityCardReadyClass,
            AbilityStatusReadyClass,
            AbilityBarReadyClass);

        if (_brakeStatusLabel != null)
        {
            _brakeStatusLabel.text = "LISTO";
        }

        if (_brakeBarFill != null)
        {
            _brakeBarFill.style.width = Length.Percent(100f);
        }
    }

    private void SetBrakeActiveVisual(float normalizedRemaining)
    {
        ApplyAbilityStateClasses(
            _brakeCard,
            _brakeStatusLabel,
            _brakeBarFill,
            AbilityCardActiveClass,
            AbilityStatusActiveClass,
            AbilityBarActiveClass);

        if (_brakeStatusLabel != null)
        {
            _brakeStatusLabel.text = "FRENANDO";
        }

        if (_brakeBarFill != null)
        {
            _brakeBarFill.style.width = Length.Percent(Mathf.Clamp01(normalizedRemaining) * 100f);
        }
    }

    private void UpdateShootAmmoBar()
    {
        if (_shootDeniedFlashTimer > 0f)
        {
            _shootDeniedFlashTimer = Mathf.Max(0f, _shootDeniedFlashTimer - Time.deltaTime);
            if (_shootCard != null)
            {
                float pulse = _shootDeniedFlashTimer > 0f ? 1.04f : 1f;
                _shootCard.style.scale = new Scale(new Vector2(pulse, pulse));
            }
        }

        if (_playerCombat == null)
        {
            return;
        }

        if (_playerCombat.CurrentAmmo < _playerCombat.MaxAmmo || _playerCombat.IsShootOnCooldown)
        {
            RefreshShootAmmoView();
        }
    }

    private void RefreshShootAmmoView()
    {
        int maxAmmo = _playerCombat != null ? _playerCombat.MaxAmmo : 4;
        int currentAmmo = _playerCombat != null ? _playerCombat.CurrentAmmo : maxAmmo;
        int clampedAmmo = Mathf.Clamp(currentAmmo, 0, Mathf.Max(1, maxAmmo));

        for (int i = 0; i < _ammoSlots.Length; i++)
        {
            VisualElement slot = _ammoSlots[i];
            if (slot == null)
            {
                continue;
            }

            slot.RemoveFromClassList(AmmoSlotFilledClass);
            slot.RemoveFromClassList(AmmoSlotEmptyClass);
            slot.AddToClassList(i < clampedAmmo ? AmmoSlotFilledClass : AmmoSlotEmptyClass);
        }

        if (_shootStatusLabel != null)
        {
            _shootStatusLabel.text = $"{clampedAmmo} / {maxAmmo}";
        }

        bool isDeniedFlash = _shootDeniedFlashTimer > 0f;
        bool isEmpty = clampedAmmo <= 0;
        bool isOnCooldown = _playerCombat != null && _playerCombat.IsShootOnCooldown;
        bool isRecharging = clampedAmmo < maxAmmo;

        if (isEmpty || isDeniedFlash)
        {
            ApplyAbilityStateClasses(
                _shootCard,
                _shootStatusLabel,
                _shootBarFill,
                AbilityCardCooldownClass,
                AbilityStatusCooldownClass,
                AbilityBarCooldownClass);
        }
        else if (isOnCooldown)
        {
            ApplyAbilityStateClasses(
                _shootCard,
                _shootStatusLabel,
                _shootBarFill,
                AbilityCardCooldownClass,
                AbilityStatusReadyClass,
                AbilityBarCooldownClass);
        }
        else
        {
            ApplyAbilityStateClasses(
                _shootCard,
                _shootStatusLabel,
                _shootBarFill,
                AbilityCardReadyClass,
                AbilityStatusReadyClass,
                AbilityBarReadyClass);
        }

        if (_shootBarFill != null)
        {
            float fillPercent;
            if (isRecharging && _playerCombat != null)
            {
                fillPercent = _playerCombat.AmmoRechargeProgress * 100f;
            }
            else if (isOnCooldown && _playerCombat != null)
            {
                float safeDuration = Mathf.Max(0.05f, _playerCombat.ShootCooldownDuration);
                fillPercent = (1f - Mathf.Clamp01(_playerCombat.ShootCooldownRemaining / safeDuration)) * 100f;
            }
            else
            {
                fillPercent = 100f;
            }

            _shootBarFill.style.width = Length.Percent(fillPercent);
        }
    }

    private static void ApplyAbilityStateClasses(
        VisualElement card,
        Label statusLabel,
        VisualElement barFill,
        string cardClass,
        string statusClass,
        string barClass)
    {
        if (card != null)
        {
            card.RemoveFromClassList(AbilityCardReadyClass);
            card.RemoveFromClassList(AbilityCardActiveClass);
            card.RemoveFromClassList(AbilityCardCooldownClass);
            card.AddToClassList(cardClass);
        }

        if (statusLabel != null)
        {
            statusLabel.RemoveFromClassList(AbilityStatusReadyClass);
            statusLabel.RemoveFromClassList(AbilityStatusActiveClass);
            statusLabel.RemoveFromClassList(AbilityStatusCooldownClass);
            statusLabel.AddToClassList(statusClass);
        }

        if (barFill != null)
        {
            barFill.RemoveFromClassList(AbilityBarReadyClass);
            barFill.RemoveFromClassList(AbilityBarActiveClass);
            barFill.RemoveFromClassList(AbilityBarCooldownClass);
            barFill.AddToClassList(barClass);
        }
    }

    private int GetLevel2Threshold()
    {
        return _progressionConfig != null ? _progressionConfig.ResidentialThreshold : 50000;
    }

    private float GetConfiguredBrakeDuration()
    {
        return _playerConfig != null && _playerConfig.BrakeDuration > 0f ? _playerConfig.BrakeDuration : 2.5f;
    }

    private float GetConfiguredBrakeCooldown()
    {
        return _playerConfig != null && _playerConfig.BrakeCooldown > 0f ? _playerConfig.BrakeCooldown : 12f;
    }

    private static string FormatClp(int amount)
    {
        return "$" + Mathf.Max(0, amount).ToString("N0", ClpNumberFormat);
    }
}
