using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Printing;
using System.Text;

namespace DrSounds.WFC.Example
{
    public class ExampleView : WFCView
    {
        private readonly RichTextBox textBox = new()
        {
            AcceptsTab = true,
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = RichTextBoxScrollBars.Vertical
        };
        private bool updating;

        public ExampleView()
        {
            Controls.Add(textBox);
            textBox.TextChanged += textBox_TextChanged;

            // Like an MFC message map with ON_COMMAND and ON_UPDATE_COMMAND_UI.
            CommandMap
                .OnCommand(ExampleCommand.WordWrap, () => WordWrap = !WordWrap)
                .OnUpdateCommandUI(ExampleCommand.WordWrap, cmdUI => cmdUI.SetCheck(WordWrap))
                .OnCommandRange(ExampleCommand.ZoomNormal, ExampleCommand.ZoomLarge,
                    command => textBox.ZoomFactor = ZoomFactorOf(command))
                .OnUpdateCommandUIRange(ExampleCommand.ZoomNormal, ExampleCommand.ZoomLarge,
                    (command, cmdUI) => cmdUI.SetRadio(textBox.ZoomFactor == ZoomFactorOf(command)));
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

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool WordWrap
        {
            get => textBox.WordWrap;
            set => textBox.WordWrap = value;
        }

        private static float ZoomFactorOf(ExampleCommand command) => command == ExampleCommand.ZoomLarge ? 2 : 1;

        public override bool CanUndo => textBox.CanUndo;
        public override bool CanRedo => textBox.CanRedo;
        public override bool CanCut => !textBox.ReadOnly && textBox.SelectionLength > 0;
        public override bool CanCopy => textBox.SelectionLength > 0;
        public override bool CanPaste => !textBox.ReadOnly && textBox.CanPaste(DataFormats.GetFormat(DataFormats.UnicodeText));
        public override bool CanPrint => Document is ExampleDocument;

        public override void Undo() => textBox.Undo();
        public override void Redo() => textBox.Redo();
        public override void Cut() => textBox.Cut();
        public override void Copy() => textBox.Copy();
        public override void Paste() => textBox.Paste();

        public override PrintDocument CreatePrintDocument()
        {
            string content = textBox.Text;
            int position = 0;
            PrintDocument printDocument = new() { DocumentName = Document.Title };
            printDocument.BeginPrint += (_, _) => position = 0;
            printDocument.PrintPage += (sender, e) =>
            {
                if (e.Graphics is null || position >= content.Length)
                    return;

                using StringFormat format = new(StringFormat.GenericTypographic);
                format.FormatFlags |= StringFormatFlags.LineLimit;
                string remaining = content[position..];
                e.Graphics.MeasureString(remaining, textBox.Font, e.MarginBounds.Size, format,
                    out int charactersFitted, out _);
                if (charactersFitted == 0)
                    throw new InvalidOperationException("The printable area is too small for the text.");

                e.Graphics.DrawString(remaining[..charactersFitted], textBox.Font, Brushes.Black, e.MarginBounds, format);
                position += charactersFitted;
                e.HasMorePages = position < content.Length;
            };
            return printDocument;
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
