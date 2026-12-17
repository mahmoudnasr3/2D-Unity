using UnityEngine;

public enum Sfx { Jump, Pickup, Hurt, Death, Shoot, EnemyHit, EnemyDeath, Stomp, Bounce, Win }

/// <summary>Plays every sound effect and the background music of a scene.</summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public class SoundBank : MonoBehaviour
{
    public static SoundBank Instance { get; private set; }

    [Header("Sound effects")]
    public AudioClip jump;
    public AudioClip pickup;
    public AudioClip hurt;
    public AudioClip death;
    public AudioClip shoot;
    public AudioClip enemyHit;
    public AudioClip enemyDeath;
    public AudioClip stomp;
    public AudioClip bounce;
    public AudioClip win;

    [Header("Music")]
    public AudioClip music;

    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    [Range(0f, 1f)] public float musicVolume = 0.3f;

    AudioSource sfxSource;
    AudioSource musicSource;

    void Awake()
    {
        Instance = this;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.clip = music;
        musicSource.volume = musicVolume;
        if (music != null) musicSource.Play();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Play(Sfx sound, float volume = 1f)
    {
        if (Instance == null) return;
        AudioClip clip = Instance.Get(sound);
        if (clip != null) Instance.sfxSource.PlayOneShot(clip, Instance.sfxVolume * volume);
    }

    public static void StopMusic()
    {
        if (Instance != null) Instance.musicSource.Stop();
    }

    AudioClip Get(Sfx sound)
    {
        switch (sound)
        {
            case Sfx.Jump: return jump;
            case Sfx.Pickup: return pickup;
            case Sfx.Hurt: return hurt;
            case Sfx.Death: return death;
            case Sfx.Shoot: return shoot;
            case Sfx.EnemyHit: return enemyHit;
            case Sfx.EnemyDeath: return enemyDeath;
            case Sfx.Stomp: return stomp;
            case Sfx.Bounce: return bounce;
            case Sfx.Win: return win;
        }
        return null;
    }
}
