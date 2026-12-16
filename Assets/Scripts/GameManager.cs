using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

/// <summary>
/// Last Light - GameManager
/// Keeps the game state: fuses collected, win / lose, timer and on-screen messages.
/// Press R on the end screen to restart.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public FirstPersonController player;
    public int fusesRequired = 5;

    public int FusesCollected { get; private set; }
    public GameState State { get; private set; } = GameState.Playing;
    public float ElapsedTime { get; private set; }
    public string Message { get; private set; } = "";
    public string EndReason { get; private set; } = "";
    public bool AllFusesCollected => FusesCollected >= fusesRequired;

    private float messageTimer;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (player == null) player = FindFirstObjectByType<FirstPersonController>();
        ShowMessage("Find the " + fusesRequired + " fuses and restore the power.", 6f);
    }

    void Update()
    {
        if (State == GameState.Playing) ElapsedTime += Time.deltaTime;

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f) Message = "";
        }

        if (State != GameState.Playing && Input.GetKeyDown(KeyCode.R)) Restart();
    }

    public void CollectFuse()
    {
        FusesCollected++;
        if (AllFusesCollected)
            ShowMessage("Power restored! Get to the exit door!", 5f);
        else
            ShowMessage("Fuse collected (" + FusesCollected + "/" + fusesRequired + ")", 3f);
    }

    public void ShowMessage(string text, float seconds)
    {
        Message = text;
        messageTimer = seconds;
    }

    public void TriggerWin()
    {
        if (State != GameState.Playing) return;
        State = GameState.Won;
        EndReason = "You escaped the school!";
        EndGame();
    }

    public void TriggerLose(string reason)
    {
        if (State != GameState.Playing) return;
        State = GameState.Lost;
        EndReason = reason;
        EndGame();
    }

    void EndGame()
    {
        if (player != null) player.CanMove = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }
}
