namespace AI_Agent
{
    partial class FormSettings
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
            webView2Settings = new Microsoft.Web.WebView2.WinForms.WebView2();
            ((System.ComponentModel.ISupportInitialize)webView2Settings).BeginInit();
            SuspendLayout();
            // 
            // webView2Settings
            // 
            webView2Settings.AllowExternalDrop = true;
            webView2Settings.CreationProperties = null;
            webView2Settings.DefaultBackgroundColor = Color.White;
            webView2Settings.Dock = DockStyle.Fill;
            webView2Settings.Location = new Point(0, 0);
            webView2Settings.Name = "webView2Settings";
            webView2Settings.Size = new Size(800, 450);
            webView2Settings.TabIndex = 3;
            webView2Settings.ZoomFactor = 1D;
            webView2Settings.NavigationCompleted += webView21_NavigationCompleted;
            webView2Settings.WebMessageReceived += WebMessageReceived;
            // 
            // FormSettings
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(webView2Settings);
            Name = "FormSettings";
            Text = "FormSettings";
            Load += FormSettings_Load;
            ((System.ComponentModel.ISupportInitialize)webView2Settings).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Microsoft.Web.WebView2.WinForms.WebView2 webView2Settings;
    }
}