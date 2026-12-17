using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class QuickMenu : MonoBehaviour
{
    [Serializable]
    public class Level
    {
        public string sceneName;
        public TMP_Text bestTimeText;
        public TMP_Text leastObjectsText;
        public Button button;
        public GameObject[] startingObjects;
        public bool hasGun;
    }

    public GameObject menuPanel;
    public Level[] levels;

    void Start()
    {
        menuPanel.SetActive(false);

        for (int i = 0; i < levels.Length; i++)
        {
            int index = i;
            levels[i].button.onClick.AddListener(() => StartLevel(index));

            float bestTime = SaveManager.Instance.GetBestTime(levels[i].sceneName);
            int leastObjects = SaveManager.Instance.GetLeastObjects(levels[i].sceneName);

            if (bestTime < 0)
                levels[i].bestTimeText.text = "Best Time: ";
            else
            {
                TimeSpan time = TimeSpan.FromSeconds(bestTime);
                levels[i].bestTimeText.text = "Best Time: " + string.Format("{0:00}:{1:00}.{2:00}", (int)time.TotalMinutes, time.Seconds, time.Milliseconds / 10);
            }

            levels[i].leastObjectsText.text = leastObjects < 0 ? "Least Objects: ": "Least Objects: " + leastObjects;
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            menuPanel.SetActive(!menuPanel.activeSelf);
    }

    void StartLevel(int index)
    {
        string objectIDs = "";

        foreach (GameObject obj in levels[index].startingObjects)
        {
            ObjectData objectData = obj.GetComponent<ObjectData>();

            if (objectData != null)
                objectIDs += objectData.objData.id + ",";
        }

        PlayerPrefs.SetInt("QuickPlay", 1);
        PlayerPrefs.SetString("QuickPlayObjects", objectIDs);
        PlayerPrefs.SetInt("HasGun", levels[index].hasGun ? 1 : 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene(levels[index].sceneName);
    }
}

