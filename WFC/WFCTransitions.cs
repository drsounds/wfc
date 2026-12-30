using static DrSounds.WFC.WFCPolynomialInterpolator;

namespace DrSounds.WFC
{
    /// <summary>The direction in which a sine wave starts, like <c>UI_ANIMATION_SLOPE</c>.</summary>
    public enum WFCAnimationSlope
    {
        /// <summary>The value increases first.</summary>
        Increasing = 0,

        /// <summary>The value decreases first.</summary>
        Decreasing = 1
    }

    /// <summary>
    /// Speeds up, moves steadily, and slows down until it stops, like the MFC <c>CAccelerateDecelerateTransition</c> class.
    /// </summary>
    public sealed class WFCAccelerateDecelerateTransition : WFCBaseTransition
    {
        private readonly double duration;
        private readonly double finalValue;
        private readonly double accelerationRatio;
        private readonly double decelerationRatio;

        /// <summary>Initializes the transition.</summary>
        /// <param name="duration">The duration in seconds. It is shorter if the variable already moves faster to its goal.</param>
        /// <param name="finalValue">The value at the end.</param>
        /// <param name="accelerationRatio">The part of the time to speed up, from 0 to 1.</param>
        /// <param name="decelerationRatio">The part of the time to slow down. The sum of both is at most 1.</param>
        public WFCAccelerateDecelerateTransition(double duration, double finalValue, double accelerationRatio = 0.3,
            double decelerationRatio = 0.3)
        {
            this.duration = CheckDuration(duration);
            this.finalValue = CheckFinite(finalValue, nameof(finalValue));
            ArgumentOutOfRangeException.ThrowIfNegative(accelerationRatio);
            ArgumentOutOfRangeException.ThrowIfNegative(decelerationRatio);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(accelerationRatio + decelerationRatio, 1 + 1e-9, nameof(decelerationRatio));
            this.accelerationRatio = accelerationRatio;
            this.decelerationRatio = decelerationRatio;
        }

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration)
        {
            double total = duration ?? this.duration;
            if (total <= 0)
                return Constant(0, finalValue);

            // Everything is calculated in the direction of the final value.
            double direction = finalValue >= initialValue ? 1 : -1;
            double distance = Math.Abs(finalValue - initialValue);
            double velocity = initialVelocity * direction;
            // The distance at the highest speed is this part of the time from standing still to the end.
            double cruise = 1 - (accelerationRatio + decelerationRatio) / 2;

            if (accelerationRatio == 0)
                return Create(total, distance / (total * cruise), decelerationRatio * total);
            if (distance == 0 && velocity == 0)
                return Constant(total, finalValue);

            // The ratios count from the moment when the velocity is zero. That is after the start if the variable moves
            // away from the final value, and before the start if it already moves towards it. The acceleration a follows from
            // acceleration ratio * cruise * (a * total + velocity)^2 = a * distance + velocity^2 / 2.
            double k = accelerationRatio * cruise;
            double b = 2 * k * total * velocity - distance;
            double c = velocity * velocity * (k - 0.5);
            double acceleration = (-b + Math.Sqrt(Math.Max(0, b * b - 4 * k * total * total * c))) / (2 * k * total * total);
            double standstill = acceleration > 0 ? -velocity / acceleration : 0;
            double accelerating = accelerationRatio * (total - standstill);
            if (velocity > 0 && velocity >= acceleration * accelerating)
            {
                // Already too fast: keep the speed, and arrive earlier.
                double ratio = accelerationRatio < 1 ? Math.Min(1, decelerationRatio / (1 - accelerationRatio)) : 0;
                double time = distance / (velocity * (1 - ratio / 2));
                return Create(time, velocity, ratio * time);
            }

            Part first = new(0, initialValue, initialVelocity, acceleration * direction);
            Part second = first.Then(standstill + accelerating, 0);
            double decelerating = decelerationRatio * (total - standstill);
            return decelerating <= 0
                ? new WFCPolynomialInterpolator(total, finalValue, first, second) { StopsAtEnd = true }
                : new WFCPolynomialInterpolator(total, finalValue, first, second,
                    second.Then(total - decelerating, -second.Velocity / decelerating));

            // Moves at a steady speed, and slows down at the end.
            WFCInterpolator Create(double time, double speed, double decelerating)
            {
                if (time <= 0)
                    return Constant(0, finalValue);
                Part steady = new(0, initialValue, speed * direction);
                return decelerating <= 0
                    ? new WFCPolynomialInterpolator(time, finalValue, steady) { StopsAtEnd = true }
                    : new WFCPolynomialInterpolator(time, finalValue, steady,
                        steady.Then(time - decelerating, -speed * direction / decelerating));
            }
        }
    }

    /// <summary>Keeps the value for a time, like the MFC <c>CConstantTransition</c> class.</summary>
    /// <param name="duration">The duration in seconds.</param>
    public sealed class WFCConstantTransition(double duration) : WFCBaseTransition
    {
        private readonly double duration = CheckDuration(duration);

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration) =>
            Constant(duration ?? this.duration, initialValue);
    }

    /// <summary>
    /// Moves from the current velocity to a final velocity along a cubic curve, like the MFC <c>CCubicTransition</c> class.
    /// </summary>
    /// <param name="duration">The duration in seconds.</param>
    /// <param name="finalValue">The value at the end.</param>
    /// <param name="finalVelocity">The velocity at the end, for the next transition of the variable.</param>
    public sealed class WFCCubicTransition(double duration, double finalValue, double finalVelocity) : WFCBaseTransition
    {
        private readonly double duration = CheckDuration(duration);
        private readonly double finalValue = CheckFinite(finalValue, nameof(finalValue));
        private readonly double finalVelocity = CheckFinite(finalVelocity, nameof(finalVelocity));

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration) =>
            Cubic(duration ?? this.duration, initialValue, initialVelocity, finalValue, finalVelocity);
    }

    /// <summary>Changes the value at once after a delay, like the MFC <c>CDiscreteTransition</c> class.</summary>
    /// <param name="delay">The seconds before the change.</param>
    /// <param name="finalValue">The value after the delay.</param>
    /// <param name="hold">The seconds before the next transition of the variable.</param>
    public sealed class WFCDiscreteTransition(double delay, double finalValue, double hold) : WFCBaseTransition
    {
        private readonly double delay = CheckDuration(delay);
        private readonly double finalValue = CheckFinite(finalValue, nameof(finalValue));
        private readonly double hold = CheckDuration(hold);

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration)
        {
            double own = delay + hold;
            double total = duration ?? own;
            return new WFCDiscreteInterpolator(own > 0 ? delay * total / own : 0, total, initialValue, finalValue);
        }
    }

    /// <summary>Changes the value at once, like the MFC <c>CInstantaneousTransition</c> class.</summary>
    /// <param name="finalValue">The new value.</param>
    public sealed class WFCInstantaneousTransition(double finalValue) : WFCBaseTransition
    {
        private readonly double finalValue = CheckFinite(finalValue, nameof(finalValue));

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration) =>
            Constant(duration ?? 0, finalValue);
    }

    /// <summary>Moves at a steady speed for a time, like the MFC <c>CLinearTransition</c> class.</summary>
    /// <param name="duration">The duration in seconds.</param>
    /// <param name="finalValue">The value at the end.</param>
    public sealed class WFCLinearTransition(double duration, double finalValue) : WFCBaseTransition
    {
        private readonly double duration = CheckDuration(duration);
        private readonly double finalValue = CheckFinite(finalValue, nameof(finalValue));

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration) =>
            Linear(duration ?? this.duration, initialValue, finalValue);
    }

    /// <summary>Moves with a given speed, like the MFC <c>CLinearTransitionFromSpeed</c> class.</summary>
    /// <param name="speed">The change per second, which is greater than 0 in both directions.</param>
    /// <param name="finalValue">The value at the end.</param>
    public sealed class WFCLinearTransitionFromSpeed(double speed, double finalValue) : WFCBaseTransition
    {
        private readonly double speed = CheckPositive(speed, nameof(speed));
        private readonly double finalValue = CheckFinite(finalValue, nameof(finalValue));

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration) =>
            Linear(duration ?? Math.Abs(finalValue - initialValue) / speed, initialValue, finalValue);
    }

    /// <summary>
    /// Moves with a given acceleration and deceleration, like the MFC <c>CParabolicTransitionFromAcceleration</c> class.
    /// </summary>
    /// <param name="finalValue">The value at the end.</param>
    /// <param name="finalVelocity">The velocity at the end. The variable passes the final value and returns if that is needed.</param>
    /// <param name="acceleration">The change of the velocity per second, which is not 0. Its sign has no effect.</param>
    public sealed class WFCParabolicTransitionFromAcceleration(double finalValue, double finalVelocity, double acceleration)
        : WFCBaseTransition
    {
        private readonly double finalValue = CheckFinite(finalValue, nameof(finalValue));
        private readonly double finalVelocity = CheckFinite(finalVelocity, nameof(finalVelocity));
        private readonly double acceleration = CheckPositive(Math.Abs(acceleration), nameof(acceleration));

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration)
        {
            if (duration is { } between)
                return Cubic(between, initialValue, initialVelocity, finalValue, finalVelocity);

            // Accelerate in one direction, and then in the other. As in MFC, upwards comes first if both are possible.
            double best = double.PositiveInfinity;
            double change = 0;
            double signed = 0;
            foreach (double sign in new[] { 1.0, -1.0 })
            {
                double start = sign * initialVelocity;
                double end = sign * finalVelocity;
                double square = (start * start + end * end) / 2 + sign * acceleration * (finalValue - initialValue);
                double root = Math.Sqrt(Math.Max(0, square));
                double tolerance = 1e-9 * (1 + root);
                foreach (double peak in new[] { root, -root })
                {
                    double time = (2 * peak - start - end) / acceleration;
                    if (square < -tolerance || peak < Math.Max(start, end) - tolerance || time >= best)
                        continue;
                    best = time;
                    change = Math.Max(0, (peak - start) / acceleration);
                    signed = sign * acceleration;
                }
                if (double.IsFinite(best))
                    break;
            }

            if (!(best > 0) || double.IsInfinity(best))
                return Constant(0, finalValue);
            Part first = new(0, initialValue, initialVelocity, signed);
            return new WFCPolynomialInterpolator(best, finalValue, first, first.Then(change, -signed));
        }
    }

    /// <summary>
    /// Slows down, turns, and is back at the same value with the opposite velocity, like the MFC <c>CReversalTransition</c> class.
    /// </summary>
    /// <param name="duration">The duration in seconds.</param>
    public sealed class WFCReversalTransition(double duration) : WFCBaseTransition
    {
        private readonly double duration = CheckDuration(duration);

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration) =>
            Cubic(duration ?? this.duration, initialValue, initialVelocity, initialValue, -initialVelocity);
    }

    /// <summary>
    /// Swings between two values as a sine wave, like the MFC <c>CSinusoidalTransitionFromRange</c> class.
    /// </summary>
    /// <param name="duration">The duration in seconds.</param>
    /// <param name="minimumValue">The lowest value. A variable outside the range moves into it at once.</param>
    /// <param name="maximumValue">The highest value.</param>
    /// <param name="period">The seconds of one wave.</param>
    /// <param name="slope">Whether the value increases or decreases first.</param>
    public sealed class WFCSinusoidalTransitionFromRange(double duration, double minimumValue, double maximumValue,
        double period, WFCAnimationSlope slope) : WFCBaseTransition
    {
        private readonly double duration = CheckDuration(duration);
        private readonly double period = CheckPositive(period, nameof(period));
        private readonly double center = CheckFinite((minimumValue + maximumValue) / 2, nameof(maximumValue));
        private readonly double amplitude = Math.Abs(maximumValue - minimumValue) / 2;

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration)
        {
            double phase = amplitude == 0 ? 0 : Math.Asin(Math.Clamp((initialValue - center) / amplitude, -1, 1));
            return new WFCSineInterpolator(duration ?? this.duration, center, amplitude, period,
                slope == WFCAnimationSlope.Decreasing ? Math.PI - phase : phase);
        }
    }

    /// <summary>
    /// Swings around the current value as a sine wave that starts with the current velocity, like the MFC
    /// <c>CSinusoidalTransitionFromVelocity</c> class. A variable that does not move keeps its value.
    /// </summary>
    /// <param name="duration">The duration in seconds.</param>
    /// <param name="period">The seconds of one wave.</param>
    public sealed class WFCSinusoidalTransitionFromVelocity(double duration, double period) : WFCBaseTransition
    {
        private readonly double duration = CheckDuration(duration);
        private readonly double period = CheckPositive(period, nameof(period));

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration) =>
            new WFCSineInterpolator(duration ?? this.duration, initialValue, initialVelocity * period / (2 * Math.PI), period, 0);
    }

    /// <summary>Slows down and stops at the final value, like the MFC <c>CSmoothStopTransition</c> class.</summary>
    /// <param name="maximumDuration">
    /// The duration in seconds. It is shorter if the variable already moves fast enough to its goal.
    /// </param>
    /// <param name="finalValue">The value at the end.</param>
    public sealed class WFCSmoothStopTransition(double maximumDuration, double finalValue) : WFCBaseTransition
    {
        private readonly double maximumDuration = CheckDuration(maximumDuration);
        private readonly double finalValue = CheckFinite(finalValue, nameof(finalValue));

        /// <inheritdoc/>
        protected internal override WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration)
        {
            double distance = finalValue - initialValue;
            double time = duration ?? (distance == 0 ? 0 : maximumDuration);
            // The time of a steady deceleration, for which the cubic curve is a parabola.
            if (duration is null && distance * initialVelocity > 0)
                time = Math.Min(time, 2 * distance / initialVelocity);
            return Cubic(time, initialValue, initialVelocity, finalValue, 0);
        }
    }
}
