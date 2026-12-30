namespace DrSounds.WFC.Example
{
    partial class ContactView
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
            nameLabel = new Label();
            nameTextBox = new TextBox();
            ageLabel = new Label();
            ageTextBox = new TextBox();
            customerCheckBox = new CheckBox();
            notesLabel = new Label();
            notesTextBox = new TextBox();
            SuspendLayout();
            // 
            // nameLabel
            // 
            nameLabel.AutoSize = true;
            nameLabel.Location = new Point(12, 15);
            nameLabel.Name = "nameLabel";
            nameLabel.Size = new Size(60, 15);
            nameLabel.TabIndex = 0;
            nameLabel.Text = "&Name:";
            // 
            // nameTextBox
            // 
            nameTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            nameTextBox.Location = new Point(100, 12);
            nameTextBox.Name = "nameTextBox";
            nameTextBox.Size = new Size(288, 23);
            nameTextBox.TabIndex = 1;
            nameTextBox.TextChanged += Field_Changed;
            // 
            // ageLabel
            // 
            ageLabel.AutoSize = true;
            ageLabel.Location = new Point(12, 44);
            ageLabel.Name = "ageLabel";
            ageLabel.Size = new Size(60, 15);
            ageLabel.TabIndex = 2;
            ageLabel.Text = "&Age:";
            // 
            // ageTextBox
            // 
            ageTextBox.Location = new Point(100, 41);
            ageTextBox.Name = "ageTextBox";
            ageTextBox.Size = new Size(60, 23);
            ageTextBox.TabIndex = 3;
            ageTextBox.TextChanged += Field_Changed;
            // 
            // customerCheckBox
            // 
            customerCheckBox.AutoSize = true;
            customerCheckBox.CheckedChanged += Field_Changed;
            customerCheckBox.Location = new Point(100, 70);
            customerCheckBox.Name = "customerCheckBox";
            customerCheckBox.Size = new Size(78, 19);
            customerCheckBox.TabIndex = 4;
            customerCheckBox.Text = "&Customer";
            customerCheckBox.UseVisualStyleBackColor = true;
            // 
            // notesLabel
            // 
            notesLabel.AutoSize = true;
            notesLabel.Location = new Point(12, 98);
            notesLabel.Name = "notesLabel";
            notesLabel.Size = new Size(60, 15);
            notesLabel.TabIndex = 5;
            notesLabel.Text = "N&otes:";
            // 
            // notesTextBox
            // 
            notesTextBox.AcceptsReturn = true;
            notesTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            notesTextBox.Location = new Point(100, 95);
            notesTextBox.Multiline = true;
            notesTextBox.Name = "notesTextBox";
            notesTextBox.ScrollBars = ScrollBars.Vertical;
            notesTextBox.Size = new Size(288, 123);
            notesTextBox.TabIndex = 6;
            notesTextBox.TextChanged += Field_Changed;
            // 
            // ContactView
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(notesTextBox);
            Controls.Add(notesLabel);
            Controls.Add(customerCheckBox);
            Controls.Add(ageTextBox);
            Controls.Add(ageLabel);
            Controls.Add(nameTextBox);
            Controls.Add(nameLabel);
            Name = "ContactView";
            Size = new Size(400, 230);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label nameLabel;
        private TextBox nameTextBox;
        private Label ageLabel;
        private TextBox ageTextBox;
        private CheckBox customerCheckBox;
        private Label notesLabel;
        private TextBox notesTextBox;
    }
}
