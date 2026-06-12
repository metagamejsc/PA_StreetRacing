/*  CANVAS HIERARCHY GỢI Ý (text/hình bạn tự kéo thả, script chỉ bật/tắt)
 *  ──────────────────────────────────────────────────────────────────────
 *  Canvas  (gắn ChaseUIManager.cs)
 *   ├─ PerfectDriftPopup    "PERFECT DRIFT"     (tắt sẵn)
 *   ├─ CloseCallPopup       "CLOSE CALL"        (tắt sẵn)
 *   ├─ EscapeBonusPopup     "ESCAPE BONUS"      (tắt sẵn)
 *   ├─ TooFastPopup         "TOO FAST FOR COPS" (tắt sẵn)
 *   ├─ FailedPopup          "FAILED" + RetryButton (tắt sẵn)
 *   └─ TutorialHand         (object cha gắn TutorialHand.cs, LUÔN BẬT;
 *                            icon bàn tay là CHILD, kéo vào field "hand")
 *  ──────────────────────────────────────────────────────────────────────
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ChaseUIManager : MonoBehaviour
{
    public static ChaseUIManager Instance { get; private set; }

    [Header("Popups (kéo thả text/panel của bạn)")]
    public GameObject perfectDriftPopup;
    public GameObject closeCallPopup;
    public GameObject escapeBonusPopup;
    public GameObject tooFastPopup;
    public GameObject startTapPopup;
    public GameObject winPopup;

    [Header("Failed")]
    public GameObject failedPopup;
    public Button     retryButton;

    [Header("Tutorial")]
    public TutorialHand tutorialHand;

    [Header("Timing")]
    public float popupDuration = 1.1f;

    private readonly Dictionary<GameObject, Coroutine> running =
        new Dictionary<GameObject, Coroutine>();

    void Awake() => Instance = this;

    void Start()
    {
        HideAllPopups();
        if (tutorialHand != null) tutorialHand.Hide();

        if (retryButton != null)
            retryButton.onClick.AddListener(OnRetryClicked);
        else
            Debug.LogWarning("[ChaseUI] retryButton chưa được gán trong Inspector!");
    }

    private void OnRetryClicked()
    {
        HideAllPopups();
        ChaseGameManager.Instance?.RestartLevel();
    }

    // ── Popups ────────────────────────────────────────────────────────────

    public void ShowPerfectDrift() => Flash(perfectDriftPopup);
    public void ShowCloseCall()    => Flash(closeCallPopup);
    public void ShowEscapeBonus()  => Flash(escapeBonusPopup);
    public void ShowTooFast()      => Flash(tooFastPopup, 2.2f);
    public void ShowStartTap()     => ShowPersistent(startTapPopup);
    public void HideStartTap()     => SetOff(startTapPopup);
    public void ShowWin()          => ShowPersistent(winPopup != null ? winPopup : tooFastPopup);

    public void ShowFailed()
    {
        if (failedPopup == null)
        {
            Debug.LogWarning("[ChaseUI] failedPopup chưa được gán trong Inspector!");
            return;
        }
        StartCoroutine(ShowFailedDelayed());
    }

    private IEnumerator ShowFailedDelayed()
    {
        yield return new WaitForSecondsRealtime(0.8f);
        failedPopup.SetActive(true);
        StartCoroutine(PunchScale(failedPopup.transform));
    }

    public void HideAllPopups()
    {
        foreach (KeyValuePair<GameObject, Coroutine> kv in running)
            if (kv.Value != null) StopCoroutine(kv.Value);
        running.Clear();

        SetOff(perfectDriftPopup);
        SetOff(closeCallPopup);
        SetOff(escapeBonusPopup);
        SetOff(tooFastPopup);
        SetOff(startTapPopup);
        SetOff(winPopup);
        SetOff(failedPopup);
    }

    // ── Tutorial hand ─────────────────────────────────────────────────────

    public void ShowSwipeHand(int dir) { if (tutorialHand != null) tutorialHand.ShowSwipe(dir); }
    public void ShowHoldHand()         { if (tutorialHand != null) tutorialHand.ShowHold(); }
    public void HideHand()             { if (tutorialHand != null) tutorialHand.Hide(); }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void SetOff(GameObject g)
    {
        if (g != null) g.SetActive(false);
    }

    private void ShowPersistent(GameObject popup)
    {
        if (popup == null) return;

        Coroutine co;
        if (running.TryGetValue(popup, out co) && co != null)
            StopCoroutine(co);
        running.Remove(popup);

        popup.SetActive(true);
        StartCoroutine(PunchScale(popup.transform));
    }

  

    private void Flash(GameObject popup, float duration = -1f)
    {
        if (popup == null) return;

        Coroutine co;
        if (running.TryGetValue(popup, out co) && co != null)
            StopCoroutine(co);

        running[popup] = StartCoroutine(
            FlashRoutine(popup, duration > 0f ? duration : popupDuration));
    }

    private IEnumerator FlashRoutine(GameObject popup, float duration)
    {
        popup.SetActive(true);
        yield return StartCoroutine(PunchScale(popup.transform));
        yield return new WaitForSecondsRealtime(duration);
        popup.SetActive(false);
        running.Remove(popup);
    }

    // Phồng to rồi về 1 — dùng unscaled time để chạy được cả trong slow-motion
    private IEnumerator PunchScale(Transform t)
    {
        const float d = 0.25f;
        float elapsed = 0f;
        while (elapsed < d)
        {
            elapsed += Time.unscaledDeltaTime;
            float r  = Mathf.Clamp01(elapsed / d);
            t.localScale = Vector3.one * (1f + Mathf.Sin(r * Mathf.PI) * 0.25f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
