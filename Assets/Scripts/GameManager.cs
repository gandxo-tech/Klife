using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Gère le score, la fin de partie et le redémarrage.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public Text scoreText;
    public Text highScoreText;
    public GameObject gameOverPanel;
    public PlayerController player;

    private float score;
    private bool isGameOver;

    public bool IsGameOver => isGameOver;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        UpdateHighScoreLabel();
    }

    void Update()
    {
        if (isGameOver) return;

        score += Time.deltaTime * 10f;
        if (scoreText != null)
            scoreText.text = "Score " + Mathf.FloorToInt(score);
    }

    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;

        if (player != null) player.Kill();

        int final = Mathf.FloorToInt(score);
        int best = PlayerPrefs.GetInt("KlifeHighScore", 0);
        if (final > best)
        {
            best = final;
            PlayerPrefs.SetInt("KlifeHighScore", best);
            PlayerPrefs.Save();
        }

        if (highScoreText != null)
            highScoreText.text = "Meilleur score : " + best;

        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void UpdateHighScoreLabel()
    {
        if (highScoreText != null)
            highScoreText.text = "Meilleur score : " + PlayerPrefs.GetInt("KlifeHighScore", 0);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Quit()
    {
        Application.Quit();
    }
}
