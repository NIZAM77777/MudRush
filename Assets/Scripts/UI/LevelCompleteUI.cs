using System.Collections;
using MudRider.Audio;
using MudRider.Core;
using MudRider.Level;
using MudRider.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    public class LevelCompleteUI : UIScreen
    {
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI timeLabel;
        [SerializeField] private TextMeshProUGUI targetLabel;
        [SerializeField] private TextMeshProUGUI coinsLabel;
        [SerializeField] private TextMeshProUGUI rewardLabel;
        [SerializeField] private TextMeshProUGUI rewardDetailLabel;
        [SerializeField] private TextMeshProUGUI newRecordLabel;
        [SerializeField] private StarDisplay stars;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button doubleCoinsButton;

        private LevelManager _manager;
        private Coroutine _starRoutine;
        private Coroutine _rewardRoutine;

        public void Bind(LevelManager manager)
        {
            _manager = manager;
            replayButton?.onClick.AddListener(() => _manager.LeaveResults(() => _manager.Restart()));
            nextButton?.onClick.AddListener(() => _manager.LeaveResults(() => _manager.PlayNextLevel()));
            levelSelectButton?.onClick.AddListener(() => _manager.LeaveResults(() => _manager.GoToLevelSelection()));
            doubleCoinsButton?.onClick.AddListener(() => _manager.TryDoubleCoins());
        }

        public void Show(LevelCompletionController.Outcome outcome, bool canDouble)
        {
            if (titleLabel != null) titleLabel.text = outcome.stars >= 3 ? "PERFECT RUN!" : "LEVEL COMPLETE!";
            if (timeLabel != null) timeLabel.text = MathUtil.FormatTime(outcome.time);
            if (targetLabel != null) targetLabel.text = $"Target {MathUtil.FormatTime(outcome.level.targetTime)}";
            if (coinsLabel != null) coinsLabel.text = $"{outcome.coinsCollected}/{outcome.coinsTotal}";
            if (rewardLabel != null) rewardLabel.text = "+0";
            if (rewardDetailLabel != null)
            {
                var r = outcome.reward;
                string detail = $"Collected {r.collectedCoins}  •  Completion {r.completionBonus}";
                if (r.starBonus > 0) detail += $"  •  New stars {r.starBonus}";
                if (r.worldBonus > 0) detail += $"  •  World cleared {r.worldBonus}";
                rewardDetailLabel.text = detail;
            }
            if (newRecordLabel != null) newRecordLabel.gameObject.SetActive(outcome.delta != null && outcome.delta.newBestTime && !outcome.delta.firstCompletion);
            if (nextButton != null) nextButton.gameObject.SetActive(outcome.nextLevel != null);
            if (doubleCoinsButton != null) doubleCoinsButton.gameObject.SetActive(canDouble && outcome.reward.Total > 0);

            Show();
            if (stars != null)
            {
                stars.Set(0);
                if (_starRoutine != null) StopCoroutine(_starRoutine);
                _starRoutine = StartCoroutine(RevealStars(outcome.stars));
            }
            if (rewardLabel != null)
            {
                if (_rewardRoutine != null) StopCoroutine(_rewardRoutine);
                _rewardRoutine = StartCoroutine(CountReward(outcome.reward.Total));
            }
        }

        // The reward counts up as the payoff rather than snapping to its final value.
        private IEnumerator CountReward(int total)
        {
            yield return new WaitForSecondsRealtime(0.4f);
            if (total <= 0)
            {
                if (rewardLabel != null) rewardLabel.text = "+0";
                yield break;
            }
            const float d = 0.6f;
            float e = 0f;
            while (e < d)
            {
                e += Time.unscaledDeltaTime;
                int v = Mathf.RoundToInt(Mathf.Lerp(0f, total, Mathf.Clamp01(e / d)));
                if (rewardLabel != null) rewardLabel.text = $"+{v}";
                yield return null;
            }
            if (rewardLabel != null) rewardLabel.text = $"+{total}";
        }

        private IEnumerator RevealStars(int count)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            GameServices.TryGet<AudioManager>(out var audio);
            for (int i = 1; i <= count; i++)
            {
                stars.Set(i);
                var star = stars.GetStar(i - 1);
                if (star != null) StartCoroutine(PopStar(star.transform));
                if (audio != null && audio.Library != null) audio.PlaySfx(audio.Library.starEarned, 0.8f, 0.9f + i * 0.1f, true);
                yield return new WaitForSecondsRealtime(0.4f);
            }
        }

        private static IEnumerator PopStar(Transform t)
        {
            float d = 0.3f;
            float e = 0f;
            while (e < d)
            {
                e += Time.unscaledDeltaTime;
                float k = e / d;
                float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.45f;
                t.localScale = Vector3.one * s;
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        public void ShowDoubled(LevelCompletionController.Outcome outcome, int extra)
        {
            if (_rewardRoutine != null) { StopCoroutine(_rewardRoutine); _rewardRoutine = null; }
            if (rewardLabel != null) rewardLabel.text = $"+{outcome.reward.Total + extra}";
            if (rewardDetailLabel != null) rewardDetailLabel.text += $"  •  Ad bonus {extra}";
            if (doubleCoinsButton != null) doubleCoinsButton.gameObject.SetActive(false);
        }
    }
}
