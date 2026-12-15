using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnderpinSlot.Core;

namespace UnderpinSlot.UI
{
    /// <summary>
    /// Animates the central status banner inside the machine's middle display box.
    /// </summary>
    public class WinBannerAnimator : MonoBehaviour
    {
        [SerializeField] private Text messageText;
        [SerializeField] private Image frameHighlight;
        [SerializeField] private Image[] paylineHighlights;

        private Coroutine _pulseCoroutine;

        private static readonly Color IdleColor = new Color(0.95f, 0.95f, 1f);
        private static readonly Color SpinColor = new Color(0.65f, 0.88f, 1f);
        private static readonly Color WinColor = new Color(1f, 0.85f, 0.25f);
        private static readonly Color JackpotColor = new Color(1f, 0.45f, 0.15f);
        private static readonly Color MissColor = new Color(0.75f, 0.78f, 0.88f);
        private static readonly Color DefaultPaylineColor = new Color(0f, 0.90f, 0.46f, 0.96f);

        public void ShowIdle()
        {
            StopPulse();
            SetMessage("PULL LEVER OR PRESS SPIN!", IdleColor);
            ResetHighlights();
        }

        public void ShowSpinning(bool isFreeSpin, float activeMultiplier)
        {
            StopPulse();
            ResetHighlights();
            string msg = isFreeSpin
                ? $"FREE SPIN ACTIVE ({activeMultiplier:0.#}x)..."
                : activeMultiplier > 1.01f
                    ? $"SPINNING ({activeMultiplier:0.#}x STREAK)..."
                    : "GOOD LUCK!";
            SetMessage(msg, SpinColor);
        }

        public void ShowResult(SpinResult result, float nextStreakMultiplier)
        {
            StopPulse();

            if (!result.IsWin)
            {
                SetMessage("TRY AGAIN!", MissColor);
                ResetHighlights();
                return;
            }

            string prefix = result.IsJackpot ? "JACKPOT! " : "BIG WIN! ";
            string bonus = result.FreeSpinsAwarded > 0
                ? $"  (+{result.FreeSpinsAwarded} FREE SPINS!)"
                : nextStreakMultiplier > 1.01f
                    ? $"  (NEXT: {nextStreakMultiplier:0.#}x)"
                    : string.Empty;

            string msg = $"{prefix}3x {result.WinningSymbol.DisplayName.ToUpperInvariant()}  +{result.TotalPayout:N0}G{bonus}";
            SetMessage(msg, result.IsJackpot ? JackpotColor : WinColor);

            if (gameObject.activeInHierarchy)
            {
                _pulseCoroutine = StartCoroutine(PulseRoutine(result.IsJackpot));
            }
        }

        public void Configure(Text message, Image highlight = null, Image[] paylines = null)
        {
            messageText = message;
            frameHighlight = highlight;
            paylineHighlights = paylines;
        }

        private void ResetHighlights()
        {
            if (frameHighlight != null) frameHighlight.color = Color.white;
            SetPaylinesColor(DefaultPaylineColor);
        }

        private void SetPaylinesColor(Color color)
        {
            if (paylineHighlights == null) return;
            for (int i = 0; i < paylineHighlights.Length; i++)
            {
                if (paylineHighlights[i] != null)
                {
                    paylineHighlights[i].color = color;
                }
            }
        }

        private void SetMessage(string text, Color color)
        {
            if (messageText != null)
            {
                messageText.text = text;
                messageText.color = color;
            }
        }

        private void StopPulse()
        {
            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }

            if (messageText != null)
            {
                messageText.rectTransform.localScale = Vector3.one;
            }
        }

        private IEnumerator PulseRoutine(bool isJackpot)
        {
            if (messageText == null)
            {
                yield break;
            }

            RectTransform rt = messageText.rectTransform;
            float duration = isJackpot ? 1.4f : 0.8f;
            float cycles = isJackpot ? 4f : 2f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float wave = Mathf.Abs(Mathf.Sin(t * Mathf.PI * cycles));
                float scale = 1f + 0.12f * wave;
                rt.localScale = new Vector3(scale, scale, 1f);

                Color target = isJackpot ? JackpotColor : WinColor;
                if (frameHighlight != null)
                {
                    frameHighlight.color = Color.Lerp(Color.white, target, 0.45f * wave);
                }

                SetPaylinesColor(Color.Lerp(DefaultPaylineColor, new Color(target.r, target.g, target.b, 1f), wave));

                yield return null;
            }

            rt.localScale = Vector3.one;
            ResetHighlights();
            _pulseCoroutine = null;
        }
    }
}
