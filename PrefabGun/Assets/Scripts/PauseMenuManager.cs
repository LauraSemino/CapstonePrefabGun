using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;


public class PauseMenu : MonoBehaviour
{
    public static PauseMenu instance;
    public GameObject pausePanel;
    public GameObject optionsPanel;
    bool isPaused;
    public bool canPause = true;
    public bool inMain;
    void Start()
    {
        pausePanel.SetActive(false);
        optionsPanel.SetActive(false);
    }

    void Awake()
    {
        instance = this;
        if (inMain)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
    }
    }


    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (optionsPanel.activeSelf)
            {
                BackToPause();
                Debug.Log("topause");
            }
            else if (isPaused)
            {
                ContinueGame();
            }
            else
            {
                PauseGame();
            }
        }
    }


    public void PauseGame()
    {
        if (!canPause && !inMain) return;
        isPaused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void StartGame()
    {
        SaveManager.Instance.LoadLevel();
    }


    public void ContinueGame()
    {
        isPaused = false;
        pausePanel.SetActive(false);
        optionsPanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ReturnToCheckpoint()
    {
        isPaused = false;
        pausePanel.SetActive(false);
        optionsPanel.SetActive(false);
        Time.timeScale = 1f;
        PlayerControl player = FindFirstObjectByType<PlayerControl>();
        player.ResetPlayer();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenOptions()
    {
        pausePanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void BackToPause()
    {
        optionsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void OpenMenu()
    {
        SceneManager.LoadScene("MenuScene");
    }
}
