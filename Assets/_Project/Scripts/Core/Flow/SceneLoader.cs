using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Loads the scene each game state needs; survives scene changes and reacts only to GameStateChanged.
public class SceneLoader : MonoBehaviour
{
    [SerializeField] string bootScene = "Boot";
    [SerializeField] string homeScene = "Home";
    [SerializeField] string runScene = "Run";

    bool loading;
    string pending;  // scene requested while another one is loading

    void Awake() => DontDestroyOnLoad(gameObject);

    void OnEnable() => EventBus.Subscribe<GameStateChanged>(OnStateChanged);
    void OnDisable() => EventBus.Unsubscribe<GameStateChanged>(OnStateChanged);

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
        if (loading)
            pending = target;
        else if (target != SceneManager.GetActiveScene().name)
            StartCoroutine(Load(target));
    }

    // Loads one scene at a time; a scene requested meanwhile is loaded right after.
    IEnumerator Load(string scene)
    {
        loading = true;
        while (scene != null)
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            if (op == null)
            {
                Debug.LogError($"SceneLoader: '{scene}' is not in the build scene list");
                break;
            }
            while (!op.isDone)
                yield return null;
            EventBus.Publish(new SceneLoaded { Name = scene });
            scene = pending != scene ? pending : null;
            pending = null;
        }
        loading = false;
        pending = null;
    }
}
