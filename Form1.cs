using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Tesseract;

namespace OCRChecker
{
    public partial class Form1 : Form
    {
        private ComboBox cboDevices;
        private Button btnRefreshDevices;
        private Button btnCapture;
        private PictureBox pictureBox;
        private RichTextBox txtResult;
        private CheckBox chkThai;
        private CheckBox chkEnglish;
        private Label lblStatus;
        private string adbPath;
        private string tessdataPath;

        public Form1()
        {
            InitializeComponent();
            SetupPaths();
            LoadDevices();
        }

        private void InitializeComponent()
        {
            this.Text = "OCR Checker - Screenshot and Text Recognition";
            this.Size = new Size(1200, 800);
            this.StartPosition = FormStartPosition.CenterScreen;

            var lblDevice = new Label { Text = "Device:", Location = new Point(10, 15), AutoSize = true };
            cboDevices = new ComboBox { Location = new Point(60, 12), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            btnRefreshDevices = new Button { Text = "Refresh", Location = new Point(370, 10), Width = 80 };
            btnRefreshDevices.Click += (s, e) => LoadDevices();

            chkEnglish = new CheckBox { Text = "English", Location = new Point(470, 14), Checked = true, AutoSize = true };
            chkThai = new CheckBox { Text = "Thai", Location = new Point(550, 14), Checked = false, AutoSize = true };

            btnCapture = new Button { Text = "Capture and OCR", Location = new Point(630, 10), Width = 120, Height = 25 };
            btnCapture.Click += BtnCapture_Click;

            lblStatus = new Label { Text = "Ready", Location = new Point(760, 15), AutoSize = true };

            pictureBox = new PictureBox
            {
                Location = new Point(10, 50),
                Size = new Size(580, 700),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            txtResult = new RichTextBox
            {
                Location = new Point(600, 50),
                Size = new Size(580, 700),
                Font = new Font("Consolas", 10),
                ReadOnly = true
            };

            this.Controls.AddRange(new Control[] { 
                lblDevice, cboDevices, btnRefreshDevices, 
                chkEnglish, chkThai, btnCapture, lblStatus,
                pictureBox, txtResult 
            });
        }

        private void SetupPaths()
        {
            var possibleAdbPaths = new string[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "platform-tools", "adb.exe"),
                @"D:\CreateRealFB\CreateFBRealPhone\platform-tools\adb.exe",
                @"C:\platform-tools\adb.exe"
            };
            adbPath = possibleAdbPaths.FirstOrDefault(File.Exists) ?? "adb";

            tessdataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");
            if (!Directory.Exists(tessdataPath))
            {
                Directory.CreateDirectory(tessdataPath);
                MessageBox.Show(
                    "Please download traineddata files to:" + Environment.NewLine + tessdataPath + Environment.NewLine + Environment.NewLine +
                    "eng.traineddata: https://github.com/tesseract-ocr/tessdata/raw/main/eng.traineddata" + Environment.NewLine +
                    "tha.traineddata: https://github.com/tesseract-ocr/tessdata/raw/main/tha.traineddata",
                    "Tessdata Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void LoadDevices()
        {
            cboDevices.Items.Clear();
            try
            {
                var result = RunAdbCommand("devices");
                var lines = result.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines.Skip(1))
                {
                    if (line.Contains("device") && !line.Contains("offline"))
                    {
                        var deviceId = line.Split('\t')[0].Trim();
                        cboDevices.Items.Add(deviceId);
                    }
                }
                if (cboDevices.Items.Count > 0)
                    cboDevices.SelectedIndex = 0;
                lblStatus.Text = "Found " + cboDevices.Items.Count + " device(s)";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Error: " + ex.Message;
            }
        }

        private async void BtnCapture_Click(object sender, EventArgs e)
        {
            if (cboDevices.SelectedItem == null)
            {
                MessageBox.Show("Please select a device first.", "No Device", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnCapture.Enabled = false;
            lblStatus.Text = "Capturing...";
            txtResult.Clear();

            try
            {
                var deviceId = cboDevices.SelectedItem.ToString();
                var screenshotPath = Path.Combine(Path.GetTempPath(), "screenshot_" + deviceId.Replace(":", "_") + ".png");

                RunAdbCommand("-s " + deviceId + " shell screencap -p /sdcard/screenshot.png");
                RunAdbCommand("-s " + deviceId + " pull /sdcard/screenshot.png " + screenshotPath);
                RunAdbCommand("-s " + deviceId + " shell rm /sdcard/screenshot.png");

                if (!File.Exists(screenshotPath))
                {
                    lblStatus.Text = "Failed to capture";
                    return;
                }

                var img = Image.FromFile(screenshotPath);
                pictureBox.Image = img;

                lblStatus.Text = "Running OCR...";
                await System.Threading.Tasks.Task.Run(() => PerformOCR(screenshotPath));

                lblStatus.Text = "Done!";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Error: " + ex.Message;
                txtResult.Text = ex.ToString();
            }
            finally
            {
                btnCapture.Enabled = true;
            }
        }

        private void PerformOCR(string imagePath)
        {
            var languages = new List<string>();
            if (chkEnglish.Checked) languages.Add("eng");
            if (chkThai.Checked) languages.Add("tha");
            
            if (languages.Count == 0)
            {
                this.Invoke((Action)(() => txtResult.Text = "Please select at least one language."));
                return;
            }

            var langString = string.Join("+", languages);
            var sb = new StringBuilder();

            try
            {
                using (var engine = new TesseractEngine(tessdataPath, langString, EngineMode.Default))
                using (var img = Pix.LoadFromFile(imagePath))
                using (var page = engine.Process(img))
                {
                    sb.AppendLine("=== FULL TEXT ===");
                    sb.AppendLine(page.GetText());
                    sb.AppendLine();
                    sb.AppendLine("Confidence: " + page.GetMeanConfidence().ToString("P2"));
                    sb.AppendLine();
                    sb.AppendLine("=== WORDS WITH POSITIONS ===");

                    using (var iter = page.GetIterator())
                    {
                        iter.Begin();
                        do
                        {
                            if (iter.TryGetBoundingBox(PageIteratorLevel.Word, out var bounds))
                            {
                                var word = iter.GetText(PageIteratorLevel.Word);
                                if (!string.IsNullOrWhiteSpace(word))
                                {
                                    sb.AppendLine("[" + bounds.X1 + "," + bounds.Y1 + "] " + word.Trim());
                                }
                            }
                        } while (iter.Next(PageIteratorLevel.Word));
                    }
                }

                this.Invoke((Action)(() => txtResult.Text = sb.ToString()));
            }
            catch (Exception ex)
            {
                this.Invoke((Action)(() => txtResult.Text = "OCR Error: " + ex.Message + Environment.NewLine + Environment.NewLine + "Make sure tessdata files exist in:" + Environment.NewLine + tessdataPath));
            }
        }

        private string RunAdbCommand(string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = adbPath,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (var process = Process.Start(psi))
            {
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return output;
            }
        }
    }
}
