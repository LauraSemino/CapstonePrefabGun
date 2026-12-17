using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance;

    SaveData data = new SaveData();
    string savePath;
    private int id;
    public bool startReset;
    public float levelTimer;
    public int objectsUse;

    public bool showTimer;
    public bool showCounter;

    public GameObject timer;
    public TextMeshProUGUI timerText;
    public GameObject counter;
    public GameObject demomode;
    [SerializeField] private TextMeshProUGUI counterText;


    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        savePath = Application.persistentDataPath + "/save.json";


        LoadGame();
        showTimer = PlayerPrefs.GetInt("ShowTimer", 0) == 1;
        showCounter = PlayerPrefs.GetInt("ShowCounter", 0) == 1;
    }

    void Start()
    {
        ApplySaveData();
        ApplyCounters();
        demomode.SetActive(startReset);
    }

    public void CollectBudgetUpgrade(string id)
    {
        if (!data.budgetUpgrades.Contains(id))
            data.budgetUpgrades.Add(id);

        SaveGame();
    }

    public void CollectDevlog(string id)
    {
        if (!data.devlogsGot.Contains(id))
            data.devlogsGot.Add(id);

        SaveGame();
    }

    public void SeeDialogue(string id)
    {
        if (!data.dialogueSeen.Contains(id))
            data.dialogueSeen.Add(id);

        SaveGame();
    }

    public void CollectGun()
    {
        data.hasGun = true;
        SaveGame();
    }

    public void SetLastDeleter(string id)
    {
        data.lastCheckpoint = id;
        SaveGame();
    }

    public void SaveGame()
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
        Debug.Log("Game Saved!");
    }

    public void LoadGame()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            data = JsonUtility.FromJson<SaveData>(json);

            if (data == null) data = new SaveData();
            if (data.budgetUpgrades == null) data.budgetUpgrades = new List<string>();
            if (data.scannedObjects == null) data.scannedObjects = new List<string>();
            if (data.levelNames == null) data.levelNames = new List<string>();
            if (data.levelTimes == null) data.levelTimes = new List<float>();
            if (data.levelObjects == null) data.levelObjects = new List<int>();
            if (data.leastLevelObjects == null) data.leastLevelObjects = new List<int>();
            Time.timeScale = 1f;
        }
    }

    public float GetBestTime(string sceneName)
    {
        int index = data.levelNames.IndexOf(sceneName);

        if (index == -1)
            return -1;

        return data.levelTimes[index];
    }

    public int GetLeastObjects(string sceneName)
    {
        int index = data.levelNames.IndexOf(sceneName);

        if (index == -1 || index >= data.leastLevelObjects.Count)
            return -1;

        return data.leastLevelObjects[index];
    }

    public void SaveLevel(int id)
    {
        data.currLevel = id;
        SaveGame();
    }

    public void LoadLevel()
    {
        id = data.currLevel;
        if (startReset)
        {
            SceneManager.LoadSceneAsync(1, LoadSceneMode.Single);
            if (File.Exists(savePath))
            {
                File.Delete(savePath);
                data = new SaveData();

                Debug.Log("Save file deleted!");
            }
        }
        else if (!startReset)
        {
            if (id >= 1)
                SceneManager.LoadSceneAsync(id, LoadSceneMode.Single);
            else
                SceneManager.LoadSceneAsync(1, LoadSceneMode.Single);
        }
    }

    void ApplySaveData()
    {
        PrefabGun pg = FindFirstObjectByType<PrefabGun>();

        if (pg != null)
        {
            if (data.hasGun)
                pg.hasGun = true;

            foreach (string scannedID in data.scannedObjects)
            {
                if (int.TryParse(scannedID, out int objectID))
                    pg.RestoreScannedObject(objectID);
            }
        }
            if (PlayerPrefs.GetInt("QuickPlay", 0) == 1)
            {
                ApplyQuickPlay();
                return;
            }

            if ((data.dialogueSeen.Count > 0 || data.currLevel > 1)  && DialogueController.Instance != null)
               DialogueController.Instance.mrGo.SetActive(true);

        CalculateBudget();
        ApplyBudgetUpgrades();
        ApplyCheckpoint();
        ApplyDialogueStuff();
    }

    void ApplyBudgetUpgrades()
    {
        BudgetChanger[] upgrades = FindObjectsByType<BudgetChanger>(FindObjectsSortMode.None);

        foreach (BudgetChanger upgrade in upgrades)
        {
            SaveID saveID = upgrade.GetComponent<SaveID>();

            if (saveID != null && data.budgetUpgrades.Contains(saveID.id))
            {
                upgrade.isCollected = true;
                upgrade.gameObject.SetActive(false);
            }
        }
    }

    public void ApplyCounters()
    {
        if (timer != null) timer.SetActive(showTimer);

        if (counter != null) counter.SetActive(showCounter);
    }

    public void ToggleTimer(bool value)
    {
        showTimer = value;
        PlayerPrefs.SetInt("ShowTimer", value ? 1 : 0);
        PlayerPrefs.Save();
        ApplyCounters();
    }

    public void ToggleCounter(bool value)
    {
        showCounter = value;
        PlayerPrefs.SetInt("ShowCounter", value ? 1 : 0);
        PlayerPrefs.Save();
        ApplyCounters();
    }

    void ApplyDialogueStuff()
    {
        DialogueTrigger[] dts = FindObjectsByType<DialogueTrigger>(FindObjectsSortMode.None);

        foreach (DialogueTrigger dt in dts)
        {
            if (data.dialogueSeen.Contains(dt.startingBlock))
                dt.gameObject.SetActive(false);
        }

        DevlogTrigger[] devts = FindObjectsByType<DevlogTrigger>(FindObjectsSortMode.None);

        foreach (DevlogTrigger devt in devts)
        {
            if (data.devlogsGot.Contains(devt.startingBlock))
                devt.gameObject.SetActive(false);
        }
    }

    void ApplyCheckpoint()
    {
        if (string.IsNullOrEmpty(data.lastCheckpoint))
            return;

        SaveID[] saveIDs = FindObjectsByType<SaveID>(FindObjectsSortMode.None);

        foreach (SaveID saveID in saveIDs)
        {
            if (saveID.id == data.lastCheckpoint)
            {
                PlayerControl player = FindFirstObjectByType<PlayerControl>();

                if (player != null)
                {
                    player.spawnPos = saveID.transform.position;
                    player.rb.position = saveID.transform.position;
                    player.rb.linearVelocity = Vector3.zero;
                }

                return;
            }
        }
    }

    public void CalculateBudget()
    {
        PrefabGun pg = FindFirstObjectByType<PrefabGun>();

        if (pg == null)
            return;

        float budget = 5 + data.budgetUpgrades.Count;
        pg.maxBudget = budget;
        pg.BuildBudgetLines();
        pg.UpdateBudgetUI();
    }

    public void AddScannedObject(int id)
    {
        string objectID = id.ToString();

        if (!data.scannedObjects.Contains(objectID))
            data.scannedObjects.Add(objectID);

        SaveGame();
    }

    void Update()
    {
        if (timer != null)
        {
            levelTimer += Time.deltaTime;
            TimeSpan time = TimeSpan.FromSeconds(levelTimer);

            timerText.text = string.Format("{0:00}:{1:00}.{2:00}", (int)time.TotalMinutes, time.Seconds, time.Milliseconds / 10);
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.deleteKey.wasPressedThisFrame)
                ClearSave();

            if (Keyboard.current.insertKey.wasPressedThisFrame)
                OpenSaveFolder();

            if (Keyboard.current.semicolonKey.wasPressedThisFrame)
            {
                if(demomode != null)
                {
                    startReset = !startReset;
                    demomode.SetActive(startReset);
                    Debug.Log(startReset);
                }
            }
        }
    }

    void ApplyQuickPlay()
    {
        PrefabGun pg = FindFirstObjectByType<PrefabGun>();

        if (pg != null)
        {
            pg.hasGun = PlayerPrefs.GetInt("HasGun") == 1;
            if(PlayerPrefs.GetInt("HasGun") == 1)
            {
                DialogueController.Instance.mrGo.SetActive(true);
            }
            pg.savedIDs.Clear();
            pg.savedObjects.Clear();
            string[] objectIDs = PlayerPrefs.GetString("QuickPlayObjects", "").Split(',');

            foreach (string id in objectIDs)
            {
                if (int.TryParse(id, out int objectID)) pg.RestoreScannedObject(objectID);
            }
            pg.UpdateDisplay();
        }
        data.lastCheckpoint = "";
        data.hasGun = false;
        data.devlogsGot.Clear();
        data.budgetUpgrades.Clear();
        data.dialogueSeen.Clear();

        StartLevel();
        PlayerPrefs.SetInt("QuickPlay", 0);
        PlayerPrefs.Save();
    }


    public void StartLevel()
    {
        levelTimer = 0;
        objectsUse = 0;

        if (counterText != null) 
            counterText.text = "0";
    }

    public void AddObjectUsed()
    {
        objectsUse++;

        if (counterText != null) 
            counterText.text = objectsUse.ToString();
    }

    public void CompleteLevel()
    {
        string level = SceneManager.GetActiveScene().name;
        int index = data.levelNames.IndexOf(level);

        if (index == -1)
        {
            data.levelNames.Add(level);
            data.levelTimes.Add(levelTimer);
            data.levelObjects.Add(objectsUse);
            data.leastLevelObjects.Add(objectsUse);
        }
        else
        {
            if (levelTimer < data.levelTimes[index])
            {
                data.levelTimes[index] = levelTimer;
                data.levelObjects[index] = objectsUse;
            }

            if (objectsUse < data.leastLevelObjects[index])
                data.leastLevelObjects[index] = objectsUse;
        }

        SaveGame();
    }




    public void ClearSave()
    {
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
            data = new SaveData();

            Debug.Log("Save file deleted!");
        }
    }

    public void OpenSaveFolder()
    {
        if (!File.Exists(savePath))
            SaveGame();

        Application.OpenURL(Application.persistentDataPath);
    }
}
