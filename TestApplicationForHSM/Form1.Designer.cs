namespace TestApplicationForHSM
{
    partial class Form1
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
            this.components = new System.ComponentModel.Container();
            this.tabControl = new TabControl();
            this.tabKeys = new TabPage();
            this.tabEncrypt = new TabPage();
            this.tabSend = new TabPage();

            // Keys Tab Controls
            this.grpImportKey = new GroupBox();
            this.btnScanFromWebcam = new Button();
            this.btnScanFromFile = new Button();
            this.btnScanFromClipboard = new Button();
            this.txtQrContent = new TextBox();
            this.btnImportManual = new Button();
            this.lblQrStatus = new Label();

            this.grpStoredKeys = new GroupBox();
            this.lstKeys = new ListBox();
            this.btnRefreshKeys = new Button();
            this.btnDeleteKey = new Button();
            this.txtKeyDetails = new TextBox();

            // Encrypt Tab Controls
            this.grpEncrypt = new GroupBox();
            this.lblSelectKey = new Label();
            this.cboKeys = new ComboBox();
            this.lblMessage = new Label();
            this.txtMessage = new TextBox();
            this.lblCharCount = new Label();
            this.btnEncrypt = new Button();
            this.txtEncryptedResult = new TextBox();
            this.btnCopyEncrypted = new Button();
            this.picQrCode = new PictureBox();
            this.btnSaveQrCode = new Button();

            // Send Tab Controls
            this.grpDelivery = new GroupBox();
            this.lblDeliveryService = new Label();
            this.cboDeliveryService = new ComboBox();
            this.lblRecipient = new Label();
            this.txtRecipient = new TextBox();
            this.btnSendMessage = new Button();
            this.btnSendQrCode = new Button();
            this.lblSendStatus = new Label();

            this.grpDeliveryConfig = new GroupBox();
            this.lblConfigInfo = new Label();
            this.dgvConfig = new DataGridView();
            this.btnSaveConfig = new Button();

            // Status Bar
            this.statusStrip = new StatusStrip();
            this.statusLabel = new ToolStripStatusLabel();

            this.SuspendLayout();

            // 
            // tabControl
            // 
            this.tabControl.Controls.Add(this.tabKeys);
            this.tabControl.Controls.Add(this.tabEncrypt);
            this.tabControl.Controls.Add(this.tabSend);
            this.tabControl.Dock = DockStyle.Fill;
            this.tabControl.Location = new Point(0, 0);
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.Size = new Size(1000, 650);
            this.tabControl.TabIndex = 0;

            // 
            // tabKeys - Import & Manage Keys
            // 
            this.tabKeys.Controls.Add(this.grpImportKey);
            this.tabKeys.Controls.Add(this.grpStoredKeys);
            this.tabKeys.Location = new Point(4, 29);
            this.tabKeys.Name = "tabKeys";
            this.tabKeys.Padding = new Padding(10);
            this.tabKeys.Size = new Size(992, 617);
            this.tabKeys.TabIndex = 0;
            this.tabKeys.Text = "🔑 Keys";
            this.tabKeys.UseVisualStyleBackColor = true;

            // 
            // grpImportKey
            // 
            this.grpImportKey.Controls.Add(this.btnScanFromWebcam);
            this.grpImportKey.Controls.Add(this.btnScanFromFile);
            this.grpImportKey.Controls.Add(this.btnScanFromClipboard);
            this.grpImportKey.Controls.Add(this.txtQrContent);
            this.grpImportKey.Controls.Add(this.btnImportManual);
            this.grpImportKey.Controls.Add(this.lblQrStatus);
            this.grpImportKey.Location = new Point(13, 13);
            this.grpImportKey.Name = "grpImportKey";
            this.grpImportKey.Size = new Size(660, 200);
            this.grpImportKey.TabIndex = 0;
            this.grpImportKey.TabStop = false;
            this.grpImportKey.Text = "Import Public Key from HSM";

            this.btnScanFromWebcam.Location = new Point(15, 30);
            this.btnScanFromWebcam.Name = "btnScanFromWebcam";
            this.btnScanFromWebcam.Size = new Size(150, 35);
            this.btnScanFromWebcam.TabIndex = 0;
            this.btnScanFromWebcam.Text = "📷 Scan from Webcam";
            this.btnScanFromWebcam.UseVisualStyleBackColor = true;
            this.btnScanFromWebcam.Click += new EventHandler(this.btnScanFromWebcam_Click);

            this.btnScanFromFile.Location = new Point(175, 30);
            this.btnScanFromFile.Name = "btnScanFromFile";
            this.btnScanFromFile.Size = new Size(140, 35);
            this.btnScanFromFile.TabIndex = 1;
            this.btnScanFromFile.Text = "📂 Scan from File";
            this.btnScanFromFile.UseVisualStyleBackColor = true;
            this.btnScanFromFile.Click += new EventHandler(this.btnScanFromFile_Click);

            this.btnScanFromClipboard.Location = new Point(325, 30);
            this.btnScanFromClipboard.Name = "btnScanFromClipboard";
            this.btnScanFromClipboard.Size = new Size(160, 35);
            this.btnScanFromClipboard.TabIndex = 2;
            this.btnScanFromClipboard.Text = "📋 Scan from Clipboard";
            this.btnScanFromClipboard.UseVisualStyleBackColor = true;
            this.btnScanFromClipboard.Click += new EventHandler(this.btnScanFromClipboard_Click);

            this.txtQrContent.Location = new Point(15, 80);
            this.txtQrContent.Multiline = true;
            this.txtQrContent.Name = "txtQrContent";
            this.txtQrContent.PlaceholderText = "Or paste QR content manually (format: alias:publicKeyBase64)";
            this.txtQrContent.ScrollBars = ScrollBars.Vertical;
            this.txtQrContent.Size = new Size(630, 70);
            this.txtQrContent.TabIndex = 3;

            this.btnImportManual.Location = new Point(15, 158);
            this.btnImportManual.Name = "btnImportManual";
            this.btnImportManual.Size = new Size(120, 30);
            this.btnImportManual.TabIndex = 4;
            this.btnImportManual.Text = "⬇️ Import Key";
            this.btnImportManual.UseVisualStyleBackColor = true;
            this.btnImportManual.Click += new EventHandler(this.btnImportManual_Click);

            this.lblQrStatus.Location = new Point(145, 158);
            this.lblQrStatus.Name = "lblQrStatus";
            this.lblQrStatus.Size = new Size(500, 30);
            this.lblQrStatus.TabIndex = 5;
            this.lblQrStatus.TextAlign = ContentAlignment.MiddleLeft;

            // 
            // grpStoredKeys
            // 
            this.grpStoredKeys.Controls.Add(this.lstKeys);
            this.grpStoredKeys.Controls.Add(this.btnRefreshKeys);
            this.grpStoredKeys.Controls.Add(this.btnDeleteKey);
            this.grpStoredKeys.Controls.Add(this.txtKeyDetails);
            this.grpStoredKeys.Location = new Point(13, 230);
            this.grpStoredKeys.Name = "grpStoredKeys";
            this.grpStoredKeys.Size = new Size(966, 370);
            this.grpStoredKeys.TabIndex = 1;
            this.grpStoredKeys.TabStop = false;
            this.grpStoredKeys.Text = "Stored Public Keys";

            this.lstKeys.FormattingEnabled = true;
            this.lstKeys.ItemHeight = 20;
            this.lstKeys.Location = new Point(15, 30);
            this.lstKeys.Name = "lstKeys";
            this.lstKeys.Size = new Size(300, 284);
            this.lstKeys.TabIndex = 0;
            this.lstKeys.SelectedIndexChanged += new EventHandler(this.lstKeys_SelectedIndexChanged);

            this.btnRefreshKeys.Location = new Point(15, 325);
            this.btnRefreshKeys.Name = "btnRefreshKeys";
            this.btnRefreshKeys.Size = new Size(100, 30);
            this.btnRefreshKeys.TabIndex = 1;
            this.btnRefreshKeys.Text = "🔄 Refresh";
            this.btnRefreshKeys.UseVisualStyleBackColor = true;
            this.btnRefreshKeys.Click += new EventHandler(this.btnRefreshKeys_Click);

            this.btnDeleteKey.Location = new Point(125, 325);
            this.btnDeleteKey.Name = "btnDeleteKey";
            this.btnDeleteKey.Size = new Size(100, 30);
            this.btnDeleteKey.TabIndex = 2;
            this.btnDeleteKey.Text = "🗑️ Delete";
            this.btnDeleteKey.UseVisualStyleBackColor = true;
            this.btnDeleteKey.Click += new EventHandler(this.btnDeleteKey_Click);

            this.txtKeyDetails.Location = new Point(330, 30);
            this.txtKeyDetails.Multiline = true;
            this.txtKeyDetails.Name = "txtKeyDetails";
            this.txtKeyDetails.ReadOnly = true;
            this.txtKeyDetails.ScrollBars = ScrollBars.Both;
            this.txtKeyDetails.Size = new Size(620, 325);
            this.txtKeyDetails.TabIndex = 3;
            this.txtKeyDetails.Font = new Font("Consolas", 9F);

            // 
            // tabEncrypt - Encrypt Messages
            // 
            this.tabEncrypt.Controls.Add(this.grpEncrypt);
            this.tabEncrypt.Location = new Point(4, 29);
            this.tabEncrypt.Name = "tabEncrypt";
            this.tabEncrypt.Padding = new Padding(10);
            this.tabEncrypt.Size = new Size(992, 617);
            this.tabEncrypt.TabIndex = 1;
            this.tabEncrypt.Text = "🔒 Encrypt";
            this.tabEncrypt.UseVisualStyleBackColor = true;

            // 
            // grpEncrypt
            // 
            this.grpEncrypt.Controls.Add(this.lblSelectKey);
            this.grpEncrypt.Controls.Add(this.cboKeys);
            this.grpEncrypt.Controls.Add(this.lblMessage);
            this.grpEncrypt.Controls.Add(this.txtMessage);
            this.grpEncrypt.Controls.Add(this.lblCharCount);
            this.grpEncrypt.Controls.Add(this.btnEncrypt);
            this.grpEncrypt.Controls.Add(this.txtEncryptedResult);
            this.grpEncrypt.Controls.Add(this.btnCopyEncrypted);
            this.grpEncrypt.Controls.Add(this.picQrCode);
            this.grpEncrypt.Controls.Add(this.btnSaveQrCode);
            this.grpEncrypt.Location = new Point(13, 13);
            this.grpEncrypt.Name = "grpEncrypt";
            this.grpEncrypt.Size = new Size(966, 590);
            this.grpEncrypt.TabIndex = 0;
            this.grpEncrypt.TabStop = false;
            this.grpEncrypt.Text = "Encrypt Message with Public Key";

            this.lblSelectKey.AutoSize = true;
            this.lblSelectKey.Location = new Point(15, 35);
            this.lblSelectKey.Name = "lblSelectKey";
            this.lblSelectKey.Size = new Size(75, 20);
            this.lblSelectKey.TabIndex = 0;
            this.lblSelectKey.Text = "Select Key:";

            this.cboKeys.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cboKeys.FormattingEnabled = true;
            this.cboKeys.Location = new Point(100, 32);
            this.cboKeys.Name = "cboKeys";
            this.cboKeys.Size = new Size(250, 28);
            this.cboKeys.TabIndex = 1;

            this.lblMessage.AutoSize = true;
            this.lblMessage.Location = new Point(15, 75);
            this.lblMessage.Name = "lblMessage";
            this.lblMessage.Size = new Size(68, 20);
            this.lblMessage.TabIndex = 2;
            this.lblMessage.Text = "Message:";

            this.txtMessage.Location = new Point(15, 100);
            this.txtMessage.Multiline = true;
            this.txtMessage.Name = "txtMessage";
            this.txtMessage.ScrollBars = ScrollBars.Vertical;
            this.txtMessage.Size = new Size(450, 120);
            this.txtMessage.TabIndex = 3;
            this.txtMessage.TextChanged += new EventHandler(this.txtMessage_TextChanged);

            this.lblCharCount.AutoSize = true;
            this.lblCharCount.Location = new Point(15, 225);
            this.lblCharCount.Name = "lblCharCount";
            this.lblCharCount.Size = new Size(100, 20);
            this.lblCharCount.TabIndex = 4;
            this.lblCharCount.Text = "0 / 190 bytes";

            this.btnEncrypt.Location = new Point(15, 255);
            this.btnEncrypt.Name = "btnEncrypt";
            this.btnEncrypt.Size = new Size(120, 35);
            this.btnEncrypt.TabIndex = 5;
            this.btnEncrypt.Text = "🔐 Encrypt";
            this.btnEncrypt.UseVisualStyleBackColor = true;
            this.btnEncrypt.Click += new EventHandler(this.btnEncrypt_Click);

            this.txtEncryptedResult.Location = new Point(15, 305);
            this.txtEncryptedResult.Multiline = true;
            this.txtEncryptedResult.Name = "txtEncryptedResult";
            this.txtEncryptedResult.ReadOnly = true;
            this.txtEncryptedResult.ScrollBars = ScrollBars.Both;
            this.txtEncryptedResult.Size = new Size(450, 200);
            this.txtEncryptedResult.TabIndex = 6;
            this.txtEncryptedResult.Font = new Font("Consolas", 9F);

            this.btnCopyEncrypted.Location = new Point(15, 515);
            this.btnCopyEncrypted.Name = "btnCopyEncrypted";
            this.btnCopyEncrypted.Size = new Size(150, 30);
            this.btnCopyEncrypted.TabIndex = 7;
            this.btnCopyEncrypted.Text = "📋 Copy to Clipboard";
            this.btnCopyEncrypted.UseVisualStyleBackColor = true;
            this.btnCopyEncrypted.Click += new EventHandler(this.btnCopyEncrypted_Click);

            this.picQrCode.BorderStyle = BorderStyle.FixedSingle;
            this.picQrCode.Location = new Point(500, 100);
            this.picQrCode.Name = "picQrCode";
            this.picQrCode.Size = new Size(400, 400);
            this.picQrCode.SizeMode = PictureBoxSizeMode.Zoom;
            this.picQrCode.TabIndex = 8;
            this.picQrCode.TabStop = false;

            this.btnSaveQrCode.Location = new Point(500, 515);
            this.btnSaveQrCode.Name = "btnSaveQrCode";
            this.btnSaveQrCode.Size = new Size(150, 30);
            this.btnSaveQrCode.TabIndex = 9;
            this.btnSaveQrCode.Text = "💾 Save QR Code";
            this.btnSaveQrCode.UseVisualStyleBackColor = true;
            this.btnSaveQrCode.Click += new EventHandler(this.btnSaveQrCode_Click);

            // 
            // tabSend - Send Messages
            // 
            this.tabSend.Controls.Add(this.grpDelivery);
            this.tabSend.Controls.Add(this.grpDeliveryConfig);
            this.tabSend.Location = new Point(4, 29);
            this.tabSend.Name = "tabSend";
            this.tabSend.Padding = new Padding(10);
            this.tabSend.Size = new Size(992, 617);
            this.tabSend.TabIndex = 2;
            this.tabSend.Text = "📤 Send";
            this.tabSend.UseVisualStyleBackColor = true;

            // 
            // grpDelivery
            // 
            this.grpDelivery.Controls.Add(this.lblDeliveryService);
            this.grpDelivery.Controls.Add(this.cboDeliveryService);
            this.grpDelivery.Controls.Add(this.lblRecipient);
            this.grpDelivery.Controls.Add(this.txtRecipient);
            this.grpDelivery.Controls.Add(this.btnSendMessage);
            this.grpDelivery.Controls.Add(this.btnSendQrCode);
            this.grpDelivery.Controls.Add(this.lblSendStatus);
            this.grpDelivery.Location = new Point(13, 13);
            this.grpDelivery.Name = "grpDelivery";
            this.grpDelivery.Size = new Size(470, 200);
            this.grpDelivery.TabIndex = 0;
            this.grpDelivery.TabStop = false;
            this.grpDelivery.Text = "Send Encrypted Message";

            this.lblDeliveryService.AutoSize = true;
            this.lblDeliveryService.Location = new Point(15, 35);
            this.lblDeliveryService.Name = "lblDeliveryService";
            this.lblDeliveryService.Size = new Size(113, 20);
            this.lblDeliveryService.TabIndex = 0;
            this.lblDeliveryService.Text = "Delivery Service:";

            this.cboDeliveryService.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cboDeliveryService.FormattingEnabled = true;
            this.cboDeliveryService.Location = new Point(140, 32);
            this.cboDeliveryService.Name = "cboDeliveryService";
            this.cboDeliveryService.Size = new Size(200, 28);
            this.cboDeliveryService.TabIndex = 1;
            this.cboDeliveryService.SelectedIndexChanged += new EventHandler(this.cboDeliveryService_SelectedIndexChanged);

            this.lblRecipient.AutoSize = true;
            this.lblRecipient.Location = new Point(15, 75);
            this.lblRecipient.Name = "lblRecipient";
            this.lblRecipient.Size = new Size(70, 20);
            this.lblRecipient.TabIndex = 2;
            this.lblRecipient.Text = "Recipient:";

            this.txtRecipient.Location = new Point(140, 72);
            this.txtRecipient.Name = "txtRecipient";
            this.txtRecipient.PlaceholderText = "Phone number, email, or username";
            this.txtRecipient.Size = new Size(310, 27);
            this.txtRecipient.TabIndex = 3;

            this.btnSendMessage.Location = new Point(15, 115);
            this.btnSendMessage.Name = "btnSendMessage";
            this.btnSendMessage.Size = new Size(140, 35);
            this.btnSendMessage.TabIndex = 4;
            this.btnSendMessage.Text = "📨 Send Message";
            this.btnSendMessage.UseVisualStyleBackColor = true;
            this.btnSendMessage.Click += new EventHandler(this.btnSendMessage_Click);

            this.btnSendQrCode.Location = new Point(165, 115);
            this.btnSendQrCode.Name = "btnSendQrCode";
            this.btnSendQrCode.Size = new Size(140, 35);
            this.btnSendQrCode.TabIndex = 5;
            this.btnSendQrCode.Text = "📱 Send QR Code";
            this.btnSendQrCode.UseVisualStyleBackColor = true;
            this.btnSendQrCode.Click += new EventHandler(this.btnSendQrCode_Click);

            this.lblSendStatus.Location = new Point(15, 160);
            this.lblSendStatus.Name = "lblSendStatus";
            this.lblSendStatus.Size = new Size(440, 25);
            this.lblSendStatus.TabIndex = 6;
            this.lblSendStatus.TextAlign = ContentAlignment.MiddleLeft;

            // 
            // grpDeliveryConfig
            // 
            this.grpDeliveryConfig.Controls.Add(this.lblConfigInfo);
            this.grpDeliveryConfig.Controls.Add(this.dgvConfig);
            this.grpDeliveryConfig.Controls.Add(this.btnSaveConfig);
            this.grpDeliveryConfig.Location = new Point(13, 230);
            this.grpDeliveryConfig.Name = "grpDeliveryConfig";
            this.grpDeliveryConfig.Size = new Size(470, 370);
            this.grpDeliveryConfig.TabIndex = 1;
            this.grpDeliveryConfig.TabStop = false;
            this.grpDeliveryConfig.Text = "Service Configuration";

            this.lblConfigInfo.AutoSize = true;
            this.lblConfigInfo.Location = new Point(15, 30);
            this.lblConfigInfo.Name = "lblConfigInfo";
            this.lblConfigInfo.Size = new Size(200, 20);
            this.lblConfigInfo.TabIndex = 0;
            this.lblConfigInfo.Text = "Configure delivery service settings";

            this.dgvConfig.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvConfig.Location = new Point(15, 60);
            this.dgvConfig.Name = "dgvConfig";
            this.dgvConfig.RowHeadersWidth = 51;
            this.dgvConfig.Size = new Size(440, 260);
            this.dgvConfig.TabIndex = 1;

            this.btnSaveConfig.Location = new Point(15, 330);
            this.btnSaveConfig.Name = "btnSaveConfig";
            this.btnSaveConfig.Size = new Size(120, 30);
            this.btnSaveConfig.TabIndex = 2;
            this.btnSaveConfig.Text = "💾 Save Config";
            this.btnSaveConfig.UseVisualStyleBackColor = true;
            this.btnSaveConfig.Click += new EventHandler(this.btnSaveConfig_Click);

            // 
            // statusStrip
            // 
            this.statusStrip.ImageScalingSize = new Size(20, 20);
            this.statusStrip.Items.AddRange(new ToolStripItem[] { this.statusLabel });
            this.statusStrip.Location = new Point(0, 653);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new Size(1000, 26);
            this.statusStrip.TabIndex = 1;
            this.statusStrip.Text = "statusStrip1";

            this.statusLabel.Name = "statusLabel";
            this.statusLabel.Size = new Size(50, 20);
            this.statusLabel.Text = "Ready";

            // 
            // Form1
            // 
            this.AutoScaleDimensions = new SizeF(8F, 20F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(1000, 680);
            this.Controls.Add(this.tabControl);
            this.Controls.Add(this.statusStrip);
            this.MinimumSize = new Size(1020, 730);
            this.Name = "Form1";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "PoorMansHSM Test Application";
            this.Load += new EventHandler(this.Form1_Load);
            
            this.tabControl.ResumeLayout(false);
            this.tabKeys.ResumeLayout(false);
            this.grpImportKey.ResumeLayout(false);
            this.grpImportKey.PerformLayout();
            this.grpStoredKeys.ResumeLayout(false);
            this.grpStoredKeys.PerformLayout();
            this.tabEncrypt.ResumeLayout(false);
            this.grpEncrypt.ResumeLayout(false);
            this.grpEncrypt.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picQrCode)).EndInit();
            this.tabSend.ResumeLayout(false);
            this.grpDelivery.ResumeLayout(false);
            this.grpDelivery.PerformLayout();
            this.grpDeliveryConfig.ResumeLayout(false);
            this.grpDeliveryConfig.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConfig)).EndInit();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private TabControl tabControl;
        private TabPage tabKeys;
        private TabPage tabEncrypt;
        private TabPage tabSend;

        // Keys Tab
        private GroupBox grpImportKey;
        private Button btnScanFromWebcam;
        private Button btnScanFromFile;
        private Button btnScanFromClipboard;
        private TextBox txtQrContent;
        private Button btnImportManual;
        private Label lblQrStatus;

        private GroupBox grpStoredKeys;
        private ListBox lstKeys;
        private Button btnRefreshKeys;
        private Button btnDeleteKey;
        private TextBox txtKeyDetails;

        // Encrypt Tab
        private GroupBox grpEncrypt;
        private Label lblSelectKey;
        private ComboBox cboKeys;
        private Label lblMessage;
        private TextBox txtMessage;
        private Label lblCharCount;
        private Button btnEncrypt;
        private TextBox txtEncryptedResult;
        private Button btnCopyEncrypted;
        private PictureBox picQrCode;
        private Button btnSaveQrCode;

        // Send Tab
        private GroupBox grpDelivery;
        private Label lblDeliveryService;
        private ComboBox cboDeliveryService;
        private Label lblRecipient;
        private TextBox txtRecipient;
        private Button btnSendMessage;
        private Button btnSendQrCode;
        private Label lblSendStatus;

        private GroupBox grpDeliveryConfig;
        private Label lblConfigInfo;
        private DataGridView dgvConfig;
        private Button btnSaveConfig;

        // Status
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;
    }
}

