using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Temporary run driver until the Delivery module (M3): starts the order clock, feeds the HUD,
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

    void OnEnable()
    {
        EventBus.Subscribe<CargoBroken>(OnCargoBroken);
        EventBus.Subscribe<OrderTimeUp>(OnTimeUp);
        EventBus.Subscribe<ArrivedAtCustomer>(OnArrived);
        if (hud != null)
            hud.horn.Pressed += RequestHorn;
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<CargoBroken>(OnCargoBroken);
        EventBus.Unsubscribe<OrderTimeUp>(OnTimeUp);
        EventBus.Unsubscribe<ArrivedAtCustomer>(OnArrived);
        if (hud != null)
            hud.horn.Pressed -= RequestHorn;
    }

    static void RequestHorn() => EventBus.Publish(new HornRequested());

    void Start()
    {
        timer.Begin(cargo.Data != null ? cargo.Data.timeLimit : 220f);
        if (hud != null)
            hud.SetAddress(address);
    }

    void Update()
    {
        if (hud != null)
        {
            hud.SetTimer(timer.Remaining);
            hud.SetQ(cargo.Q);
            if (horn != null)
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
        float left = timer.Remaining;
        End($"Giao hàng thành công! Hàng còn {cargo.Q:0}%, dư {left:0} giây", false);
    }

    void End(string message, bool failed = true)
    {
        if (banner != null)
            return;
        banner = message + "\nChạm màn hình hoặc bấm R để chơi lại";
        endedAt = Time.time;
        vehicle.enabled = false;
        cargo.enabled = false;
        timer.Stop();
        if (failed)
            Haptics.Fail();
        else
            Haptics.ConfirmTick();
    }

    void OnGUI()
    {
        if (banner == null)
            return;
        var style = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(Screen.height * 0.025f), wordWrap = true };
        float w = Screen.width * 0.9f;
        GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height * 0.42f, w, Screen.height * 0.12f), banner, style);
    }
}
