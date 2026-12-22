using System.Drawing;
using System.Windows.Forms;
using System;

namespace OriERP.Forms
{
    internal sealed partial class FrmMain
    {
        private Panel content;
        private TableLayoutPanel dashboard;
        private Label stockCount, rentalCount, laundryCount, netCash, cashBreakdown;
        private BieuDoTonKho inventoryChart;
        private Button catalogNavigation, rentalsNavigation, laundryNavigation, historyNavigation;

        private void KhoiTaoGiaoDien()
        {
            Text = "Tiệm Áo Dài Ori · Quản lý cho thuê";
            Font = new Font("Segoe UI", 10);
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1360, 900);
            MinimumSize = new Size(1080, 740);
            AutoScaleMode = AutoScaleMode.Dpi;

            var split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty, BackColor = Ui.Line
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var nav = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, WrapContents = false, Dock = DockStyle.Fill,
                Padding = new Padding(15, 12, 15, 10), Margin = new Padding(0, 0, 1, 0), BackColor = Color.White
            };
            var brand = Ui.TaoKhungAnh(188, 167);
            brand.AccessibleName = "ORI · Tiệm thuê đồ Bến Tre";
            brand.Margin = new Padding(0, 0, 0, 12);
            using (var stream = typeof(FrmMain).Assembly.GetManifestResourceStream("OriERP.OriLogo.png"))
            using (var image = new Bitmap(stream))
                brand.Image = new Bitmap(image);
            brand.Disposed += (s, e) => Ui.ThayAnh(brand, null);
            nav.Controls.Add(brand);
            ThemMucDieuHuong(nav);
            content = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Ui.Blush };
            split.Controls.Add(nav, 0, 0);
            split.Controls.Add(content, 1, 0);
            Controls.Add(split);

            dashboard = Ui.TaoBoCucDoc();
            dashboard.BackColor = Ui.Blush;
            dashboard.Padding = new Padding(28, 23, 28, 28);
            var header = new TableLayoutPanel
            {
                AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 18)
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var title = Ui.TaoTieuDe("Tổng quan");
            title.Font = new Font("Segoe UI", 27, FontStyle.Bold);
            var refresh = Ui.TaoNut("Làm mới", (s, e) => Ui.ThucHienAnToan(LamMoiTongQuan));
            refresh.Anchor = AnchorStyles.Right;
            refresh.Margin = Padding.Empty;
            header.Controls.Add(title, 0, 0);
            header.Controls.Add(refresh, 1, 0);
            Ui.ThemHang(dashboard, header);

            var metrics = new TableLayoutPanel
            {
                ColumnCount = 4, RowCount = 1, Height = 107, Margin = new Padding(0, 0, 0, 21)
            };
            for (var index = 0; index < 4; index++)
                metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            metrics.Controls.Add(TaoTheChiSo("Tổng số áo trong kho", out stockCount, catalogNavigation.PerformClick), 0, 0);
            metrics.Controls.Add(TaoTheChiSo("Áo đang thuê", out rentalCount, rentalsNavigation.PerformClick), 1, 0);
            metrics.Controls.Add(TaoTheChiSo("Áo đang giặt", out laundryCount, laundryNavigation.PerformClick), 2, 0);
            var revenueCard = TaoTheChiSo("Thực nhận hôm nay", out netCash, XemDoanhThu, true);
            revenueCard.Margin = Padding.Empty;
            metrics.Controls.Add(revenueCard, 3, 0);
            Ui.ThemHang(dashboard, metrics);
            cashBreakdown = Ui.TaoNhan("");
            cashBreakdown.Margin = new Padding(0, 0, 0, 12);
            Ui.ThemHang(dashboard, cashBreakdown);

            inventoryChart = new BieuDoTonKho();
            Ui.ThemHang(dashboard, inventoryChart);
            var more = Ui.TaoNut("Thông tin khác", (s, e) => Ui.ThucHienAnToan(XemThongTinKhac));
            var cash = Ui.TaoNut("Sổ thu/hoàn và doanh thu", (s, e) => Ui.ThucHienAnToan(XemDoanhThu));
            var history = Ui.TaoNut("Toàn bộ lịch sử thay đổi", (s, e) => historyNavigation.PerformClick());
            Ui.ThemHang(dashboard, Ui.TaoNhomDieuKhien(cash, history, more));
        }

        private void XemDoanhThu()
        {
            using (var report = new FrmDoanhThu(reports)) report.ShowDialog(this);
            LamMoiTongQuan();
        }

        private static Control TaoTheChiSo(string heading, out Label value, Action mo, bool dark = false)
        {
            var card = Ui.TaoBoCucDoc();
            card.BackColor = dark ? Ui.Accent : Color.White;
            Ui.ThemVienManh(card);
            card.Padding = new Padding(15, 11, 15, 10);
            card.Margin = new Padding(0, 0, 12, 0);
            var color = dark ? Color.White : Ui.Ink;
            var label = new LinkLabel
            {
                Text = heading, AutoSize = true, Margin = new Padding(0, 2, 0, 5),
                LinkColor = color, ActiveLinkColor = color, LinkBehavior = LinkBehavior.HoverUnderline
            };
            value = new Label
            {
                Text = "—", ForeColor = dark ? Color.White : Ui.Ink,
                Font = new Font("Segoe UI", dark ? 18 : 24, FontStyle.Bold),
                AutoEllipsis = true, Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleLeft
            };
            Ui.ThemHang(card, label);
            Ui.ThemHang(card, value, true);
            card.Cursor = value.Cursor = Cursors.Hand;
            EventHandler click = (s, e) => Ui.ThucHienAnToan(mo);
            card.Click += click;
            label.LinkClicked += (s, e) => click(s, e);
            value.Click += click;
            return card;
        }

    }
}
