using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

public class CinematicManager : MonoBehaviour
{
    [Header("Timeline")]
    public PlayableDirector director;

    [Header("Player")]
    public Transform player;
    public CharacterController characterController;
    public PlayerMovement playerMovement;

    [Header("Camera")]
    public CameraController cameraController;

    [Header("Spawn Points (Kéo 2 object riêng vào đây)")]
    [Tooltip("Chỗ cam đẹp bạn đã đặt sẵn cho Camera đi đến.")]
    public Transform cameraSpawnPoint;
    [Tooltip("Chỗ đứng cho Player spawn sau khi xong Timeline (đặt sát mặt sàn).")]
    public Transform playerSpawnPoint;

    [Header("Transition Settings")]
    public float transitionDuration = 0.35f;
    [Tooltip("Bù thêm vị trí cho Player nếu tâm Pivot hơi lệch.")]
    public Vector3 playerPositionOffset = Vector3.zero;
    [Tooltip("Giữ Player đứng thẳng (chỉ lấy hướng quay trục Y của Player Spawn Point).")]
    public bool keepPlayerUpright = true;
    [Tooltip("Bật để tự bám sát mặt sàn bên dưới điểm spawn, tránh bị lơ lửng rồi rơi.")]
    public bool snapPlayerToGround = true;
    public LayerMask groundMask = ~0;

    private bool cinematicFinished = false;
    private Animator playerAnimator;

    void Start()
    {
        ResolveReferences();

        if (playerMovement != null)
            playerMovement.enabled = false;

        if (cameraController != null)
            cameraController.canControl = false;

        if (director != null)
        {
            director.stopped += OnTimelineFinished;
            director.Play();
        }
    }

    void ResolveReferences()
    {
        if (player == null && playerMovement != null)
            player = playerMovement.transform;

        if (characterController == null && player != null)
            characterController = player.GetComponent<CharacterController>();

        if (characterController == null && playerMovement != null)
            characterController = playerMovement.GetComponent<CharacterController>();

        if (playerAnimator == null && player != null)
            playerAnimator = player.GetComponentInChildren<Animator>();

        if (cameraTransform == null)
        {
            if (cameraController != null)
                cameraTransform = cameraController.transform;
            else if (Camera.main != null)
                cameraTransform = Camera.main.transform;
        }
    }

    [HideInInspector] public Transform cameraTransform;

    void OnTimelineFinished(PlayableDirector playableDirector)
    {
        if (cinematicFinished) return;
        cinematicFinished = true;

        StartCoroutine(FinishAndSpawnRoutine());
    }

    private Quaternion GetPlayerTargetRotation()
    {
        if (playerSpawnPoint == null)
            return player != null ? player.rotation : Quaternion.identity;

        if (!keepPlayerUpright)
            return playerSpawnPoint.rotation;

        Vector3 forward = playerSpawnPoint.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
            return Quaternion.Euler(0f, playerSpawnPoint.eulerAngles.y, 0f);

        return Quaternion.LookRotation(forward.normalized, Vector3.up);
    }

    private Vector3 GetGroundedPosition(Vector3 rawPos)
    {
        Vector3 pos = rawPos + playerPositionOffset;

        if (!snapPlayerToGround)
            return pos;

        Vector3 rayOrigin = pos + Vector3.up * 0.6f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 2.5f, groundMask, QueryTriggerInteraction.Ignore))
        {
            float footOffset = 0f;
            if (characterController != null)
            {
                // Hạ tâm CharacterController xuống sát mặt đất theo chiều cao/tâm của controller
                footOffset = Mathf.Max(0f, characterController.height * 0.5f - characterController.center.y + characterController.skinWidth);
            }

            pos.y = hit.point.y + footOffset + playerPositionOffset.y;
        }

        return pos;
    }

    IEnumerator FinishAndSpawnRoutine()
    {
        ResolveReferences();

        if (director != null && director.state == PlayState.Playing)
            director.Stop();

        bool hadController = characterController != null;
        if (hadController)
            characterController.enabled = false;

        bool hadAnimator = playerAnimator != null && playerAnimator.enabled;
        if (hadAnimator)
            playerAnimator.enabled = false;

        yield return null;

        bool movePlayer = player != null && playerSpawnPoint != null;
        bool moveCamera = cameraTransform != null && cameraSpawnPoint != null;

        Vector3 pStartPos = movePlayer ? player.position : Vector3.zero;
        Quaternion pStartRot = movePlayer ? player.rotation : Quaternion.identity;
        Vector3 pTargetPos = movePlayer ? GetGroundedPosition(playerSpawnPoint.position) : Vector3.zero;
        Quaternion pTargetRot = movePlayer ? GetPlayerTargetRotation() : Quaternion.identity;

        Vector3 cStartPos = moveCamera ? cameraTransform.position : Vector3.zero;
        Quaternion cStartRot = moveCamera ? cameraTransform.rotation : Quaternion.identity;
        Vector3 cTargetPos = moveCamera ? cameraSpawnPoint.position : Vector3.zero;
        Quaternion cTargetRot = moveCamera ? cameraSpawnPoint.rotation : Quaternion.identity;

        if (transitionDuration <= 0.01f)
        {
            if (movePlayer)
                player.SetPositionAndRotation(pTargetPos, pTargetRot);

            if (moveCamera)
                cameraTransform.SetPositionAndRotation(cTargetPos, cTargetRot);
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (movePlayer)
                {
                    player.SetPositionAndRotation(
                        Vector3.Lerp(pStartPos, pTargetPos, smoothT),
                        Quaternion.Slerp(pStartRot, pTargetRot, smoothT)
                    );
                }

                if (moveCamera)
                {
                    cameraTransform.SetPositionAndRotation(
                        Vector3.Lerp(cStartPos, cTargetPos, smoothT),
                        Quaternion.Slerp(cStartRot, cTargetRot, smoothT)
                    );
                }

                yield return null;
            }

            if (movePlayer)
                player.SetPositionAndRotation(pTargetPos, pTargetRot);

            if (moveCamera)
                cameraTransform.SetPositionAndRotation(cTargetPos, cTargetRot);
        }

        if (movePlayer)
            player.SetPositionAndRotation(pTargetPos, pTargetRot);

        yield return null;

        if (hadAnimator)
            playerAnimator.enabled = true;

        if (hadController)
        {
            characterController.enabled = true;
            // Đẩy nhẹ xuống nền để CharacterController nhận trạng thái isGrounded ngay lập tức
            characterController.Move(Vector3.down * 0.02f);
        }

        if (playerMovement != null)
            playerMovement.enabled = true;

        if (cameraController != null)
            cameraController.canControl = true;
    }

    private void OnDrawGizmos()
    {
        if (playerSpawnPoint != null)
        {
            Vector3 pPos = playerSpawnPoint.position + playerPositionOffset;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(pPos, 0.35f);
            Gizmos.DrawRay(pPos + Vector3.up * 0.5f, playerSpawnPoint.forward * 1.5f);
        }

        if (cameraSpawnPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(cameraSpawnPoint.position, 0.25f);
            Gizmos.DrawRay(cameraSpawnPoint.position, cameraSpawnPoint.forward * 1.5f);
        }
    }

    void OnDestroy()
    {
        if (director != null)
            director.stopped -= OnTimelineFinished;
    }
}