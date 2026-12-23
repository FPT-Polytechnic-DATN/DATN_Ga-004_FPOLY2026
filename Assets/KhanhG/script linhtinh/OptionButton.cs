
using UnityEngine;

public class OptionButton : MonoBehaviour
{
    public void OpenSettings()
    {
        if (SceneTransition.Instance != null)
        {
            SceneTransition.Instance.OpenSettings();
        }
    }
}
