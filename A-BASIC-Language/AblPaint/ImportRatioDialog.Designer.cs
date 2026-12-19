namespace AblPaint
{
    partial class ImportRatioDialog
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.radio2_1 = new System.Windows.Forms.RadioButton();
            this.radio1_1 = new System.Windows.Forms.RadioButton();
            this.radio2_3 = new System.Windows.Forms.RadioButton();
            this.radio1_2 = new System.Windows.Forms.RadioButton();
            this.widthLabel = new System.Windows.Forms.Label();
            this.widthInput = new System.Windows.Forms.NumericUpDown();
            this.heightLabel = new System.Windows.Forms.Label();
            this.heightInput = new System.Windows.Forms.NumericUpDown();
            this.btnOk = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.widthInput)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.heightInput)).BeginInit();
            this.SuspendLayout();
            // 
            // radio2_1
            // 
            this.radio2_1.AutoSize = true;
            this.radio2_1.Location = new System.Drawing.Point(8, 8);
            this.radio2_1.Name = "radio2_1";
            this.radio2_1.Size = new System.Drawing.Size(117, 17);
            this.radio2_1.TabIndex = 0;
            this.radio2_1.TabStop = true;
            this.radio2_1.Text = "Ratio 2:1 (160*200)";
            this.radio2_1.UseVisualStyleBackColor = true;
            // 
            // radio1_1
            // 
            this.radio1_1.AutoSize = true;
            this.radio1_1.Location = new System.Drawing.Point(8, 28);
            this.radio1_1.Name = "radio1_1";
            this.radio1_1.Size = new System.Drawing.Size(117, 17);
            this.radio1_1.TabIndex = 1;
            this.radio1_1.TabStop = true;
            this.radio1_1.Text = "Ratio 1:1 (320*200)";
            this.radio1_1.UseVisualStyleBackColor = true;
            // 
            // radio2_3
            // 
            this.radio2_3.AutoSize = true;
            this.radio2_3.Location = new System.Drawing.Point(8, 48);
            this.radio2_3.Name = "radio2_3";
            this.radio2_3.Size = new System.Drawing.Size(117, 17);
            this.radio2_3.TabIndex = 2;
            this.radio2_3.TabStop = true;
            this.radio2_3.Text = "Ratio 2:3 (480*200)";
            this.radio2_3.UseVisualStyleBackColor = true;
            // 
            // radio1_2
            // 
            this.radio1_2.AutoSize = true;
            this.radio1_2.Location = new System.Drawing.Point(8, 68);
            this.radio1_2.Name = "radio1_2";
            this.radio1_2.Size = new System.Drawing.Size(117, 17);
            this.radio1_2.TabIndex = 3;
            this.radio1_2.TabStop = true;
            this.radio1_2.Text = "Ratio 1:2 (640*200)";
            this.radio1_2.UseVisualStyleBackColor = true;
            // 
            // widthLabel
            // 
            this.widthLabel.AutoSize = true;
            this.widthLabel.Location = new System.Drawing.Point(4, 94);
            this.widthLabel.Name = "widthLabel";
            this.widthLabel.Size = new System.Drawing.Size(82, 13);
            this.widthLabel.TabIndex = 4;
            this.widthLabel.Text = "Maximum width:";
            // 
            // widthInput
            // 
            this.widthInput.Location = new System.Drawing.Point(8, 112);
            this.widthInput.Maximum = new decimal(new int[] {
            640,
            0,
            0,
            0});
            this.widthInput.Minimum = new decimal(new int[] {
            8,
            0,
            0,
            0});
            this.widthInput.Name = "widthInput";
            this.widthInput.Size = new System.Drawing.Size(152, 20);
            this.widthInput.TabIndex = 5;
            this.widthInput.Value = new decimal(new int[] {
            320,
            0,
            0,
            0});
            // 
            // heightLabel
            // 
            this.heightLabel.AutoSize = true;
            this.heightLabel.Location = new System.Drawing.Point(4, 136);
            this.heightLabel.Name = "heightLabel";
            this.heightLabel.Size = new System.Drawing.Size(86, 13);
            this.heightLabel.TabIndex = 6;
            this.heightLabel.Text = "Maximum height:";
            // 
            // heightInput
            // 
            this.heightInput.Location = new System.Drawing.Point(8, 152);
            this.heightInput.Maximum = new decimal(new int[] {
            200,
            0,
            0,
            0});
            this.heightInput.Minimum = new decimal(new int[] {
            8,
            0,
            0,
            0});
            this.heightInput.Name = "heightInput";
            this.heightInput.Size = new System.Drawing.Size(152, 20);
            this.heightInput.TabIndex = 7;
            this.heightInput.Value = new decimal(new int[] {
            200,
            0,
            0,
            0});
            // 
            // btnOk
            // 
            this.btnOk.Location = new System.Drawing.Point(8, 184);
            this.btnOk.Name = "btnOk";
            this.btnOk.Size = new System.Drawing.Size(75, 23);
            this.btnOk.TabIndex = 8;
            this.btnOk.Text = "OK";
            this.btnOk.UseVisualStyleBackColor = true;
            this.btnOk.Click += new System.EventHandler(this.btnOk_Click);
            // 
            // btnCancel
            // 
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Location = new System.Drawing.Point(88, 184);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(75, 23);
            this.btnCancel.TabIndex = 9;
            this.btnCancel.Text = "Cancel";
            this.btnCancel.UseVisualStyleBackColor = true;
            // 
            // ImportRatioDialog
            // 
            this.AcceptButton = this.btnOk;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(172, 213);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnOk);
            this.Controls.Add(this.widthLabel);
            this.Controls.Add(this.widthInput);
            this.Controls.Add(this.heightLabel);
            this.Controls.Add(this.heightInput);
            this.Controls.Add(this.radio1_2);
            this.Controls.Add(this.radio2_3);
            this.Controls.Add(this.radio1_1);
            this.Controls.Add(this.radio2_1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ImportRatioDialog";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Import ratio and size";
            this.Load += new System.EventHandler(this.ImportRatioDialog_Load);
            ((System.ComponentModel.ISupportInitialize)(this.widthInput)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.heightInput)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.RadioButton radio2_1;
        private System.Windows.Forms.RadioButton radio1_1;
        private System.Windows.Forms.RadioButton radio2_3;
        private System.Windows.Forms.RadioButton radio1_2;
        private System.Windows.Forms.Label widthLabel;
        private System.Windows.Forms.NumericUpDown widthInput;
        private System.Windows.Forms.Label heightLabel;
        private System.Windows.Forms.NumericUpDown heightInput;
        private System.Windows.Forms.Button btnOk;
        private System.Windows.Forms.Button btnCancel;
    }
}