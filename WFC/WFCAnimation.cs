namespace DrSounds.WFC
{
    /// <summary>
    /// Something that can be animated, like the MFC <c>CAnimationBaseObject</c> class. Use
    /// <see cref="WFCAnimationValue"/>, <see cref="WFCAnimationPoint"/>, <see cref="WFCAnimationSize"/>,
    /// <see cref="WFCAnimationRect"/>, or <see cref="WFCAnimationColor"/>, or derive a class with other variables.
    /// </summary>
    /// <remarks>
    /// Add it to a <see cref="WFCAnimationController"/>, add transitions, call
    /// <see cref="WFCAnimationController.AnimateGroup"/>, and draw the current value in the view.
    /// </remarks>
    public abstract class WFCAnimation
    {
        /// <summary>Initializes the object.</summary>
        /// <param name="groupId">The group of objects that are animated together.</param>
        /// <param name="objectId">An identifier for the application.</param>
        /// <param name="userData">Data of the application.</param>
        protected WFCAnimation(int groupId, int objectId, object? userData)
        {
            GroupId = groupId;
            ObjectId = objectId;
            UserData = userData;
        }

        /// <summary>Gets the group of objects that are animated together.</summary>
        public int GroupId { get; private set; }

        /// <summary>Gets the identifier for the application.</summary>
        public int ObjectId { get; private set; }

        /// <summary>Gets or sets data of the application.</summary>
        public object? UserData { get; set; }

        /// <summary>Gets the controller that this object was added to, or null.</summary>
        public WFCAnimationController? Controller { get; internal set; }

        /// <summary>Gets the animated numbers. It must always return the same ones.</summary>
        public abstract IReadOnlyList<WFCAnimationVariable> Variables { get; }

        /// <summary>Changes the identifiers, and moves the object to the other group.</summary>
        /// <param name="objectId">An identifier for the application.</param>
        /// <param name="groupId">The group of objects that are animated together.</param>
        public void SetID(int objectId, int groupId = 0)
        {
            ObjectId = objectId;
            if (groupId == GroupId)
                return;
            WFCAnimationController? controller = Controller;
            controller?.Detach(this);
            GroupId = groupId;
            controller?.AddAnimationObject(this);
        }

        /// <summary>Removes the transitions that wait for the next animation. A running animation goes on.</summary>
        public void ClearTransitions()
        {
            foreach (WFCAnimationVariable variable in Variables)
                variable.ClearTransitions();
        }

        /// <summary>Adds one transition for each variable. Null leaves the variable alone.</summary>
        private protected void AddTransitions(params WFCBaseTransition?[] transitions)
        {
            for (int i = 0; i < transitions.Length; i++)
            {
                if (transitions[i] is { } transition)
                    Variables[i].AddTransition(transition);
            }
        }
    }

    /// <summary>An animated number, like the MFC <c>CAnimationValue</c> class.</summary>
    public class WFCAnimationValue : WFCAnimation
    {
        /// <summary>Initializes the number.</summary>
        /// <param name="defaultValue">The value before the first animation.</param>
        /// <param name="groupId">The group of objects that are animated together.</param>
        /// <param name="objectId">An identifier for the application.</param>
        /// <param name="userData">Data of the application.</param>
        public WFCAnimationValue(double defaultValue = 0, int groupId = 0, int objectId = -1, object? userData = null)
            : base(groupId, objectId, userData)
        {
            Variable = new WFCAnimationVariable(defaultValue);
            Variables = [Variable];
        }

        /// <summary>Gets the variable of the number.</summary>
        public WFCAnimationVariable Variable { get; }

        /// <inheritdoc/>
        public sealed override IReadOnlyList<WFCAnimationVariable> Variables { get; }

        /// <summary>Gets the current value.</summary>
        public double Value => Variable.Value;

        /// <summary>Gets or sets the value before the first animation. Setting it also sets <see cref="Value"/>.</summary>
        public double DefaultValue
        {
            get => Variable.DefaultValue;
            set => Variable.DefaultValue = value;
        }

        /// <summary>Adds a transition for the next animation.</summary>
        /// <param name="transition">The transition.</param>
        public void AddTransition(WFCBaseTransition transition) => Variable.AddTransition(transition);
    }

    /// <summary>An animated point, like the MFC <c>CAnimationPoint</c> class.</summary>
    public class WFCAnimationPoint : WFCAnimation
    {
        /// <summary>Initializes the point.</summary>
        /// <param name="defaultValue">The point before the first animation.</param>
        /// <param name="groupId">The group of objects that are animated together.</param>
        /// <param name="objectId">An identifier for the application.</param>
        /// <param name="userData">Data of the application.</param>
        public WFCAnimationPoint(Point defaultValue = default, int groupId = 0, int objectId = -1, object? userData = null)
            : base(groupId, objectId, userData)
        {
            X = new WFCAnimationVariable(defaultValue.X);
            Y = new WFCAnimationVariable(defaultValue.Y);
            Variables = [X, Y];
        }

        /// <summary>Gets the horizontal position.</summary>
        public WFCAnimationVariable X { get; }

        /// <summary>Gets the vertical position.</summary>
        public WFCAnimationVariable Y { get; }

        /// <inheritdoc/>
        public sealed override IReadOnlyList<WFCAnimationVariable> Variables { get; }

        /// <summary>Gets the current point.</summary>
        public Point Value => new(X.IntegerValue, Y.IntegerValue);

        /// <summary>Gets or sets the point before the first animation. Setting it also sets <see cref="Value"/>.</summary>
        public Point DefaultValue
        {
            get => new(WFCAnimationVariable.Round(X.DefaultValue), WFCAnimationVariable.Round(Y.DefaultValue));
            set
            {
                X.DefaultValue = value.X;
                Y.DefaultValue = value.Y;
            }
        }

        /// <summary>Adds transitions for the next animation.</summary>
        /// <param name="x">The transition of the horizontal position, or null.</param>
        /// <param name="y">The transition of the vertical position, or null.</param>
        public void AddTransition(WFCBaseTransition? x, WFCBaseTransition? y) => AddTransitions(x, y);
    }

    /// <summary>An animated size, like the MFC <c>CAnimationSize</c> class.</summary>
    public class WFCAnimationSize : WFCAnimation
    {
        /// <summary>Initializes the size.</summary>
        /// <param name="defaultValue">The size before the first animation.</param>
        /// <param name="groupId">The group of objects that are animated together.</param>
        /// <param name="objectId">An identifier for the application.</param>
        /// <param name="userData">Data of the application.</param>
        public WFCAnimationSize(Size defaultValue = default, int groupId = 0, int objectId = -1, object? userData = null)
            : base(groupId, objectId, userData)
        {
            Width = new WFCAnimationVariable(defaultValue.Width);
            Height = new WFCAnimationVariable(defaultValue.Height);
            Variables = [Width, Height];
        }

        /// <summary>Gets the width, which is <c>CAnimationSize::GetCX</c>.</summary>
        public WFCAnimationVariable Width { get; }

        /// <summary>Gets the height, which is <c>CAnimationSize::GetCY</c>.</summary>
        public WFCAnimationVariable Height { get; }

        /// <inheritdoc/>
        public sealed override IReadOnlyList<WFCAnimationVariable> Variables { get; }

        /// <summary>Gets the current size.</summary>
        public Size Value => new(Width.IntegerValue, Height.IntegerValue);

        /// <summary>Gets or sets the size before the first animation. Setting it also sets <see cref="Value"/>.</summary>
        public Size DefaultValue
        {
            get => new(WFCAnimationVariable.Round(Width.DefaultValue), WFCAnimationVariable.Round(Height.DefaultValue));
            set
            {
                Width.DefaultValue = value.Width;
                Height.DefaultValue = value.Height;
            }
        }

        /// <summary>Adds transitions for the next animation.</summary>
        /// <param name="width">The transition of the width, or null.</param>
        /// <param name="height">The transition of the height, or null.</param>
        public void AddTransition(WFCBaseTransition? width, WFCBaseTransition? height) => AddTransitions(width, height);
    }

    /// <summary>An animated rectangle, like the MFC <c>CAnimationRect</c> class.</summary>
    public class WFCAnimationRect : WFCAnimation
    {
        /// <summary>Initializes the rectangle.</summary>
        /// <param name="defaultValue">The rectangle before the first animation.</param>
        /// <param name="groupId">The group of objects that are animated together.</param>
        /// <param name="objectId">An identifier for the application.</param>
        /// <param name="userData">Data of the application.</param>
        public WFCAnimationRect(Rectangle defaultValue = default, int groupId = 0, int objectId = -1, object? userData = null)
            : base(groupId, objectId, userData)
        {
            Left = new WFCAnimationVariable(defaultValue.Left);
            Top = new WFCAnimationVariable(defaultValue.Top);
            Right = new WFCAnimationVariable(defaultValue.Right);
            Bottom = new WFCAnimationVariable(defaultValue.Bottom);
            Variables = [Left, Top, Right, Bottom];
        }

        /// <summary>Gets the left side.</summary>
        public WFCAnimationVariable Left { get; }

        /// <summary>Gets the top side.</summary>
        public WFCAnimationVariable Top { get; }

        /// <summary>Gets the right side.</summary>
        public WFCAnimationVariable Right { get; }

        /// <summary>Gets the bottom side.</summary>
        public WFCAnimationVariable Bottom { get; }

        /// <inheritdoc/>
        public sealed override IReadOnlyList<WFCAnimationVariable> Variables { get; }

        /// <summary>
        /// Gets or sets whether the rectangle keeps the size of <see cref="DefaultValue"/>, like <c>m_bFixedSize</c>. The
        /// transitions of the right and bottom sides then have no effect.
        /// </summary>
        public bool FixedSize { get; set; }

        /// <summary>Gets the current rectangle.</summary>
        public Rectangle Value => FixedSize
            ? new Rectangle(new Point(Left.IntegerValue, Top.IntegerValue), DefaultValue.Size)
            : Rectangle.FromLTRB(Left.IntegerValue, Top.IntegerValue, Right.IntegerValue, Bottom.IntegerValue);

        /// <summary>Gets or sets the rectangle before the first animation. Setting it also sets <see cref="Value"/>.</summary>
        public Rectangle DefaultValue
        {
            get => Rectangle.FromLTRB(WFCAnimationVariable.Round(Left.DefaultValue), WFCAnimationVariable.Round(Top.DefaultValue),
                WFCAnimationVariable.Round(Right.DefaultValue), WFCAnimationVariable.Round(Bottom.DefaultValue));
            set
            {
                Left.DefaultValue = value.Left;
                Top.DefaultValue = value.Top;
                Right.DefaultValue = value.Right;
                Bottom.DefaultValue = value.Bottom;
            }
        }

        /// <summary>Adds transitions for the next animation, in the order of <c>CAnimationRect::AddTransition</c>.</summary>
        /// <param name="left">The transition of the left side, or null.</param>
        /// <param name="top">The transition of the top side, or null.</param>
        /// <param name="right">The transition of the right side, or null.</param>
        /// <param name="bottom">The transition of the bottom side, or null.</param>
        public void AddTransition(WFCBaseTransition? left, WFCBaseTransition? top, WFCBaseTransition? right, WFCBaseTransition? bottom) =>
            AddTransitions(left, top, right, bottom);
    }

    /// <summary>An animated color, like the MFC <c>CAnimationColor</c> class. It is always opaque.</summary>
    public class WFCAnimationColor : WFCAnimation
    {
        /// <summary>Initializes the color.</summary>
        /// <param name="defaultValue">The color before the first animation.</param>
        /// <param name="groupId">The group of objects that are animated together.</param>
        /// <param name="objectId">An identifier for the application.</param>
        /// <param name="userData">Data of the application.</param>
        public WFCAnimationColor(Color defaultValue, int groupId = 0, int objectId = -1, object? userData = null)
            : base(groupId, objectId, userData)
        {
            R = new WFCAnimationVariable(defaultValue.R);
            G = new WFCAnimationVariable(defaultValue.G);
            B = new WFCAnimationVariable(defaultValue.B);
            Variables = [R, G, B];
        }

        /// <summary>Gets the red part, from 0 to 255.</summary>
        public WFCAnimationVariable R { get; }

        /// <summary>Gets the green part, from 0 to 255.</summary>
        public WFCAnimationVariable G { get; }

        /// <summary>Gets the blue part, from 0 to 255.</summary>
        public WFCAnimationVariable B { get; }

        /// <inheritdoc/>
        public sealed override IReadOnlyList<WFCAnimationVariable> Variables { get; }

        /// <summary>
        /// Gets the current color. A part outside 0 to 255 is limited to that range, while MFC starts again from the other end.
        /// </summary>
        public Color Value => ToColor(R.Value, G.Value, B.Value);

        /// <summary>Gets or sets the color before the first animation. Setting it also sets <see cref="Value"/>.</summary>
        public Color DefaultValue
        {
            get => ToColor(R.DefaultValue, G.DefaultValue, B.DefaultValue);
            set
            {
                R.DefaultValue = value.R;
                G.DefaultValue = value.G;
                B.DefaultValue = value.B;
            }
        }

        /// <summary>Adds transitions for the next animation.</summary>
        /// <param name="r">The transition of the red part, or null.</param>
        /// <param name="g">The transition of the green part, or null.</param>
        /// <param name="b">The transition of the blue part, or null.</param>
        public void AddTransition(WFCBaseTransition? r, WFCBaseTransition? g, WFCBaseTransition? b) => AddTransitions(r, g, b);

        private static Color ToColor(double r, double g, double b) => Color.FromArgb(ToByte(r), ToByte(g), ToByte(b));

        private static int ToByte(double value) => Math.Clamp(WFCAnimationVariable.Round(value), 0, 255);
    }
}
