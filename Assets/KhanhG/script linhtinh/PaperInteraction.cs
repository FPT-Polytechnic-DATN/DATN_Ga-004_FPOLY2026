
using UnityEngine;
using TMPro;

public class PaperInteraction : MonoBehaviour
{
    [Header("Player")]
    public Transform player;

    [Header("Distance")]
    public float noticeDistance = 5f;
    public float interactDistance = 2f;

    [Header("UI - Paper")]
    public GameObject noticeIcon;
    public GameObject pressE;
    public GameObject paperPanel;

    [Header("UI - Mission")]
    public GameObject missionPanel;
    public TMP_Text missionTitle;
    public TMP_Text missionDescription;

    [Header("Mission Content")]
    public string newMissionTitle = "NEW OBJECTIVE";
    [TextArea(2, 5)]
    public string newMissionDescription =
        "Find a way out of the hospital.";

    private bool isReading = false;
    private bool missionActivated = false;

    void Start()
    {
        noticeIcon.SetActive(false);
        pressE.SetActive(false);
        paperPanel.SetActive(false);

        // Ẩn nhiệm vụ ban đầu
        missionPanel.SetActive(false);
    }

    void Update()
    {
        if (isReading)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ClosePaper();
            }

            return;
        }

        float distance = Vector3.Distance(
            player.position,
            transform.position
        );

        bool showIcon =
            distance <= noticeDistance &&
            distance > interactDistance;

        bool showE = distance <= interactDistance;

        noticeIcon.SetActive(showIcon);
        pressE.SetActive(showE);

        if (showE && Input.GetKeyDown(KeyCode.E))
        {
            OpenPaper();
        }
    }

    void OpenPaper()
    {
        isReading = true;

        noticeIcon.SetActive(false);
        pressE.SetActive(false);
        paperPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ClosePaper()
    {
        if (!isReading) return;

        isReading = false;

        paperPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Hoàn thành đọc giấy -> hiện nhiệm vụ
        if (!missionActivated)
        {
            ShowMission();
        }
    }

    void ShowMission()
    {
        missionActivated = true;

        missionPanel.SetActive(true);

        missionTitle.text = newMissionTitle;
        missionDescription.text = newMissionDescription;
    }
}
