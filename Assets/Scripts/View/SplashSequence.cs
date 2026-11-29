using DG.Tweening;
using UnityEngine;
using Archer.Scripts.Utility;

namespace Archer.Scripts.View
{
    /// <summary>
    /// Drives the boot splash (Splash scene, build index 0): the studio logo, then the game
    /// logo, then hands off to MainMenu through SceneLoader so the loading screen covers the
    /// switch. Built by Archer/Scenes/Build Splash Scene (Editor/SplashBuilder.cs).
    ///
    /// Everything runs on unscaled time. A tap skips to the next step; MainMenu is requested
    /// exactly once.
    /// </summary>
    public class SplashSequence : MonoBehaviour
    {
        private const string NextScene = "MainMenu";

        [SerializeField] private CanvasGroup studioLayer;
        [SerializeField] private CanvasGroup gameLayer;
        [SerializeField] private RectTransform gameLogo;

        [Header("Timings (seconds, unscaled)")]
        [SerializeField] private float studioFadeIn = 0.5f;
        [SerializeField] private float studioHold = 1.2f;
        [SerializeField] private float studioFadeOut = 0.4f;
        [SerializeField] private float gameFadeIn = 0.4f;
        [SerializeField] private float gameHold = 1.2f;

        private enum Step { Studio, Game, Done }

        private Step step;
        private Sequence sequence;
        private bool loadRequested;

        private void Start()
        {
            studioLayer.alpha = 0f;
            gameLayer.alpha = 0f;
            gameLayer.gameObject.SetActive(false);
            PlayStudio();
        }

        private void Update()
        {
            // Tap / click to skip ahead to the next step.
            if (Input.GetMouseButtonDown(0))
            {
                if (step == Step.Studio) PlayGame();
                else if (step == Step.Game) LoadMenu();
            }
        }

        private void PlayStudio()
        {
            step = Step.Studio;
            sequence = DOTween.Sequence()
                .Append(studioLayer.DOFade(1f, studioFadeIn))
                .AppendInterval(studioHold)
                .Append(studioLayer.DOFade(0f, studioFadeOut))
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(PlayGame);
        }

        private void PlayGame()
        {
            if (step == Step.Game || step == Step.Done) return;
            step = Step.Game;

            sequence?.Kill();
            studioLayer.alpha = 0f;
            studioLayer.gameObject.SetActive(false);

            gameLayer.gameObject.SetActive(true);
            gameLogo.localScale = Vector3.one * 0.9f;
            sequence = DOTween.Sequence()
                .Append(gameLayer.DOFade(1f, gameFadeIn))
                .Join(gameLogo.DOScale(1f, gameFadeIn + 0.25f).SetEase(Ease.OutBack))
                .AppendInterval(gameHold)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(LoadMenu);
        }

        private void LoadMenu()
        {
            if (loadRequested) return;
            loadRequested = true;
            step = Step.Done;

            sequence?.Kill();
            SceneLoader.Instance.LoadScene(NextScene);
        }
    }
}
