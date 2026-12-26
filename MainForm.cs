using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HammingSimulatorApp
{
    public class MainForm : Form
    {
        private readonly HammingSimulator _simulator;
        private readonly Random _random = new();
        private readonly HashSet<int> _injectedPositions = new();
        private string _currentMemoryState = "";
        private string _originalEncodedState = "";

        // UI Controls
        private TextBox txtDataIn = null!;
        private CheckBox chkSecDed = null!;
        private Button btnEncode = null!;
        private Button btnPreset8 = null!;
        private Button btnPreset16 = null!;
        private Button btnRandom = null!;
        private Button btnReset = null!;
        private FlowLayoutPanel pnlMemory = null!;
        private Button btnDecode = null!;
        private Label lblStatus = null!;
        private Label lblMetrics = null!;
        private TextBox txtDataOut = null!;

        public MainForm()
        {
            _simulator = new HammingSimulator();
            InitializeUI();
        }

        private void InitializeUI()
        {
            Text = "Hamming SEC-DED Code Simulator — BLM230 Bilgisayar Mimarisi";
            Size = new Size(920, 620);
            MinimumSize = new Size(860, 580);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245, 247, 250);

            Label lblHeader = new()
            {
                Text = "Hamming SEC-DED Hata Tespit ve Düzeltme Simülatörü",
                Location = new Point(24, 16),
                AutoSize = true,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };

            Label lblTitle = new()
            {
                Text = "Giriş Verisi (Binary - 0 ve 1):",
                Location = new Point(24, 56),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            txtDataIn = new TextBox
            {
                Location = new Point(24, 82),
                Width = 340,
                Font = new Font("Consolas", 12),
                PlaceholderText = "Örn: 10110010"
            };

            btnEncode = new Button
            {
                Text = "Belleğe Yaz (Encode)",
                Location = new Point(376, 80),
                Width = 175,
                Height = 32,
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnEncode.Click += BtnEncode_Click;

            chkSecDed = new CheckBox
            {
                Text = "SEC-DED Modu (Genel Parite P0 ile Çift Hata Tespiti)",
                Location = new Point(24, 120),
                AutoSize = true,
                Checked = true,
                Font = new Font("Segoe UI", 9.5f)
            };
            chkSecDed.CheckedChanged += (_, _) =>
            {
                if (!string.IsNullOrEmpty(txtDataIn.Text.Trim()))
                    BtnEncode_Click(this, EventArgs.Empty);
            };

            btnPreset8 = CreateQuickButton("8-Bit Örnek", new Point(564, 80), 95, (_, _) =>
            {
                txtDataIn.Text = "10110010";
                BtnEncode_Click(this, EventArgs.Empty);
            });

            btnPreset16 = CreateQuickButton("16-Bit Örnek", new Point(665, 80), 105, (_, _) =>
            {
                txtDataIn.Text = "1101001110100101";
                BtnEncode_Click(this, EventArgs.Empty);
            });

            btnRandom = CreateQuickButton("Rastgele", new Point(776, 80), 95, (_, _) =>
            {
                char[] bits = new char[8];
                for (int i = 0; i < bits.Length; i++)
                    bits[i] = _random.Next(2) == 0 ? '0' : '1';
                txtDataIn.Text = new string(bits);
                BtnEncode_Click(this, EventArgs.Empty);
            });

            Label lblMemoryTitle = new()
            {
                Text = "Bellek Blokları (Yapay bit hatası enjekte etmek için kutulara tıklayın):",
                Location = new Point(24, 156),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            Label lblLegend = new()
            {
                Text = "Renkler:  [Mavi = Parite (Pk)]   [Mor = Genel Parite (P0)]   [Beyaz = Veri (Dm)]   [Kırmızı = Hatalı Bit]   [Altın = Düzeltilen Bit]",
                Location = new Point(24, 180),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(71, 85, 105)
            };

            pnlMemory = new FlowLayoutPanel
            {
                Location = new Point(24, 204),
                Size = new Size(848, 155),
                AutoScroll = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                Padding = new Padding(8)
            };

            btnDecode = new Button
            {
                Text = "Bellekten Oku, Sendrom Hesapla ve Düzelt",
                Location = new Point(24, 376),
                Width = 340,
                Height = 40,
                BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnDecode.Click += BtnDecode_Click;

            btnReset = CreateQuickButton("Hataları Sıfırla", new Point(376, 376), 140, (_, _) =>
            {
                if (string.IsNullOrEmpty(_originalEncodedState)) return;
                _currentMemoryState = _originalEncodedState;
                _injectedPositions.Clear();
                RenderMemoryBlocks();
                lblStatus.Text = "Durum: Bellek ilk kodlanan hatasız durumuna geri döndürüldü.";
                lblStatus.ForeColor = Color.FromArgb(30, 64, 175);
            });
            btnReset.Height = 40;

            lblStatus = new Label
            {
                Text = "Durum: Veri girişi bekleniyor...",
                Location = new Point(24, 432),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.DimGray
            };

            lblMetrics = new Label
            {
                Text = "Sendrom Analizi: -",
                Location = new Point(24, 460),
                AutoSize = true,
                Font = new Font("Consolas", 10),
                ForeColor = Color.FromArgb(51, 65, 85)
            };

            Label lblOutTitle = new()
            {
                Text = "Çıkış Verisi (Okunan / Düzeltilen Veri Bitleri):",
                Location = new Point(24, 498),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            txtDataOut = new TextBox
            {
                Location = new Point(24, 524),
                Width = 340,
                Font = new Font("Consolas", 12),
                ReadOnly = true,
                BackColor = Color.White
            };

            Controls.AddRange(new Control[]
            {
                lblHeader, lblTitle, txtDataIn, btnEncode, chkSecDed,
                btnPreset8, btnPreset16, btnRandom,
                lblMemoryTitle, lblLegend, pnlMemory,
                btnDecode, btnReset, lblStatus, lblMetrics,
                lblOutTitle, txtDataOut
            });
        }

        private static Button CreateQuickButton(string text, Point location, int width, EventHandler onClick)
        {
            Button btn = new()
            {
                Text = text,
                Location = location,
                Width = width,
                Height = 32,
                BackColor = Color.FromArgb(226, 232, 240),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f)
            };
            btn.Click += onClick;
            return btn;
        }

        private void BtnEncode_Click(object? sender, EventArgs e)
        {
            string dataIn = txtDataIn.Text.Trim();
            if (string.IsNullOrEmpty(dataIn))
            {
                MessageBox.Show("Lütfen kodlanacak binary veriyi girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            foreach (char c in dataIn)
            {
                if (c != '0' && c != '1')
                {
                    MessageBox.Show("Lütfen yalnızca 0 ve 1 karakterleri girin.", "Hatalı Giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            bool secDed = chkSecDed.Checked;
            _currentMemoryState = _simulator.Encode(dataIn, secDed);
            _originalEncodedState = _currentMemoryState;
            _injectedPositions.Clear();

            int k = _simulator.CalculateParityBitsCount(dataIn.Length);
            RenderMemoryBlocks();

            string modeName = secDed ? $"SEC-DED ({k} Hamming + 1 P0 genel parite)" : $"Standart SEC ({k} Hamming parite)";
            lblStatus.Text = $"Durum: {dataIn.Length}-bit veri başarıyla belleğe yazıldı. Toplam saklanan bit: {_currentMemoryState.Length}";
            lblStatus.ForeColor = Color.FromArgb(15, 23, 42);
            lblMetrics.Text = $"Mod: {modeName} | Veri Bitleri (m): {dataIn.Length} | Toplam Bellek Biti: {_currentMemoryState.Length}";
            txtDataOut.Text = "";
        }

        private void RenderMemoryBlocks(int? correctedPosition = null, bool verifiedHealthy = false, bool uncorrectableError = false)
        {
            pnlMemory.SuspendLayout();
            pnlMemory.Controls.Clear();

            List<BitCellInfo> cells = _simulator.DescribeBits(_currentMemoryState, chkSecDed.Checked);

            foreach (BitCellInfo cell in cells)
            {
                Color bgColor;
                if (correctedPosition.HasValue && cell.Position == correctedPosition.Value)
                {
                    bgColor = Color.FromArgb(253, 224, 71); // Altın sarısı: sendrom ile tespit edilip düzeltilen bit
                }
                else if (uncorrectableError && _injectedPositions.Contains(cell.Position))
                {
                    bgColor = Color.FromArgb(248, 113, 113); // Kırmızı: düzeltilemeyen çift hata noktaları
                }
                else if (_injectedPositions.Contains(cell.Position))
                {
                    bgColor = Color.Salmon; // Yapay hata enjekte edilmiş bit
                }
                else if (verifiedHealthy)
                {
                    bgColor = cell.IsOverallParity
                        ? Color.FromArgb(216, 180, 254)
                        : cell.IsParity
                            ? Color.FromArgb(191, 219, 254)
                            : Color.FromArgb(187, 247, 208); // Doğrulanmış yeşil veri biti
                }
                else if (cell.IsOverallParity)
                {
                    bgColor = Color.FromArgb(233, 213, 255); // Mor: P0 genel parite
                }
                else if (cell.IsParity)
                {
                    bgColor = Color.FromArgb(219, 234, 254); // Açık mavi: Pk parite bitleri
                }
                else
                {
                    bgColor = Color.White; // Veri bitleri
                }

                Button bitBtn = new()
                {
                    Text = $"{cell.Label}\n{cell.Bit}\n#{cell.Position}",
                    Width = 58,
                    Height = 62,
                    Margin = new Padding(4),
                    Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                    Tag = cell.Position,
                    BackColor = bgColor,
                    FlatStyle = FlatStyle.Flat
                };
                bitBtn.FlatAppearance.BorderColor = Color.FromArgb(148, 163, 184);
                bitBtn.Click += MemoryBit_Click;
                pnlMemory.Controls.Add(bitBtn);
            }

            pnlMemory.ResumeLayout();
        }

        private void MemoryBit_Click(object? sender, EventArgs e)
        {
            if (sender is Button clickedBtn && clickedBtn.Tag is int position)
            {
                _currentMemoryState = _simulator.InjectError(_currentMemoryState, position);

                if (_injectedPositions.Contains(position))
                    _injectedPositions.Remove(position);
                else
                    _injectedPositions.Add(position);

                RenderMemoryBlocks();

                lblStatus.Text = _injectedPositions.Count == 0
                    ? "Durum: Enjekte edilen bit hataları geri alındı."
                    : $"Durum: {_injectedPositions.Count} adet yapay bit hatası bellekte aktif (Son değişen pozisyon: #{position}).";
                lblStatus.ForeColor = _injectedPositions.Count == 0 ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
            }
        }

        private void BtnDecode_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentMemoryState))
                return;

            bool secDed = chkSecDed.Checked;
            CorrectionResult result = _simulator.CheckAndCorrect(_currentMemoryState, secDed);

            string p0Info = secDed ? $" | Genel Parite (P0) Durumu: {(result.OverallParityError ? "1 (Tek sayıda hata)" : "0 (Çift/Sıfır hata)")}" : "";
            lblMetrics.Text = $"Sendrom (S): {result.SyndromeBinary}₂ ({result.SyndromeWord}₁₀){p0Info}";

            if (!result.HasError)
            {
                _injectedPositions.Clear();
                RenderMemoryBlocks(verifiedHealthy: true);
                lblStatus.Text = "Durum: Bellek hatasız okundu. Hiçbir bit bozulması tespit edilmedi.";
                lblStatus.ForeColor = Color.FromArgb(22, 163, 74);
                txtDataOut.Text = result.CorrectedBits;
            }
            else if (result.IsDoubleError)
            {
                RenderMemoryBlocks(uncorrectableError: true);
                lblStatus.Text = "Durum: ÇİFT BİT HATASI TESPİT EDİLDİ! (Sendrom ≠ 0, P0 = 0 — SEC-DED çift hatayı yakaladı, otomatik düzeltilemez)";
                lblStatus.ForeColor = Color.FromArgb(185, 28, 28);
                txtDataOut.Text = "HATA (Çift Bit Bozulması)";
            }
            else if (result.IsUncorrectableError)
            {
                RenderMemoryBlocks(uncorrectableError: true);
                lblStatus.Text = $"Durum: Düzeltilemeyen çoklu bit hatası! (Sendrom bellek sınırını aştı: {result.SyndromeWord})";
                lblStatus.ForeColor = Color.FromArgb(185, 28, 28);
                txtDataOut.Text = "HATA (Çoklu Bit Bozulması)";
            }
            else
            {
                _currentMemoryState = result.CorrectedEncodedBits ?? _currentMemoryState;
                _injectedPositions.Clear();
                RenderMemoryBlocks(correctedPosition: result.ErrorPosition, verifiedHealthy: true);

                string posLabel = secDed && result.ErrorPosition == _currentMemoryState.Length
                    ? $"#{result.ErrorPosition} (P0 Genel Parite Biti)"
                    : $"#{result.ErrorPosition}";
                lblStatus.Text = $"Durum: Tek bit hatası tespit edildi ve otomatik düzeltildi! (Hatalı Pozisyon: {posLabel})";
                lblStatus.ForeColor = Color.FromArgb(180, 83, 9);
                txtDataOut.Text = result.CorrectedBits;
            }
        }
    }
}
