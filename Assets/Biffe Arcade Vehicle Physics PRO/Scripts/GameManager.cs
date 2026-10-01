using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Playable
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        [Header("Luna Field")] [LunaPlaygroundField("Total Event For CTA")] [SerializeField]
        private int _totalEvent;

        [LunaPlaygroundField("End Time")] [SerializeField]
        private int _endTime = 30;

        [LunaPlaygroundAsset("Background Music")] [SerializeField]
        private AudioClip _backgroundMusic;

        [LunaPlaygroundAsset("Background Texture")] [SerializeField]
        private Texture2D _backgroundTexture;

        [SerializeField] private Button _btnBlock;
        [SerializeField] private float _pulseScale = 1.12f;
        [SerializeField] private float _pulseDuration = 0.45f;
        [SerializeField] private Image _background;


        private int _quantityEvent = 0;
        private Vector3 _buttonOriginalScale;
        private Tween _buttonPulseTween;

        public int EndTime => _endTime;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _btnBlock.onClick.AddListener(ShowEndCard);
            _btnBlock.gameObject.SetActive(false);

            if (_backgroundTexture) _background.sprite = CreateSprite(_backgroundTexture);
            if (_backgroundMusic) AudioManager.Instance.PlayMusic(_backgroundMusic);
            // CountdownEndGame();
        }


        public void EndGame()
        {
            Debug.Log("End Game");
            Luna.Unity.LifeCycle.GameEnded();
            // _btnBlock.gameObject.SetActive(true); 
        }

        public void ShowEndCard()
        {
            Luna.Unity.Playable.InstallFullGame();
        }


        private void OnDestroy()
        {
            if (_buttonPulseTween != null && _buttonPulseTween.IsActive())
                _buttonPulseTween.Kill();
        }

        protected void CountEvent()
        {
            _quantityEvent++;
            if (_quantityEvent >= _totalEvent)
            {
                EndGame();
            }
        }

        public void CountdownEndGame()
        {
            StartCoroutine(IECountdownEndGame());
        }

        private IEnumerator IECountdownEndGame()
        {
            yield return new WaitForSeconds(_endTime);
            EndGame();
        }

        protected Sprite CreateSprite(Texture2D texture)
        {
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f));
        }
    }
}