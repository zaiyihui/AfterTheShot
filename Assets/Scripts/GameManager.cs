using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameState
{
    Playing,
    Won,
    Lost
}

public class GameManager : MonoBehaviour
{
    public const float RunDurationSeconds = 900f;
    public const float ShelterStayRequiredSeconds = 10f;

    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject endGamePanel;
    [SerializeField] private Text resultText;

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsGameOver => State != GameState.Playing;
    public float ElapsedTime => elapsedTime;
    public float RemainingTime => Mathf.Max(0f, RunDurationSeconds - elapsedTime);

    private float elapsedTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (Instance == null)
        {
            new GameObject(nameof(GameManager)).AddComponent<GameManager>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;
        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            return;
        }

        ResolveResultUI();
        if (endGamePanel != null)
        {
            endGamePanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            return;
        }

        if (IsGameOver)
        {
            if (Time.timeScale == 0f && Input.GetKeyDown(KeyCode.Escape))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("MainMenu");
            }

            return;
        }

        elapsedTime = Mathf.Min(elapsedTime + Time.deltaTime, RunDurationSeconds);
        if (elapsedTime >= RunDurationSeconds)
        {
            LoseGame();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool WinGame(ShelterZone shelter)
    {
        if (State != GameState.Playing || shelter == null || !shelter.CanCompleteExtraction)
        {
            return false;
        }

        State = GameState.Won;
        Time.timeScale = 0f;
        ShowEndGame("生存成功！按 Esc 返回主菜单");
        RestoreCursor();
        return true;
    }

    public void LoseGame()
    {
        if (State != GameState.Playing)
        {
            return;
        }

        State = GameState.Lost;
        Time.timeScale = 0f;
        ShowEndGame("游戏结束！按 Esc 返回主菜单");
        RestoreCursor();
    }

    private void ShowEndGame(string message)
    {
        if (resultText != null)
        {
            resultText.text = message;
            resultText.gameObject.SetActive(true);
        }

        if (endGamePanel == null)
        {
            Debug.LogWarning("GameManager 找不到 EndGamePanel，无法显示结算界面。", this);
            return;
        }

        endGamePanel.SetActive(true);
    }

    private void ResolveResultUI()
    {
        if (endGamePanel == null)
        {
            GameObject panelObject = GameObject.Find("EndGamePanel");
            if (panelObject != null)
            {
                endGamePanel = panelObject;
            }
        }

        if (resultText == null && endGamePanel != null)
        {
            resultText = endGamePanel.GetComponentInChildren<Text>(true);
        }

        if (endGamePanel == null)
        {
            Debug.LogWarning("GameManager 场景引用未配置，且找不到名为 EndGamePanel 的对象。", this);
        }

        if (resultText == null)
        {
            Debug.LogWarning("GameManager 找不到结算文字 ResultText。", this);
        }
    }

    private static void RestoreCursor()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void OnGUI()
    {
        if (State == GameState.Playing)
        {
            return;
        }

        if (endGamePanel != null)
        {
            return;
        }

        string message = State == GameState.Won
            ? "生存成功！按 Esc 返回主菜单"
            : "游戏结束！按 Esc 返回主菜单";
        const float width = 320f;
        const float height = 100f;
        Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        GUI.Box(panel, message);
    }
}
