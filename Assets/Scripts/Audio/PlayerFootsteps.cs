using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PlayerFootsteps : MonoBehaviour
{
    [SerializeField] AudioClip footstepClip;
    [SerializeField] float baseStepInterval = 0.38f;
    [SerializeField] float firstStepDelay = 0.06f;
    [SerializeField] float volumeMin = 0.92f;
    [SerializeField] float volumeMax = 1f;
    [SerializeField] float pitchMin = 0.94f;
    [SerializeField] float pitchMax = 1.06f;
    [SerializeField] float movementThreshold = 0.01f;

    PlayerController playerController;
    AudioSource audioSource;
    float stepTimer;
    bool wasMoving;

    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        audioSource = AudioVariation.GetOrCreate2DSource(gameObject);
        audioSource.loop = false;
        audioSource.volume = 1f;
    }

    void Update()
    {
        if (playerController == null || footstepClip == null)
        {
            return;
        }

        Vector2 move = playerController.GetMoveInput();
        float moveMagnitude = move.magnitude;
        bool isMoving = moveMagnitude > movementThreshold;
        if (!isMoving)
        {
            wasMoving = false;
            stepTimer = 0f;
            return;
        }

        if (!wasMoving)
        {
            stepTimer = firstStepDelay;
            wasMoving = true;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f)
        {
            return;
        }

        PlayFootstep();

        float cadenceScale = Mathf.Clamp(moveMagnitude, 0.65f, 1.25f);
        stepTimer = baseStepInterval / cadenceScale;
    }

    void PlayFootstep()
    {
        AudioVariation.PlayVariedOneShot(audioSource, footstepClip, volumeMin, volumeMax, pitchMin, pitchMax);
    }
}
