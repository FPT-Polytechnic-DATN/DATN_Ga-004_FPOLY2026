using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Gắn lên Player. Q = đổi chìa đang cầm, E = mở cửa bằng chìa đang cầm.
public class PlayerKeys : MonoBehaviour
{
    public float interactRange = 2f;
    public float messageTime = 2f;
    public bool removeKeyAfterUse = true;

    private class Key { public string id, name; }

    private readonly List<Key> keys = new List<Key>();
    private int selected;
    private LockedDoor nearDoor;
    private string message;
    private float messageUntil;

    public void AddKey(string id, string keyName)
    {
        keys.Add(new Key { id = id, name = keyName });
        ShowMessage("Đã nhặt " + keyName);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return; // đang tạm dừng

        nearDoor = FindDoor();
        if (SwitchPressed() && keys.Count > 0) selected = (selected + 1) % keys.Count;
        if (nearDoor != null && InteractPressed()) UseKey();
    }

    // Cửa đang khóa gần nhất trong tầm với
    private LockedDoor FindDoor()
    {
        Vector3 point = transform.position + Vector3.up;
        LockedDoor best = null;
        float bestDistance = interactRange;

        foreach (LockedDoor door in LockedDoor.All)
        {
            if (door.IsOpen) continue;
            float distance = door.DistanceTo(point);
            if (distance > bestDistance) continue;
            bestDistance = distance;
            best = door;
        }
        return best;
    }

    private void UseKey()
    {
        if (keys.Count == 0)
        {
            nearDoor.TryOpen(null); // chỉ phát âm thanh cửa khóa
            ShowMessage("Cửa đã khóa. Bạn chưa có chìa khóa.");
            return;
        }

        if (!nearDoor.TryOpen(keys[selected].id))
        {
            ShowMessage("Chìa khóa không chính xác!");
            return;
        }

        ShowMessage("Đã mở cửa");
        if (removeKeyAfterUse)
        {
            keys.RemoveAt(selected);
            selected = 0;
        }
        nearDoor = null;
    }

    private void ShowMessage(string text)
    {
        message = text;
        messageUntil = Time.time + messageTime;
    }

    private void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
        style.normal.textColor = Color.white;

        if (keys.Count > 0)
            GUI.Label(new Rect(20, Screen.height - 60, 700, 40),
                "Chìa: " + keys[selected].name + " (" + (selected + 1) + "/" + keys.Count + ")   [Q] đổi", style);

        style.alignment = TextAnchor.MiddleCenter;
        var rect = new Rect(0, Screen.height * 0.65f, Screen.width, 40);
        if (Time.time < messageUntil) GUI.Label(rect, message, style);
        else if (nearDoor != null) GUI.Label(rect, "Nhấn E để mở cửa", style);
    }

    private static bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    private static bool SwitchPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Q);
#endif
    }
}