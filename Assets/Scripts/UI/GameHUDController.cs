using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// Controla la interfaz completa del HUD en UI Toolkit suscribiéndose a eventos desacoplados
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

    private const string AbilityCardReadyClass = "ability-card--ready";
    private const string AbilityCardActiveClass = "ability-card--active";
    private const string AbilityCardCooldownClass = "ability-card--cooldown";

    private const string AbilityStatusReadyClass = "ability-status--ready";
    private const string AbilityStatusActiveClass = "ability-status--active";
    private const string AbilityStatusCooldownClass = "ability-status--cooldown";

    private const string AbilityBarReadyClass = "ability-bar-fill--ready";
    private const string AbilityBarActiveClass = "ability-bar-fill--active";
    private const string AbilityBarCooldownClass = "ability-bar-fill--cooldown";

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

    [Header("Optional Config References")]
    [SerializeField] private ProgressionConfigSO _progressionConfig;
    [SerializeField] private PlayerConfigSO _playerConfig;

    [Header("HUD Timings")]
    [SerializeField] private float _intersectionWarningDuration = 3.0f;

    // Elementos visuales cacheados del árbol UXML
    private VisualElement _healthPanel;
    private Label _healthValueLabel;
    private readonly VisualElement[] _healthSlots = new VisualElement[3];

    private Label _phaseLabel;
    private Label _progressPercentLabel;
    private Label _moneyLabel;
    private VisualElement _progressBarFill;

    private VisualElement _intersectionWarningBanner;
    private Label _intersectionWarningDistanceLabel;

    private VisualElement _brakeCard;
    private Label _brakeStatusLabel;
    private VisualElement _brakeBarFill;

    private VisualElement _shootCard;
    private Label _shootStatusLabel;
    private VisualElement _shootBarFill;

    private VisualElement _level2Panel;
    private Button _continueFreeButton;
    private Button _restartLevel1Button;

    private VisualElement _gameOverOverlay;
    private Label _gameOverMoneyLabel;
    private Button _retryButton;

    private float _intersectionWarningTimer;
    private float _brakeActiveRemaining;
    private float _brakeCooldownTotal;
    private bool _isSubscribed;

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
        UnbindButtonCallbacks();
    }

    private void Update()
    {
        UpdateIntersectionWarningPulse();
        UpdateActiveBrakeBar();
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

        _healthPanel = root.Q<VisualElement>("health-panel");
        _healthValueLabel = root.Q<Label>("health-value-label");
        _healthSlots[0] = root.Q<VisualElement>("health-slot-0");
        _healthSlots[1] = root.Q<VisualElement>("health-slot-1");
        _healthSlots[2] = root.Q<VisualElement>("health-slot-2");

        _phaseLabel = root.Q<Label>("phase-label");
        _progressPercentLabel = root.Q<Label>("progress-percent-label");
        _moneyLabel = root.Q<Label>("money-label");
        _progressBarFill = root.Q<VisualElement>("progress-bar-fill");

        _intersectionWarningBanner = root.Q<VisualElement>("intersection-warning-banner");
        _intersectionWarningDistanceLabel = root.Q<Label>("intersection-warning-distance");

        _brakeCard = root.Q<VisualElement>("brake-card");
        _brakeStatusLabel = root.Q<Label>("brake-status-label");
        _brakeBarFill = root.Q<VisualElement>("brake-bar-fill");

        _shootCard = root.Q<VisualElement>("shoot-card");
        _shootStatusLabel = root.Q<Label>("shoot-status-label");
        _shootBarFill = root.Q<VisualElement>("shoot-bar-fill");

        _level2Panel = root.Q<VisualElement>("level2-panel");
        _continueFreeButton = root.Q<Button>("btn-continue-free");
        _restartLevel1Button = root.Q<Button>("btn-restart-level1");

        _gameOverOverlay = root.Q<VisualElement>("game-over-overlay");
        _gameOverMoneyLabel = root.Q<Label>("game-over-money-label");
        _retryButton = root.Q<Button>("btn-retry");

        UnbindButtonCallbacks();

        if (_continueFreeButton != null)
        {
            _continueFreeButton.clicked += HandleContinueFreeClicked;
        }

        if (_restartLevel1Button != null)
        {
            _restartLevel1Button.clicked += HandleRestartClicked;
        }

        if (_retryButton != null)
        {
            _retryButton.clicked += HandleRestartClicked;
        }
    }

    private void UnbindButtonCallbacks()
    {
        if (_continueFreeButton != null)
        {
            _continueFreeButton.clicked -= HandleContinueFreeClicked;
        }

        if (_restartLevel1Button != null)
        {
            _restartLevel1Button.clicked -= HandleRestartClicked;
        }

        if (_retryButton != null)
        {
            _retryButton.clicked -= HandleRestartClicked;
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
            _gameManager.OnMoneyChanged += HandleMoneyChanged;
            _gameManager.OnPhaseChanged += HandlePhaseChanged;
            _gameManager.OnGameOver += HandleGameOver;
            _gameManager.OnIntersectionWarning += HandleIntersectionWarning;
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
            _gameManager.OnMoneyChanged -= HandleMoneyChanged;
            _gameManager.OnPhaseChanged -= HandlePhaseChanged;
            _gameManager.OnGameOver -= HandleGameOver;
            _gameManager.OnIntersectionWarning -= HandleIntersectionWarning;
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
        }

        _isSubscribed = false;
    }

    private void RefreshAllViews()
    {
        int maxHealth = _playerHealth != null ? _playerHealth.MaxHealth : 3;
        int currentHealth = _playerHealth != null && _playerHealth.CurrentHealth > 0
            ? _playerHealth.CurrentHealth
            : (_playerHealth != null && _playerHealth.IsDead ? 0 : maxHealth);
        UpdateHealthView(currentHealth, maxHealth);

        int currentMoney = _gameManager != null ? _gameManager.CurrentMoney : 0;
        UpdateMoneyView(currentMoney);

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

        if (_playerCombat != null && _playerCombat.IsShootOnCooldown)
        {
            HandleShootCooldownChanged(_playerCombat.ShootCooldownRemaining, _playerCombat.ShootCooldownDuration);
        }
        else
        {
            SetShootReadyVisual();
        }

        HideIntersectionWarning();

        if (_gameManager != null && _gameManager.IsGameOver)
        {
            HandleGameOver();
        }
        else
        {
            _gameOverOverlay?.AddToClassList(HiddenClass);

            if (currentPhase == GamePhase.ResidentialCondos)
            {
                _level2Panel?.RemoveFromClassList(HiddenClass);
            }
            else
            {
                _level2Panel?.AddToClassList(HiddenClass);
            }
        }
    }

    // --- Manejadores de Eventos ---

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        UpdateHealthView(currentHealth, maxHealth);
    }

    private void HandleMoneyChanged(int currentMoney)
    {
        UpdateMoneyView(currentMoney);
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
        if (remainingSeconds <= 0.01f)
        {
            SetShootReadyVisual();
            return;
        }

        float safeDuration = Mathf.Max(0.05f, totalDuration);
        float fillPercent = (1f - Mathf.Clamp01(remainingSeconds / safeDuration)) * 100f;

        ApplyAbilityStateClasses(
            _shootCard,
            _shootStatusLabel,
            _shootBarFill,
            AbilityCardCooldownClass,
            AbilityStatusCooldownClass,
            AbilityBarCooldownClass);

        if (_shootStatusLabel != null)
        {
            _shootStatusLabel.text = remainingSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";
        }

        if (_shootBarFill != null)
        {
            _shootBarFill.style.width = Length.Percent(fillPercent);
        }
    }

    // --- Botones Interactivos ---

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

    private void SetShootReadyVisual()
    {
        ApplyAbilityStateClasses(
            _shootCard,
            _shootStatusLabel,
            _shootBarFill,
            AbilityCardReadyClass,
            AbilityStatusReadyClass,
            AbilityBarReadyClass);

        if (_shootStatusLabel != null)
        {
            _shootStatusLabel.text = "LISTO";
        }

        if (_shootBarFill != null)
        {
            _shootBarFill.style.width = Length.Percent(100f);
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
