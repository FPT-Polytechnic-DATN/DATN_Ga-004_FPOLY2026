using System.Collections.Generic;
using UnityEngine;

// Gắn lên mỗi tờ giấy / mảnh ảnh trong map. ClueManager lo việc đọc.
public class ClueNote : MonoBehaviour
{
    public static readonly List<ClueNote> All = new List<ClueNote>();

    public string title;
    [TextArea(8, 30)] public string content;
    [Tooltip("Mục tiêu hiện lên sau khi đọc xong. Để trống = giữ mục tiêu cũ.")]
    public string nextObjective;
    public bool isMemory;                  // mảnh ảnh ký ức
    public AudioClip soundAfterReading;

    private void OnEnable() { All.Add(this); }
    private void OnDisable() { All.Remove(this); }
}
