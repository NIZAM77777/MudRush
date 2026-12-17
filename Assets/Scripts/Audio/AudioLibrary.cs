using UnityEngine;

namespace MudRider.Audio
{
    /// <summary>
    /// All audio clips referenced by name. Generated clips are assigned by the content generator.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Audio/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Music")]
        public AudioClip menuMusic;
        public AudioClip gameplayMusic;

        [Header("Bike")]
        public AudioClip engineLoop;
        public AudioClip engineIdleLoop;
        public AudioClip brakeSqueal;
        public AudioClip wheelRollLoop;
        public AudioClip jump;
        public AudioClip landing;
        public AudioClip crash;
        public AudioClip suspensionThud;

        [Header("Environment")]
        public AudioClip mudSplash;
        public AudioClip waterSplash;
        public AudioClip woodCreak;
        public AudioClip rockHit;

        [Header("Gameplay")]
        public AudioClip coinCollect;
        public AudioClip checkpoint;
        public AudioClip levelComplete;
        public AudioClip starEarned;
        public AudioClip countdownTick;
        public AudioClip countdownGo;

        [Header("UI")]
        public AudioClip buttonClick;
        public AudioClip buttonBack;
        public AudioClip purchase;
        public AudioClip unlock;
        public AudioClip error;
        public AudioClip rewardCoins;
    }
}
