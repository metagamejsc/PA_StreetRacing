using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Playable
{
    public class WinPanel : MonoBehaviour
    {
        [SerializeField] private Button _cta;
        [SerializeField] private Transform _btnPlay;
        [SerializeField] private RectTransform _light;

        private void OnEnable()
        {
            if (_cta != null && GameManager.Instance != null)
                _cta.onClick.AddListener(GameManager.Instance.ShowEndCard);

            _btnPlay.DOScale(new Vector3(1.2f, 1.2f, 1.2f), 0.5f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Yoyo);
            _light.DOAnchorPosX(450, 0.6f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart);

            if (GameManager.Instance != null)
                GameManager.Instance.EndGame();
        }
    }
}