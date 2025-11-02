namespace EMA_AUTOMATION
{
    partial class Form1 : Form
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblPortal;
        private System.Windows.Forms.Label lblMR;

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
            lblPortal = new Label();
            lblMR = new Label();
            txtEmaUrl = new TextBox();
            txtMrNumber = new TextBox();
            lblstatus = new Label();
            btnRun = new Button();
            btnUploadFile = new Button();
            openFileDialog1 = new OpenFileDialog();
            lblOutputPath = new Label();
            txtOutputPath = new TextBox();
            btnOutputPath = new Button();
            openFileDialog2 = new OpenFileDialog();
            lblEmailId = new Label();
            txtEmailId = new TextBox();
            SuspendLayout();
            // 
            // lblPortal
            // 
            lblPortal.AutoSize = true;
            lblPortal.Location = new Point(20, 20);
            lblPortal.Name = "lblPortal";
            lblPortal.Size = new Size(115, 20);
            lblPortal.TabIndex = 0;
            lblPortal.Text = "EMA Portal Link:";
            // 
            // lblMR
            // 
            lblMR.AutoSize = true;
            lblMR.Location = new Point(20, 60);
            lblMR.Name = "lblMR";
            lblMR.Size = new Size(92, 20);
            lblMR.TabIndex = 2;
            lblMR.Text = "MR Number:";
            // 
            // txtEmaUrl
            // 
            txtEmaUrl.Location = new Point(168, 20);
            txtEmaUrl.Name = "txtEmaUrl";
            txtEmaUrl.PlaceholderText = "Please Provide the EMA Application Url";
            txtEmaUrl.Size = new Size(248, 27);
            txtEmaUrl.TabIndex = 5;
            txtEmaUrl.TextChanged += txtEmaUrl_TextChanged;
            // 
            // txtMrNumber
            // 
            txtMrNumber.Location = new Point(167, 60);
            txtMrNumber.Name = "txtMrNumber";
            txtMrNumber.PlaceholderText = "Please Upload Mr's Data file";
            txtMrNumber.Size = new Size(248, 27);
            txtMrNumber.TabIndex = 6;
            txtMrNumber.TextChanged += txtMrNumber_TextChanged;
            // 
            // lblstatus
            // 
            lblstatus.AutoSize = true;
            lblstatus.Location = new Point(168, 197);
            lblstatus.Name = "lblstatus";
            lblstatus.Size = new Size(49, 20);
            lblstatus.TabIndex = 9;
            lblstatus.Text = "Status";
            lblstatus.Click += lblstatus_Click;
            // 
            // btnRun
            // 
            btnRun.Location = new Point(20, 188);
            btnRun.Name = "btnRun";
            btnRun.Size = new Size(94, 29);
            btnRun.TabIndex = 10;
            btnRun.Text = "RUN";
            btnRun.UseVisualStyleBackColor = true;
            btnRun.Click += btnRun_Click;
            // 
            // btnUploadFile
            // 
            btnUploadFile.Location = new Point(424, 60);
            btnUploadFile.Name = "btnUploadFile";
            btnUploadFile.Size = new Size(94, 29);
            btnUploadFile.TabIndex = 11;
            btnUploadFile.Text = "Choose File";
            btnUploadFile.UseVisualStyleBackColor = true;
            btnUploadFile.Click += btnUploadFile_Click;
            // 
            // openFileDialog1
            // 
            openFileDialog1.FileName = "openFileDialog1";
            // 
            // lblOutputPath
            // 
            lblOutputPath.AutoSize = true;
            lblOutputPath.Location = new Point(20, 100);
            lblOutputPath.Name = "lblOutputPath";
            lblOutputPath.Size = new Size(118, 20);
            lblOutputPath.TabIndex = 12;
            lblOutputPath.Text = "MR's OutPUt File";
            // 
            // txtOutputPath
            // 
            txtOutputPath.Location = new Point(166, 100);
            txtOutputPath.Name = "txtOutputPath";
            txtOutputPath.PlaceholderText = "Please Upload Mr's output File";
            txtOutputPath.Size = new Size(249, 27);
            txtOutputPath.TabIndex = 13;
            // 
            // btnOutputPath
            // 
            btnOutputPath.Location = new Point(421, 98);
            btnOutputPath.Name = "btnOutputPath";
            btnOutputPath.Size = new Size(94, 29);
            btnOutputPath.TabIndex = 14;
            btnOutputPath.Text = "Choose File";
            btnOutputPath.UseVisualStyleBackColor = true;
            btnOutputPath.Click += btnOutputPath_Click;
            // 
            // openFileDialog2
            // 
            openFileDialog2.FileName = "openFileDialog2";
            // 
            // lblEmailId
            // 
            lblEmailId.AutoSize = true;
            lblEmailId.Location = new Point(24, 143);
            lblEmailId.Name = "lblEmailId";
            lblEmailId.Size = new Size(105, 20);
            lblEmailId.TabIndex = 15;
            lblEmailId.Text = "USER EMAILID";
            // 
            // txtEmailId
            // 
            txtEmailId.Location = new Point(165, 144);
            txtEmailId.Name = "txtEmailId";
            txtEmailId.PlaceholderText = "Please Provide the EmailId";
            txtEmailId.Size = new Size(250, 27);
            txtEmailId.TabIndex = 16;
            // 
            // Form1
            // 
            ClientSize = new Size(530, 241);
            Controls.Add(txtEmailId);
            Controls.Add(lblEmailId);
            Controls.Add(btnOutputPath);
            Controls.Add(txtOutputPath);
            Controls.Add(lblOutputPath);
            Controls.Add(btnUploadFile);
            Controls.Add(btnRun);
            Controls.Add(lblstatus);
            Controls.Add(txtMrNumber);
            Controls.Add(txtEmaUrl);
            Controls.Add(lblMR);
            Controls.Add(lblPortal);
            Name = "Form1";
            Text = "EMA Automation Testing";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TextBox txtEmaUrl;
        private TextBox txtMrNumber;
        private Label lblstatus;
        private Button btnRun;
        private Button btnUploadFile;
        private OpenFileDialog openFileDialog1;
        private Label lblOutputPath;
        private TextBox txtOutputPath;
        private Button btnOutputPath;
        private OpenFileDialog openFileDialog2;
        private Label lblEmailId;
        private TextBox txtEmailId;
    }
}
