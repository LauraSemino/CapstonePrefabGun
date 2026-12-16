using FMOD.Studio;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsMenu : MonoBehaviour
{
    public PlayerControl player;

    public Slider sensitivitySlider;
    public Slider volumeSlider;
    public Toggle fullscreenToggle;


    void Start()
    {
        // Sensitivity
        sensitivitySlider.minValue = 0.2f;
        sensitivitySlider.maxValue = 1f;

        float sensitivity = PlayerPrefs.GetFloat("Sensitivity", 1f);
        sensitivitySlider.value = sensitivity;
        player.SetSensitivity(sensitivity);

        float volume = PlayerPrefs.GetFloat("Volume", 1f);
        volumeSlider.value = volume;
        ChangeVolume(volume);

        bool fullscreen = PlayerPrefs.GetInt("Fullscreen", 1) == 1;
        fullscreenToggle.isOn = fullscreen;
        ChangeFullscreen(fullscreen);
    }

    public void ChangeSensitivity(float value)
    {
        Debug.Log(value);
        player.SetSensitivity(value);
        PlayerPrefs.SetFloat("Sensitivity", value);
    }

    public void ChangeVolume(float volume)
    {
        Bus masterBus = RuntimeManager.GetBus("bus:/");
        masterBus.setVolume(volume);

        PlayerPrefs.SetFloat("Volume", volume);
        PlayerPrefs.Save();
    }

    public void ChangeFullscreen(bool fullscreen)
    {
        Screen.fullScreen = fullscreen;

        PlayerPrefs.SetInt("Fullscreen", fullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }
}

