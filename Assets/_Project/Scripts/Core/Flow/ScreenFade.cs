using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Cover between scenes (built in Boot, lives for the whole session): it fades in over the old scene, shows a hopping
// delivery pin over "Đang tải..." in the middle while the next scene loads, then fades out over the new one.
public class ScreenFade : MonoBehaviour
{
    const float FadeIn = 0.2f, FadeOut = 0.3f, MinShow = 0.3f, Hop = 16f;

    static ScreenFade instance;

    public CanvasGroup group;
    public RectTransform pin;

    float shownAt;

    public static bool Ready => instance != null;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        group.alpha = 0f;
        group.blocksRaycasts = false;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    // Covers the screen (taps blocked). Going to the main screen its music plays on; going anywhere else the cover is
    // silent and the next scene starts its own music. Effects still playing stop once it is up (the tap's click is over).
    public static IEnumerator Cover(string next)
    {
        if (instance == null)
            yield break;
        instance.group.blocksRaycasts = true;
        AudioManager.PlayMusic(next == "Home" ? Music.Home : Music.None);
        yield return instance.FadeTo(1f, FadeIn);
        AudioManager.StopEffects();
        instance.shownAt = Time.unscaledTime;
    }

    // Uncovers the new scene, once the cover has been up a moment (no flicker on a quick load).
    public static IEnumerator Uncover()
    {
        if (instance == null)
            yield break;
        while (Time.unscaledTime - instance.shownAt < MinShow)
            yield return null;
        yield return instance.FadeTo(0f, FadeOut);
        instance.group.blocksRaycasts = false;
    }

    // Loads a scene under the cover (Đổi đơn reloads the run this way, outside the game flow).
    public static void Load(string scene)
    {
        if (instance == null)
        {
            SceneManager.LoadSceneAsync(scene);
            return;
        }
        instance.StartCoroutine(instance.Loading(scene));
    }

    IEnumerator Loading(string scene)
    {
        yield return Cover(scene);
        AsyncOperation op = SceneManager.LoadSceneAsync(scene);
        while (op != null && !op.isDone)
            yield return null;
        yield return Uncover();
    }

    IEnumerator FadeTo(float alpha, float seconds)
    {
        float from = group.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, alpha, t / seconds);
            yield return null;
        }
        group.alpha = alpha;
    }

    void Update()
    {
        if (group.alpha > 0f && pin != null)  // the pin hops while the cover shows
            pin.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * Hop);
    }
}
