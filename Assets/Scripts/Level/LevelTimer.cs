using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// Run timer. Uses scaled time so pausing (timeScale 0) stops it automatically.
    /// </summary>
    public class LevelTimer : MonoBehaviour
    {
        public float Elapsed { get; private set; }
        public bool IsRunning { get; private set; }

        public void StartTimer()
        {
            IsRunning = true;
        }

        public void StopTimer()
        {
            IsRunning = false;
        }

        public void ResetTimer()
        {
            Elapsed = 0f;
            IsRunning = false;
        }

        private void Update()
        {
            if (IsRunning)
            {
                Elapsed += Time.deltaTime;
            }
        }
    }
}
