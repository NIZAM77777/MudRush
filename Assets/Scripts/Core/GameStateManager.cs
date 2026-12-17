using System;
using UnityEngine;

namespace MudRider.Core
{
    /// <summary>
    /// Tracks the high level game state and owns Time.timeScale so pausing is handled in one place.
    /// </summary>
    public class GameStateManager
    {
        public GameState Current { get; private set; } = GameState.Boot;
        public GameState Previous { get; private set; } = GameState.Boot;

        public event Action<GameState, GameState> OnStateChanged;

        public bool IsGameplayActive => Current == GameState.Playing;
        public bool IsPaused => Current == GameState.Paused;

        public void SetState(GameState next)
        {
            if (next == Current)
            {
                return;
            }

            Previous = Current;
            Current = next;
            ApplyTimeScale(next);
            OnStateChanged?.Invoke(Previous, Current);
        }

        private static void ApplyTimeScale(GameState state)
        {
            switch (state)
            {
                case GameState.Paused:
                    Time.timeScale = 0f;
                    break;
                default:
                    Time.timeScale = 1f;
                    break;
            }
        }

        public void Pause()
        {
            if (Current == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
        }

        public void Resume()
        {
            if (Current == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }
    }
}
