
using UnityEngine;
using UnityEngine.UI;

public class ButtonSound : MonoBehaviour
{
    public AudioSource audioSource;

    private Button button;

    void Start()
    {
        button = GetComponent<Button>();

        button.onClick.AddListener(PlayClickSound);
    }

    void PlayClickSound()
    {
        audioSource.PlayOneShot(audioSource.clip);
    }
}
