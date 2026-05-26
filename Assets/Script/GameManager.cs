/*  SCENE SETUP GUIDE
 *  ──────────────────────────────────────────────────────────────────────
 *  GameObjects required:
 *    [GameManager]   – attach GameManager.cs
 *    [PlayerCar]     – attach PlayerCar.cs;  CarStats: maxSpeed=12, accel=6, nitroSpeed=0
 *    [OpponentCar]   – attach OpponentCar.cs; CarStats: maxSpeed=12, accel=6, nitroSpeed=24; nitroDelay=2
 *    [Canvas]        – attach UIManager.cs; set up child panels (see UIManager comments)
 *    [Main Camera]   – attach CameraFollow.cs; assign PlayerCar as target
 *    [Road]          – a Plane/Quad with tiling texture; attach RoadScroller.cs
 *
 *  Car start positions:
 *    PlayerCar   → local position (0, -0.5, 0)   (bottom lane)
 *    OpponentCar → local position (0,  0.5, 0)   (top lane)
 *
 *  GameManager – Upgraded Player Stats (set in Inspector):
 *    maxSpeed=14, acceleration=8, nitroSpeed=36, nitroDuration=4
 *
 *  Win/Lose thresholds (Inspector defaults work well, tweak as needed):
 *    finishLineDistance = 100
 *    loseGapDistance    = 22
 *  ──────────────────────────────────────────────────────────────────────
 */

using UnityEngine;
using System.Collections;

public enum GameState { Idle, Countdown, Racing, Lose, Win }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Cars")]
    public PlayerCar   playerCar;
    public OpponentCar opponentCar;

    [Header("Camera")]
    public CameraFollow cameraFollow;

    [Header("Race Settings")]
    [Tooltip("Progress (units) — cả 2 xe cùng chạy đến vạch này")]
    public float finishLineDistance = 100f;

    [Header("Countdown Shake")]
    public float shakeMagnitude = 0.08f;

    [Header("Sound Effects")]
    public AudioSource sfxSource;
    public AudioClip countdown3Sound;
    public AudioClip countdown2Sound;
    public AudioClip countdown1Sound;
    public AudioClip goSound;
    public AudioClip nitroSound;
    public AudioClip winSound;
    public AudioClip loseSound;

    [Header("Upgraded Player Stats")]
    public CarStats upgradedStats = new CarStats
    {
        maxSpeed     = 14f,
        acceleration = 8f,
        nitroSpeed   = 36f,
        nitroDuration= 4f
    };

    private GameState state = GameState.Idle;

    public GameState CurrentState => state;

    void Awake()
    {
        Instance = this;

        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null)
                sfxSource = gameObject.AddComponent<AudioSource>();
        }

        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
    }

    void Update()
    {
        if (state == GameState.Racing)
            CheckRaceOutcome();
    }

    // ── Public entry points ──────────────────────────────────────────────

    public void BeginCountdown()
    {
        if (state == GameState.Countdown || state == GameState.Racing)
            return;

        StopAllCoroutines();
        StartCoroutine(CountdownSequence());
    }

    public void OnOpponentNitroActivated()
    {
        PlaySfx(nitroSound);
        UIManager.Instance?.ShowOpponentNitroBanner();
    }

    public void OnPlayerNitroActivated()
    {
        PlaySfx(nitroSound);
        UIManager.Instance?.ShowPlayerNitroBanner();
    }

    // Called by upgrade buttons in LosePopup
    public void OnUpgradeChosen(int upgradeIndex)
    {
        Debug.Log($"[GameManager] Upgrade {upgradeIndex} chọn → reset và chạy lại");

        playerCar.ApplyUpgrade(upgradedStats);

        playerCar.ResetCar();
        opponentCar.ResetCar();

        // Snap camera immediately so it doesn't lerp from the far end-of-race
        // position — without this the cars are invisible during countdown
        // because they're behind the camera.
        cameraFollow?.SnapToTarget();

        UIManager.Instance?.HideLosePopup();
        BeginCountdown();
    }

    // ── Internal flow ────────────────────────────────────────────────────

    private IEnumerator CountdownSequence()
    {
        state = GameState.Countdown;
        Debug.Log("[GameManager] Countdown bắt đầu");

        string[] steps = { "3", "2", "1", "GO!" };
        foreach (string step in steps)
        {
            bool isGo = step == "GO!";
            PlaySfx(GetCountdownSound(step));
            UIManager.Instance?.ShowCountdownStep(step);
            yield return StartCoroutine(ShakeBothCars(isGo ? 0f : 0.85f));
            yield return new WaitForSeconds(isGo ? 0.4f : 0.05f);
        }

        UIManager.Instance?.HideCountdown();
        LaunchRace();
    }

    private IEnumerator ShakeBothCars(float duration)
    {
        if (duration <= 0f) yield break;

        Vector3 pOrigin = playerCar.transform.localPosition;
        Vector3 oOrigin = opponentCar.transform.localPosition;
        float   elapsed = 0f;

        while (elapsed < duration)
        {
            Vector2 s = Random.insideUnitCircle * shakeMagnitude;
            playerCar.transform.localPosition   = pOrigin + new Vector3(s.x, s.y, 0);
            opponentCar.transform.localPosition = oOrigin + new Vector3(s.x, s.y, 0);
            elapsed += Time.deltaTime;
            yield return null;
        }

        playerCar.transform.localPosition   = pOrigin;
        opponentCar.transform.localPosition = oOrigin;
    }

    private void LaunchRace()
    {
        state = GameState.Racing;
        playerCar.StartRace();
        opponentCar.StartRace();
        Debug.Log("[GameManager] Race bắt đầu!");
    }

    private void CheckRaceOutcome()
    {
        // Player cán vạch đích trước → WIN (ưu tiên kiểm tra trước)
        if (playerCar.RaceProgress >= finishLineDistance)
        {
            SetState(GameState.Win);
            return;
        }

        // Opponent cán vạch đích trước → LOSE
        if (opponentCar.RaceProgress >= finishLineDistance)
        {
            SetState(GameState.Lose);
        }
    }

    private void SetState(GameState next)
    {
        if (state == next) return;   // tránh gọi nhiều lần cùng frame
        state = next;

        playerCar.StopRace();
        opponentCar.StopRace();

        Debug.Log($"[GameManager] State → {next}");

        if (next == GameState.Lose)
        {
            PlaySfx(loseSound);
            UIManager.Instance?.ShowLosePopup();
        }

        if (next == GameState.Win)
        {
            PlaySfx(winSound);
            UIManager.Instance?.ShowWinPopup();
        }
    }

    private void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }

    private AudioClip GetCountdownSound(string step)
    {
        switch (step)
        {
            case "3": return countdown3Sound;
            case "2": return countdown2Sound;
            case "1": return countdown1Sound;
            default:  return goSound;
        }
    }
}
