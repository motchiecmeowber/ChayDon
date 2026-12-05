using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Loads the scene each game state needs; survives scene changes and reacts only to GameStateChanged.
// Only one loader lives: a second copy (Boot loaded again) removes itself.
public class SceneLoader : MonoBehaviour
{
    static SceneLoader instance;

    [SerializeField] string bootScene = "Boot";
    [SerializeField] string homeScene = "Home";
    [SerializeField] string runScene = "Run";

    bool loading;
    string pending;  // scene requested while another one is loading

    void Awake()
    {
        if (instance != null && instance != this)
        {
            enabled = false;  // no OnEnable subscription before the destroy takes effect
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable() => EventBus.Subscribe<GameStateChanged>(OnStateChanged);

    void OnDisable()
    {
        EventBus.Unsubscribe<GameStateChanged>(OnStateChanged);
        loading = false;  // the load coroutine stops with the component
        pending = null;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    // Scene hosting each state; Run also hosts the order popup, quiz and summary.
    string SceneFor(GameState state) => state switch
    {
        GameState.Boot => bootScene,
        GameState.Home => homeScene,
        _ => runScene,
    };

    void OnStateChanged(GameStateChanged e)
    {
        string target = SceneFor(e.To);
        bool replay = e.From == GameState.Summary && e.To == GameState.PreRun;  // a fresh Run scene for the next order
        if (loading)
            pending = target;
        else if (replay || target != SceneManager.GetActiveScene().name)
            StartCoroutine(Load(target));
    }

    // Loads one scene at a time under the ScreenFade cover; a scene requested meanwhile is loaded right after.
    IEnumerator Load(string scene)
    {
        loading = true;
        try
        {
            yield return ScreenFade.Cover(scene);
            while (scene != null)
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(scene);
                if (op == null)
                {
                    Debug.LogError($"SceneLoader: '{scene}' is not in the build scene list");
                }
                else
                {
                    while (!op.isDone)
                        yield return null;
                    EventBus.Publish(new SceneLoaded { Name = scene });
                }
                scene = pending != scene ? pending : null;
                pending = null;
            }
            yield return ScreenFade.Uncover();
        }
        finally
        {
            loading = false;  // also when a SceneLoaded listener throws
        }
    }
}
