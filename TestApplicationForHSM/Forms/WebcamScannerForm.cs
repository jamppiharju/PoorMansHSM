using OpenCvSharp;
using OpenCvSharp.Extensions;
using TestApplicationForHSM.Interfaces;
using ZXing;
using ZXing.Windows.Compatibility;

namespace TestApplicationForHSM.Forms;

/// <summary>
/// Form for scanning QR codes using the webcam
/// </summary>
public class WebcamScannerForm : Form
{
    private readonly PictureBox _pictureBox;
    private readonly Label _statusLabel;
    private readonly Button _cancelButton;
    private readonly ComboBox _cameraSelector;
    private readonly Label _cameraLabel;
    private readonly BarcodeReader _barcodeReader;

    private VideoCapture? _videoCapture;
    private System.Windows.Forms.Timer? _frameTimer;
    private bool _isScanning;
    private string? _scannedContent;

    public string? ScannedContent => _scannedContent;

    public WebcamScannerForm()
    {
        _barcodeReader = new BarcodeReader
        {
            AutoRotate = true,
            Options = new ZXing.Common.DecodingOptions
            {
                TryHarder = true,
                PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE }
            }
        };

        // Form settings
        Text = "?? Webcam QR Code Scanner";
        Size = new System.Drawing.Size(700, 600);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        // Camera selector
        _cameraLabel = new Label
        {
            Text = "Camera:",
            Location = new System.Drawing.Point(15, 18),
            Size = new System.Drawing.Size(60, 25),
            AutoSize = true
        };

        _cameraSelector = new ComboBox
        {
            Location = new System.Drawing.Point(80, 15),
            Size = new System.Drawing.Size(300, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cameraSelector.SelectedIndexChanged += CameraSelector_SelectedIndexChanged;

        // Picture box for webcam feed
        _pictureBox = new PictureBox
        {
            Location = new System.Drawing.Point(15, 50),
            Size = new System.Drawing.Size(654, 440),
            BorderStyle = BorderStyle.FixedSingle,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Black
        };

        // Status label
        _statusLabel = new Label
        {
            Location = new System.Drawing.Point(15, 500),
            Size = new System.Drawing.Size(500, 25),
            Text = "Position QR code in front of the camera...",
            ForeColor = Color.DarkBlue
        };

        // Cancel button
        _cancelButton = new Button
        {
            Text = "Cancel",
            Location = new System.Drawing.Point(580, 510),
            Size = new System.Drawing.Size(90, 35),
            DialogResult = DialogResult.Cancel
        };
        _cancelButton.Click += CancelButton_Click;

        // Add controls
        Controls.Add(_cameraLabel);
        Controls.Add(_cameraSelector);
        Controls.Add(_pictureBox);
        Controls.Add(_statusLabel);
        Controls.Add(_cancelButton);

        CancelButton = _cancelButton;

        // Setup frame timer
        _frameTimer = new System.Windows.Forms.Timer
        {
            Interval = 33 // ~30 FPS
        };
        _frameTimer.Tick += FrameTimer_Tick;

        // Load on shown
        Shown += WebcamScannerForm_Shown;
        FormClosing += WebcamScannerForm_FormClosing;
    }

    private void WebcamScannerForm_Shown(object? sender, EventArgs e)
    {
        LoadCameras();
    }

    private void LoadCameras()
    {
        _cameraSelector.Items.Clear();

        // Try to enumerate cameras by testing indices
        var cameraCount = 0;
        for (int i = 0; i < 10; i++)
        {
            using var testCapture = new VideoCapture(i);
            if (testCapture.IsOpened())
            {
                cameraCount++;
                _cameraSelector.Items.Add($"Camera {i}");
                testCapture.Release();
            }
        }

        if (_cameraSelector.Items.Count > 0)
        {
            _cameraSelector.SelectedIndex = 0;
        }
        else
        {
            _statusLabel.Text = "? No cameras found";
            _statusLabel.ForeColor = Color.Red;
        }
    }

    private void CameraSelector_SelectedIndexChanged(object? sender, EventArgs e)
    {
        StartCamera(_cameraSelector.SelectedIndex);
    }

    private void StartCamera(int cameraIndex)
    {
        StopCamera();

        try
        {
            _videoCapture = new VideoCapture(cameraIndex);
            
            if (!_videoCapture.IsOpened())
            {
                _statusLabel.Text = "? Failed to open camera";
                _statusLabel.ForeColor = Color.Red;
                return;
            }

            // Set camera resolution
            _videoCapture.Set(VideoCaptureProperties.FrameWidth, 640);
            _videoCapture.Set(VideoCaptureProperties.FrameHeight, 480);

            _isScanning = true;
            _frameTimer?.Start();
            
            _statusLabel.Text = "?? Position QR code in front of the camera...";
            _statusLabel.ForeColor = Color.DarkBlue;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"? Camera error: {ex.Message}";
            _statusLabel.ForeColor = Color.Red;
        }
    }

    private void StopCamera()
    {
        _isScanning = false;
        _frameTimer?.Stop();

        if (_videoCapture != null)
        {
            _videoCapture.Release();
            _videoCapture.Dispose();
            _videoCapture = null;
        }
    }

    private void FrameTimer_Tick(object? sender, EventArgs e)
    {
        if (!_isScanning || _videoCapture == null || !_videoCapture.IsOpened())
            return;

        try
        {
            using var frame = new Mat();
            if (!_videoCapture.Read(frame) || frame.Empty())
                return;

            // Convert to bitmap for display
            var bitmap = BitmapConverter.ToBitmap(frame);
            
            // Update picture box
            var oldImage = _pictureBox.Image;
            _pictureBox.Image = bitmap;
            oldImage?.Dispose();

            // Try to decode QR code
            var result = _barcodeReader.Decode(bitmap);
            if (result != null && !string.IsNullOrEmpty(result.Text))
            {
                _scannedContent = result.Text;
                _isScanning = false;
                _frameTimer?.Stop();

                _statusLabel.Text = "? QR code detected!";
                _statusLabel.ForeColor = Color.Green;

                // Small delay to show success message
                Task.Delay(500).ContinueWith(_ =>
                {
                    if (!IsDisposed)
                    {
                        Invoke(() =>
                        {
                            DialogResult = DialogResult.OK;
                            Close();
                        });
                    }
                });
            }
        }
        catch
        {
            // Ignore frame processing errors
        }
    }

    private void CancelButton_Click(object? sender, EventArgs e)
    {
        StopCamera();
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private void WebcamScannerForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        StopCamera();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopCamera();
            _frameTimer?.Dispose();
            _pictureBox.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
