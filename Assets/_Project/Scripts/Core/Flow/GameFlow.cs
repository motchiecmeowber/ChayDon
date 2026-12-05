using UnityEngine;
using UnityEngine.SceneManagement;

// Owns the game flow state machine for the whole session: lives in the Boot scene, survives scene loads and moves to
// Home once everything has started. Screens ask for the next state through GameFlow.Go; SceneLoader loads the scenes.
public class GameFlow : MonoBehaviour
{
    static GameFlow instance;

    readonly GameFlowStateMachine machine = new GameFlowStateMachine();

    // Current state; a scene played on its own in the Editor (no Boot) counts as Run.
    public static GameState State => instance != null ? instance.machine.Current : GameState.Run;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    // Seconds the splash (logo and loading bar) stays before Home.
    public const float SplashTime = 1.5f;

    System.Collections.IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(SplashTime);
        machine.TryChange(GameState.Home);
    }

    // Asks for a state. Without a GameFlow (a scene played directly in the Editor) it loads Home or a fresh Run itself.
    public static void Go(GameState to)
    {
        if (instance != null)
        {
            instance.machine.TryChange(to);
            return;
        }
        if (to == GameState.Home)
            SceneManager.LoadScene("Home");
        else if (to == GameState.PreRun)
            SceneManager.LoadScene("Run");
    }
}
