using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class DoorTriggerAction : MonoBehaviour
{
    public Animator doorAnimator;

    [Header("Colliders")]
    public Collider doorCollider;    // kéo object "Door" vào
    public Collider triggerCollider; // kéo object "Door_Trigger" vào

    [Header("Door Sound")]
    public AudioClip doorOpenSound;
    [Range(0f, 1f)]
    public float doorSoundVolume = 1f;

    private bool playerInRange = false;
    private bool hasOpened = false;
    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        // Nếu quên kéo trigger thì tự lấy collider trên object này
        if (triggerCollider == null)
            triggerCollider = GetComponent<Collider>();

        // Đảm bảo trigger không chắn đường
        if (triggerCollider != null)
            triggerCollider.isTrigger = true;
    }

    void Update()
    {
        if (playerInRange && !hasOpened && Input.GetKeyDown(KeyCode.E))
        {
            OpenDoor();
        }
    }

    void OpenDoor()
    {
        hasOpened = true;
        playerInRange = false;

        if (doorAnimator != null)
            doorAnimator.SetBool("isOpen", true);

        if (doorOpenSound != null)
            audioSource.PlayOneShot(doorOpenSound, doorSoundVolume);

        // Tắt collider cánh cửa để đi qua được
        if (doorCollider != null)
            doorCollider.enabled = false;

        // Tắt trigger để không bấm E lại và không chắn đường
        if (triggerCollider != null)
            triggerCollider.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInRange = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInRange = false;
    }
}