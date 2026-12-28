using System;
using System.Collections.Generic;
using UnityEngine;

namespace Archer.Scripts.View.Interface
{
    public enum UIState
    {
        None,
        MainMenu,
        Gameplay,
        PauseMenu,
        GameOver,
        Settings,
        Loading,
        // Serialized by index on every panel prefab: only ever append to this list.
        ExitConfirm
    }

    public enum UITransitionType
    {
        Instant,
        Fade,
        Slide,
        Scale,
        Custom
    }

    public interface IUIPanel
    {
        UIState PanelState { get; }
        bool IsVisible { get; }
        void Show(UITransitionType transition = UITransitionType.Instant, Action onComplete = null);
        void Hide(UITransitionType transition = UITransitionType.Instant, Action onComplete = null);
        void Initialize();
        void Cleanup();
        void OnStateEnter();
        void OnStateExit();
        void OnStateUpdate();

        /// <summary>
        /// The Android Back button (Escape in the Editor) was pressed while this panel is the
        /// current one. Return true when the panel dealt with it; false lets UIManager fall
        /// back to its default, which is to return to the previous state.
        /// </summary>
        bool HandleBack();
    }
}