using UnityEngine;

[DisallowMultipleComponent]
public class BackgroundMusicPlayer : MonoBehaviour
{
    public AudioClip musicClip;
    [Range(0f, 1f)] public float musicVolume = 0.4f;
    public bool playOnStart = true;

    AudioSource audioSource;

    void Awake()
    {
        audioSource = AudioVariation.GetOrCreate2DSource(gameObject);
        audioSource.loop = true;
        audioSource.volume = musicVolume;
    }

    void Start()
    {
        if (!playOnStart)
        {
            return;
        }

        Play();
    }

    void OnValidate()
    {
        if (audioSource != null)
        {
            audioSource.volume = musicVolume;
        }
    }

    public void Play()
    {
        if (audioSource == null)
        {
            audioSource = AudioVariation.GetOrCreate2DSource(gameObject);
            audioSource.loop = true;
        }

        audioSource.volume = musicVolume;

        if (musicClip == null)
        {
            audioSource.Stop();
            audioSource.clip = null;
            return;
        }

        if (audioSource.clip != musicClip)
        {
            audioSource.clip = musicClip;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }
}
