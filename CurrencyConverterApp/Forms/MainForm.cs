using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CurrencyConverterApp.Models;
using CurrencyConverterApp.Services;

namespace CurrencyConverterApp.Forms
{
    public partial class MainForm : Form
    {
        private readonly IRateArchiveService _archiveService;
        private readonly IConversionService _conversionService;
        private readonly HistoricalAnalyticsService _analyticsService;
        private readonly IFavoritesService _favoritesService;

        private ComboBox cmbDate;
        private ComboBox cmbFrom;
        private ComboBox cmbTo;
        private TextBox txtAmount;
        private Button btnConvert;
        private Button btnSwap;
        private Button btnAddFav;
        private Button btnRemoveFav;
        private Label lblResult;
        private Label lblRateInfo;
        private ListBox lstFavorites;
        private ComboBox cmbChartCurrency;
        private DataGridView dgvHistory;

        private DailyRatesArchive _currentArchive;

        private static readonly Dictionary<string, string> CurrencyNames = new Dictionary<string, string>
        {
            { "USD", "دولار أمريكي" },
            { "EUR", "يورو" },
            { "GBP", "جنيه إسترليني" },
            { "SAR", "ريال سعودي" },
            { "AED", "درهم إماراتي" },
            { "EGP", "جنيه مصري" },
            { "JOD", "دينار أردني" },
            { "ILS", "شيكل" },
            { "KWD", "دينار كويتي" },
            { "QAR", "ريال قطري" },
            { "TRY", "ليرة تركية" }
        };

        public MainForm()
        {
            InitializeComponent();
            _archiveService = new JsonArchiveService();
            _conversionService = new ConversionService();
            _analyticsService = new HistoricalAnalyticsService(_archiveService);
            _favoritesService = new SessionFavoritesService();

            BuildUi();
            LoadInitialData();
        }

        private void BuildUi()
        {
            Text = "محول العملات - لوحة التحكم";
            Size = new Size(920, 620);
            StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Segoe UI", 10F);

            var lblDate = new Label { Text = "التاريخ:", Location = new Point(810, 25), AutoSize = true };
            cmbDate = new ComboBox { Location = new Point(650, 22), Size = new Size(145, 28), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDate.SelectedIndexChanged += (s, e) => LoadSelectedArchive();

            var lblAmount = new Label { Text = "المبلغ:", Location = new Point(810, 72), AutoSize = true };
            txtAmount = new TextBox { Location = new Point(650, 69), Size = new Size(145, 28), Text = "100" };

            var lblFrom = new Label { Text = "من عملة:", Location = new Point(810, 118), AutoSize = true };
            cmbFrom = new ComboBox { Location = new Point(620, 115), Size = new Size(175, 28), DropDownStyle = ComboBoxStyle.DropDownList };

            btnSwap = new Button { Text = "⇄ تبديل", Location = new Point(530, 114), Size = new Size(80, 30) };
            btnSwap.Click += (s, e) =>
            {
                int i = cmbFrom.SelectedIndex;
                cmbFrom.SelectedIndex = cmbTo.SelectedIndex;
                cmbTo.SelectedIndex = i;
            };

            var lblTo = new Label { Text = "إلى عملة:", Location = new Point(510, 118), AutoSize = true };
            cmbTo = new ComboBox { Location = new Point(320, 115), Size = new Size(175, 28), DropDownStyle = ComboBoxStyle.DropDownList };

            btnConvert = new Button
            {
                Text = "تحويل",
                Location = new Point(650, 162),
                Size = new Size(145, 38),
                BackColor = Color.FromArgb(25, 118, 210),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnConvert.Click += BtnConvert_Click;

            btnAddFav = new Button { Text = "إضافة للمفضلة", Location = new Point(495, 162), Size = new Size(140, 38) };
            btnAddFav.Click += BtnAddFav_Click;

            lblResult = new Label
            {
                Text = "النتيجة: —",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.DarkGreen,
                Location = new Point(320, 215),
                AutoSize = true
            };

            lblRateInfo = new Label
            {
                Text = "",
                ForeColor = Color.DimGray,
                Location = new Point(320, 248),
                AutoSize = true
            };

            var grpFav = new GroupBox { Text = "مفضلة الجلسة", Location = new Point(25, 20), Size = new Size(270, 250) };
            lstFavorites = new ListBox { Location = new Point(15, 30), Size = new Size(240, 160) };
            lstFavorites.DoubleClick += LstFavorites_DoubleClick;
            btnRemoveFav = new Button { Text = "حذف المحدد", Location = new Point(15, 200), Size = new Size(240, 34) };
            btnRemoveFav.Click += BtnRemoveFav_Click;
            grpFav.Controls.AddRange(new Control[] { lstFavorites, btnRemoveFav });

            var grpHistory = new GroupBox { Text = "تحليل تاريخي مقابل USD (2026-12-01 إلى 2026-12-05)", Location = new Point(25, 290), Size = new Size(855, 270) };
            var lblChart = new Label { Text = "اختر العملة:", Location = new Point(745, 34), AutoSize = true };
            cmbChartCurrency = new ComboBox { Location = new Point(575, 30), Size = new Size(160, 28), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbChartCurrency.SelectedIndexChanged += (s, e) => RefreshHistoryGrid();

            dgvHistory = new DataGridView
            {
                Location = new Point(20, 72),
                Size = new Size(815, 180),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            grpHistory.Controls.AddRange(new Control[] { lblChart, cmbChartCurrency, dgvHistory });

            Controls.AddRange(new Control[]
            {
                lblDate, cmbDate, lblAmount, txtAmount,
                lblFrom, cmbFrom, btnSwap, lblTo, cmbTo,
                btnConvert, btnAddFav, lblResult, lblRateInfo,
                grpFav, grpHistory
            });
        }

        private void LoadInitialData()
        {
            try
            {
                var dates = _archiveService.GetAvailableDates();
                cmbDate.DataSource = dates;

                var currencies = CurrencyNames.Select(kv => $"{kv.Key} - {kv.Value}").ToList();
                cmbFrom.DataSource = new List<string>(currencies);
                cmbTo.DataSource = new List<string>(currencies);
                cmbChartCurrency.DataSource = new List<string>(currencies);

                cmbFrom.SelectedIndex = 0;
                cmbTo.SelectedIndex = 3;
                cmbChartCurrency.SelectedIndex = 3;

                LoadSelectedArchive();
                RefreshHistoryGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "خطأ في التحميل", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSelectedArchive()
        {
            if (cmbDate.SelectedItem == null) return;
            try
            {
                string date = cmbDate.SelectedItem.ToString();
                _currentArchive = _archiveService.LoadArchiveByDate(date);
                lblRateInfo.Text = $"تم تحميل أرشيف {date} (الأساس: {_currentArchive.BaseCurrency})";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "تنبيه الأرشيف", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private string ExtractCode(object item)
        {
            if (item == null) return string.Empty;
            string text = item.ToString().Trim();
            int dashIndex = text.IndexOf('-');
            return dashIndex > 0 ? text.Substring(0, dashIndex).Trim().ToUpperInvariant() : text.ToUpperInvariant();
        }

        private void BtnConvert_Click(object sender, EventArgs e)
        {
            if (_currentArchive == null) return;

            if (!decimal.TryParse(txtAmount.Text.Trim(), out decimal amount) || amount < 0)
            {
                MessageBox.Show("يرجى إدخال مبلغ رقمي صحيح.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string from = ExtractCode(cmbFrom.SelectedItem);
                string to = ExtractCode(cmbTo.SelectedItem);
                var res = _conversionService.Convert(amount, from, to, _currentArchive);

                lblResult.Text = $"النتيجة: {res.ConvertedAmount:0.####} {res.ToCurrency}";
                lblRateInfo.Text = $"سعر التحويل الفعال: 1 {res.FromCurrency} = {res.EffectiveRate:0.######} {res.ToCurrency} ({res.RateDate})";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "خطأ في التحويل", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnAddFav_Click(object sender, EventArgs e)
        {
            string from = ExtractCode(cmbFrom.SelectedItem);
            string to = ExtractCode(cmbTo.SelectedItem);

            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || from == to)
            {
                MessageBox.Show("اختاري عملتين مختلفتين أولاً.", "مفضلة الجلسة", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!_favoritesService.AddFavorite(from, to))
            {
                MessageBox.Show($"الزوج {from} → {to} موجود مسبقاً في المفضلة.", "مفضلة الجلسة", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            RefreshFavorites();
        }

        private void BtnRemoveFav_Click(object sender, EventArgs e)
        {
            if (lstFavorites.SelectedItem == null) return;
            string text = lstFavorites.SelectedItem.ToString();
            string pairId = text.Replace(" → ", "->");
            _favoritesService.RemoveFavorite(pairId);
            RefreshFavorites();
        }

        private void LstFavorites_DoubleClick(object sender, EventArgs e)
        {
            if (lstFavorites.SelectedItem == null) return;
            var parts = lstFavorites.SelectedItem.ToString().Split(new[] { " → " }, StringSplitOptions.None);
            if (parts.Length != 2) return;

            SelectCurrencyCombo(cmbFrom, parts[0].Trim());
            SelectCurrencyCombo(cmbTo, parts[1].Trim());
            BtnConvert_Click(sender, e);
        }

        private void SelectCurrencyCombo(ComboBox combo, string code)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (combo.Items[i].ToString().StartsWith(code + " "))
                {
                    combo.SelectedIndex = i;
                    break;
                }
            }
        }

        private void RefreshFavorites()
        {
            lstFavorites.Items.Clear();
            foreach (var fav in _favoritesService.GetFavorites())
                lstFavorites.Items.Add(fav.GetSummary());
        }

        private void RefreshHistoryGrid()
        {
            if (cmbChartCurrency.SelectedItem == null) return;
            try
            {
                string code = ExtractCode(cmbChartCurrency.SelectedItem);
                var series = _analyticsService.GetUsdSeries(code);
                dgvHistory.DataSource = series.Select(x => new
                {
                    التاريخ = x.Date,
                    العملة = code,
                    المقابل_لـ_USD = x.RateToUsd
                }).ToList();
            }
            catch
            {
                dgvHistory.DataSource = null;
            }
        }
    }
}