
using UnityEngine;

public class MenuTabManager : MonoBehaviour
{
    [Header("Menu Panels")]
    public GameObject graphicsPanel;
    public GameObject audioPanel;
    public GameObject controlPanel;

    void Start()
    {
        ShowGraphics();
    }

    public void ShowGraphics()
    {
        graphicsPanel.SetActive(true);
        audioPanel.SetActive(false);
        controlPanel.SetActive(false);
    }

    public void ShowAudio()
    {
        graphicsPanel.SetActive(false);
        audioPanel.SetActive(true);
        controlPanel.SetActive(false);
    }

    public void ShowControl()
    {
        graphicsPanel.SetActive(false);
        audioPanel.SetActive(false);
        controlPanel.SetActive(true);
    }
}
