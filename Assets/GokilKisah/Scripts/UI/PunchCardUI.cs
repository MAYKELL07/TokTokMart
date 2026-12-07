using System;
using UnityEngine;
using UnityEngine.UI;

namespace GokilKisah
{
    public sealed class PunchCardUI : MonoBehaviour
    {
        public const string ResourcePath = "UI/TokMartPunchCardUI";
        internal static int LastShift => ShiftPlan.Count;

        static readonly Color Navy = new Color32(17, 39, 47, 255);
        static readonly Color Cream = new Color32(255, 245, 213, 255);
        static readonly Color Gold = new Color32(255, 192, 33, 255);
        static readonly Color Muted = new Color32(181, 197, 193, 255);
        static readonly Color32 TileMuted = new Color32(42, 67, 72, 255);

        [Serializable]
        sealed class ShiftTile
        {
            public Image background;
            public Text title, status;
            public RawImage[] stars = new RawImage[3];
            public Button button;
        }

        [SerializeField] ShiftTile[] tiles = new ShiftTile[20];
        [SerializeField] Text[] taskTotals = new Text[4];
        [SerializeField] Text[] starThresholds = new Text[3];
        [SerializeField] RawImage[] resultStars = new RawImage[3];
        [SerializeField] RectTransform map, results, loading, loadingFill;
        [SerializeField] Text pageText, shiftLabel, shiftTitle, shiftHint, shiftTargets, shiftTime, punchLabel;
        [SerializeField] Text resultHeading, primaryLabel, resultFailure, resultTimeLabel, resultTime;
        [SerializeField] RawImage cardArt;
        [SerializeField] PunchCardIntake intake;
        [SerializeField] Button previous, next, punch, back, replay, primary, levelSelect;
        [SerializeField] CanvasGroup loadingGroup;
        readonly Vector3[] starScales = new Vector3[3];
        float loadingWidth;
        Texture regularCardArt;
        float resultsOpened;
        CanvasGroup mapGroup, resultsGroup;
        Text scoreBreakdown;
        float mapOpened;

        internal void Connect(Action<int> select, Action<int> turnPage, Action start, Action closeMap, Action<int> result)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                int index = i;
                tiles[i].button.onClick.AddListener(() => select(index));
            }
            previous.onClick.AddListener(() => turnPage(-1));
            next.onClick.AddListener(() => turnPage(1));
            intake.Connect(map, punch, start);
            back.onClick.AddListener(() => closeMap());
            primary.onClick.AddListener(() => result(0));
            replay.onClick.AddListener(() => result(1));
            levelSelect.onClick.AddListener(() => result(2));

            mapGroup = map.GetComponent<CanvasGroup>();
            resultsGroup = results.gameObject.AddComponent<CanvasGroup>();
            var breakdown = new GameObject("Point breakdown", typeof(RectTransform), typeof(Text));
            breakdown.transform.SetParent(resultFailure.transform.parent, false);
            var breakdownRect = (RectTransform)breakdown.transform;
            breakdownRect.anchorMin = breakdownRect.anchorMax = new Vector2(0, 1);
            breakdownRect.pivot = new Vector2(0, 1);
            breakdownRect.anchoredPosition = new Vector2(105, -725);
            breakdownRect.sizeDelta = new Vector2(930, 38);
            scoreBreakdown = breakdown.GetComponent<Text>();
            scoreBreakdown.font = resultFailure.font;
            scoreBreakdown.fontSize = 24;
            scoreBreakdown.fontStyle = FontStyle.Bold;
            scoreBreakdown.alignment = TextAnchor.MiddleCenter;
            scoreBreakdown.color = Navy;
            scoreBreakdown.raycastTarget = false;
            regularCardArt = cardArt.texture;
            loadingWidth = loadingFill.rect.width;
            for (int i = 0; i < resultStars.Length; i++)
                starScales[i] = resultStars[i].rectTransform.localScale;
            Show(false, false, -1);
        }

#if UNITY_EDITOR
        public RectTransform GetPreviewScreen(int screen) => screen switch
        {
            0 => map,
            1 => results,
            2 => loading,
            _ => throw new ArgumentOutOfRangeException(nameof(screen))
        };
#endif

        public void Show(bool showMap, bool showResults, float progress)
        {
            bool mapVisible = showMap && progress < 0;
            if (mapVisible && !map.gameObject.activeSelf) mapOpened = Time.unscaledTime;
            map.gameObject.SetActive(mapVisible);
            if (mapVisible && mapGroup) mapGroup.alpha = StoreGameController.ReducedMotion ? 1 : EaseIn(mapOpened, .17f);
            bool visible = showResults && progress < 0;
            if (visible && !results.gameObject.activeSelf) resultsOpened = Time.unscaledTime;
            results.gameObject.SetActive(visible);
            if (visible)
            {
                if (resultsGroup) resultsGroup.alpha = StoreGameController.ReducedMotion ? 1 : EaseIn(resultsOpened, .22f);
                for (int i = 0; i < resultStars.Length; i++)
                {
                    float t = StoreGameController.ReducedMotion ? 1 : Mathf.Clamp01((Time.unscaledTime - resultsOpened - .12f * i) * 5);
                    resultStars[i].rectTransform.localScale = starScales[i] * Mathf.SmoothStep(.1f, 1f, t);
                }
            }
            loading.gameObject.SetActive(progress >= 0);
            if (progress >= 0)
            {
                loadingFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, loadingWidth * Mathf.Clamp01(progress * 1.25f));
                loadingGroup.alpha = progress < .75f ? Mathf.SmoothStep(.18f, 1, progress / .75f) :
                    Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - progress) / .25f));
            }
        }

        static float EaseIn(float start, float duration) => Mathf.SmoothStep(0, 1, (Time.unscaledTime - start) / duration);

        public void BindMap(int first, int selected, int unlocked, Func<int, int> stars, string hint, string boss)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                int level = first + i;
                var tile = tiles[i];
                tile.button.gameObject.SetActive(level <= LastShift);
                if (level > LastShift) continue;
                bool canPlay = level <= unlocked;
                tile.background.color = level == selected ? Gold : canPlay ? Cream : (Color)TileMuted;
                tile.button.interactable = canPlay;
                tile.title.color = canPlay ? Navy : Muted;
                tile.title.text = canPlay ? "SHIFT " + level.ToString("00") : "LOCKED";
                tile.status.text = new ShiftTargets(level).Title.ToUpperInvariant();
                tile.status.color = canPlay ? Navy : Muted;
                int earned = canPlay ? stars(level) : 0;
                for (int j = 0; j < tile.stars.Length; j++)
                    tile.stars[j].color = j < earned ? Color.white : new Color(.45f, .42f, .34f, .9f);
            }

            var target = new ShiftTargets(selected);
            cardArt.texture = selected % 5 == 0 ? GameArtLibrary.UI("PunchCardBoss") : regularCardArt;
            shiftLabel.text = "SHIFT " + selected.ToString("00");
            shiftTitle.text = target.Title.ToUpperInvariant();
            shiftHint.text = hint;
            shiftTargets.text = target.serve + " customers";
            if (target.stock > 0)
                shiftTargets.text += "\n" + target.stock + " restock" + (target.stock == 1 ? "" : "s");
            if (target.clean > 0)
                shiftTargets.text += "\n" + target.clean + " spill" + (target.clean == 1 ? "" : "s");
            int seconds = Mathf.CeilToInt(target.duration);
            string closing = seconds / 60 + ":" + (seconds % 60).ToString("00");
            shiftTime.text = string.IsNullOrEmpty(boss) ? "CLOSING IN " + closing : boss.ToUpperInvariant() + "  /  " + closing;
            punch.interactable = selected <= unlocked;
            punchLabel.text = "PLAY SHIFT " + selected;
            pageText.text = "SHIFTS " + first + " – " + Mathf.Min(LastShift, first + tiles.Length - 1);
            previous.interactable = first > 1;
            next.interactable = first + tiles.Length <= Mathf.Min(LastShift, unlocked);
        }

        public void BindResults(int level, bool won, ShiftScore score, string failure,
            int stocked, int cleaned, int hazards, int hazardsRemaining, int served, float elapsed)
        {
            resultHeading.text = "SHIFT <color=#C70000><size=77>" + level.ToString("00")
                + "</size></color>" + (won ? " COMPLETE!" : " CLOSED");
            starThresholds[0].text = score.oneStar + "\nPTS";
            starThresholds[1].text = score.twoStars + "\nPTS";
            starThresholds[2].text = score.threeStars + "\nPTS";
            for (int i = 0; i < resultStars.Length; i++) resultStars[i].gameObject.SetActive(i < score.stars);
            var targets = new ShiftTargets(level);
            taskTotals[0].text = TaskTotal(stocked, targets.stock);
            taskTotals[1].text = TaskTotal(cleaned, targets.clean);
            taskTotals[2].text = TaskTotal(hazards, hazards + hazardsRemaining);
            taskTotals[3].text = TaskTotal(served, targets.serve);
            resultFailure.fontSize = won ? 26 : resultHeading.fontSize / 2;
            resultFailure.fontStyle = won ? FontStyle.Bold : FontStyle.Normal;
            resultFailure.text = won ? score.total + " / " + score.maximum + " POINTS" : failure;
            if (scoreBreakdown)
            {
                scoreBreakdown.gameObject.SetActive(won);
                scoreBreakdown.text = "TASKS " + score.objectives + "   ·   ACCURACY " + score.accuracy + "/200" +
                    "   ·   SPEED " + score.speed + "/200   ·   CONTROL " + score.control + "/100";
            }
            resultTimeLabel.text = won ? "Complete shift in:" : "Time in shop:";
            int seconds = Mathf.Max(0, Mathf.FloorToInt(elapsed));
            resultTime.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            primaryLabel.text = !won ? "RETRY SHIFT " + level : level < LastShift ? "NEXT SHIFT " + (level + 1) : "SHIFT SELECT";
        }

        static string TaskTotal(int done, int goal) => goal == 0 ? "—" :
            "<color=#11272F><size=32>x</size></color> " + done + "<color=#11272F><size=36>/" + goal + "</size></color>";
    }
}
