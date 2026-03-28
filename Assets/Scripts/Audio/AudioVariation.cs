using UnityEngine;

public static class AudioVariation
{
    public static AudioSource GetOrCreate2DSource(GameObject host)
    {
        AudioSource source = host.GetComponent<AudioSource>();
        if (source == null)
        {
            source = host.AddComponent<AudioSource>();
        }

        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        return source;
    }

    public static void PlayVariedOneShot(
        AudioSource source,
        AudioClip clip,
        float volumeMin = 0.92f,
        float volumeMax = 1f,
        float pitchMin = 0.94f,
        float pitchMax = 1.06f,
        float pitchMultiplier = 1f)
    {
        if (source == null || clip == null)
        {
            return;
        }

        source.loop = false;
        source.pitch = Random.Range(pitchMin, pitchMax) * Mathf.Max(0.01f, pitchMultiplier);
        source.PlayOneShot(clip, Random.Range(volumeMin, volumeMax));
    }

    public static void PlayVariedLoop(
        AudioSource source,
        AudioClip clip,
        float volumeMin = 0.92f,
        float volumeMax = 1f,
        float pitchMin = 0.94f,
        float pitchMax = 1.06f)
    {
        if (source == null)
        {
            return;
        }

        if (clip == null)
        {
            source.Stop();
            source.clip = null;
            return;
        }

        source.loop = true;
        source.pitch = Random.Range(pitchMin, pitchMax);
        source.volume = Random.Range(volumeMin, volumeMax);

        if (source.clip != clip)
        {
            source.clip = clip;
        }

        if (!source.isPlaying)
        {
            source.Play();
        }
    }
}
