using System.ComponentModel;

namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        /// <summary>
        /// Gets the toolbox, or null if the frame has none. The frame creates it when it loads if a document type has
        /// <see cref="WFCDocTemplate.Tools"/>, or with <see cref="EnableToolBox"/>.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public WFCToolBox? ToolBox { get; private set; }

        /// <summary>
        /// Adds a toolbox at the left side of the frame. Call this in the constructor of the frame to change its layout, or to
        /// show it also if no document type has tools.
        /// </summary>
        /// <returns>The toolbox, which is the existing one if there is one.</returns>
        public WFCToolBox EnableToolBox()
        {
            if (ToolBox is null)
            {
                ToolBox = new WFCToolBox(this, dockManager);
                UpdateToolBox();
            }
            return ToolBox;
        }

        /// <summary>Gets the views that use a set of tools.</summary>
        internal IEnumerable<WFCView> GetViews(WFCToolSet tools) => DocumentHosts
            .SelectMany(host => host.Controls.OfType<WFCView>()).Where(view => GetTools(view) == tools).ToArray();

        /// <summary>Gets the tools of a view, or null if it is not in the frame.</summary>
        internal WFCToolSet? GetTools(WFCView view) => view.Tools ?? GetTemplate(view)?.Tools;

        /// <summary>Shows the tools for the active view.</summary>
        internal void UpdateToolBox()
        {
            WFCView? view = ActiveView;
            WFCDocTemplate? template = view is null ? null : GetTemplate(view);
            if (ToolBox is null && (view?.Tools?.HasTools == true || template?.HasTools == true))
                ToolBox = new WFCToolBox(this, dockManager);
            ToolBox?.Update(view, template);
        }

        /// <summary>Adds the toolbox if a document type has tools, before the frame restores the layout.</summary>
        private void InitializeToolBox()
        {
            if (App is not { } app)
                return;
            WFCDocTemplate[] templates = app.DocTemplates.Where(template => template.HasTools).ToArray();
            if (templates.Length > 0)
                EnableToolBox();
            foreach (WFCDocTemplate template in templates)
                ToolBox!.Register(template.Tools, template.Title);
        }

        private WFCDocTemplate? GetTemplate(WFCView view) =>
            view.Document is { } document ? documentTemplates.GetValueOrDefault(document) : null;
    }
}
