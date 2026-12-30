using DrSounds.WFC;

namespace WfcApp1
{
    partial class MainView
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            contentTextBox = new TextBox();
            SuspendLayout();
            // 
            // contentTextBox
            // 
            contentTextBox.AcceptsReturn = true;
            contentTextBox.Dock = DockStyle.Fill;
            contentTextBox.Location = new Point(0, 0);
            contentTextBox.Multiline = true;
            contentTextBox.Name = "contentTextBox";
            contentTextBox.ScrollBars = ScrollBars.Vertical;
            contentTextBox.Size = new Size(400, 300);
            contentTextBox.TabIndex = 0;
            contentTextBox.TextChanged += contentTextBox_TextChanged;
            // 
            // MainView
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(contentTextBox);
            Name = "MainView";
            Size = new Size(400, 300);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TextBox contentTextBox;
    }
}
