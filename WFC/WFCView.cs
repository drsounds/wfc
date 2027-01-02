using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Text;

namespace DrSounds.WFC
{
    /// <summary>A Windows Forms control that displays and edits a document.</summary>
    public partial class WFCView : UserControl, IWFCCommandTarget
    {
        private WFCDocument? document;

        /// <summary>Gets or sets the associated document, updating its view list.</summary>
        /// <remarks>A view may be unattached before a template assigns its document.</remarks>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public WFCDocument Document
        {
            get => document!;
            set
            {
                if (ReferenceEquals(document, value))
                    return;

                document?.Views.Remove(this);
                document = value;
                if (document is not null && !document.Views.Contains(this))
                    document.Views.Add(this);
            }
        }

        /// <summary>Initializes a view.</summary>
        public WFCView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Gets the commands that this view handles, like the message map of an MFC class. Fill it in the constructor.
        /// </summary>
        [System.ComponentModel.Browsable(false)]
        protected WFCCommandMap CommandMap { get; } = new();

        /// <summary>
        /// Offers a command to this view and then to its document, like the MFC <c>CView::OnCmdMsg</c> method. Override
        /// this to offer commands to other objects, such as the focused pane of a splitter.
        /// </summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled, which ends the route.</returns>
        public virtual bool OnCmdMsg(WFCCommandMessage message) => CommandMap.Dispatch(message) || document?.OnCmdMsg(message) == true;

        /// <summary>Called when a document notifies this view of a change.</summary>
        /// <param name="document">The changed document.</param>
        /// <param name="hint">Optional application-defined information about the change.</param>
        public virtual void OnUpdate(WFCDocument document, object? hint)
        {
        }

        /// <summary>
        /// Called once, after the frame has shown the view with its document, like the MFC <c>CView::OnInitialUpdate</c>
        /// method. The base implementation does nothing; <see cref="WFCScrollView"/> and <see cref="WFCFormView"/> call
        /// <see cref="OnUpdate"/>, as MFC does.
        /// </summary>
        public virtual void OnInitialUpdate()
        {
        }

        /// <summary>Gets the frame that shows this view, like the MFC <c>CWnd::GetParentFrame</c> method.</summary>
        /// <returns>The frame, or null if the view is not in a frame. With MDI, this is not the child window.</returns>
        public WFCFrame? GetParentFrame() => FindForm() is { } form ? form as WFCFrame ?? form.MdiParent as WFCFrame : null;

        private WFCToolSet? tools;
        private WFCTool? activeTool;
        private Cursor? cursorWithoutTool;

        /// <summary>
        /// Gets or sets the tools that the toolbox of the frame shows while this view is active, or null for the
        /// <see cref="WFCDocTemplate.Tools"/> of the document type. Set this if a document type has views that need different
        /// tools, or if the tools depend on what the view shows.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public WFCToolSet? Tools
        {
            get => tools;
            set
            {
                if (tools == value)
                    return;
                tools = value;
                WFCFrame? frame = GetParentFrame();
                frame?.UpdateToolBox();
                if (frame is { ToolBox: { } toolBox } && frame.GetTools(this) is { } current)
                    ApplyTool(toolBox.GetActiveTool(current));
            }
        }

        /// <summary>
        /// Gets or sets the tool that the user has chosen in the toolbox for this view and the others with the same tools. This
        /// is <see cref="WFCTool.Pointer"/> if the frame has no toolbox.
        /// </summary>
        /// <exception cref="ArgumentException">The tools of this view do not contain the tool.</exception>
        /// <remarks>
        /// For example, compare this with your tools when the user presses a mouse button, and set it to
        /// <see cref="WFCTool.Pointer"/> after a tool that is only used once.
        /// </remarks>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public WFCTool ActiveTool
        {
            get => activeTool ?? WFCTool.Pointer;
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                if (GetParentFrame() is { ToolBox: { } toolBox } frame && frame.GetTools(this) is { } current)
                    toolBox.SetActiveTool(current, value);
                else
                    ApplyTool(value);
            }
        }

        /// <summary>
        /// Called when <see cref="ActiveTool"/> has changed. The base implementation shows the <see cref="WFCTool.Cursor"/> of
        /// the tool over the view. Child controls that have a cursor of their own keep it.
        /// </summary>
        protected virtual void OnActiveToolChanged()
        {
            if (ActiveTool.Cursor is { } cursor)
            {
                cursorWithoutTool ??= Cursor;
                Cursor = cursor;
            }
            else if (cursorWithoutTool is not null)
            {
                Cursor = cursorWithoutTool;
                cursorWithoutTool = null;
            }
        }

        internal void ApplyTool(WFCTool tool)
        {
            if (ActiveTool == tool)
                return;
            activeTool = tool;
            OnActiveToolChanged();
        }

        /// <summary>The commands that were assigned to items of this view in the designer.</summary>
        internal List<WFCCommandProvider> CommandProviders { get; } = new();

        /// <summary>Called before the frame changes the size of the view.</summary>
        internal virtual void PrepareForFrame()
        {
        }

        /// <summary>Gets whether this view can undo an edit.</summary>
        [Browsable(false)]
        public virtual bool CanUndo => false;
        /// <summary>Gets whether this view can redo an edit.</summary>
        [Browsable(false)]
        public virtual bool CanRedo => false;
        /// <summary>Gets whether this view can cut its selection.</summary>
        [Browsable(false)]
        public virtual bool CanCut => false;
        /// <summary>Gets whether this view can copy its selection.</summary>
        [Browsable(false)]
        public virtual bool CanCopy => false;
        /// <summary>Gets whether this view can paste.</summary>
        [Browsable(false)]
        public virtual bool CanPaste => false;
        /// <summary>Gets whether this view supports printing and print preview.</summary>
        [Browsable(false)]
        public virtual bool CanPrint => false;

        /// <summary>Undoes an edit in this view.</summary>
        public virtual void Undo() { }
        /// <summary>Redoes an edit in this view.</summary>
        public virtual void Redo() { }
        /// <summary>Cuts this view's selection.</summary>
        public virtual void Cut() { }
        /// <summary>Copies this view's selection.</summary>
        public virtual void Copy() { }
        /// <summary>Pastes into this view.</summary>
        public virtual void Paste() { }

        /// <summary>Creates a print document configured to render this view.</summary>
        /// <returns>A new print document, or null if printing is unavailable. The caller disposes it.</returns>
        /// <remarks>Override this and <see cref="CanPrint"/> to support printing and preview.</remarks>
        public virtual PrintDocument? CreatePrintDocument() => null;

        private void WFCView_Load(object sender, EventArgs e) { }
    }
}
