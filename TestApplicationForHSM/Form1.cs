using System.Data;
using System.Text;
using TestApplicationForHSM.Interfaces;
using TestApplicationForHSM.Services;
using TestApplicationForHSM.Services.MessageDelivery;

namespace TestApplicationForHSM
{
    public partial class Form1 : Form
    {
        private readonly IPublicKeyStore _publicKeyStore;
        private readonly IMessageEncryptor _messageEncryptor;
        private readonly IQrCodeGenerator _qrCodeGenerator;
        private readonly IQrCodeScanner _qrCodeScanner;
        private readonly List<IMessageDeliveryService> _deliveryServices;

        private string? _lastEncryptedMessage;
        private byte[]? _lastQrCodeBytes;

        public Form1()
        {
            InitializeComponent();

            // Initialize services
            _publicKeyStore = new FilePublicKeyStore();
            _messageEncryptor = new RsaMessageEncryptor(_publicKeyStore);
            _qrCodeGenerator = new ZXingQrCodeGenerator();
            _qrCodeScanner = new ZXingQrCodeScanner();

            // Initialize delivery services
            _deliveryServices = new List<IMessageDeliveryService>
            {
                new ClipboardDeliveryService(),
                new WhatsAppDeliveryService(),
                new TelegramDeliveryService(),
                new SignalDeliveryService(),
                new EmailDeliveryService()
            };
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            await RefreshKeysListAsync();
            LoadDeliveryServices();
            UpdateStatus("Ready");
        }

        #region Keys Tab Event Handlers

        private async void btnScanFromFile_Click(object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Select QR Code Image",
                Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files|*.*"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                UpdateStatus("Scanning QR code from file...");
                var content = await _qrCodeScanner.ScanFromImageAsync(dialog.FileName);

                if (!string.IsNullOrEmpty(content))
                {
                    txtQrContent.Text = content;
                    lblQrStatus.Text = "? QR code scanned successfully";
                    lblQrStatus.ForeColor = Color.Green;
                    UpdateStatus("QR code scanned");
                }
                else
                {
                    lblQrStatus.Text = "? No QR code found in image";
                    lblQrStatus.ForeColor = Color.Red;
                    UpdateStatus("Failed to scan QR code");
                }
            }
        }

        private async void btnScanFromClipboard_Click(object sender, EventArgs e)
        {
            UpdateStatus("Scanning QR code from clipboard...");
            var content = await _qrCodeScanner.ScanFromClipboardAsync();

            if (!string.IsNullOrEmpty(content))
            {
                txtQrContent.Text = content;
                lblQrStatus.Text = "? QR code scanned from clipboard";
                lblQrStatus.ForeColor = Color.Green;
                UpdateStatus("QR code scanned from clipboard");
            }
            else
            {
                lblQrStatus.Text = "? No QR code found in clipboard";
                lblQrStatus.ForeColor = Color.Red;
                UpdateStatus("No QR code in clipboard");
            }
        }

        private async void btnImportManual_Click(object sender, EventArgs e)
        {
            var content = txtQrContent.Text.Trim();
            if (string.IsNullOrEmpty(content))
            {
                MessageBox.Show("Please scan or paste QR code content first.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UpdateStatus("Importing key...");
            var alias = await _publicKeyStore.ImportFromQrCodeAsync(content);

            if (alias != null)
            {
                lblQrStatus.Text = $"? Key '{alias}' imported successfully";
                lblQrStatus.ForeColor = Color.Green;
                txtQrContent.Clear();
                await RefreshKeysListAsync();
                UpdateStatus($"Key '{alias}' imported");
            }
            else
            {
                lblQrStatus.Text = "? Invalid key format. Expected: alias:publicKeyBase64";
                lblQrStatus.ForeColor = Color.Red;
                UpdateStatus("Failed to import key");
            }
        }

        private async void btnRefreshKeys_Click(object sender, EventArgs e)
        {
            await RefreshKeysListAsync();
            UpdateStatus("Keys refreshed");
        }

        private async void btnDeleteKey_Click(object sender, EventArgs e)
        {
            if (lstKeys.SelectedItem is not string alias)
            {
                MessageBox.Show("Please select a key to delete.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var result = MessageBox.Show($"Are you sure you want to delete the key '{alias}'?",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                await _publicKeyStore.DeletePublicKeyAsync(alias);
                await RefreshKeysListAsync();
                txtKeyDetails.Clear();
                UpdateStatus($"Key '{alias}' deleted");
            }
        }

        private async void lstKeys_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lstKeys.SelectedItem is not string alias)
            {
                txtKeyDetails.Clear();
                return;
            }

            var keys = await _publicKeyStore.GetAllPublicKeysAsync();
            var keyInfo = keys.FirstOrDefault(k => k.Alias == alias);

            if (keyInfo != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Alias: {keyInfo.Alias}");
                sb.AppendLine($"Imported: {keyInfo.ImportedAt:yyyy-MM-dd HH:mm:ss}");
                if (keyInfo.LastUsedAt.HasValue)
                    sb.AppendLine($"Last Used: {keyInfo.LastUsedAt.Value:yyyy-MM-dd HH:mm:ss}");
                if (!string.IsNullOrEmpty(keyInfo.Description))
                    sb.AppendLine($"Description: {keyInfo.Description}");
                sb.AppendLine();
                sb.AppendLine("Public Key (Base64):");
                sb.AppendLine(FormatBase64(keyInfo.PublicKeyBase64, 64));

                txtKeyDetails.Text = sb.ToString();
            }
        }

        #endregion

        #region Encrypt Tab Event Handlers

        private void txtMessage_TextChanged(object sender, EventArgs e)
        {
            var bytes = Encoding.UTF8.GetBytes(txtMessage.Text);
            var maxBytes = _messageEncryptor.MaxMessageLength;
            
            lblCharCount.Text = $"{bytes.Length} / {maxBytes} bytes";
            lblCharCount.ForeColor = bytes.Length > maxBytes ? Color.Red : Color.Black;
        }

        private async void btnEncrypt_Click(object sender, EventArgs e)
        {
            if (cboKeys.SelectedItem is not string alias)
            {
                MessageBox.Show("Please select a key.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var message = txtMessage.Text;
            if (string.IsNullOrEmpty(message))
            {
                MessageBox.Show("Please enter a message to encrypt.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Validate message
            var (isValid, errorMessage) = await _messageEncryptor.ValidateMessageAsync(alias, message);
            if (!isValid)
            {
                MessageBox.Show(errorMessage, "Validation Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                UpdateStatus("Encrypting message...");
                
                _lastEncryptedMessage = await _messageEncryptor.EncryptMessageAsync(alias, message);
                txtEncryptedResult.Text = _lastEncryptedMessage;

                // Generate QR code
                _lastQrCodeBytes = _qrCodeGenerator.GenerateQrCodeBytes(_lastEncryptedMessage, 400, 400);
                using var ms = new MemoryStream(_lastQrCodeBytes);
                picQrCode.Image?.Dispose();
                picQrCode.Image = Image.FromStream(ms);

                UpdateStatus("Message encrypted successfully");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Encryption failed: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatus("Encryption failed");
            }
        }

        private void btnCopyEncrypted_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtEncryptedResult.Text))
            {
                MessageBox.Show("No encrypted message to copy.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Clipboard.SetText(txtEncryptedResult.Text);
            UpdateStatus("Encrypted message copied to clipboard");
        }

        private void btnSaveQrCode_Click(object sender, EventArgs e)
        {
            if (_lastQrCodeBytes == null)
            {
                MessageBox.Show("No QR code to save. Please encrypt a message first.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Title = "Save QR Code",
                Filter = "PNG Image|*.png|JPEG Image|*.jpg|All Files|*.*",
                DefaultExt = "png",
                FileName = "encrypted_message_qr.png"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                File.WriteAllBytes(dialog.FileName, _lastQrCodeBytes);
                UpdateStatus($"QR code saved to {dialog.FileName}");
            }
        }

        #endregion

        #region Send Tab Event Handlers

        private void cboDeliveryService_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadServiceConfiguration();
        }

        private async void btnSendMessage_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_lastEncryptedMessage))
            {
                MessageBox.Show("Please encrypt a message first on the Encrypt tab.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await SendViaSelectedServiceAsync(_lastEncryptedMessage, isQrCode: false);
        }

        private async void btnSendQrCode_Click(object sender, EventArgs e)
        {
            if (_lastQrCodeBytes == null)
            {
                MessageBox.Show("Please encrypt a message first on the Encrypt tab.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await SendViaSelectedServiceAsync(null, isQrCode: true);
        }

        private async void btnSaveConfig_Click(object sender, EventArgs e)
        {
            if (cboDeliveryService.SelectedIndex < 0)
                return;

            var service = _deliveryServices[cboDeliveryService.SelectedIndex];
            var settings = new Dictionary<string, string>();

            foreach (DataGridViewRow row in dgvConfig.Rows)
            {
                if (row.Cells[0].Value is string key && row.Cells[1].Value is string value)
                {
                    settings[key] = value;
                }
            }

            await service.ConfigureAsync(settings);
            
            var isAvailable = await service.IsAvailableAsync();
            lblSendStatus.Text = isAvailable ? "? Service configured" : "?? Configuration incomplete";
            lblSendStatus.ForeColor = isAvailable ? Color.Green : Color.Orange;
            
            UpdateStatus("Configuration saved");
        }

        #endregion

        #region Helper Methods

        private async Task RefreshKeysListAsync()
        {
            var keys = await _publicKeyStore.GetAllPublicKeysAsync();
            var keyList = keys.Select(k => k.Alias).ToList();

            lstKeys.DataSource = null;
            lstKeys.DataSource = keyList;

            cboKeys.DataSource = null;
            cboKeys.DataSource = keyList.ToList();
        }

        private void LoadDeliveryServices()
        {
            cboDeliveryService.Items.Clear();
            foreach (var service in _deliveryServices)
            {
                cboDeliveryService.Items.Add($"{service.ServiceIcon} {service.ServiceName}");
            }

            if (cboDeliveryService.Items.Count > 0)
            {
                cboDeliveryService.SelectedIndex = 0;
            }
        }

        private void LoadServiceConfiguration()
        {
            if (cboDeliveryService.SelectedIndex < 0)
                return;

            var service = _deliveryServices[cboDeliveryService.SelectedIndex];
            var requirements = service.GetConfigurationRequirements().ToList();

            dgvConfig.Columns.Clear();
            dgvConfig.Columns.Add("Setting", "Setting");
            dgvConfig.Columns.Add("Value", "Value");
            dgvConfig.Columns[0].Width = 150;
            dgvConfig.Columns[1].Width = 270;
            dgvConfig.Columns[0].ReadOnly = true;

            dgvConfig.Rows.Clear();
            foreach (var requirement in requirements)
            {
                dgvConfig.Rows.Add(requirement, "");
            }

            if (requirements.Count == 0)
            {
                lblConfigInfo.Text = $"? {service.ServiceName} requires no additional configuration";
            }
            else
            {
                lblConfigInfo.Text = $"Configure settings for {service.ServiceName}:";
            }
        }

        private async Task SendViaSelectedServiceAsync(string? message, bool isQrCode)
        {
            if (cboDeliveryService.SelectedIndex < 0)
            {
                MessageBox.Show("Please select a delivery service.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var recipient = txtRecipient.Text.Trim();
            var service = _deliveryServices[cboDeliveryService.SelectedIndex];

            // Check if service is available
            var isAvailable = await service.IsAvailableAsync();
            if (!isAvailable)
            {
                MessageBox.Show($"{service.ServiceName} is not configured. Please configure it first.", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                UpdateStatus($"Sending via {service.ServiceName}...");
                bool success;

                if (isQrCode && _lastQrCodeBytes != null)
                {
                    success = await service.SendQrCodeAsync(recipient, _lastQrCodeBytes);
                }
                else if (!string.IsNullOrEmpty(message))
                {
                    success = await service.SendMessageAsync(recipient, message);
                }
                else
                {
                    success = false;
                }

                if (success)
                {
                    lblSendStatus.Text = $"? Sent via {service.ServiceName}";
                    lblSendStatus.ForeColor = Color.Green;
                    UpdateStatus($"Message sent via {service.ServiceName}");
                }
                else
                {
                    lblSendStatus.Text = $"? Failed to send via {service.ServiceName}";
                    lblSendStatus.ForeColor = Color.Red;
                    UpdateStatus("Failed to send message");
                }
            }
            catch (Exception ex)
            {
                lblSendStatus.Text = $"? Error: {ex.Message}";
                lblSendStatus.ForeColor = Color.Red;
                UpdateStatus("Error sending message");
            }
        }

        private void UpdateStatus(string message)
        {
            statusLabel.Text = message;
        }

        private static string FormatBase64(string base64, int lineLength)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < base64.Length; i += lineLength)
            {
                sb.AppendLine(base64.Substring(i, Math.Min(lineLength, base64.Length - i)));
            }
            return sb.ToString().TrimEnd();
        }

        #endregion

        private async void btnScanFromWebcam_Click(object sender, EventArgs e)
        {
            try
            {
                UpdateStatus("Opening webcam scanner...");
                var content = await _qrCodeScanner.ScanFromCameraAsync();

                if (!string.IsNullOrEmpty(content))
                {
                    txtQrContent.Text = content;
                    lblQrStatus.Text = "✅ QR code scanned from webcam";
                    lblQrStatus.ForeColor = Color.Green;
                    UpdateStatus("QR code scanned from webcam");
                }
                else
                {
                    lblQrStatus.Text = "ℹ️ Webcam scan cancelled or no QR code found";
                    lblQrStatus.ForeColor = Color.Gray;
                    UpdateStatus("Webcam scan cancelled");
                }
            }
            catch (Exception ex)
            {
                lblQrStatus.Text = $"❌ Webcam error: {ex.Message}";
                lblQrStatus.ForeColor = Color.Red;
                UpdateStatus("Webcam scan failed");
            }
        }
    }
}
