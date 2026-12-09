using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class SettingsMenu : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public Button left;
        public Button right;
        public TMP_Text valueText;
    }

    [Header("Âm thanh khi bấm")]
    [SerializeField] private AudioClip clickSound;

    [Header("Các dòng cài đặt")]
    [SerializeField] private Row resolutionRow;
    [SerializeField] private Row vSyncRow;
    [SerializeField] private Row windowModeRow;
    [SerializeField] private Row refreshRateRow;
    [SerializeField] private Row graphicRow;

    private readonly FullScreenMode[] modes =
    {
        FullScreenMode.ExclusiveFullScreen,
        FullScreenMode.FullScreenWindow,
        FullScreenMode.Windowed
    };
    private readonly string[] modeNames = { "Fullscreen", "Borderless", "Windowed" };

    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    private readonly List<RefreshRate> refreshRates = new List<RefreshRate>();

    private AudioSource audioSource;
    private int resolutionIndex, modeIndex, refreshIndex, qualityIndex;
    private bool vSync;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        LoadSettings();

        Bind(resolutionRow, ChangeResolution);
        Bind(vSyncRow, ChangeVSync);
        Bind(windowModeRow, ChangeWindowMode);
        Bind(refreshRateRow, ChangeRefreshRate);
        Bind(graphicRow, ChangeGraphic);

        ApplyQuality();
        ApplyScreen();
        UpdateTexts();
    }

    private void Bind(Row row, Action<int> change)
    {
        row.left.onClick.AddListener(() => OnArrowClick(change, -1));
        row.right.onClick.AddListener(() => OnArrowClick(change, 1));
    }

    private void OnArrowClick(Action<int> change, int direction)
    {
        if (clickSound != null) audioSource.PlayOneShot(clickSound);

        change(direction);
        SaveSettings();
        UpdateTexts();
    }

    // Chạy vòng: qua cuối danh sách thì quay lại đầu
    private static int Wrap(int index, int count) => (index + count) % count;

    private void ChangeResolution(int direction)
    {
        int hz = Hz(refreshRates[refreshIndex]);
        resolutionIndex = Wrap(resolutionIndex + direction, resolutions.Count);
        BuildRefreshRates(hz);
        ApplyScreen();
    }

    private void ChangeVSync(int direction)
    {
        vSync = !vSync;
        ApplyQuality();
    }

    private void ChangeWindowMode(int direction)
    {
        modeIndex = Wrap(modeIndex + direction, modes.Length);
        ApplyScreen();
    }

    private void ChangeRefreshRate(int direction)
    {
        refreshIndex = Wrap(refreshIndex + direction, refreshRates.Count);
        ApplyScreen();
    }

    private void ChangeGraphic(int direction)
    {
        qualityIndex = Wrap(qualityIndex + direction, QualitySettings.names.Length);
        ApplyQuality();
    }

    private void ApplyQuality()
    {
        QualitySettings.SetQualityLevel(qualityIndex, true);
        // Phải đặt sau SetQualityLevel vì mỗi mức đồ họa có V-Sync riêng
        QualitySettings.vSyncCount = vSync ? 1 : 0;
    }

    private void ApplyScreen()
    {
        Vector2Int size = resolutions[resolutionIndex];
        Screen.SetResolution(size.x, size.y, modes[modeIndex], refreshRates[refreshIndex]);
    }

    private void UpdateTexts()
    {
        Vector2Int size = resolutions[resolutionIndex];
        resolutionRow.valueText.text = $"{size.x} x {size.y}";
        vSyncRow.valueText.text = vSync ? "On" : "Off";
        windowModeRow.valueText.text = modeNames[modeIndex];
        refreshRateRow.valueText.text = $"{Hz(refreshRates[refreshIndex])} Hz";
        graphicRow.valueText.text = QualitySettings.names[qualityIndex];
    }

    private static int Hz(RefreshRate rate) => Mathf.RoundToInt((float)rate.value);

    private void BuildResolutions()
    {
        resolutions.Clear();
        foreach (Resolution r in Screen.resolutions)
        {
            var size = new Vector2Int(r.width, r.height);
            if (!resolutions.Contains(size)) resolutions.Add(size);
        }
        if (resolutions.Count == 0) resolutions.Add(new Vector2Int(Screen.width, Screen.height));
    }

    // Lấy các tần số quét của độ phân giải đang chọn, ưu tiên mức gần preferredHz nhất
    private void BuildRefreshRates(int preferredHz)
    {
        refreshRates.Clear();
        Vector2Int size = resolutions[resolutionIndex];

        foreach (Resolution r in Screen.resolutions)
        {
            if (r.width != size.x || r.height != size.y) continue;
            if (!refreshRates.Exists(x => Hz(x) == Hz(r.refreshRateRatio)))
                refreshRates.Add(r.refreshRateRatio);
        }
        if (refreshRates.Count == 0) refreshRates.Add(Screen.currentResolution.refreshRateRatio);

        refreshIndex = 0;
        for (int i = 1; i < refreshRates.Count; i++)
        {
            if (Mathf.Abs(Hz(refreshRates[i]) - preferredHz) <
                Mathf.Abs(Hz(refreshRates[refreshIndex]) - preferredHz))
                refreshIndex = i;
        }
    }

    private void LoadSettings()
    {
        BuildResolutions();

        var saved = new Vector2Int(
            PlayerPrefs.GetInt("width", Screen.width),
            PlayerPrefs.GetInt("height", Screen.height));
        resolutionIndex = resolutions.IndexOf(saved);
        if (resolutionIndex < 0) resolutionIndex = resolutions.Count - 1;

        BuildRefreshRates(PlayerPrefs.GetInt("hz", Hz(Screen.currentResolution.refreshRateRatio)));

        int currentMode = Mathf.Max(0, Array.IndexOf(modes, Screen.fullScreenMode));
        modeIndex = Mathf.Clamp(PlayerPrefs.GetInt("windowMode", currentMode), 0, modes.Length - 1);

        vSync = PlayerPrefs.GetInt("vSync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;

        qualityIndex = Mathf.Clamp(
            PlayerPrefs.GetInt("quality", QualitySettings.GetQualityLevel()),
            0, QualitySettings.names.Length - 1);
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetInt("width", resolutions[resolutionIndex].x);
        PlayerPrefs.SetInt("height", resolutions[resolutionIndex].y);
        PlayerPrefs.SetInt("hz", Hz(refreshRates[refreshIndex]));
        PlayerPrefs.SetInt("windowMode", modeIndex);
        PlayerPrefs.SetInt("vSync", vSync ? 1 : 0);
        PlayerPrefs.SetInt("quality", qualityIndex);
        PlayerPrefs.Save();
    }
}
