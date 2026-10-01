using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Playable
{
    public class LosePanel : MonoBehaviour
    {
         [SerializeField] private Button _cta;
        [SerializeField] private GameObject _text;

        [Header("Slam Scale")] [SerializeField, Min(1f)]
        private float _startScale = 2.4f;

        [SerializeField, Min(0.01f)] private float _slamDuration = 0.18f;

        private Coroutine _sequence;

        private void OnEnable()
        {
            _cta.onClick.AddListener(GameManager.Instance.ShowEndCard);
            GameManager.Instance.EndGame();
            PrepareObject(_text);
            _sequence = StartCoroutine(PlaySequence());
        }

        private void OnDisable()
        {
            if (_cta != null && GameManager.Instance != null)
                _cta.onClick.RemoveListener(GameManager.Instance.ShowEndCard);

            if (_sequence != null)
            {
                StopCoroutine(_sequence);
                _sequence = null;
            }

            SetScale(_text, 1f);
        }

        private IEnumerator PlaySequence()
        {
            if (_text != null)
            {
                _text.SetActive(true);
                yield return SlamToOne(_text.transform);
            }
            _sequence = null;
            yield return new WaitForSecondsRealtime(1f);
            GameManager.Instance.ShowEndCard();
        }

        private IEnumerator SlamToOne(Transform target)
        {
            yield return Scale(target, _startScale, 1f, _slamDuration);
            target.localScale = Vector3.one;
        }

        private static IEnumerator Scale(
            Transform target,
            float from,
            float to,
            float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                progress = progress * progress * progress;
                target.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, progress);
                yield return null;
            }

            target.localScale = Vector3.one * to;
        }

        private void PrepareObject(GameObject target)
        {
            if (target == null) return;
            target.SetActive(false);
            SetScale(target, _startScale);
        }

        private static void SetScale(GameObject target, float scale)
        {
            if (target != null) target.transform.localScale = Vector3.one * scale;
        }
    }
}
