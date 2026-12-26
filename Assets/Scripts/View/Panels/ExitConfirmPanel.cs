using UnityEngine;
using UnityEngine.UI;
using Archer.Scripts.View.Abstract;
using Archer.Scripts.View.Manager;

namespace Archer.Scripts.View.Panels
{
    /// <summary>
    /// "Quit game?" card shown from the main menu, by the Back button or the desktop QUIT
    /// button. STAY (and Back again) returns to the menu through the default HandleBack.
    /// </summary>
    public class ExitConfirmPanel : BaseUIPanel
    {
        [SerializeField] private Button stayButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private PanelIntro intro;

        public override void Initialize()
        {
            if (stayButton != null)
            {
                stayButton.onClick.RemoveAllListeners();
                stayButton.onClick.AddListener(OnStayClicked);
            }

            if (exitButton != null)
            {
                exitButton.onClick.RemoveAllListeners();
                exitButton.onClick.AddListener(OnExitClicked);
            }
        }

        public override void OnStateEnter()
        {
            if (intro != null) intro.Play();
        }

        // Click sounds and haptics come from UIButtonFeel on each button.
        private void OnStayClicked() => UIManager.Instance.GoBack();

        private void OnExitClicked()
        {
#if UNITY_EDITOR
            // Application.Quit is ignored in the Editor; leaving play mode is the equivalent.
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
