namespace TeacherClient
{
    partial class FormTeacher
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.grpStudents = new System.Windows.Forms.GroupBox();
            this.listBoxStudents = new System.Windows.Forms.ListBox();
            this.grpControl = new System.Windows.Forms.GroupBox();
            this.picStudentScreen = new System.Windows.Forms.PictureBox();
            this.btnScreenshot = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.btnSendMessage = new System.Windows.Forms.Button();
            this.txtMessage = new System.Windows.Forms.TextBox();
            this.lblStatus = new System.Windows.Forms.Label();
            this.btnRemoteControl = new System.Windows.Forms.Button();
            this.lblRemoteStatus = new System.Windows.Forms.Label();
            this.grpStudents.SuspendLayout();
            this.grpControl.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picStudentScreen)).BeginInit();
            this.SuspendLayout();

            // grpStudents
            this.grpStudents.Controls.Add(this.listBoxStudents);
            this.grpStudents.Location = new System.Drawing.Point(12, 12);
            this.grpStudents.Name = "grpStudents";
            this.grpStudents.Size = new System.Drawing.Size(220, 420);
            this.grpStudents.TabIndex = 0;
            this.grpStudents.TabStop = false;
            this.grpStudents.Text = "在线学生列表";

            // listBoxStudents
            this.listBoxStudents.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listBoxStudents.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.listBoxStudents.FormattingEnabled = true;
            this.listBoxStudents.ItemHeight = 17;
            this.listBoxStudents.Location = new System.Drawing.Point(3, 21);
            this.listBoxStudents.Name = "listBoxStudents";
            this.listBoxStudents.Size = new System.Drawing.Size(214, 396);
            this.listBoxStudents.TabIndex = 0;
            this.listBoxStudents.SelectedIndexChanged += new System.EventHandler(this.listBoxStudents_SelectedIndexChanged);

            // grpControl
            this.grpControl.Controls.Add(this.picStudentScreen);
            this.grpControl.Controls.Add(this.btnScreenshot);
            this.grpControl.Controls.Add(this.btnRefresh);
            this.grpControl.Controls.Add(this.btnSendMessage);
            this.grpControl.Controls.Add(this.txtMessage);
            this.grpControl.Controls.Add(this.btnRemoteControl);
            this.grpControl.Controls.Add(this.lblRemoteStatus);
            this.grpControl.Location = new System.Drawing.Point(240, 12);
            this.grpControl.Name = "grpControl";
            this.grpControl.Size = new System.Drawing.Size(420, 420);
            this.grpControl.TabIndex = 1;
            this.grpControl.TabStop = false;
            this.grpControl.Text = "控制操作";

            // picStudentScreen
            this.picStudentScreen.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.picStudentScreen.Location = new System.Drawing.Point(15, 180);
            this.picStudentScreen.Name = "picStudentScreen";
            this.picStudentScreen.Size = new System.Drawing.Size(390, 220);
            this.picStudentScreen.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picStudentScreen.TabIndex = 4;
            this.picStudentScreen.TabStop = false;

            // btnScreenshot
            this.btnScreenshot.Enabled = false;
            this.btnScreenshot.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.btnScreenshot.Location = new System.Drawing.Point(140, 120);
            this.btnScreenshot.Name = "btnScreenshot";
            this.btnScreenshot.Size = new System.Drawing.Size(100, 35);
            this.btnScreenshot.TabIndex = 3;
            this.btnScreenshot.Text = "请求截图";
            this.btnScreenshot.UseVisualStyleBackColor = true;
            this.btnScreenshot.Click += new System.EventHandler(this.btnScreenshot_Click);

            // btnRefresh
            this.btnRefresh.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.btnRefresh.Location = new System.Drawing.Point(15, 30);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(100, 35);
            this.btnRefresh.TabIndex = 2;
            this.btnRefresh.Text = "刷新学生列表";
            this.btnRefresh.UseVisualStyleBackColor = true;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            // btnSendMessage
            this.btnSendMessage.Enabled = false;
            this.btnSendMessage.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.btnSendMessage.Location = new System.Drawing.Point(140, 70);
            this.btnSendMessage.Name = "btnSendMessage";
            this.btnSendMessage.Size = new System.Drawing.Size(100, 35);
            this.btnSendMessage.TabIndex = 1;
            this.btnSendMessage.Text = "发送消息";
            this.btnSendMessage.UseVisualStyleBackColor = true;
            this.btnSendMessage.Click += new System.EventHandler(this.btnSendMessage_Click);

            // txtMessage
            this.txtMessage.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.txtMessage.Location = new System.Drawing.Point(15, 78);
            this.txtMessage.Name = "txtMessage";
            this.txtMessage.Size = new System.Drawing.Size(110, 23);
            this.txtMessage.TabIndex = 0;

            // btnRemoteControl
            this.btnRemoteControl.Enabled = false;
            this.btnRemoteControl.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.btnRemoteControl.Location = new System.Drawing.Point(15, 120);
            this.btnRemoteControl.Name = "btnRemoteControl";
            this.btnRemoteControl.Size = new System.Drawing.Size(110, 35);
            this.btnRemoteControl.TabIndex = 5;
            this.btnRemoteControl.Text = "开始远程控制";
            this.btnRemoteControl.UseVisualStyleBackColor = true;
            this.btnRemoteControl.Click += new System.EventHandler(this.btnRemoteControl_Click);

            // lblRemoteStatus
            this.lblRemoteStatus.AutoSize = true;
            this.lblRemoteStatus.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblRemoteStatus.Location = new System.Drawing.Point(260, 130);
            this.lblRemoteStatus.Name = "lblRemoteStatus";
            this.lblRemoteStatus.Size = new System.Drawing.Size(56, 17);
            this.lblRemoteStatus.TabIndex = 6;
            this.lblRemoteStatus.Text = "未启动";
            this.lblRemoteStatus.ForeColor = System.Drawing.Color.Gray;

            // lblStatus
            this.lblStatus.AutoSize = true;
            this.lblStatus.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblStatus.Location = new System.Drawing.Point(12, 445);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(56, 17);
            this.lblStatus.TabIndex = 2;
            this.lblStatus.Text = "状态：就绪";

            // FormTeacher
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(680, 480);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.grpControl);
            this.Controls.Add(this.grpStudents);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "FormTeacher";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "教学机房教师端";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FormTeacher_FormClosing);
            this.Load += new System.EventHandler(this.FormTeacher_Load);

            this.grpStudents.ResumeLayout(false);
            this.grpControl.ResumeLayout(false);
            this.grpControl.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picStudentScreen)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.GroupBox grpStudents;
        private System.Windows.Forms.ListBox listBoxStudents;
        private System.Windows.Forms.GroupBox grpControl;
        private System.Windows.Forms.Button btnSendMessage;
        private System.Windows.Forms.TextBox txtMessage;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.Button btnScreenshot;
        private System.Windows.Forms.PictureBox picStudentScreen;
        private System.Windows.Forms.Button btnRemoteControl;
        private System.Windows.Forms.Label lblRemoteStatus;
    }
}