using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace OriERP.Forms
{
    internal sealed class BieuDoTonKho : TableLayoutPanel
    {
        private static readonly string[] TrangThai = { "Ở tiệm · Có thể thuê", "Đang cho thuê", "Đang giặt" };
        private static readonly Color[] Mau = {
            Color.FromArgb(87, 143, 116), Color.FromArgb(109, 126, 180), Color.FromArgb(173, 126, 58)
        };
        private readonly Chart chart = new Chart();
        private readonly Series series = new Series("Áo") { ChartType = SeriesChartType.Doughnut };
        private readonly Title tongAo = new Title();
        private readonly Label[] soLuong = new Label[TrangThai.Length];
        private readonly Label[] phanTram = new Label[TrangThai.Length];

        public BieuDoTonKho()
        {
            ColumnCount = 2;
            RowCount = 2;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(18, 15, 18, 16);
            Margin = new Padding(0, 0, 0, 16);
            BackColor = Color.White;
            AccessibleName = "Biểu đồ trạng thái áo";
            Ui.ThemVienManh(this);
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var heading = Ui.TaoNhan("Trạng thái áo");
            var headingFont = new Font("Segoe UI", 15, FontStyle.Bold);
            heading.Font = headingFont;
            heading.Disposed += (s, e) => headingFont.Dispose();
            heading.Margin = new Padding(0, 0, 0, 6);
            Controls.Add(heading, 0, 0);
            SetColumnSpan(heading, ColumnCount);

            chart.Size = new Size(216, 216);
            chart.Anchor = AnchorStyles.Right;
            chart.Margin = new Padding(0, 0, 24, 0);
            chart.AccessibleName = "Phân bố áo theo trạng thái";
            chart.AccessibleRole = AccessibleRole.Chart;
            chart.TabStop = false;
            chart.ChartAreas.Add(new ChartArea("Kho") {
                Position = new ElementPosition(0, 0, 100, 100),
                InnerPlotPosition = new ElementPosition(1, 1, 98, 98)
            });
            series["DoughnutRadius"] = "32";
            series["PieStartAngle"] = "270";
            series["PieLabelStyle"] = "Disabled";
            chart.Series.Add(series);
            tongAo.ForeColor = Ui.Ink;
            tongAo.Font = new Font("Segoe UI", 23, FontStyle.Bold);
            tongAo.Position = new ElementPosition(20, 34, 60, 23);
            chart.Titles.Add(tongAo);
            chart.Titles.Add(new Title("Tổng số áo") {
                Position = new ElementPosition(22, 54, 56, 13), ForeColor = Ui.Muted,
                Font = new Font("Segoe UI", 10)
            });
            Controls.Add(chart, 0, 1);

            var legend = new TableLayoutPanel {
                ColumnCount = 4, RowCount = TrangThai.Length, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, Anchor = AnchorStyles.Left,
                Margin = new Padding(10, 0, 0, 0)
            };
            for (int i = 0; i < legend.ColumnCount; i++)
                legend.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < TrangThai.Length; i++)
            {
                legend.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                var swatch = new Panel { Size = new Size(12, 12), BackColor = Mau[i],
                    Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 10, 0) };
                var label = Ui.TaoNhan(TrangThai[i]);
                label.Margin = new Padding(0, 12, 22, 12);
                soLuong[i] = Ui.TaoNhan("—");
                soLuong[i].Anchor = AnchorStyles.Right;
                soLuong[i].Margin = new Padding(0, 0, 16, 0);
                phanTram[i] = Ui.TaoNhan("—");
                phanTram[i].Anchor = AnchorStyles.Right;
                phanTram[i].Margin = Padding.Empty;
                phanTram[i].ForeColor = Ui.Muted;
                legend.Controls.Add(swatch, 0, i);
                legend.Controls.Add(label, 1, i);
                legend.Controls.Add(soLuong[i], 2, i);
                legend.Controls.Add(phanTram[i], 3, i);
            }
            Controls.Add(legend, 1, 1);
        }

        public void CapNhat(long tong, long oTiem, long dangThue, long dangGiat)
        {
            long[] counts = { oTiem, dangThue, dangGiat };
            series.Points.Clear();
            tongAo.Text = tong.ToString("N0");
            chart.AccessibleDescription = "Tổng số áo: " + tongAo.Text;
            for (int i = 0; i < counts.Length; i++)
            {
                decimal tyLe = tong == 0 ? 0 : 100m * counts[i] / tong;
                soLuong[i].Text = counts[i].ToString("N0") + " áo";
                phanTram[i].Text = tyLe.ToString("0.#") + "%";
                if (counts[i] == 0) continue;
                series.Points.Add(new DataPoint(0, counts[i]) {
                    Color = Mau[i], BorderColor = Color.White, BorderWidth = counts[i] == tong ? 0 : 2,
                    ToolTip = TrangThai[i] + ": " + soLuong[i].Text + " (" + phanTram[i].Text + ")"
                });
            }
            if (tong == 0)
                series.Points.Add(new DataPoint(0, 1) { Color = Ui.Line, ToolTip = "Kho chưa có áo" });
        }
    }
}
