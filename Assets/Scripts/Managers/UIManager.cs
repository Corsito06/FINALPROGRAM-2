using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [SerializeField] private GameObject panelMenuInicio;
    [SerializeField] private GameObject subPanelMenuPrincipal;
    [SerializeField] private GameObject subPanelCreditos;
    [SerializeField] private GameObject subPanelControles;
    [SerializeField] private GameObject panelPausa;
    [SerializeField] private GameObject panelHUD;
    [SerializeField] private GameObject panelVictoria;
    [SerializeField] private GameObject panelDerrota;
    [SerializeField] private GameObject interactPromptPanel;
    [SerializeField] private GameObject adrenalineIndicator;

    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image healthFillImage;
    [SerializeField] private Text healthText;
    [SerializeField] private Text ammoText;
    [SerializeField] private Text lowAmmoWarningText;
    [SerializeField] private int lowAmmoThreshold = 4;
    [SerializeField] private Text reloadingText;
    [SerializeField] private Text activeWeaponText;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text cratesText;
    [SerializeField] private Text victoryMessageText;
    [SerializeField] private Text victoryScoreText;
    [SerializeField] private Text defeatScoreText;
    [SerializeField] private Text highScoreText;
    [SerializeField] private Text totalKillsText;
    [SerializeField] private Text totalCratesText;

    [SerializeField] private UnityEvent onReloadStarted;
    [SerializeField] private UnityEvent onReloadFinished;

    private bool isCurrentlyReloading;

    public event Action<float> OnReloadAnimationStart;
    public event Action OnReloadAnimationEnd;

    public bool HasStartPanel => panelMenuInicio != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void SetPanels(bool start, bool pause, bool hud, bool victory, bool defeat)
    {
        if (panelMenuInicio != null) panelMenuInicio.SetActive(start);
        if (panelPausa != null) panelPausa.SetActive(pause);
        if (panelHUD != null) panelHUD.SetActive(hud);
        if (panelVictoria != null) panelVictoria.SetActive(victory);
        if (panelDerrota != null) panelDerrota.SetActive(defeat);

        if (start)
        {
            ShowMainMenuSubpanel();
        }

        if (!hud)
        {
            SetInteractPrompt(false);
            SetAdrenalineActive(false);
            if (!pause)
            {
                SetReloading(false);
            }
        }
    }

    public void ShowStartScreen()
    {
        SetPanels(true, false, false, false, false);
    }

    public void ShowPauseScreen()
    {
        SetPanels(false, true, false, false, false);
    }

    public void ShowHudScreen()
    {
        SetPanels(false, false, true, false, false);
    }

    public void ShowVictoryScreen()
    {
        if (victoryMessageText != null)
        {
            victoryMessageText.text = "¡Felicidades! Recogiste todos los botiquines";
        }

        SetPanels(false, false, false, true, false);
    }

    public void ShowDefeatScreen()
    {
        SetPanels(false, false, false, false, true);
    }

    public void ShowMainMenuSubpanel()
    {
        if (subPanelMenuPrincipal != null) subPanelMenuPrincipal.SetActive(true);
        if (subPanelCreditos != null) subPanelCreditos.SetActive(false);
        if (subPanelControles != null) subPanelControles.SetActive(false);
    }

    public void ShowCreditsSubpanel()
    {
        if (subPanelMenuPrincipal != null) subPanelMenuPrincipal.SetActive(false);
        if (subPanelCreditos != null) subPanelCreditos.SetActive(true);
        if (subPanelControles != null) subPanelControles.SetActive(false);
    }

    public void ShowControlsSubpanel()
    {
        if (subPanelMenuPrincipal != null) subPanelMenuPrincipal.SetActive(false);
        if (subPanelCreditos != null) subPanelCreditos.SetActive(false);
        if (subPanelControles != null) subPanelControles.SetActive(true);
    }

    public void UpdateHealth(float currentHealth, float maxHealth)
    {
        float safeMax = maxHealth > 0f ? maxHealth : 1f;
        float ratio = Mathf.Clamp01(currentHealth / safeMax);

        if (healthSlider != null)
        {
            healthSlider.maxValue = safeMax;
            healthSlider.value = Mathf.Clamp(currentHealth, 0f, safeMax);
        }

        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = ratio;
        }

        if (healthText != null)
        {
            healthText.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(safeMax)}";
        }
    }

    public void UpdateAmmo(int currentInMag, int maxInMag)
    {
        UpdateAmmo(currentInMag, maxInMag, true);
    }

    public void UpdateAmmo(int currentInMag, int maxInMag, bool isInfinite)
    {
        if (ammoText != null)
        {
            ammoText.text = isInfinite ? $"{currentInMag} / \u221e" : $"{currentInMag} / {maxInMag}";
        }

        bool showLowAmmo = !isCurrentlyReloading && currentInMag > 0 && currentInMag <= lowAmmoThreshold;
        if (lowAmmoWarningText != null)
        {
            lowAmmoWarningText.text = "Poca munición";
            lowAmmoWarningText.gameObject.SetActive(showLowAmmo);
        }
    }

    public void UpdateActiveWeapon(string weaponName)
    {
        if (activeWeaponText != null)
        {
            activeWeaponText.text = weaponName;
        }
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = $"Puntos: {score}";
        }

        if (victoryScoreText != null)
        {
            victoryScoreText.text = $"Puntos finales: {score}";
        }

        if (defeatScoreText != null)
        {
            defeatScoreText.text = $"Puntos finales: {score}";
        }
    }

    public void UpdateCrates(int collected, int required)
    {
        if (cratesText != null)
        {
            cratesText.text = $"Botiquines: {collected} / {required}";
        }
    }

    public void UpdateMedkits(int collected, int required)
    {
        UpdateCrates(collected, required);
    }

    public void UpdatePersistentStats(int highScore, int totalKills, int totalCrates)
    {
        if (highScoreText != null)
        {
            highScoreText.text = $"Record: {highScore}";
        }

        if (totalKillsText != null)
        {
            totalKillsText.text = $"Bajas Totales: {totalKills}";
        }

        if (totalCratesText != null)
        {
            totalCratesText.text = $"Botiquines Totales: {totalCrates}";
        }
    }

    public void SetInteractPrompt(bool visible)
    {
        if (interactPromptPanel != null)
        {
            interactPromptPanel.SetActive(visible);
        }
    }

    public void SetAdrenalineActive(bool active)
    {
        if (adrenalineIndicator != null)
        {
            adrenalineIndicator.SetActive(active);
        }
    }

    public void SetReloading(bool isReloading)
    {
        SetReloading(isReloading, 1.5f);
    }

    public void SetReloading(bool isReloading, float reloadDuration)
    {
        bool stateChanged = isCurrentlyReloading != isReloading;
        isCurrentlyReloading = isReloading;

        if (reloadingText != null)
        {
            reloadingText.text = "Recargando...";
            reloadingText.gameObject.SetActive(isReloading);
        }

        if (isReloading && lowAmmoWarningText != null)
        {
            lowAmmoWarningText.gameObject.SetActive(false);
        }

        if (stateChanged)
        {
            TriggerReloadAnimation(isReloading, reloadDuration);
        }
    }

    public void TriggerReloadAnimation(bool isReloading, float reloadDuration = 1.5f)
    {
        if (isReloading)
        {
            OnReloadAnimationStart?.Invoke(reloadDuration);
            onReloadStarted?.Invoke();
        }
        else
        {
            OnReloadAnimationEnd?.Invoke();
            onReloadFinished?.Invoke();
        }
    }

    public void OnPlayButtonPressed()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlayGame();
        }
    }

    public void OnOpenCreditsButtonPressed()
    {
        ShowCreditsSubpanel();
    }

    public void OnOpenControlsButtonPressed()
    {
        ShowControlsSubpanel();
    }

    public void OnBackToMainMenuSubpanelButtonPressed()
    {
        ShowMainMenuSubpanel();
    }

    public void OnResumeButtonPressed()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
        }
    }

    public void OnRestartButtonPressed()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
    }

    public void OnMenuButtonPressed()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ReturnToMenu();
        }
    }

    public void OnQuitButtonPressed()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.QuitGame();
        }
        else
        {
            Application.Quit();
        }
    }
}
