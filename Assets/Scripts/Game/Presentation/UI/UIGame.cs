using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIGame : MonoBehaviour
{
    private IAudioService _audio;

    public Button homeButton;
    public Button pauseButton;
    public Button settingButton;
    public Button resumeButton;
    public Button resumeSettingButton;
    public Button replayButton;
    public Button replayGameOverButton;

    [Header("UI Texts")]
    [SerializeField] private TextMeshProUGUI gameOverScoreText;
    [SerializeField] private TextMeshProUGUI gameOverHighScoreText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI movesText;       // ← NEW: shows moves left

    [Header("UI Panels")]
    public GameObject pausePanel;
    public GameObject setttingPanel;
    public GameObject gameOverPanel;

    public void Initialize(IAudioService audio)
    {
        _audio = audio;

        homeButton.onClick.AddListener(OnHomeGame);
        pauseButton.onClick.AddListener(OnPauseGame);
        settingButton.onClick.AddListener(OnSettingGame);
        resumeButton.onClick.AddListener(OnResumeGame);
        resumeSettingButton.onClick.AddListener(OnResumeGame);
        replayButton.onClick.AddListener(OnReplayGame);
        replayGameOverButton.onClick.AddListener(OnReplayGame);

        pausePanel.SetActive(false);
        setttingPanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    // ── Public update callbacks ───────────────────────────────────────────────

    public void UpdateScore(int score)
    {
        if (scoreText != null)
            scoreText.text = score.ToString();
    }

    /// <summary>Called whenever the player uses a move.</summary>
    public void UpdateMoves(int movesLeft)
    {
        if (movesText != null)
            movesText.text = movesLeft.ToString();
    }

    public void ShowGameOver(int currentScore, int highScore)
    {
        _audio.PlayGameOverBGM();
        Time.timeScale = 0f;
        gameOverPanel.SetActive(true);

        if (gameOverScoreText != null) gameOverScoreText.text = "Score: " + currentScore;
        if (gameOverHighScoreText != null) gameOverHighScoreText.text = "Best\n" + highScore;
    }

    // ── Button handlers ───────────────────────────────────────────────────────

    private void OnHomeGame()
    {
        _audio.PlayClick();
        Time.timeScale = 1f;
        SceneManager.LoadScene("StartScene");
    }

    private void OnPauseGame()
    {
        _audio.PlayClick();
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
    }

    private void OnSettingGame()
    {
        _audio.PlayClick();
        Time.timeScale = 0f;
        setttingPanel.SetActive(true);
    }

    private void OnResumeGame()
    {
        _audio.PlayClick();
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        setttingPanel.SetActive(false);
    }

    private void OnReplayGame()
    {
        Time.timeScale = 1f;
        _audio.PlayClick();
        _audio.PlayGameBGM();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
