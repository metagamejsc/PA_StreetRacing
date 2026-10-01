using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class GameController : MonoBehaviour
{
    public enum GameState
    {
        Intro,
        PoliceApproach,
        Surrounded,
        NitroWindow,
        Escaping,
        Lost,
        Won
    }

    [Header("References")] [SerializeField]
    CarController player;

    [SerializeField] Enemy leftPolice;
    [SerializeField] Enemy rightPolice;
    [SerializeField] GameObject nitroObj;
    [SerializeField] Button nitroButton;

    [Tooltip("Image dạng Filled dùng để hiển thị thời gian Nitro từ 1 về 0.")] [SerializeField]
    Image nitroProgressImage;

    [SerializeField] GameObject winPanel;
    [SerializeField] GameObject losePanel;
    [SerializeField] InfiniteRoadController infiniteRoad;

    [Header("Sequence timing")] [Min(0f)] [SerializeField]
    float policeAppearDelay = 3f;

    [Min(0f)] [SerializeField] float approachDuration = 3f;
    [Min(0f)] [SerializeField] float surroundedDuration = 4f;
    [Min(0.1f)] [SerializeField] float escapeDuration = 2.5f;
    [Min(0.1f)] [SerializeField] float loseBlockDuration = 1.6f;
    [Min(0f)] [SerializeField] float playerLoseStopDuration = 0.45f;

    [Header("Police attacks")] [SerializeField]
    Vector2 ramInterval = new Vector2(1.1f, 2.2f);

    [SerializeField] private AudioClip _polishCarSound;

    [Header("Events")] [SerializeField] UnityEvent onNitroAvailable;
    [SerializeField] UnityEvent onWin;
    [SerializeField] UnityEvent onLose;

    Coroutine ramRoutine;
    Coroutine winRoutine;
    GameState state;

    public GameState State => state;
    public float NitroTimeRemaining { get; private set; }

    void Awake()
    {
        if (nitroButton != null) nitroButton.onClick.AddListener(UseNitro);
        if (nitroProgressImage == null && nitroButton != null)
            nitroProgressImage = nitroButton.image;
        SetNitroProgress(0f);
        SetActive(nitroObj, false);
        SetActive(winPanel, false);
        SetActive(losePanel, false);
    }

    void Start()
    {
        StartGame();
    }

    void OnDestroy()
    {
        if (nitroButton != null) nitroButton.onClick.RemoveListener(UseNitro);
    }


    public void StartGame()
    {
        StopAllCoroutines();
        ramRoutine = null;
        winRoutine = null;
        SetActive(nitroObj, false);
        SetActive(winPanel, false);
        SetActive(losePanel, false);
        leftPolice?.ResetEnemy();
        rightPolice?.ResetEnemy();

        state = GameState.Intro;
        NitroTimeRemaining = 0f;
        SetNitroProgress(0f);
        player?.StartDriving();
        StartCoroutine(GameSequence());
    }

    IEnumerator GameSequence()
    {
        yield return new WaitForSeconds(policeAppearDelay);
        state = GameState.PoliceApproach;
        leftPolice?.BeginApproach();
        rightPolice?.BeginApproach();

        yield return new WaitForSeconds(approachDuration);
        state = GameState.Surrounded;
        leftPolice?.BeginHarassment();
        rightPolice?.BeginHarassment();
        ramRoutine = StartCoroutine(PoliceRamLoop());

        yield return new WaitForSeconds(surroundedDuration);
        state = GameState.NitroWindow;
        NitroTimeRemaining = Playable.GameManager.Instance.EndTime;
        SetNitroProgress(1f);
        SetActive(nitroObj, true);
        onNitroAvailable?.Invoke();

        while (state == GameState.NitroWindow && NitroTimeRemaining > 0f)
        {
            NitroTimeRemaining -= Time.deltaTime;
            SetNitroProgress(NitroTimeRemaining / Playable.GameManager.Instance.EndTime);
            yield return null;
        }

        if (state == GameState.NitroWindow) LoseGame();
    }

    IEnumerator PoliceRamLoop()
    {
        while (state == GameState.Surrounded || state == GameState.NitroWindow)
        {
            yield return new WaitForSeconds(Random.Range(ramInterval.x, ramInterval.y));
            if (state != GameState.Surrounded && state != GameState.NitroWindow) yield break;
            (Random.value < 0.5f ? leftPolice : rightPolice)?.RamPlayer();
        }
    }

    public void UseNitro()
    {
        if (state != GameState.NitroWindow) return;

        state = GameState.Escaping;
        NitroTimeRemaining = 0f;
        SetNitroProgress(0f);
        SetActive(nitroObj, false);
        if (ramRoutine != null) StopCoroutine(ramRoutine);
        float policeCruiseSpeed = player != null ? player.CurrentSpeed : 0f;
        leftPolice?.BeginPlayerEscape(policeCruiseSpeed);
        rightPolice?.BeginPlayerEscape(policeCruiseSpeed);
        player?.ActivateNitro();
        if (infiniteRoad != null && player != null)
            infiniteRoad.SpawnFinish(player.GetNitroTravelDistance(escapeDuration));
        winRoutine = StartCoroutine(CompleteWinAfterEscape());
    }

    IEnumerator CompleteWinAfterEscape()
    {
        if (infiniteRoad != null && infiniteRoad.FinishSpawned)
        {
            while (!infiniteRoad.HasPlayerPassedFinish)
                yield return null;
        }
        else
        {
            yield return new WaitForSeconds(escapeDuration);
        }

        if (state != GameState.Escaping)
        {
            winRoutine = null;
            yield break;
        }

        state = GameState.Won;
        SetActive(losePanel, false);
        SetActive(winPanel, true);
        onWin?.Invoke();
        winRoutine = null;
    }

    void LoseGame()
    {
        if (state == GameState.Lost || state == GameState.Won) return;

        state = GameState.Lost;
        if (winRoutine != null)
        {
            StopCoroutine(winRoutine);
            winRoutine = null;
        }

        NitroTimeRemaining = 0f;
        SetNitroProgress(0f);
        SetActive(nitroObj, false);
        if (ramRoutine != null) StopCoroutine(ramRoutine);

        if (AudioManager.Instance != null && _polishCarSound != null)
            AudioManager.Instance.PlaySound(_polishCarSound);

        rightPolice?.FormRoadBlock(true);
        leftPolice?.FormRoadBlock(false);
        StartCoroutine(StopPlayerAfterBlock());
    }

    IEnumerator StopPlayerAfterBlock()
    {
        float playerStopDelay = rightPolice != null
            ? rightPolice.FrontPlayerStopDelay
            : loseBlockDuration * 0.4f;
        float blockDuration = rightPolice != null
            ? Mathf.Max(loseBlockDuration, rightPolice.FrontBlockSequenceDuration)
            : loseBlockDuration;

        yield return new WaitForSeconds(playerStopDelay);
        if (player != null) player.StopCarSmoothly(playerLoseStopDuration);

        yield return new WaitForSeconds(Mathf.Max(0f, blockDuration - playerStopDelay));
        if (state != GameState.Lost) yield break;
        SetActive(winPanel, false);
        SetActive(losePanel, true);
        onLose?.Invoke();
    }

    static void SetActive(GameObject target, bool active)
    {
        if (target != null) target.SetActive(active);
    }

    void SetNitroProgress(float progress)
    {
        if (nitroProgressImage != null)
            nitroProgressImage.fillAmount = Mathf.Clamp01(progress);
    }
}
