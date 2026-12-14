using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject defeatPanel;
    [SerializeField] private GameObject interactPromptPanel;
    [SerializeField] private GameObject adrenalineIndicator;

    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image healthFillImage;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text activeWeaponText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text cratesText;
    [SerializeField] private TMP_Text highScoreText;
    [SerializeField] private TMP_Text totalKillsText;
    [SerializeField] private TMP_Text totalCratesText;
    [SerializeField] private TMP_Text reloadingText;

    public bool HasStartPanel => startPanel != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void SetPanels(bool start, bool hud, bool victory, bool defeat)
    {
        if (startPanel != null) startPanel.SetActive(start);
        if (hudPanel != null) hudPanel.SetActive(hud);
        if (victoryPanel != null) victoryPanel.SetActive(victory);
        if (defeatPanel != null) defeatPanel.SetActive(defeat);

        if (!hud)
        {
            SetInteractPrompt(false);
            SetAdrenalineActive(false);
            SetReloading(false);
        }
    }

    public void ShowStartScreen()
    {
        SetPanels(true, false, false, false);
    }

    public void ShowHudScreen()
    {
        SetPanels(false, true, false, false);
    }

    public void ShowVictoryScreen()
    {
        SetPanels(false, false, true, false);
    }

    public void ShowDefeatScreen()
    {
        SetPanels(false, false, false, true);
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

    public void UpdateAmmo(int currentInMag, int reserveAmmo)
    {
        if (ammoText != null)
        {
            ammoText.text = $"{currentInMag} / {reserveAmmo}";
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
            scoreText.text = $"Puntaje: {score}";
        }

        if (finalScoreText != null)
        {
            finalScoreText.text = $"Puntaje Final: {score}";
        }
    }

    public void UpdateCrates(int collected, int required)
    {
        if (cratesText != null)
        {
            cratesText.text = $"Cajas: {collected}/{required}";
        }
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
            totalCratesText.text = $"Cajas Totales: {totalCrates}";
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
        if (reloadingText != null)
        {
            reloadingText.gameObject.SetActive(isReloading);
        }
    }

    public void OnPlayButtonPressed()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlayGame();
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
}
