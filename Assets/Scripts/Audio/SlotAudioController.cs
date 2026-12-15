using UnityEngine;

namespace UnderpinSlot.Audio
{
    /// <summary>
    /// Centralized audio controller for slot machine sound effects with mute support.
    /// </summary>
    public class SlotAudioController : MonoBehaviour
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;

        [Header("Sound Clips")]
        [SerializeField] private AudioClip spinStartClip;
        [SerializeField] private AudioClip reelTickClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winChimeClip;
        [SerializeField] private AudioClip jackpotFanfareClip;
        [SerializeField] private AudioClip bonusTriggerClip;
        [SerializeField] private AudioClip buttonClickClip;

        private float _lastTickTime;
        private const float MinTickInterval = 0.045f;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (sfxSource == null)
            {
                sfxSource = GetComponent<AudioSource>();
            }
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            if (sfxSource != null)
            {
                sfxSource.mute = IsMuted;
            }
        }

        public void PlaySpinStart() => PlayOneShot(spinStartClip, 0.85f);

        public void PlayReelTick()
        {
            // Throttle ticks when 3 reels spin concurrently so audio stays crisp.
            if (Time.unscaledTime - _lastTickTime < MinTickInterval)
            {
                return;
            }

            _lastTickTime = Time.unscaledTime;
            PlayOneShot(reelTickClip, 0.35f);
        }

        public void PlayReelStop() => PlayOneShot(reelStopClip, 0.75f);
        public void PlayWinChime() => PlayOneShot(winChimeClip, 0.9f);
        public void PlayJackpotFanfare() => PlayOneShot(jackpotFanfareClip, 1f);
        public void PlayBonusTrigger() => PlayOneShot(bonusTriggerClip, 0.9f);
        public void PlayButtonClick() => PlayOneShot(buttonClickClip, 0.65f);

        public void ConfigureClips(
            AudioSource source,
            AudioClip spinStart,
            AudioClip reelTick,
            AudioClip reelStop,
            AudioClip winChime,
            AudioClip jackpotFanfare,
            AudioClip bonusTrigger,
            AudioClip buttonClick)
        {
            sfxSource = source;
            spinStartClip = spinStart;
            reelTickClip = reelTick;
            reelStopClip = reelStop;
            winChimeClip = winChime;
            jackpotFanfareClip = jackpotFanfare;
            bonusTriggerClip = bonusTrigger;
            buttonClickClip = buttonClick;
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (IsMuted || sfxSource == null || clip == null)
            {
                return;
            }

            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
