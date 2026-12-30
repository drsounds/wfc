namespace DrSounds.WFC
{
    /// <summary>
    /// The curve of a transition from the moment it starts, like the MFC <c>CCustomInterpolator</c> class. Return one
    /// from <see cref="WFCBaseTransition.CreateInterpolator"/> to define your own transition.
    /// </summary>
    public abstract class WFCInterpolator
    {
        /// <summary>Gets the length of the transition in seconds.</summary>
        public abstract double Duration { get; }

        /// <summary>Calculates the value, like <c>CCustomInterpolator::InterpolateValue</c>.</summary>
        /// <param name="time">
        /// The seconds since the start, from 0 to <see cref="Duration"/>. The value at the end stays after the transition.
        /// </param>
        /// <returns>The value of the variable.</returns>
        public abstract double GetValue(double time);

        /// <summary>Calculates the velocity, like <c>CCustomInterpolator::InterpolateVelocity</c>.</summary>
        /// <param name="time">The seconds since the start, from 0 to <see cref="Duration"/>.</param>
        /// <returns>The change of the value per second. The next transition of the variable can start with it.</returns>
        public abstract double GetVelocity(double time);
    }

    /// <summary>A curve of polynomials of at most the third degree.</summary>
    internal sealed class WFCPolynomialInterpolator : WFCInterpolator
    {
        /// <summary>A part that starts at a time with a value, a velocity, an acceleration, and a change of acceleration.</summary>
        internal readonly record struct Part(double Start, double Value, double Velocity, double Acceleration = 0, double Jerk = 0)
        {
            public double ValueAt(double time)
            {
                double t = time - Start;
                return Value + t * (Velocity + t * (Acceleration / 2 + t * Jerk / 6));
            }

            public double VelocityAt(double time)
            {
                double t = time - Start;
                return Velocity + t * (Acceleration + t * Jerk / 2);
            }

            /// <summary>Continues at a time with the value and velocity of this part.</summary>
            public Part Then(double start, double acceleration) => new(start, ValueAt(start), VelocityAt(start), acceleration);
        }

        private readonly Part[] parts;
        private readonly double finalValue;

        public WFCPolynomialInterpolator(double duration, double finalValue, params Part[] parts)
        {
            Duration = duration;
            this.finalValue = finalValue;
            this.parts = parts;
        }

        /// <summary>Keeps a value.</summary>
        public static WFCPolynomialInterpolator Constant(double duration, double value) =>
            new(duration, value, new Part(0, value, 0));

        public static WFCPolynomialInterpolator Linear(double duration, double initialValue, double finalValue) =>
            duration <= 0 ? Constant(0, finalValue)
                : new(duration, finalValue, new Part(0, initialValue, (finalValue - initialValue) / duration));

        public static WFCPolynomialInterpolator Cubic(double duration, double initialValue, double initialVelocity,
            double finalValue, double finalVelocity)
        {
            if (duration <= 0)
                return Constant(0, finalValue);
            double slope = (finalValue - initialValue) / duration;
            return new WFCPolynomialInterpolator(duration, finalValue, new Part(0, initialValue, initialVelocity,
                (6 * slope - 4 * initialVelocity - 2 * finalVelocity) / duration,
                6 * (initialVelocity + finalVelocity - 2 * slope) / (duration * duration)));
        }

        /// <summary>Whether the velocity is 0 at the end, even if the last part still moves.</summary>
        public bool StopsAtEnd { get; init; }

        public override double Duration { get; }

        public override double GetValue(double time) => time >= Duration ? finalValue : PartAt(time).ValueAt(time);

        public override double GetVelocity(double time) =>
            StopsAtEnd && time >= Duration ? 0 : PartAt(time).VelocityAt(time);

        private Part PartAt(double time)
        {
            int index = parts.Length - 1;
            while (index > 0 && time < parts[index].Start)
                index--;
            return parts[index];
        }
    }

    /// <summary>A sine wave.</summary>
    internal sealed class WFCSineInterpolator(double duration, double center, double amplitude, double period, double phase)
        : WFCInterpolator
    {
        private readonly double frequency = 2 * Math.PI / period;

        public override double Duration => duration;

        public override double GetValue(double time) =>
            center + amplitude * Math.Sin(phase + frequency * Math.Min(time, duration));

        public override double GetVelocity(double time) => amplitude * frequency * Math.Cos(phase + frequency * time);
    }

    /// <summary>A value that changes at once after a delay.</summary>
    internal sealed class WFCDiscreteInterpolator(double delay, double duration, double initialValue, double finalValue)
        : WFCInterpolator
    {
        public override double Duration => duration;

        public override double GetValue(double time) => time >= delay ? finalValue : initialValue;

        public override double GetVelocity(double time) => 0;
    }
}
