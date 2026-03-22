using Microsoft.Web.WebView2.Core;

namespace AI_Agent
{
    partial class FormMain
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMain));
            webViewChat = new Microsoft.Web.WebView2.WinForms.WebView2();
            panelHeader = new Panel();
            buttonSettings = new Button();
            buttonMinimize = new Button();
            buttonMaximize = new Button();
            labelCaption = new Label();
            buttonClose = new Button();
            panelFooter = new Panel();
            splitContainerMain = new SplitContainer();
            ((System.ComponentModel.ISupportInitialize)webViewChat).BeginInit();
            panelHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainerMain).BeginInit();
            splitContainerMain.Panel1.SuspendLayout();
            splitContainerMain.SuspendLayout();
            SuspendLayout();
            // 
            // webViewChat
            // 
            webViewChat.AllowExternalDrop = true;
            webViewChat.CreationProperties = null;
            webViewChat.DefaultBackgroundColor = Color.FromArgb(64, 64, 64);
            webViewChat.Dock = DockStyle.Fill;
            webViewChat.Enabled = false;
            webViewChat.ForeColor = Color.White;
            webViewChat.Location = new Point(0, 0);
            webViewChat.Name = "webViewChat";
            webViewChat.Size = new Size(896, 587);
            webViewChat.TabIndex = 0;
            webViewChat.ZoomFactor = 1D;
            webViewChat.CoreWebView2InitializationCompleted += webViewChat_CoreWebView2InitializationCompleted;
            webViewChat.NavigationStarting += webViewChat_NavigationStarting;
            webViewChat.NavigationCompleted += webViewChat_NavigationCompleted;
            webViewChat.WebMessageReceived += webViewChat_WebMessageReceived;
            // 
            // panelHeader
            // 
            panelHeader.BackColor = Color.FromArgb(75, 75, 75);
            panelHeader.Controls.Add(buttonSettings);
            panelHeader.Controls.Add(buttonMinimize);
            panelHeader.Controls.Add(buttonMaximize);
            panelHeader.Controls.Add(labelCaption);
            panelHeader.Controls.Add(buttonClose);
            panelHeader.Cursor = Cursors.Hand;
            panelHeader.Dock = DockStyle.Top;
            panelHeader.Location = new Point(6, 6);
            panelHeader.Name = "panelHeader";
            panelHeader.Size = new Size(1321, 44);
            panelHeader.TabIndex = 3;
            panelHeader.MouseDown += panelHeader_MouseDown;
            // 
            // buttonSettings
            // 
            buttonSettings.BackColor = Color.FromArgb(75, 75, 75);
            buttonSettings.Cursor = Cursors.Hand;
            buttonSettings.FlatAppearance.BorderSize = 0;
            buttonSettings.FlatAppearance.MouseDownBackColor = Color.Black;
            buttonSettings.FlatAppearance.MouseOverBackColor = Color.Gray;
            buttonSettings.FlatStyle = FlatStyle.Flat;
            buttonSettings.Font = new Font("Segoe MDL2 Assets", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            buttonSettings.ForeColor = Color.Gainsboro;
            buttonSettings.Location = new Point(138, 0);
            buttonSettings.Name = "buttonSettings";
            buttonSettings.Size = new Size(45, 42);
            buttonSettings.TabIndex = 4;
            buttonSettings.TabStop = false;
            buttonSettings.Text = "S";
            buttonSettings.UseVisualStyleBackColor = false;
            buttonSettings.Click += buttonSettings_Click;
            // 
            // buttonMinimize
            // 
            buttonMinimize.BackColor = Color.FromArgb(75, 75, 75);
            buttonMinimize.Cursor = Cursors.Hand;
            buttonMinimize.FlatAppearance.BorderSize = 0;
            buttonMinimize.FlatAppearance.MouseDownBackColor = Color.Black;
            buttonMinimize.FlatAppearance.MouseOverBackColor = Color.Gray;
            buttonMinimize.FlatStyle = FlatStyle.Flat;
            buttonMinimize.Font = new Font("Segoe UI Symbol", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            buttonMinimize.ForeColor = Color.Gainsboro;
            buttonMinimize.Location = new Point(90, 0);
            buttonMinimize.Name = "buttonMinimize";
            buttonMinimize.Size = new Size(45, 42);
            buttonMinimize.TabIndex = 3;
            buttonMinimize.TabStop = false;
            buttonMinimize.Text = "─";
            buttonMinimize.UseVisualStyleBackColor = false;
            buttonMinimize.Click += buttonMinimize_Click;
            // 
            // buttonMaximize
            // 
            buttonMaximize.BackColor = Color.FromArgb(75, 75, 75);
            buttonMaximize.Cursor = Cursors.Hand;
            buttonMaximize.FlatAppearance.BorderSize = 0;
            buttonMaximize.FlatAppearance.MouseDownBackColor = Color.Black;
            buttonMaximize.FlatAppearance.MouseOverBackColor = Color.Gray;
            buttonMaximize.FlatStyle = FlatStyle.Flat;
            buttonMaximize.Font = new Font("Segoe UI Symbol", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            buttonMaximize.ForeColor = Color.Gainsboro;
            buttonMaximize.Location = new Point(45, 0);
            buttonMaximize.Name = "buttonMaximize";
            buttonMaximize.Size = new Size(45, 42);
            buttonMaximize.TabIndex = 2;
            buttonMaximize.TabStop = false;
            buttonMaximize.Text = "□";
            buttonMaximize.UseVisualStyleBackColor = false;
            buttonMaximize.Click += buttonMaximize_Click;
            // 
            // labelCaption
            // 
            labelCaption.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            labelCaption.ForeColor = Color.DarkGray;
            labelCaption.Location = new Point(980, 4);
            labelCaption.Name = "labelCaption";
            labelCaption.RightToLeft = RightToLeft.Yes;
            labelCaption.Size = new Size(338, 37);
            labelCaption.TabIndex = 1;
            labelCaption.TextAlign = ContentAlignment.MiddleLeft;
            labelCaption.MouseDown += panelHeader_MouseDown;
            // 
            // buttonClose
            // 
            buttonClose.BackColor = Color.FromArgb(75, 75, 75);
            buttonClose.Cursor = Cursors.Hand;
            buttonClose.FlatAppearance.BorderSize = 0;
            buttonClose.FlatAppearance.MouseDownBackColor = Color.Black;
            buttonClose.FlatAppearance.MouseOverBackColor = Color.Gray;
            buttonClose.FlatStyle = FlatStyle.Flat;
            buttonClose.Font = new Font("Segoe UI Symbol", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            buttonClose.ForeColor = Color.Gainsboro;
            buttonClose.Location = new Point(0, 0);
            buttonClose.Name = "buttonClose";
            buttonClose.Size = new Size(45, 42);
            buttonClose.TabIndex = 0;
            buttonClose.TabStop = false;
            buttonClose.Text = "✕";
            buttonClose.UseVisualStyleBackColor = false;
            buttonClose.Click += buttonClose_Click;
            // 
            // panelFooter
            // 
            panelFooter.BackColor = Color.FromArgb(80, 80, 80);
            panelFooter.Dock = DockStyle.Bottom;
            panelFooter.Location = new Point(6, 637);
            panelFooter.Name = "panelFooter";
            panelFooter.Size = new Size(1321, 46);
            panelFooter.TabIndex = 4;
            // 
            // splitContainerMain
            // 
            splitContainerMain.BackColor = Color.FromArgb(64, 64, 64);
            splitContainerMain.Dock = DockStyle.Fill;
            splitContainerMain.Location = new Point(6, 50);
            splitContainerMain.Name = "splitContainerMain";
            // 
            // splitContainerMain.Panel1
            // 
            splitContainerMain.Panel1.Controls.Add(webViewChat);
            splitContainerMain.Panel1.RightToLeft = RightToLeft.No;
            // 
            // splitContainerMain.Panel2
            // 
            splitContainerMain.Panel2.RightToLeft = RightToLeft.No;
            splitContainerMain.Size = new Size(1321, 587);
            splitContainerMain.SplitterDistance = 896;
            splitContainerMain.TabIndex = 5;
            // 
            // FormMain
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(40, 40, 40);
            ClientSize = new Size(1333, 689);
            ControlBox = false;
            Controls.Add(splitContainerMain);
            Controls.Add(panelFooter);
            Controls.Add(panelHeader);
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            Icon = (Icon)resources.GetObject("$this.Icon");
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new Size(400, 400);
            Name = "FormMain";
            Padding = new Padding(6);
            Text = "وكيل الذكاء الاصطناعي";
            FormClosing += FormMain_FormClosing;
            FormClosed += FormMain_FormClosed;
            Load += FormMain_Load;
            Resize += FormMain_Resize;
            ((System.ComponentModel.ISupportInitialize)webViewChat).EndInit();
            panelHeader.ResumeLayout(false);
            splitContainerMain.Panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainerMain).EndInit();
            splitContainerMain.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
        private Microsoft.Web.WebView2.WinForms.WebView2 webViewChat;
        private Panel panelHeader;
        private Panel panelFooter;
        private SplitContainer splitContainerMain;
        private Button buttonClose;
        private Label labelCaption;
        private Button buttonMaximize;
        private Button buttonMinimize;
        private Button buttonSettings;
    }
}