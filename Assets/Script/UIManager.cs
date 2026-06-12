/*  CANVAS HIERARCHY GUIDE
 *  ──────────────────────────────────────────────────────────────────────
 *  Canvas
 *   ├─ CountdownPanel          (Image bg + TextMeshPro "countdownText")
 *   ├─ OpponentNitroBanner     (TextMeshPro "OPPONENT NITRO!" – full-width)
 *   ├─ PlayerNitroBanner       (TextMeshPro "NITRO BOOST!"    – full-width)
 *   ├─ LosePopup
 *   │   ├─ Title               "YOU LOSE"
 *   │   ├─ Hint                "Try Again – Upgrade your car!"
 *   │   └─ UpgradeGrid
 *   │       ├─ UpgradeBtn_0    "Engine Boost"
 *   │       ├─ UpgradeBtn_1    "Nitro Tank"
 *   │       └─ UpgradeBtn_2    "Turbo Tyres"
 *   ├─ WinPopup
 *   │   └─ Title               "YOU WIN!"
 *   └─ ProgressBar             (horizontal bar, screen-space)
 *       ├─ PlayerIcon          (small car icon RectTransform)
 *       └─ OpponentIcon        (small car icon RectTransform)
 *  ──────────────────────────────────────────────────────────────────────
 */

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Start")]
    public GameObject startPanel;
    public Button     startButton;

    [Header("Countdown")]
    public GameObject      countdownPanel;
    public TextMeshProUGUI countdownText;

    [Header("Nitro Banners")]
    public GameObject opponentNitroBanner;
    public GameObject playerNitroBanner;

    [Header("Lose Popup")]
    public GameObject losePopup;
    public Button     upgradeButton;   // 1 nút duy nhất "Upgrade & Try Again"

    [Header("Win Popup")]
    public GameObject winPopup;

    [Header("Progress Bar (optional)")]
    public RectTransform playerProgressIcon;
    public RectTransform opponentProgressIcon;
    public float         progressBarWidth = 500f;

    private PlayerCar   playerCar;
    private OpponentCar opponentCar;

    void Awake() => Instance = this;

    void Start()
    {
        playerCar   = FindObjectOfType<PlayerCar>();
        opponentCar = FindObjectOfType<OpponentCar>();
        HideAll();

        if (startButton != null)
            startButton.onClick.AddListener(StartRaceFromButton);
    }

    void Update() => RefreshProgressBar();

    public void StartRaceFromButton()
    {
        if (startPanel != null) startPanel.SetActive(false);
        GameManager.Instance?.BeginCountdown();
    }

    // ── Countdown ─────────────────────────────────────────────────────────

    public void ShowCountdownStep(string label)
    {
        if (countdownPanel != null) countdownPanel.SetActive(true);
        if (countdownText  != null)
        {
            countdownText.text = label;
            StartCoroutine(PulseCountdown());
        }
        Debug.Log($"[Countdown] {label}");
    }

    public void HideCountdown()
    {
        if (countdownPanel != null) countdownPanel.SetActive(false);
    }

    private IEnumerator PulseCountdown()
    {
        if (countdownText == null) yield break;
        Transform t = countdownText.transform;
        t.localScale = Vector3.one * 1.7f;
        float elapsed = 0f;
        while (elapsed < 0.35f)
        {
            elapsed     += Time.deltaTime;
            t.localScale = Vector3.Lerp(Vector3.one * 1.7f, Vector3.one, elapsed / 0.35f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    // ── Nitro Banners ─────────────────────────────────────────────────────

    public void ShowOpponentNitroBanner() => StartCoroutine(FlashBanner(opponentNitroBanner, 2f));
    public void ShowPlayerNitroBanner()   => StartCoroutine(FlashBanner(playerNitroBanner,   2f));

    private IEnumerator FlashBanner(GameObject banner, float duration)
    {
        if (banner == null) yield break;
        banner.SetActive(true);
        yield return new WaitForSeconds(duration);
        banner.SetActive(false);
    }

    // ── Lose Popup ────────────────────────────────────────────────────────

    public void ShowLosePopup() => StartCoroutine(ShowLoseDelayed());

    private IEnumerator ShowLoseDelayed()
    {
        yield return new WaitForSeconds(1.2f);

        if (losePopup == null)
        {
            Debug.LogError("[UIManager] losePopup chưa được gán trong Inspector!");
            yield break;
        }

        losePopup.SetActive(true);
        AnimatePopupIn(losePopup.transform);
        Debug.Log("[UIManager] Lose popup hiện ra");

        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.AddListener(() => GameManager.Instance.OnUpgradeChosen(0));
        }
        else
        {
            Debug.LogWarning("[UIManager] upgradeButton chưa được gán trong Inspector!");
        }
    }

    public void HideLosePopup()
    {
        if (losePopup != null) losePopup.SetActive(false);
    }

    // ── Win Popup ─────────────────────────────────────────────────────────

    public void ShowWinPopup() => StartCoroutine(ShowWinDelayed());

    private IEnumerator ShowWinDelayed()
    {
        yield return new WaitForSeconds(2f);

        if (winPopup == null)
        {
            Debug.LogError("[UIManager] winPopup chưa được gán trong Inspector!");
            yield break;
        }
        LunaManager.ins.ShowEndCard();
        winPopup.SetActive(true);
        AnimatePopupIn(winPopup.transform);
        Debug.Log("[UIManager] Win popup hiện ra");
    }

    // ── Progress Bar ──────────────────────────────────────────────────────

    private void RefreshProgressBar()
    {
        if (playerProgressIcon == null || opponentProgressIcon == null) return;
        if (playerCar == null || opponentCar == null) return;

        float finish = GameManager.Instance != null
            ? GameManager.Instance.finishLineDistance : 100f;

        float pRatio = Mathf.Clamp01(playerCar.RaceProgress   / finish);
        float oRatio = Mathf.Clamp01(opponentCar.RaceProgress / finish);

        playerProgressIcon.anchoredPosition   = new Vector2(pRatio * progressBarWidth, playerProgressIcon.anchoredPosition.y);
        opponentProgressIcon.anchoredPosition = new Vector2(oRatio * progressBarWidth, opponentProgressIcon.anchoredPosition.y);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void HideAll()
    {
        if (countdownPanel)      countdownPanel.SetActive(false);
        if (opponentNitroBanner) opponentNitroBanner.SetActive(false);
        if (playerNitroBanner)   playerNitroBanner.SetActive(false);
        if (losePopup)           losePopup.SetActive(false);
        if (winPopup)            winPopup.SetActive(false);
    }

    private void AnimatePopupIn(Transform popup)
    {
        StartCoroutine(ScaleIn(popup));
    }

    private IEnumerator ScaleIn(Transform t)
    {
        t.localScale = Vector3.zero;
        float elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed     += Time.deltaTime;
            float ratio  = elapsed / 0.3f;
            float scale  = Mathf.Sin(ratio * Mathf.PI * 0.5f) * 1.1f;
            if (elapsed > 0.25f) scale = Mathf.Lerp(1.1f, 1f, (elapsed - 0.25f) / 0.05f);
            t.localScale = Vector3.one * scale;
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
