using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Menu,
    Jugando,
    Pausa,
    Victoria,
    Derrota
}

public class GameManager : MonoBehaviour
{
    private const string HighScoreKey = "HighScore";
    private const string TotalKillsKey = "TotalKills";
    private const string TotalCratesKey = "TotalCajas";

    public static GameManager Instance { get; private set; }

    private static bool skipMenuOnReload;

    [SerializeField] private int totalCratesRequired = 3;
    [SerializeField] private string menuSceneName = "";

    private GameState currentState;
    private int currentScore;
    private int cratesCollected;
    private int sessionKills;

    private int highScore;
    private int totalKills;
    private int totalCratesAllTime;

    public GameState CurrentState => currentState;
    public bool IsPlaying => currentState == GameState.Jugando;
    public bool IsPaused => currentState == GameState.Pausa;
    public int CurrentScore => currentScore;
    public int CratesCollected => cratesCollected;
    public int TotalCratesRequired => totalCratesRequired;
    public int HighScore => highScore;
    public int TotalKills => totalKills;
    public int TotalCratesAllTime => totalCratesAllTime;
    public int SessionKills => sessionKills;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadPlayerPrefs();
    }

    private void Start()
    {
        bool hasStartMenu = UIManager.Instance != null && UIManager.Instance.HasStartPanel;

        if (!skipMenuOnReload && hasStartMenu)
        {
            EnterMenuState();
        }
        else
        {
            skipMenuOnReload = false;
            PlayGame();
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (currentState == GameState.Jugando)
            {
                PauseGame();
            }
            else if (currentState == GameState.Pausa)
            {
                ResumeGame();
            }
        }
    }

    private void LoadPlayerPrefs()
    {
        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        totalKills = PlayerPrefs.GetInt(TotalKillsKey, 0);
        totalCratesAllTime = PlayerPrefs.GetInt(TotalCratesKey, 0);
    }

    private void SavePlayerPrefs()
    {
        PlayerPrefs.SetInt(HighScoreKey, highScore);
        PlayerPrefs.SetInt(TotalKillsKey, totalKills);
        PlayerPrefs.SetInt(TotalCratesKey, totalCratesAllTime);
        PlayerPrefs.Save();
    }

    public void EnterMenuState()
    {
        currentState = GameState.Menu;
        Time.timeScale = 0f;
        SetCursorLocked(false);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowStartScreen();
            UIManager.Instance.UpdatePersistentStats(highScore, totalKills, totalCratesAllTime);
        }
    }

    public void PlayGame()
    {
        currentState = GameState.Jugando;
        Time.timeScale = 1f;
        SetCursorLocked(true);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowHudScreen();
            UIManager.Instance.UpdateScore(currentScore);
            UIManager.Instance.UpdateCrates(cratesCollected, totalCratesRequired);
            UIManager.Instance.UpdatePersistentStats(highScore, totalKills, totalCratesAllTime);
        }
    }

    public void PauseGame()
    {
        if (currentState != GameState.Jugando)
        {
            return;
        }

        currentState = GameState.Pausa;
        Time.timeScale = 0f;
        SetCursorLocked(false);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowPauseScreen();
        }
    }

    public void ResumeGame()
    {
        if (currentState != GameState.Pausa)
        {
            return;
        }

        currentState = GameState.Jugando;
        Time.timeScale = 1f;
        SetCursorLocked(true);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowHudScreen();
        }
    }

    public void AddScore(int points)
    {
        if (currentState != GameState.Jugando || points <= 0)
        {
            return;
        }

        currentScore += points;

        if (currentScore > highScore)
        {
            highScore = currentScore;
            PlayerPrefs.SetInt(HighScoreKey, highScore);
            PlayerPrefs.Save();
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateScore(currentScore);
            UIManager.Instance.UpdatePersistentStats(highScore, totalKills, totalCratesAllTime);
        }
    }

    public void RegisterEnemyKill(int points)
    {
        if (currentState != GameState.Jugando)
        {
            return;
        }

        sessionKills++;
        totalKills++;
        PlayerPrefs.SetInt(TotalKillsKey, totalKills);
        PlayerPrefs.Save();

        AddScore(points);
    }

    public void CollectCrate(int bonusPoints)
    {
        if (currentState != GameState.Jugando)
        {
            return;
        }

        cratesCollected++;
        totalCratesAllTime++;
        PlayerPrefs.SetInt(TotalCratesKey, totalCratesAllTime);
        PlayerPrefs.Save();

        AddScore(bonusPoints);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateCrates(cratesCollected, totalCratesRequired);
            UIManager.Instance.UpdatePersistentStats(highScore, totalKills, totalCratesAllTime);
        }

        if (cratesCollected >= totalCratesRequired)
        {
            TriggerVictory();
        }
    }

    public void CollectImportantMedkit(int bonusPoints)
    {
        CollectCrate(bonusPoints);
    }

    public void TriggerVictory()
    {
        if (currentState != GameState.Jugando)
        {
            return;
        }

        currentState = GameState.Victoria;
        Time.timeScale = 0f;
        SetCursorLocked(false);
        SavePlayerPrefs();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateScore(currentScore);
            UIManager.Instance.ShowVictoryScreen();
            UIManager.Instance.UpdatePersistentStats(highScore, totalKills, totalCratesAllTime);
        }
    }

    public void TriggerDefeat()
    {
        if (currentState != GameState.Jugando)
        {
            return;
        }

        currentState = GameState.Derrota;
        Time.timeScale = 0f;
        SetCursorLocked(false);
        SavePlayerPrefs();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateScore(currentScore);
            UIManager.Instance.ShowDefeatScreen();
            UIManager.Instance.UpdatePersistentStats(highScore, totalKills, totalCratesAllTime);
        }
    }

    public void RestartGame()
    {
        skipMenuOnReload = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMenu()
    {
        skipMenuOnReload = false;
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(menuSceneName))
        {
            SceneManager.LoadScene(menuSceneName);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void QuitGame()
    {
        SavePlayerPrefs();
        Application.Quit();
    }

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void ResetSavedRecords()
    {
        PlayerPrefs.DeleteKey(HighScoreKey);
        PlayerPrefs.DeleteKey(TotalKillsKey);
        PlayerPrefs.DeleteKey(TotalCratesKey);
        PlayerPrefs.Save();
        LoadPlayerPrefs();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdatePersistentStats(highScore, totalKills, totalCratesAllTime);
        }
    }
}
