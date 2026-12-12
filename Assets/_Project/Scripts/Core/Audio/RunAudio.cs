using UnityEngine;

// The run's sounds from its events: hits by what was hit, the horn, the turn locking at the commit line, delivered or
// cancelled, the street or alley ambience, and the horn layer that swells with slow traffic around the scooter. Also
// the engine (while the scooter moves, pitch with its speed) and the ticking of the last 20 s of the order clock.
// Music by the order's time slot comes from RunSession (it knows the slot).
public class RunAudio : MonoBehaviour
{
    const float Around = 30f, SlowSpeed = 2.5f, CrowdEvery = 0.5f;
    const int Jammed = 5;  // this many slow vehicles near the scooter: horn layer at full
    const float LowTime = 20f;  // GDD SFX-16: the last 20 s, same as the blinking clock
    const float EngineVolume = 0.35f;

    [SerializeField] Transform player;

    IRouteFollower follower;
    VehicleController vehicle;
    OrderTimer timer;
    bool paused;
    float crowdIn;

    void OnEnable()
    {
        EventBus.Subscribe<VehicleHit>(OnHit);
        EventBus.Subscribe<HornUsed>(OnHorn);
        EventBus.Subscribe<TurnCommitted>(OnCommit);
        EventBus.Subscribe<RoadChanged>(OnRoad);
        EventBus.Subscribe<ArrivedAtCustomer>(OnArrived);
        EventBus.Subscribe<CargoBroken>(OnBroken);
        EventBus.Subscribe<OrderTimeUp>(OnLate);
        EventBus.Subscribe<PauseChanged>(OnPause);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<VehicleHit>(OnHit);
        EventBus.Unsubscribe<HornUsed>(OnHorn);
        EventBus.Unsubscribe<TurnCommitted>(OnCommit);
        EventBus.Unsubscribe<RoadChanged>(OnRoad);
        EventBus.Unsubscribe<ArrivedAtCustomer>(OnArrived);
        EventBus.Unsubscribe<CargoBroken>(OnBroken);
        EventBus.Unsubscribe<OrderTimeUp>(OnLate);
        EventBus.Unsubscribe<PauseChanged>(OnPause);
    }

    void Start()
    {
        follower = player != null ? player.GetComponent<IRouteFollower>() : null;
        vehicle = player != null ? player.GetComponent<VehicleController>() : null;
        timer = GetComponent<OrderTimer>();
        AudioManager.SetAmbience(Ambience.Street);
    }

    void OnDestroy() => AudioManager.StopRunSounds();

    static void OnHit(VehicleHit e) => AudioManager.Play(e.Kind switch
    {
        ObstacleKind.Pothole => Sfx.Pothole,
        ObstacleKind.Puddle => Sfx.Puddle,
        ObstacleKind.Vehicle => Sfx.HitVehicle,
        _ => Sfx.HitBarrier,
    });

    static void OnHorn(HornUsed e) => AudioManager.Play(Sfx.Horn);
    static void OnCommit(TurnCommitted e) => AudioManager.Play(Sfx.Commit, 0.6f);
    static void OnRoad(RoadChanged e) => AudioManager.SetAmbience(e.Alley ? Ambience.Alley : Ambience.Street);
    void OnPause(PauseChanged e)
    {
        paused = e.Paused;
        AudioManager.Duck(e.Paused);
    }

    static void OnArrived(ArrivedAtCustomer e)
    {
        AudioManager.Loop(Sfx.TimeLow, false);
        AudioManager.Play(Sfx.Delivered);
        AudioManager.SetCrowd(0f);
    }

    static void OnBroken(CargoBroken e) => Failed();
    static void OnLate(OrderTimeUp e) => Failed();

    static void Failed()
    {
        AudioManager.Loop(Sfx.TimeLow, false);
        AudioManager.Play(Sfx.Cancelled);
        AudioManager.PlayMusic(Music.Fail);
        AudioManager.SetCrowd(0f);
    }

    // Engine while the scooter moves (higher as it speeds up), the warning while the clock is in its last 20 s.
    void Loops()
    {
        float speed = vehicle != null && !paused ? vehicle.SpeedFactor * (vehicle.CurrentSpeed > 0.1f ? 1f : 0f) : 0f;
        AudioManager.Loop(Sfx.Engine, speed > 0f, EngineVolume, 0.8f + 0.35f * speed);
        bool low = timer != null && timer.Running && !paused && timer.Remaining > 0f && timer.Remaining <= LowTime;
        AudioManager.Loop(Sfx.TimeLow, low, 0.6f);
    }

    // Slow vehicles near the scooter, counted twice a second: none = quiet street, Jammed or more = horns everywhere.
    void Update()
    {
        Loops();
        if (follower == null || (crowdIn -= Time.deltaTime) > 0f)
            return;
        crowdIn = CrowdEvery;
        int slow = 0;
        foreach (CarFollower car in CarFollower.All)
            if (car.Speed < SlowSpeed && Mathf.Abs(car.RouteDistance - follower.RouteDistance) < Around)
                slow++;
        AudioManager.SetCrowd(follower.OnMainRoad ? (float)slow / Jammed : 0f);
    }
}
