using System.Collections;
using UnityEngine;

public enum Sfx
{
    Button, Horn, HitVehicle, HitBarrier, Pothole, Puddle, Commit, Delivered, Coin, Correct, Wrong, CardNew, LevelUp,
    Countdown, CountdownGo, Cancelled, Unlock,
    Engine, Ice, Paper, Ceramic, OrderNew, TimeLow, Tick,  // GDD SFX-01, 11, 12, 13, 15, 16, 19
}

public enum Music { None, Home, RunQuiet, RunRush, Win, Fail }

public enum Ambience { None, Street, Alley }

// Sound for the whole session (built in Boot): music that crossfades between tracks and ducks during a question, a
// street or alley ambience with a horn layer that swells where traffic is heavy, and one-shot effects. Follows the
// music and sound switches of Cài đặt. A sound with no clip is simply silent, so the game runs before the files exist.
// Clips come from Art/Audio, named after these enums (music_home, amb_street, sfx_horn...): Chạy Đơn/Build Audio.
public class AudioManager : MonoBehaviour
{
    const float Fade = 0.8f, Ducked = 0.35f, CrowdFollow = 1.5f;

    static AudioManager instance;

    [Tooltip("One clip per Sfx value, in its order.")]
    public AudioClip[] effects = new AudioClip[0];
    [Tooltip("One clip per Music value, in its order (None stays empty).")]
    public AudioClip[] music = new AudioClip[0];
    [Tooltip("One clip per Ambience value, in its order (None stays empty).")]
    public AudioClip[] ambience = new AudioClip[0];
    public AudioClip crowd;   // horns piling up, under heavy traffic
    [Range(0f, 1f)] public float musicVolume = 0.55f, ambienceVolume = 0.5f, effectsVolume = 0.9f;

    AudioSource musicA, musicB, amb, crowdSource, effectsSource;
    readonly System.Collections.Generic.Dictionary<Sfx, AudioSource> loops =
        new System.Collections.Generic.Dictionary<Sfx, AudioSource>();  // engine, time warning, quiz tick
    Music playing = Music.None;
    Ambience ambient = Ambience.None;
    float duck = 1f, duckTarget = 1f, crowdLevel, crowdTarget;
    Coroutine fading;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        musicA = Source(true);
        musicB = Source(true);
        amb = Source(true);
        crowdSource = Source(true);
        effectsSource = Source(false);
        crowdSource.clip = crowd;
        Refresh();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    AudioSource Source(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = loop;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        return s;
    }

    // ---------- the calls the game makes ----------

    // One effect (nothing if sound is off or it has no clip).
    public static void Play(Sfx id, float volume = 1f)
    {
        if (instance == null || !SettingsPanel.SoundOn)
            return;
        AudioClip clip = Pick(instance.effects, (int)id);
        if (clip != null)
            instance.effectsSource.PlayOneShot(clip, volume * instance.effectsVolume);
    }

    // Starts or stops an effect that repeats (engine, time warning, quiz tick); volume and pitch can follow the game.
    public static void Loop(Sfx id, bool on, float volume = 1f, float pitch = 1f)
    {
        if (instance == null)
            return;
        if (!instance.loops.TryGetValue(id, out AudioSource s))
        {
            if (!on)
                return;
            AudioClip clip = Pick(instance.effects, (int)id);
            if (clip == null)
                return;
            s = instance.Source(true);
            s.clip = clip;
            s.mute = !SettingsPanel.SoundOn;
            instance.loops[id] = s;
        }
        s.volume = volume * instance.effectsVolume;
        s.pitch = pitch;
        if (on && !s.isPlaying)
            s.Play();
        else if (!on && s.isPlaying)
            s.Stop();
    }

    // Cuts the effects still playing (a long one like LevelUp must not run on under the loading cover), loops too.
    public static void StopEffects()
    {
        if (instance == null)
            return;
        instance.effectsSource.Stop();
        foreach (AudioSource s in instance.loops.Values)
            s.Stop();
    }

    // Changes the music with a crossfade; a short track (Win, Fail) plays once.
    public static void PlayMusic(Music track)
    {
        if (instance == null || track == instance.playing)
            return;
        instance.playing = track;
        if (instance.fading != null)
            instance.StopCoroutine(instance.fading);
        instance.fading = instance.StartCoroutine(instance.Crossfade(Pick(instance.music, (int)track),
                                                                     track != Music.Win && track != Music.Fail));
    }

    public static void SetAmbience(Ambience a)
    {
        if (instance == null || a == instance.ambient)
            return;
        instance.ambient = a;
        AudioClip clip = Pick(instance.ambience, (int)a);
        instance.amb.clip = clip;
        if (clip != null)
            instance.amb.Play();
        else
            instance.amb.Stop();
        Refresh();
    }

    // Horn layer under heavy traffic, 0 (none) to 1 (jammed); it follows smoothly.
    public static void SetCrowd(float level)
    {
        if (instance != null)
            instance.crowdTarget = Mathf.Clamp01(level);
    }

    // Music lowered (question on screen) or back.
    public static void Duck(bool on)
    {
        if (instance != null)
            instance.duckTarget = on ? Ducked : 1f;
    }

    // After the music or sound switch changed in Cài đặt.
    public static void Refresh()
    {
        if (instance == null)
            return;
        bool m = SettingsPanel.MusicOn, s = SettingsPanel.SoundOn;
        instance.musicA.mute = instance.musicB.mute = !m;
        instance.amb.mute = instance.crowdSource.mute = instance.effectsSource.mute = !s;
        foreach (AudioSource loop in instance.loops.Values)
            loop.mute = !s;
        instance.amb.volume = instance.ambienceVolume;
    }

    // Leaving a run: no street sound at home.
    public static void StopRunSounds()
    {
        SetAmbience(Ambience.None);
        SetCrowd(0f);
        Duck(false);
        if (instance != null)
            foreach (AudioSource s in instance.loops.Values)
                s.Stop();
    }

    // ---------- inside ----------

    static AudioClip Pick(AudioClip[] list, int i) => list != null && i >= 0 && i < list.Length ? list[i] : null;

    IEnumerator Crossfade(AudioClip clip, bool loop)
    {
        AudioSource from = musicA, to = musicB;
        (musicA, musicB) = (musicB, musicA);  // 'to' becomes the current one
        to.clip = clip;
        to.loop = loop;
        to.volume = 0f;
        if (clip != null)
            to.Play();
        float startFrom = from.volume;
        for (float t = 0f; t < Fade; t += Time.unscaledDeltaTime)
        {
            float k = t / Fade;
            to.volume = k * musicVolume * duck;
            from.volume = (1f - k) * startFrom;
            yield return null;
        }
        from.Stop();
        to.volume = musicVolume * duck;
        fading = null;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        duck = Mathf.MoveTowards(duck, duckTarget, dt * 2f);
        if (fading == null)
            musicA.volume = musicVolume * duck;
        crowdLevel = Mathf.MoveTowards(crowdLevel, crowdTarget, dt / CrowdFollow);
        crowdSource.volume = crowdLevel * ambienceVolume;
        if (crowdSource.clip != null && crowdLevel > 0.01f && !crowdSource.isPlaying)
            crowdSource.Play();
        else if (crowdLevel <= 0.01f && crowdSource.isPlaying)
            crowdSource.Stop();
    }
}
