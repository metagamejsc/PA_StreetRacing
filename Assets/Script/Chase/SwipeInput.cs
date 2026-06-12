using System;
using UnityEngine;

/*  Nhận input swipe trái/phải + giữ (hold) — dùng chung cho mouse và touch.
 *  ChaseGameManager sẽ tự thêm component này nếu trong scene chưa có,
 *  nên không bắt buộc phải kéo thả thủ công.
 */
public class SwipeInput : MonoBehaviour
{
    public static SwipeInput Instance { get; private set; }

    [Tooltip("Quãng kéo tối thiểu (pixel) để tính là 1 swipe")]
    public float swipeThresholdPixels = 60f;

    [Tooltip("Nhấn giữ lâu hơn (giây) mà không swipe thì tính là HOLD")]
    public float holdDelay = 0.25f;

    public event Action OnSwipeLeft;
    public event Action OnSwipeRight;
    public event Action OnHoldStart;
    public event Action OnHoldEnd;
    public event Action OnTap;

    public bool IsHolding { get; private set; }

    private Vector2 pressPos;
    private bool    pressed;
    private bool    swipeConsumed;
    private float   pressTime;

    void Awake() => Instance = this;

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            pressed       = true;
            swipeConsumed = false;
            pressPos      = Input.mousePosition;
            pressTime     = Time.unscaledTime;
        }

        if (pressed && Input.GetMouseButton(0))
        {
            Vector2 delta = (Vector2)Input.mousePosition - pressPos;

            // Swipe ngang: chỉ bắn 1 lần mỗi lượt nhấn
            if (!swipeConsumed
                && Mathf.Abs(delta.x) >= swipeThresholdPixels
                && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                swipeConsumed = true;
                if (delta.x > 0f) OnSwipeRight?.Invoke();
                else              OnSwipeLeft?.Invoke();
            }

            // Hold: giữ yên đủ lâu mà chưa swipe
            if (!IsHolding && !swipeConsumed
                && Time.unscaledTime - pressTime >= holdDelay)
            {
                IsHolding = true;
                OnHoldStart?.Invoke();
            }
        }

        if (pressed && Input.GetMouseButtonUp(0))
        {
            if (!IsHolding && !swipeConsumed)
                OnTap?.Invoke();

            if (IsHolding) OnHoldEnd?.Invoke();
            IsHolding     = false;
            pressed       = false;
            swipeConsumed = false;
        }
    }
}
