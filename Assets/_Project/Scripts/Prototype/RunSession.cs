using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Temporary run driver until the Delivery module (M3): starts the order clock, feeds the HUD, pauses on the HUD button,
// ends the order on arrival (success) or when the cargo breaks or time runs out, then restarts on a tap or R.
public class RunSession : MonoBehaviour
{
    [SerializeField] Hud hud;
    [SerializeField] OrderTimer timer;
    [SerializeField] CargoComponent cargo;
    [SerializeField] VehicleController vehicle;
    [SerializeField] HornEmitter horn;
    [SerializeField] string address = "27 Lý Tự Trọng";

    string banner;
    float endedAt;
    bool paused;
    GUIStyle style;

    void OnEnable()
    {
        EventBus.Subscribe<CargoBroken>(OnCargoBroken);
        EventBus.Subscribe<OrderTimeUp>(OnTimeUp);
        EventBus.Subscribe<ArrivedAtCustomer>(OnArrived);
        EventBus.Subscribe<TurnCommitted>(OnTurnCommitted);
        if (hud != null)
        {
            if (hud.horn != null)
                hud.horn.Pressed += RequestHorn;
            hud.PausePressed += TogglePause;
        }
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<CargoBroken>(OnCargoBroken);
        EventBus.Unsubscribe<OrderTimeUp>(OnTimeUp);
        EventBus.Unsubscribe<ArrivedAtCustomer>(OnArrived);
        EventBus.Unsubscribe<TurnCommitted>(OnTurnCommitted);
        if (hud != null)
        {
            if (hud.horn != null)
                hud.horn.Pressed -= RequestHorn;
            hud.PausePressed -= TogglePause;
        }
        if (paused)
            SetPaused(false);  // never leave the game frozen when the scene goes away
    }

    static void RequestHorn() => EventBus.Publish(new HornRequested());

    // Short tick when the turn choice locks at the commit line (GDD haptics).
    static void OnTurnCommitted(TurnCommitted e) => Haptics.ConfirmTick();

    void TogglePause()
    {
        if (banner == null)
            SetPaused(!paused);
    }

    void SetPaused(bool on)
    {
        paused = on;
        Time.timeScale = on ? 0f : 1f;
        EventBus.Publish(new PauseChanged { Paused = on });
    }

    void Start()
    {
        if (timer != null)
            timer.Begin(cargo != null && cargo.Data != null ? cargo.Data.timeLimit : 220f);
        if (hud != null)
            hud.SetAddress(address);
    }

    void Update()
    {
        if (hud != null && timer != null && cargo != null)
        {
            hud.SetTimer(timer.Remaining);
            hud.SetQ(cargo.Q);
            if (horn != null && hud.horn != null)
                hud.horn.SetHint(horn.BlockedAhead(horn.Range));
        }
        if (banner == null || Time.time - endedAt < 1f)
            return;
        bool restart = Keyboard.current?.rKey.wasPressedThisFrame == true || Pointer.current?.press.wasPressedThisFrame == true;
        if (restart)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnCargoBroken(CargoBroken e) => End("Hàng hỏng, đơn bị hủy!");
    void OnTimeUp(OrderTimeUp e) => End("Hết giờ, đơn bị hủy!");

    void OnArrived(ArrivedAtCustomer e)
    {
        float left = timer != null ? timer.Remaining : 0f;
        End($"Giao hàng thành công! Hàng còn {(cargo != null ? cargo.Q : 0f):0}%, dư {left:0} giây", false);
    }

    // Stops everything that could still change the result: driving, cargo damage, the clock and the horn.
    void End(string message, bool failed = true)
    {
        if (banner != null)
            return;
        banner = message + "\nChạm màn hình hoặc bấm R để chơi lại";
        endedAt = Time.time;
        if (vehicle != null)
            vehicle.enabled = false;
        if (cargo != null)
            cargo.enabled = false;
        if (horn != null)
            horn.enabled = false;
        if (timer != null)
            timer.Stop();
        if (failed)
            Haptics.Fail();
        else
            Haptics.ConfirmTick();
    }

    void OnGUI()
    {
        string text = banner ?? (paused ? "Tạm dừng\nBấm nút tạm dừng để chơi tiếp" : null);
        if (text == null)
            return;
        int size = Mathf.RoundToInt(Screen.height * 0.025f);
        if (style == null || style.fontSize != size)
            style = new GUIStyle(GUI.skin.box) { fontSize = size, wordWrap = true };
        float w = Screen.width * 0.9f;
        GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height * 0.42f, w, Screen.height * 0.12f), text, style);
    }
}
