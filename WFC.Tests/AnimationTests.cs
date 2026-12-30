using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests animations against values that were measured with MFC.</summary>
    [STATestClass]
    public class AnimationTests
    {
        private sealed class Controller : WFCAnimationController
        {
            public double Time { get; set; } = 100;
            public List<string> Log { get; } = new();
            public Action<WFCStoryboardStatus>? StatusChanged { get; set; }

            public override double GetTime() => Time;

            public void Update(double time)
            {
                Time = 100 + time;
                UpdateAnimationManager();
            }

            protected override void OnBeforeAnimationStart(WFCAnimationGroup group) => Log.Add($"before {group.GroupId}");

            protected override void OnStoryboardStatusChanged(WFCAnimationGroup group, WFCStoryboardStatus newStatus,
                WFCStoryboardStatus previousStatus)
            {
                Log.Add($"{previousStatus}-{newStatus}");
                StatusChanged?.Invoke(newStatus);
            }

            protected override void OnAnimationManagerStatusChanged(bool isBusy)
            {
                base.OnAnimationManagerStatusChanged(isBusy);
                Log.Add(isBusy ? "busy" : "ready");
            }

            protected override void OnAnimationValueChanged(WFCAnimationGroup group, WFCAnimation animation,
                WFCAnimationVariable variable, double newValue, double previousValue) =>
                Log.Add(FormattableString.Invariant($"{previousValue}>{newValue}"));
        }

        private readonly Controller controller = new();
        private readonly WFCAnimationValue v = new(0, 1, 1);
        private readonly WFCAnimationValue w = new(0, 1, 2);

        [TestInitialize]
        public void Initialize()
        {
            controller.AddAnimationObject(v);
            controller.AddAnimationObject(w);
        }

        private static WFCBaseTransition Parse(string text)
        {
            string[] parts = text.TrimEnd(')').Split('(');
            string[] arguments = parts[1].Split(',');
            double[] n = arguments.Where(item => item is not ("inc" or "dec"))
                .Select(item => double.Parse(item, CultureInfo.InvariantCulture)).ToArray();
            return parts[0] switch
            {
                "accdec" when n.Length == 2 => new WFCAccelerateDecelerateTransition(n[0], n[1]),
                "accdec" => new WFCAccelerateDecelerateTransition(n[0], n[1], n[2], n[3]),
                "constant" => new WFCConstantTransition(n[0]),
                "cubic" => new WFCCubicTransition(n[0], n[1], n[2]),
                "discrete" => new WFCDiscreteTransition(n[0], n[1], n[2]),
                "instant" => new WFCInstantaneousTransition(n[0]),
                "linear" => new WFCLinearTransition(n[0], n[1]),
                "speed" => new WFCLinearTransitionFromSpeed(n[0], n[1]),
                "parabolic" => new WFCParabolicTransitionFromAcceleration(n[0], n[1], n[2]),
                "reversal" => new WFCReversalTransition(n[0]),
                "sinrange" => new WFCSinusoidalTransitionFromRange(n[0], n[1], n[2], n[3],
                    arguments[^1] == "dec" ? WFCAnimationSlope.Decreasing : WFCAnimationSlope.Increasing),
                "sinvel" => new WFCSinusoidalTransitionFromVelocity(n[0], n[1]),
                "smooth" => new WFCSmoothStopTransition(n[0], n[1]),
                _ => throw new ArgumentException(text)
            };
        }

        public static IEnumerable<object[]> Curves()
        {
            using Stream stream = typeof(AnimationTests).Assembly.GetManifestResourceStream("MfcAnimationCurves.txt")!;
            using StreamReader reader = new(stream);
            while (reader.ReadLine() is { } line)
            {
                if (line.Split(' ') is [not "#", _, _] fields)
                    yield return fields;
            }
        }

        [TestMethod]
        [DynamicData(nameof(Curves))]
        public void TransitionsMoveAsInMfc(string transitions, string initialVelocity, string values)
        {
            double velocity = double.Parse(initialVelocity, CultureInfo.InvariantCulture);
            double[] expected = values.Split(',').Select(item => double.Parse(item, CultureInfo.InvariantCulture)).ToArray();
            v.DefaultValue = 10 - velocity;
            double start = velocity == 0 ? 0 : 1;
            if (velocity != 0)
                v.AddTransition(new WFCLinearTransition(1, 10));
            foreach (string transition in transitions.Split('+'))
                v.AddTransition(Parse(transition));
            Assert.IsTrue(controller.AnimateGroup(1));
            for (int i = 0; i < expected.Length; i++)
            {
                controller.Update(start + i * SampleInterval);
                Assert.AreEqual(expected[i], v.Value, 0.0002, $"{transitions} after {i * SampleInterval} s");
            }
        }

        private const double SampleInterval = 0.125;

        private void AssertValues(double start, double step, WFCAnimationValue value, params double[] expected)
        {
            for (int i = 0; i < expected.Length; i++)
            {
                controller.Update(start + i * step);
                Assert.AreEqual(expected[i], value.Value, 0.0002, $"after {start + i * step} s");
            }
        }

        [TestMethod]
        public void TransitionsRunBetweenKeyframes()
        {
            WFCBaseKeyFrame start = WFCAnimationController.GetKeyframeStoryboardStart();
            WFCLinearTransition first = new(1, 100);
            WFCLinearTransition second = new(5, 10);
            v.AddTransition(first);
            w.AddTransition(second);
            second.SetKeyframes(start, controller.CreateKeyframe(1, first));
            controller.AnimateGroup(1);
            AssertValues(0, 0.25, w, 0, 2.5, 5, 7.5, 10, 10);

            // From the end of a transition, for half a second.
            w.DefaultValue = 0;
            WFCKeyFrame end = controller.CreateKeyframe(1, first);
            second.SetKeyframes(end, controller.CreateKeyframe(1, end, 0.5));
            w.AddTransition(second);
            v.AddTransition(first);
            controller.AnimateGroup(1);
            AssertValues(1.25, 0.25, w, 0, 0, 0, 0, 0, 5, 10, 10);
        }

        [TestMethod]
        public void TransitionWithKeyframeInterruptsThePreviousOne()
        {
            WFCLinearTransition first = new(1, 100);
            WFCLinearTransition late = new(5, 10);
            v.AddTransition(first);
            w.AddTransition(late);
            w.AddTransition(new WFCLinearTransition(2, 40));
            late.SetKeyframes(new WFCKeyFrame(first));
            controller.AnimateGroup(1);
            AssertValues(0, 0.5, w, 0, 10, 20, 19, 18, 17, 16);
        }

        [TestMethod]
        public void TransitionsFitBetweenKeyframes()
        {
            WFCBaseKeyFrame start = WFCAnimationController.GetKeyframeStoryboardStart();
            // Measured with MFC between 0.5 and 1.5 seconds, after a linear transition from 0 to 10 in 0.5 seconds.
            (string Transition, double[] Expected)[] cases =
            [
                ("linear(5,50)", [10, 15, 20, 25, 30, 35, 40, 45, 50, 50]),
                ("accdec(5,50)", [10, 13.7036, 19.6857, 26.2131, 32.7404, 39.2677, 45.1856, 48.7964, 50, 50]),
                ("constant(5)", [10, 10, 10, 10, 10, 10, 10, 10, 10, 10]),
                ("cubic(5,50,0)", [10, 13.6328, 19.0625, 25.5859, 32.5, 39.1016, 44.6875, 48.5547, 50, 50]),
                ("discrete(2,50,3)", [10, 10, 10, 10, 50, 50, 50, 50, 50, 50]),
                ("instant(50)", [50, 50, 50, 50, 50, 50, 50, 50, 50, 50]),
                ("reversal(5)", [10, 12.1875, 13.75, 14.6875, 15, 14.6875, 13.75, 12.1875, 10, 10]),
                ("sinrange(5,0,100,2,inc)", [10, 24.5253, 42.9289, 62.409, 80, 93.0237, 99.4975, 98.4357, 90, 90]),
                ("sinvel(5,2)", [10, 12.4362, 14.5016, 15.8816, 16.3662, 15.8816, 14.5016, 12.4362, 10, 10])
            ];
            double time = 0;
            foreach ((string text, double[] expected) in cases)
            {
                v.DefaultValue = 0;
                WFCBaseTransition transition = Parse(text);
                v.AddTransition(new WFCLinearTransition(0.5, 10));
                v.AddTransition(transition);
                transition.SetKeyframes(new WFCKeyFrame(start, 0.5), new WFCKeyFrame(start, 1.5));
                controller.AnimateGroup(1);
                AssertValues(time + 0.5, 0.125, v, expected);
                time += 10;
                controller.Update(time);
            }
        }

        [TestMethod]
        public void NewAnimationTakesOverWithTheVelocity()
        {
            v.AddTransition(new WFCLinearTransition(1, 100));
            w.AddTransition(new WFCLinearTransition(2, 100));
            controller.AnimateGroup(1);
            controller.Update(0.5);
            v.AddTransition(new WFCCubicTransition(1, 0, 0));
            controller.AnimateGroup(1);
            AssertValues(0.5, 0.125, v, 50, 57.4219, 56.25, 48.8281, 37.5, 24.6094, 12.5, 3.5156, 0, 0);
            Assert.AreEqual(81.25, w.Value, 1e-6);
            Assert.IsTrue(controller.IsAnimationInProgress);
            controller.Update(2);
            Assert.IsFalse(controller.IsAnimationInProgress);

            // A finished animation has no velocity.
            v.DefaultValue = 100;
            v.AddTransition(new WFCCubicTransition(1, 0, 0));
            controller.AnimateGroup(1);
            AssertValues(2, 0.125, v, 100, 95.7031, 84.375);
        }

        [TestMethod]
        public void ScheduledAnimationWaitsForItsTime()
        {
            v.AddTransition(new WFCLinearTransition(1, 100));
            controller.AnimateGroup(1);
            controller.Update(0.5);
            Assert.IsFalse(controller.ScheduleGroup(1));
            v.AddTransition(new WFCCubicTransition(1, 0, 0));
            Assert.IsTrue(controller.AnimateGroup(1, false));
            Assert.IsTrue(controller.ScheduleGroup(1, controller.GetTime() + 0.25));
            AssertValues(0.5, 0.125, v, 50, 62.5, 75, 81.3477, 77.3438, 65.918, 50);
            Assert.IsFalse(controller.AnimateGroup(9));
        }

        [TestMethod]
        public void ReportsEvents()
        {
            v.AddTransition(new WFCLinearTransition(1, 4));
            controller.AnimateGroup(1);
            Assert.AreEqual(0, v.Variable.Transitions.Count);
            controller.Update(0);
            controller.Update(0.125);
            Assert.AreEqual(1, v.Variable.IntegerValue);
            bool restarted = false;
            controller.StatusChanged = status =>
            {
                if (status != WFCStoryboardStatus.Finished || restarted)
                    return;
                restarted = true;
                Assert.AreEqual(4, v.Value);
                v.AddTransition(new WFCLinearTransition(1, 0));
                controller.AnimateGroup(1);
            };
            controller.Update(1);
            controller.Update(1.5);
            Assert.AreEqual(2, v.Value, 1e-6);
            controller.AbandonAllStoryboards();
            controller.Update(1.75);
            Assert.AreEqual(2, v.Value, 1e-6);
            CollectionAssert.AreEqual(new[]
            {
                "before 1", "Building-Scheduled", "busy", "Scheduled-Playing", "0>0.5", "0.5>4", "Playing-Finished",
                "before 1", "Building-Scheduled", "Scheduled-Playing", "4>2", "Playing-Cancelled", "ready"
            }, controller.Log);
        }

        [TestMethod]
        public void TruncatedAnimationIsReported()
        {
            v.AddTransition(new WFCLinearTransition(1, 100));
            controller.AnimateGroup(1);
            controller.Update(0.5);
            v.AddTransition(new WFCLinearTransition(1, 0));
            controller.AnimateGroup(1);
            controller.Update(0.6);
            CollectionAssert.Contains(controller.Log, "Playing-Truncated");
        }

        [TestMethod]
        public void SettingTheDefaultValueStopsTheVariableButNotTheGroup()
        {
            v.AddTransition(new WFCLinearTransition(1, 8));
            controller.AnimateGroup(1);
            controller.Update(0.5);
            v.DefaultValue = 20;
            controller.Update(0.6);
            Assert.AreEqual(20, v.Value);
            Assert.IsTrue(controller.IsAnimationInProgress);
            controller.Update(1);
            Assert.IsFalse(controller.IsAnimationInProgress);
        }

        [TestMethod]
        public void RoundsAsMfc()
        {
            Assert.AreEqual(1, WFCAnimationVariable.Round(0.5));
            Assert.AreEqual(3, WFCAnimationVariable.Round(2.5));
            Assert.AreEqual(0, WFCAnimationVariable.Round(-0.5));
            Assert.AreEqual(-2, WFCAnimationVariable.Round(-2.5));
        }

        [TestMethod]
        public void AnimatesRectanglesColorsPointsAndSizes()
        {
            WFCAnimationRect rect = new(new Rectangle(0, 0, 10, 20), 2);
            WFCAnimationColor color = new(Color.White, 2);
            WFCAnimationPoint point = new(new Point(1, 2), 2);
            WFCAnimationSize size = new(new Size(3, 4), 2);
            foreach (WFCAnimation animation in new WFCAnimation[] { rect, color, point, size })
                controller.AddAnimationObject(animation);
            Assert.AreEqual(4, controller.FindAnimationGroup(2)!.Objects.Count);
            WFCLinearTransition To(double value) => new(1, value);
            rect.AddTransition(To(100), To(50), To(200), To(80));
            color.AddTransition(To(0), null, To(-400));
            point.AddTransition(To(11), To(22));
            size.AddTransition(null, To(14));
            controller.AnimateGroup(2);
            controller.Update(0.5);
            Assert.AreEqual(Rectangle.FromLTRB(50, 25, 105, 50), rect.Value);
            rect.FixedSize = true;
            Assert.AreEqual(new Rectangle(50, 25, 10, 20), rect.Value);
            Assert.AreEqual(Color.FromArgb(128, 255, 0), color.Value);
            Assert.AreEqual(new Point(6, 12), point.Value);
            Assert.AreEqual(new Size(3, 9), size.Value);
        }

        [TestMethod]
        public void MovesObjectsBetweenGroups()
        {
            v.SetID(7, 3);
            Assert.AreSame(v, controller.FindAnimationGroup(3)!.Objects.Single());
            Assert.AreSame(w, controller.FindAnimationGroup(1)!.Objects.Single());
            controller.RemoveAnimationGroup(3);
            Assert.IsNull(v.Controller);
            Assert.IsNull(controller.FindAnimationGroup(3));
            Assert.ThrowsExactly<InvalidOperationException>(() => new WFCAnimationController().AddAnimationObject(w));
        }

        [TestMethod]
        public void ReportsMistakes()
        {
            WFCLinearTransition a = new(1, 1);
            WFCLinearTransition b = new(1, 1);
            v.AddTransition(a);
            Assert.ThrowsExactly<InvalidOperationException>(() => w.AddTransition(a));
            a.SetKeyframes(new WFCKeyFrame(b));
            Assert.ThrowsExactly<InvalidOperationException>(() => controller.AnimateGroup(1));
            w.AddTransition(b);
            b.SetKeyframes(new WFCKeyFrame(a));
            Assert.ThrowsExactly<InvalidOperationException>(() => controller.AnimateGroup(1));
            Assert.IsFalse(controller.IsAnimationInProgress);
            Assert.ThrowsExactly<ArgumentNullException>(() => a.SetKeyframes(null, new WFCKeyFrame(b)));
            Assert.ThrowsExactly<ArgumentException>(() => controller.CreateKeyframe(9, a));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new WFCLinearTransitionFromSpeed(0, 1));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new WFCLinearTransition(-1, 1));
        }

        [TestMethod]
        public void TimerRunsTheAnimation()
        {
            using WFCAnimationController real = new();
            using Form form = new();
            using WFCView view = new() { Dock = DockStyle.Fill };
            int redraws = 0;
            view.Invalidated += (_, _) => redraws++;
            form.Controls.Add(view);
            form.Show();
            Application.DoEvents();
            redraws = 0;
            WFCAnimationValue value = new();
            real.SetRelatedWnd(view);
            real.EnableAnimationTimerEventHandler();
            real.AddAnimationObject(value);
            value.AddTransition(new WFCLinearTransition(0.3, 100));
            real.AnimateGroup(0);
            DateTime end = DateTime.UtcNow.AddSeconds(10);
            while (real.IsAnimationInProgress && DateTime.UtcNow < end)
            {
                Application.DoEvents();
                Thread.Sleep(5);
            }
            Application.DoEvents();
            Assert.AreEqual(100, value.Value);
            Assert.IsTrue(redraws > 1, $"{redraws} redraws");
        }
    }
}
