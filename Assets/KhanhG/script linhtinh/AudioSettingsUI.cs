
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class AudioSettingsUI : MonoBehaviour
{
    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Main Volume")]
    public Slider mainSlider;
    public TMP_Text mainText;

    [Header("Music Volume")]
    public Slider musicSlider;
    public TMP_Text musicText;

    [Header("SFX Volume")]
    public Slider sfxSlider;
    public TMP_Text sfxText;

    private const string MAIN_KEY = "MainVolume";
    private const string MUSIC_KEY = "MusicVolume";
    private const string SFX_KEY = "SFXVolume";

    private void Start()
    {
        // Cài đặt giới hạn Slider
        SetupSlider(mainSlider);
        SetupSlider(musicSlider);
        SetupSlider(sfxSlider);

        // Lấy âm lượng đã lưu
        float main = PlayerPrefs.GetFloat(MAIN_KEY, 100);
        float music = PlayerPrefs.GetFloat(MUSIC_KEY, 100);
        float sfx = PlayerPrefs.GetFloat(SFX_KEY, 100);

        // Gán giá trị cho Slider
        mainSlider.value = main;
        musicSlider.value = music;
        sfxSlider.value = sfx;

        // Đăng ký sự kiện
        mainSlider.onValueChanged.AddListener(SetMainVolume);
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);

        // Cập nhật âm thanh ban đầu
        SetMainVolume(main);
        SetMusicVolume(music);
        SetSFXVolume(sfx);
    }

    private void SetupSlider(Slider slider)
    {
        slider.minValue = 0;
        slider.maxValue = 100;
        slider.wholeNumbers = true;
    }

    private float ConvertToDB(float value)
    {
        if (value <= 0)
            return -80f;

        return Mathf.Log10(value / 100f) * 20f;
    }

    public void SetMainVolume(float value)
    {
        audioMixer.SetFloat("MainVolume", ConvertToDB(value));

        mainText.text = Mathf.RoundToInt(value).ToString();

        PlayerPrefs.SetFloat(MAIN_KEY, value);
    }

    public void SetMusicVolume(float value)
    {
        audioMixer.SetFloat("MusicVolume", ConvertToDB(value));

        musicText.text = Mathf.RoundToInt(value).ToString();

        PlayerPrefs.SetFloat(MUSIC_KEY, value);
    }

    public void SetSFXVolume(float value)
    {
        audioMixer.SetFloat("SFXVolume", ConvertToDB(value));

        sfxText.text = Mathf.RoundToInt(value).ToString();

        PlayerPrefs.SetFloat(SFX_KEY, value);
    }

    private void OnDestroy()
    {
        PlayerPrefs.Save();
    }
}
