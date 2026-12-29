using System;
using System.Collections.Generic;
using System.Text;

namespace WFC.Example
{
    public class ExampleView : WFCView
    {
        private readonly TextBox textBox = new()
        {
            AcceptsReturn = true,
            AcceptsTab = true,
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        };
        private bool updating;

        public ExampleView()
        {
            Controls.Add(textBox);
            textBox.TextChanged += textBox_TextChanged;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            RefreshContent();
        }

        public override void OnUpdate(WFCDocument document, object? hint)
        {
            if (ReferenceEquals(Document, document))
                RefreshContent();
        }

        private void textBox_TextChanged(object? sender, EventArgs e)
        {
            if (updating || Document is not ExampleDocument document)
                return;

            document.Content = textBox.Text;
            document.SetModified();
            document.UpdateAllViews(this);
        }

        private void RefreshContent()
        {
            if (Document is not ExampleDocument document)
                return;

            updating = true;
            textBox.Text = document.Content;
            updating = false;
        }
    }
}
