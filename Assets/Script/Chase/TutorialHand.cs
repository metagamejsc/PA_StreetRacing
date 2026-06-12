using System.Collections;
using UnityEngine;

/*  Bàn tay tutorial: swipe trái/phải (lắc qua lại) hoặc hold (nhấp nháy bóp).
 *
 *  SETUP:
 *   - Gắn script này vào object CHA (luôn bật) trong Canvas.
 *   - Icon bàn tay là object CON — kéo RectTransform của nó vào field "hand".
 *     (Nếu gắn chung 1 object thì script sẽ ẩn bằng scale = 0 thay vì SetActive.)
 *  Animation chạy bằng unscaled time nên vẫn mượt trong slow-motion.
 */
public class TutorialHand : MonoBehaviour
{
    public enum HandMode { None, SwipeLeft, SwipeRight, SwipeBoth, Hold }

    [Tooltip("RectTransform của icon bàn tay (nên là child của object này)")]
    public RectTransform hand;

    [Tooltip("Quãng trượt ngang của bàn tay (pixel)")]
    public float swipeOffset = 200f;
    [Tooltip("Thời gian 1 nhịp animation (giây)")]
    public float swipeCycle = 0.8f;
    [Tooltip("Scale nhỏ nhất khi nhấp nháy hold")]
    public float holdPulseScale = 0.8f;

    private HandMode  mode = HandMode.None;
    private Coroutine anim;
    private Vector2   basePos;
    private bool      baseCached;

    void Awake()
    {
        if (hand == null) hand = GetComponent<RectTransform>();
        CacheBase();
    }

    private void CacheBase()
    {
        if (!baseCached && hand != null)
        {
            basePos    = hand.anchoredPosition;
            baseCached = true;
        }
    }

    // dir: -1 = trái, +1 = phải, 0 = lắc cả 2 hướng (tutorial mở đầu)
    public void ShowSwipe(int dir)
    {
        HandMode m = dir < 0 ? HandMode.SwipeLeft
                  : dir > 0 ? HandMode.SwipeRight
                  : HandMode.SwipeBoth;
        if (mode == m) return;
        Play(m);
    }

    public void ShowHold()
    {
        if (mode != HandMode.Hold) Play(HandMode.Hold);
    }

    public void Hide()
    {
        mode = HandMode.None;
        if (anim != null) StopCoroutine(anim);
        anim = null;
        if (hand == null) return;

        hand.anchoredPosition = basePos;
        if (hand.gameObject == gameObject) hand.localScale = Vector3.zero;
        else
        {
            hand.localScale = Vector3.one;
            hand.gameObject.SetActive(false);
        }
    }

    private void Play(HandMode m)
    {
        if (hand == null) return;
        CacheBase();

        mode = m;
        if (anim != null) StopCoroutine(anim);

        hand.gameObject.SetActive(true);
        hand.anchoredPosition = basePos;
        hand.localScale = Vector3.one;

        anim = StartCoroutine(m == HandMode.Hold ? HoldRoutine() : SwipeRoutine(m));
    }

    private IEnumerator SwipeRoutine(HandMode m)
    {
        int dir = m == HandMode.SwipeLeft ? -1 : 1;

        while (true)
        {
            Vector2 from = basePos;
            Vector2 to   = basePos + Vector2.right * (swipeOffset * dir);

            float elapsed = 0f;
            while (elapsed < swipeCycle)
            {
                elapsed += Time.unscaledDeltaTime;
                float r  = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / swipeCycle));
                hand.anchoredPosition = Vector2.Lerp(from, to, r);
                yield return null;
            }

            hand.anchoredPosition = from;
            if (m == HandMode.SwipeBoth) dir = -dir;
            yield return null;
        }
    }

    private IEnumerator HoldRoutine()
    {
        while (true)
        {
            float elapsed = 0f;
            while (elapsed < swipeCycle)
            {
                elapsed += Time.unscaledDeltaTime;
                float r  = Mathf.Clamp01(elapsed / swipeCycle);
                float s  = Mathf.Lerp(1f, holdPulseScale, Mathf.Sin(r * Mathf.PI));
                hand.localScale = Vector3.one * s;
                yield return null;
            }
            yield return null;
        }
    }
}
