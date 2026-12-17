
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

    private readonly FullScreenMode[] modes =
    {
        FullScreenMode.ExclusiveFullScreen,
        FullScreenMode.FullScreenWindow,
        FullScreenMode.Windowed
    };

    private readonly string[] modeNames =
    {
        "Fullscreen",
        "Borderless",
        "Windowed"
    };

    private readonly List<Vector2Int> resolutions =
        new List<Vector2Int>();

    private readonly List<RefreshRate> refreshRates =
        new List<RefreshRate>();

    private AudioSource audioSource;

    private int resolutionIndex;
    private int modeIndex;
    private int refreshIndex;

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

        ApplyVSync();
        ApplyScreen();

        UpdateTexts();
    }

    private void Bind(Row row, Action<int> change)
    {
        row.left.onClick.AddListener(
            () => OnArrowClick(change, -1)
        );

        row.right.onClick.AddListener(
            () => OnArrowClick(change, 1)
        );
    }

    private void OnArrowClick(Action<int> change, int direction)
    {
        if (clickSound != null)
            audioSource.PlayOneShot(clickSound);

        change(direction);

        SaveSettings();
        UpdateTexts();
    }

    private static int Wrap(int index, int count)
    {
        return (index + directionSafe(count) + count) % count;
    }

    private static int directionSafe(int count)
    {
        return count > 0 ? 0 : 0;
    }

    private void ChangeResolution(int direction)
    {
        int hz = Hz(refreshRates[refreshIndex]);

        resolutionIndex = (resolutionIndex + direction
            + resolutions.Count) % resolutions.Count;

        BuildRefreshRates(hz);
        ApplyScreen();
    }

    private void ChangeVSync(int direction)
    {
        vSync = !vSync;
        ApplyVSync();
    }

    private void ChangeWindowMode(int direction)
    {
        modeIndex = (modeIndex + direction
            + modes.Length) % modes.Length;

        ApplyScreen();
    }

    private void ChangeRefreshRate(int direction)
    {
        refreshIndex = (refreshIndex + direction
            + refreshRates.Count) % refreshRates.Count;

        ApplyScreen();
    }

    private void ApplyVSync()
    {
        QualitySettings.vSyncCount = vSync ? 1 : 0;
    }

    private void ApplyScreen()
    {
        Vector2Int size = resolutions[resolutionIndex];

        Screen.SetResolution(
            size.x,
            size.y,
            modes[modeIndex],
            refreshRates[refreshIndex]
        );
    }

    private void UpdateTexts()
    {
        Vector2Int size = resolutions[resolutionIndex];

        resolutionRow.valueText.text =
            $"{size.x} x {size.y}";

        vSyncRow.valueText.text =
            vSync ? "On" : "Off";

        windowModeRow.valueText.text =
            modeNames[modeIndex];

        refreshRateRow.valueText.text =
            $"{Hz(refreshRates[refreshIndex])} Hz";
    }

    private static int Hz(RefreshRate rate)
    {
        return Mathf.RoundToInt((float)rate.value);
    }

    private void BuildResolutions()
    {
        resolutions.Clear();

        foreach (Resolution r in Screen.resolutions)
        {
            Vector2Int size =
                new Vector2Int(r.width, r.height);

            if (!resolutions.Contains(size))
                resolutions.Add(size);
        }

        if (resolutions.Count == 0)
        {
            resolutions.Add(
                new Vector2Int(Screen.width, Screen.height)
            );
        }
    }

    private void BuildRefreshRates(int preferredHz)
    {
        refreshRates.Clear();

        Vector2Int size = resolutions[resolutionIndex];

        foreach (Resolution r in Screen.resolutions)
        {
            if (r.width != size.x || r.height != size.y)
                continue;

            if (!refreshRates.Exists(
                x => Hz(x) == Hz(r.refreshRateRatio)))
            {
                refreshRates.Add(r.refreshRateRatio);
            }
        }

        if (refreshRates.Count == 0)
        {
            refreshRates.Add(
                Screen.currentResolution.refreshRateRatio
            );
        }

        refreshIndex = 0;

        for (int i = 1; i < refreshRates.Count; i++)
        {
            if (Mathf.Abs(Hz(refreshRates[i]) - preferredHz) <
                Mathf.Abs(Hz(refreshRates[refreshIndex]) - preferredHz))
            {
                refreshIndex = i;
            }
        }
    }

    private void LoadSettings()
    {
        BuildResolutions();

        Vector2Int saved = new Vector2Int(
            PlayerPrefs.GetInt("width", Screen.width),
            PlayerPrefs.GetInt("height", Screen.height)
        );

        resolutionIndex = resolutions.IndexOf(saved);

        if (resolutionIndex < 0)
            resolutionIndex = resolutions.Count - 1;

        BuildRefreshRates(
            PlayerPrefs.GetInt(
                "hz",
                Hz(Screen.currentResolution.refreshRateRatio)
            )
        );

        int currentMode = Mathf.Max(
            0,
            Array.IndexOf(modes, Screen.fullScreenMode)
        );

        modeIndex = Mathf.Clamp(
            PlayerPrefs.GetInt("windowMode", currentMode),
            0,
            modes.Length - 1
        );

        vSync = PlayerPrefs.GetInt(
            "vSync",
            QualitySettings.vSyncCount > 0 ? 1 : 0
        ) == 1;
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetInt(
            "width",
            resolutions[resolutionIndex].x
        );

        PlayerPrefs.SetInt(
            "height",
            resolutions[resolutionIndex].y
        );

        PlayerPrefs.SetInt(
            "hz",
            Hz(refreshRates[refreshIndex])
        );

        PlayerPrefs.SetInt("windowMode", modeIndex);

        PlayerPrefs.SetInt(
            "vSync",
            vSync ? 1 : 0
        );

        PlayerPrefs.Save();
    }
}
