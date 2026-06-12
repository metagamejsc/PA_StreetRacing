/*  POLICE CHASE — HƯỚNG DẪN SETUP SCENE
 *  ──────────────────────────────────────────────────────────────────────
 *  GameObjects cần có (object/model bạn tự kéo thả):
 *
 *  [ChaseGameManager]  – gắn ChaseGameManager.cs (SwipeInput tự thêm nếu thiếu)
 *  [PlayerCar]         – gắn PlayerChaseController.cs
 *                        + Rigidbody (isKinematic = TRUE)
 *                        + BoxCollider (isTrigger = TRUE)
 *  [PoliceCar x N]     – gắn PoliceChaser.cs, đặt phía sau player
 *                        (kéo thả ở đâu thì bám theo đúng đội hình đó)
 *  [Traffic/Container] – gắn Obstacle.cs + Collider thường
 *                        (traffic chạy: moveSpeed > 0, container: = 0)
 *  [RoadblockZone]     – empty + BoxCollider trigger trước roadblock,
 *                        gắn RoadblockZone.cs; 2 xe tải chặn gắn
 *                        Obstacle (type = RoadblockTruck)
 *  [BridgeZone]        – empty + BoxCollider trigger trước dốc cầu,
 *                        gắn BridgeZone.cs; kéo empty "mép cầu" vào fallEdge
 *  [Main Camera]       – gắn ChaseCameraFollow.cs, đặt sau-trên player
 *  [Canvas]            – gắn ChaseUIManager.cs; kéo các popup text
 *                        (PERFECT DRIFT / CLOSE CALL / ESCAPE BONUS /
 *                        FAILED + nút Retry / TOO FAST FOR COPS) và
 *                        TutorialHand vào Inspector
 *
 *  Đường (road), nước, cầu… là visual thuần — không cần script.
 *  Mọi chuyển động chạy theo trục +Z, lane theo trục X.
 *  ──────────────────────────────────────────────────────────────────────
 */

using System.Collections;
using UnityEngine;

public enum ChaseState { Idle, Running, Roadblock, BridgeWait, BridgeJump, Crashed, Win }

public class ChaseGameManager : MonoBehaviour
{
    public static ChaseGameManager Instance { get; private set; }

    [Header("Refs")]
    public PlayerChaseController player;
    public ChaseCameraFollow     cameraFollow;

    [Header("Flow")]
    public float startDelay = 0.5f;
    public bool  showTutorialAtStart = true;

    [Header("Popup rules")]
    [Tooltip("Swipe trong khoảng (giây) này trước khi vượt chướng ngại → PERFECT DRIFT")]
    public float driftWindow = 0.7f;
    [Tooltip("Né đủ số chướng ngại này → ESCAPE BONUS (0 = tắt)")]
    public int escapeBonusEvery = 3;

    [Header("SFX (optional)")]
    public AudioSource sfxSource;
    public AudioClip crashClip;
    public AudioClip nitroClip;
    public AudioClip splashClip;
    public AudioClip winClip;
    public AudioClip popupClip;
    public AudioClip laneChangeClip;

    private ChaseState      state = ChaseState.Idle;
    private PoliceChaser[]  police;
    private Obstacle[]      obstacles;
    private RoadblockZone[] roadblocks;
    private BridgeZone[]    bridges;

    private RoadblockZone activeRoadblock;
    private BridgeZone    activeBridge;
    private float bridgeWaitTimer;
    private float lastLaneChangeTime = -99f;
    private int   dodgeCount;
    private bool  tutorialDone;
    private bool  splashPlayed;
    private bool  waitingForStartTap;
    private bool  startTapReceived;

    public ChaseState State => state;

    void Awake()
    {
        Instance = this;

        if (player == null)       player       = FindObjectOfType<PlayerChaseController>();
        if (cameraFollow == null) cameraFollow = FindObjectOfType<ChaseCameraFollow>();
        if (FindObjectOfType<SwipeInput>() == null)
            gameObject.AddComponent<SwipeInput>();

        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        }
        sfxSource.playOnAwake  = false;
        sfxSource.spatialBlend = 0f;
    }

    void Start()
    {
        police     = FindObjectsOfType<PoliceChaser>();
        obstacles  = FindObjectsOfType<Obstacle>();
        roadblocks = FindObjectsOfType<RoadblockZone>();
        bridges    = FindObjectsOfType<BridgeZone>();

        SwipeInput.Instance.OnSwipeLeft  += () => HandleSwipe(-1);
        SwipeInput.Instance.OnSwipeRight += () => HandleSwipe(1);
        SwipeInput.Instance.OnHoldStart  += HandleHold;
        SwipeInput.Instance.OnTap        += HandleTap;

        StartCoroutine(StartFlow());
    }

    private IEnumerator StartFlow()
    {
        yield return new WaitForSeconds(startDelay);

        waitingForStartTap = true;
        startTapReceived = false;
        ChaseUIManager.Instance?.ShowStartTap();
        if (showTutorialAtStart && !tutorialDone)
            ChaseUIManager.Instance?.ShowSwipeHand(0);

        while (!startTapReceived)
            yield return null;

        waitingForStartTap = false;
        ChaseUIManager.Instance?.HideStartTap();

        state = ChaseState.Running;
        player.StartRunning();
        foreach (PoliceChaser p in police) p.StartFollowing();

        if (showTutorialAtStart && !tutorialDone)
            ChaseUIManager.Instance?.ShowSwipeHand(0);   // hand lắc qua lại 2 hướng

        Debug.Log("[Chase] Bắt đầu truy đuổi!");
    }

    void Update()
    {
        if (state == ChaseState.Roadblock && activeRoadblock != null)
        {
            UpdateRoadblockHand();
            if (player.transform.position.z > activeRoadblock.PassZ)
                RoadblockPassed();
        }
        else if (state == ChaseState.BridgeWait && activeBridge != null)
        {
            // Đếm bằng thời gian thực vì đang slow-motion
            bridgeWaitTimer += Time.unscaledDeltaTime;
            if (bridgeWaitTimer >= activeBridge.autoLaunchAfter)
                LaunchBridgeJump();
        }
    }

    // ── Input ─────────────────────────────────────────────────────────────

    private void HandleSwipe(int dir)
    {
        if (state != ChaseState.Running && state != ChaseState.Roadblock) return;
        player.ChangeLane(dir);
    }

    private void HandleHold()
    {
        if (state == ChaseState.BridgeWait) LaunchBridgeJump();
    }

    private void HandleTap()
    {
        if (state == ChaseState.Idle && waitingForStartTap)
            startTapReceived = true;
    }

    public void OnPlayerLaneChanged(int prevLane, int newLane)
    {
        lastLaneChangeTime = Time.time;
        PlaySfx(laneChangeClip != null ? laneChangeClip : popupClip);

        // Swipe đầu tiên → tắt tutorial hand
        if (!tutorialDone && state == ChaseState.Running)
        {
            tutorialDone = true;
            ChaseUIManager.Instance?.HideHand();
        }
    }

    // ── Popup né chướng ngại (Obstacle gọi khi player vượt qua) ──────────

    public void OnObstacleDodged(Obstacle ob, float lateralDistance)
    {
        if (state != ChaseState.Running && state != ChaseState.Roadblock) return;

        ChaseUIManager ui = ChaseUIManager.Instance;
        bool recentSwipe  = Time.time - lastLaneChangeTime <= driftWindow;

        if (recentSwipe && lateralDistance <= player.laneWidth * 1.25f)
        {
            ui?.ShowPerfectDrift();
            PlaySfx(popupClip);
        }
        else if (lateralDistance <= ob.closeCallDistance)
        {
            ui?.ShowCloseCall();
            PlaySfx(popupClip);
        }

        dodgeCount++;
        if (escapeBonusEvery > 0 && dodgeCount % escapeBonusEvery == 0)
            ui?.ShowEscapeBonus();
    }

    // ── Va chạm → FAILED ──────────────────────────────────────────────────

    public void OnPlayerCrash(Obstacle ob)
    {
        if (state == ChaseState.Crashed || state == ChaseState.Win) return;

        state = ChaseState.Crashed;
        Time.timeScale  = 1f;
        activeRoadblock = null;

        player.StopRunning();
        foreach (PoliceChaser p in police) p.CatchPlayer();

        PlaySfx(crashClip);
        ChaseUIManager.Instance?.HideHand();
        ChaseUIManager.Instance?.ShowFailed();
        Debug.Log("[Chase] Va chạm → FAILED");
    }

    // Nút Retry trong popup FAILED gọi hàm này
    public void RestartLevel()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;

        dodgeCount      = 0;
        splashPlayed    = false;
        waitingForStartTap = false;
        startTapReceived   = false;
        activeRoadblock = null;
        activeBridge    = null;

        player.ResetRunner();
        foreach (PoliceChaser p in police)      p.ResetChaser();
        foreach (Obstacle o in obstacles)       o.ResetObstacle();
        foreach (RoadblockZone r in roadblocks) r.ResetZone();
        foreach (BridgeZone b in bridges)       b.ResetZone();

        cameraFollow?.SnapToTarget();
        ChaseUIManager.Instance?.HideAllPopups();

        state = ChaseState.Idle;
        StartCoroutine(StartFlow());
        Debug.Log("[Chase] Retry!");
    }

    // ── Roadblock ─────────────────────────────────────────────────────────

    public void EnterRoadblock(RoadblockZone zone)
    {
        if (state != ChaseState.Running) return;

        state           = ChaseState.Roadblock;
        activeRoadblock = zone;
        Time.timeScale  = zone.slowMoScale;
        Debug.Log("[Chase] Roadblock! Swipe vào khe hở!");
    }

    private void UpdateRoadblockHand()
    {
        ChaseUIManager ui = ChaseUIManager.Instance;
        if (ui == null) return;

        int dir = activeRoadblock.gapLane - player.CurrentLane;
        if (dir == 0) ui.HideHand();                       // đã vào đúng lane khe hở
        else          ui.ShowSwipeHand(dir > 0 ? 1 : -1);
    }

    private void RoadblockPassed()
    {
        state           = ChaseState.Running;
        activeRoadblock = null;
        Time.timeScale  = 1f;

        ChaseUIManager.Instance?.HideHand();
        player.ActivateNitro();
        PlaySfx(nitroClip);
        ChaseUIManager.Instance?.ShowEscapeBonus();
        Debug.Log("[Chase] Luồn qua roadblock thành công → NITRO!");
    }

    // ── Cầu mở ────────────────────────────────────────────────────────────

    public void EnterBridge(BridgeZone zone)
    {
        if (state != ChaseState.Running) return;

        state           = ChaseState.BridgeWait;
        activeBridge    = zone;
        bridgeWaitTimer = 0f;
        Time.timeScale  = zone.slowMoScale;

        ChaseUIManager.Instance?.ShowHoldHand();
        Debug.Log("[Chase] GIỮ để nitro bay qua cầu!");
    }

    private void LaunchBridgeJump()
    {
        if (state != ChaseState.BridgeWait) return;

        state          = ChaseState.BridgeJump;
        Time.timeScale = 1f;
        ChaseUIManager.Instance?.HideHand();

        player.ActivateNitro(activeBridge.jumpDuration + 1.5f);
        player.LaunchJump(activeBridge.jumpDistance, activeBridge.jumpHeight, activeBridge.jumpDuration);
        PlaySfx(nitroClip);

        foreach (PoliceChaser p in police)
            p.FallIntoWater(activeBridge.FallEdgeZ);

        StartCoroutine(WinSequence());
    }

    private IEnumerator WinSequence()
    {
        while (player != null && player.IsJumping)
            yield return null;

        const float winDriftDuration = 1.1f;
        if (player != null)
            player.DriftToWinPose(winDriftDuration);
        yield return new WaitForSeconds(winDriftDuration);

        state = ChaseState.Win;
        ChaseUIManager.Instance?.HideHand();
        ChaseUIManager.Instance?.ShowWin();
        PlaySfx(winClip);
        Debug.Log("[Chase] WIN!");

        yield return new WaitForSeconds(1.5f);

        if (LunaManager.ins != null) LunaManager.ins.ShowEndCard();
    }

    // Police gọi khi chạm nước — chỉ phát splash 1 lần
    public void OnPoliceSplash()
    {
        if (splashPlayed) return;
        splashPlayed = true;
        PlaySfx(splashClip);
    }

    private void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }
}
