using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BugFighter
{
    /// <summary>Health, venom meter, guard, timer, round pips, banners and the combo counter.</summary>
    [DisallowMultipleComponent]
    public sealed class HudView : MonoBehaviour
    {
        static readonly Color BarBack = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color HealthColor = new Color(0.95f, 0.8f, 0.2f);
        static readonly Color HealthLowColor = new Color(0.95f, 0.3f, 0.2f);
        static readonly Color MeterColor = new Color(0.75f, 0.35f, 0.95f);
        static readonly Color MeterFullColor = new Color(1f, 0.6f, 1f);
        static readonly Color GuardColor = new Color(0.55f, 0.8f, 1f);
        static readonly Color PipOff = new Color(0f, 0f, 0f, 0.5f);
        static readonly Color PipOn = new Color(1f, 0.85f, 0.3f);

        sealed class Bar
        {
            public RectTransform Fill;
            public Image FillImage;
            public bool FromRight;
            public float Shown = -1f;

            public void Set(float fraction)
            {
                fraction = Mathf.Clamp01(fraction);
                if (Mathf.Abs(fraction - Shown) < 0.002f) return;
                Shown = fraction;
                if (FromRight)
                {
                    Fill.anchorMin = new Vector2(1f - fraction, 0f);
                    Fill.anchorMax = new Vector2(1f, 1f);
                }
                else
                {
                    Fill.anchorMin = new Vector2(0f, 0f);
                    Fill.anchorMax = new Vector2(fraction, 1f);
                }
            }
        }

        Fighter left;
        Fighter right;
        Bar leftHealth;
        Bar rightHealth;
        Bar leftMeter;
        Bar rightMeter;
        Bar leftGuard;
        Bar rightGuard;
        TextMeshProUGUI leftName;
        TextMeshProUGUI rightName;
        TextMeshProUGUI timer;
        TextMeshProUGUI banner;
        TextMeshProUGUI leftCombo;
        TextMeshProUGUI rightCombo;
        readonly Image[] leftPips = new Image[2];
        readonly Image[] rightPips = new Image[2];
        readonly string[] comboStrings = new string[40];
        float bannerTimer;
        float leftComboTimer;
        float rightComboTimer;

        public void Build(Transform canvas)
        {
            RectTransform root = (RectTransform)transform;
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            leftHealth = MakeBar(root, "LeftHealth", 0.03f, 0.938f, 0.44f, 0.962f, HealthColor, true);
            rightHealth = MakeBar(root, "RightHealth", 0.56f, 0.938f, 0.97f, 0.962f, HealthColor, false);
            leftMeter = MakeBar(root, "LeftVenom", 0.03f, 0.924f, 0.3f, 0.934f, MeterColor, false);
            rightMeter = MakeBar(root, "RightVenom", 0.7f, 0.924f, 0.97f, 0.934f, MeterColor, true);
            leftGuard = MakeBar(root, "LeftGuard", 0.03f, 0.912f, 0.22f, 0.92f, GuardColor, false);
            rightGuard = MakeBar(root, "RightGuard", 0.78f, 0.912f, 0.97f, 0.92f, GuardColor, true);

            leftName = UIFactory.Label("LeftName", root, "", 30f, Color.white, 0.03f, 0.964f, 0.44f, 0.985f, TextAlignmentOptions.Left);
            rightName = UIFactory.Label("RightName", root, "", 30f, Color.white, 0.56f, 0.964f, 0.97f, 0.985f, TextAlignmentOptions.Right);
            timer = UIFactory.Label("Timer", root, "60", 60f, Color.white, 0.45f, 0.936f, 0.55f, 0.985f, TextAlignmentOptions.Center);

            for (int i = 0; i < 2; i++)
            {
                leftPips[i] = UIFactory.Panel("LeftPip" + i, root, PipOff, 0.39f - i * 0.03f, 0.912f, 0.41f - i * 0.03f, 0.924f, false);
                rightPips[i] = UIFactory.Panel("RightPip" + i, root, PipOff, 0.59f + i * 0.03f, 0.912f, 0.61f + i * 0.03f, 0.924f, false);
            }

            banner = UIFactory.Label("Banner", root, "", 120f, Color.white, 0.08f, 0.7f, 0.92f, 0.8f, TextAlignmentOptions.Center);
            leftCombo = UIFactory.Label("LeftCombo", root, "", 48f, new Color(1f, 0.9f, 0.4f), 0.03f, 0.85f, 0.45f, 0.895f, TextAlignmentOptions.Left);
            rightCombo = UIFactory.Label("RightCombo", root, "", 48f, new Color(1f, 0.6f, 0.5f), 0.55f, 0.85f, 0.97f, 0.895f, TextAlignmentOptions.Right);

            for (int i = 0; i < comboStrings.Length; i++) comboStrings[i] = i + " HIT COMBO";
        }

        Bar MakeBar(Transform root, string barName, float minX, float minY, float maxX, float maxY, Color color, bool fillFromRight)
        {
            Image back = UIFactory.Panel(barName, root, BarBack, minX, minY, maxX, maxY, false);
            Image fill = UIFactory.Panel("Fill", back.transform, color, 0f, 0f, 1f, 1f, false);
            Bar bar = new Bar();
            bar.Fill = fill.rectTransform;
            bar.FillImage = fill;
            // fillFromRight keeps the remaining amount anchored to the bar's right end.
            bar.FromRight = fillFromRight;
            return bar;
        }

        public void Bind(Fighter leftFighter, Fighter rightFighter)
        {
            left = leftFighter;
            right = rightFighter;
            leftName.text = leftFighter.Data.displayName;
            rightName.text = rightFighter.Data.displayName + " (CPU)";
            leftCombo.text = "";
            rightCombo.text = "";
        }

        public void SetTimer(int seconds)
        {
            timer.text = NumberStrings.Get(seconds);
        }

        public void SetRoundWins(int leftWins, int rightWins)
        {
            for (int i = 0; i < 2; i++)
            {
                leftPips[i].color = i < leftWins ? PipOn : PipOff;
                rightPips[i].color = i < rightWins ? PipOn : PipOff;
            }
        }

        public void ShowBanner(string text, float seconds)
        {
            banner.text = text;
            bannerTimer = seconds;
        }

        public void ShowCombo(bool leftSide, int hits)
        {
            string text = comboStrings[Mathf.Clamp(hits, 0, comboStrings.Length - 1)];
            if (leftSide)
            {
                leftCombo.text = text;
                leftComboTimer = 1.2f;
            }
            else
            {
                rightCombo.text = text;
                rightComboTimer = 1.2f;
            }
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (bannerTimer > 0f)
            {
                bannerTimer -= dt;
                if (bannerTimer <= 0f) banner.text = "";
            }
            if (leftComboTimer > 0f)
            {
                leftComboTimer -= dt;
                if (leftComboTimer <= 0f) leftCombo.text = "";
            }
            if (rightComboTimer > 0f)
            {
                rightComboTimer -= dt;
                if (rightComboTimer <= 0f) rightCombo.text = "";
            }

            if (left == null || right == null) return;
            Refresh(left, leftHealth, leftMeter, leftGuard);
            Refresh(right, rightHealth, rightMeter, rightGuard);
        }

        static void Refresh(Fighter fighter, Bar health, Bar meter, Bar guard)
        {
            float healthFraction = (float)fighter.Health / fighter.Data.maxHealth;
            health.Set(healthFraction);
            health.FillImage.color = healthFraction < 0.25f ? HealthLowColor : HealthColor;
            meter.Set((float)fighter.Meter / Fighter.MaxMeter);
            meter.FillImage.color = fighter.Meter >= Fighter.MaxMeter ? MeterFullColor : MeterColor;
            guard.Set(fighter.Guard / Fighter.MaxGuard);
        }
    }
}
