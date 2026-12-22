using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Models;
using OriERP.Services;

namespace OriERP.Forms
{
    internal sealed partial class FrmMain : Form
    {
        private readonly CatalogRepository catalog;
        private readonly RentalRepository rentals;
        private readonly AuditRepository audit;
        private readonly BaoCaoRepository reports;
        private readonly FileStorageService files;
        private Form child;
        private Button activeNavigation;

        public FrmMain(CatalogRepository catalog, RentalRepository rentals, AuditRepository audit, BaoCaoRepository reports,
            FileStorageService files)
        {
            this.catalog = catalog;
            this.rentals = rentals;
            this.audit = audit;
            this.reports = reports;
            this.files = files;
            KhoiTaoGiaoDien();
            content.Controls.Add(dashboard);
            Shown += (s, e) => Ui.ThucHienAnToan(LamMoiTongQuan);
        }

        private void ThemMucDieuHuong(FlowLayoutPanel nav)
        {
            TaoNutDieuHuong(nav, "Tổng quan", () => { DongManHinhCon(); dashboard.Show(); LamMoiTongQuan(); });
            catalogNavigation = TaoNutDieuHuong(nav, "Danh mục áo dài", () => MoManHinh(new FrmDanhMucAoDai(catalog, files)));
            TaoNutDieuHuong(nav, "Tạo phiếu thuê", () => MoManHinh(new FrmTaoPhieuThue(rentals, files)));
            rentalsNavigation = TaoNutDieuHuong(nav, "Áo đang thuê", () => MoManHinh(new FrmDangThue(rentals)));
            laundryNavigation = TaoNutDieuHuong(nav, "Áo đang giặt", () => MoManHinh(new FrmDangGiat(catalog)));
            TaoNutDieuHuong(nav, "Thiết lập CTKM", () => MoManHinh(new FrmVoucher(rentals)));
            historyNavigation = TaoNutDieuHuong(nav, "Lịch sử thay đổi", () => MoManHinh(new FrmLichSuThayDoi(audit)));
        }

        private Button TaoNutDieuHuong(FlowLayoutPanel nav, string text, Action action)
        {
            var button = Ui.TaoNut(text, (s, e) => Ui.ThucHienAnToan(() =>
            {
                if (child is FrmTaoPhieuThue && ReferenceEquals(s, activeNavigation)) return;
                if (!CoTheRoiPhieuThue()) return;
                action();
                ChonMucDieuHuong((Button)s);
            }));
            button.AutoSize = false;
            button.Size = new Size(188, 42);
            button.Margin = new Padding(0, 0, 0, 5);
            button.TextAlign = ContentAlignment.MiddleLeft;
            nav.Controls.Add(button);
            if (activeNavigation == null) ChonMucDieuHuong(button);
            return button;
        }

        private bool CoTheRoiPhieuThue()
        {
            var draft = child as FrmTaoPhieuThue;
            return draft == null || !draft.CoPhieuChuaLuu || !Ui.HoiTiepTuc(
                "Bạn chưa tạo xong phiếu thuê. Bạn có muốn tiếp tục tạo phiếu không?\r\n\r\nChọn Không để bỏ phiếu đang soạn.");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !CoTheRoiPhieuThue())
                e.Cancel = true;
            base.OnFormClosing(e);
        }

        private void ChonMucDieuHuong(Button button)
        {
            if (activeNavigation != null)
                activeNavigation.FlatAppearance.BorderColor = Ui.ButtonBorder;
            activeNavigation = button;
            button.FlatAppearance.BorderColor = Color.FromArgb(214, 167, 185);
        }

        private void MoManHinh(Form screen)
        {
            DongManHinhCon();
            dashboard.Hide();
            child = screen;
            child.TopLevel = false;
            child.FormBorderStyle = FormBorderStyle.None;
            child.Dock = DockStyle.Fill;
            content.Controls.Add(child);
            child.Show();
        }

        private void DongManHinhCon()
        {
            if (child == null) return;
            content.Controls.Remove(child);
            child.Dispose();
            child = null;
        }

        private void LamMoiTongQuan()
        {
            DataRow metrics = catalog.LaySoLieuTongQuan();
            long tongKho = Convert.ToInt64(metrics["TongKho"]);
            long dangThue = Convert.ToInt64(metrics["DangThue"]);
            long dangGiat = Convert.ToInt64(metrics["DangGiat"]);
            stockCount.Text = tongKho.ToString("N0");
            rentalCount.Text = dangThue.ToString("N0");
            laundryCount.Text = dangGiat.ToString("N0");
            inventoryChart.CapNhat(tongKho, Convert.ToInt64(metrics["KhaDung"]), dangThue, dangGiat);
            var ngay = reports.LayNgayMayChu();
            var tien = reports.TongDongTien(ngay, ngay);
            netCash.Text = Shop.DinhDangTien(BaoCaoRepository.TinhThucNhan(tien));
            cashBreakdown.Text = "Thu cọc " + Shop.DinhDangTien(tien.Field<decimal>("ThuCoc"))
                + "   ·   Thu thêm " + Shop.DinhDangTien(tien.Field<decimal>("ThuThem"))
                + "   ·   Đã hoàn " + Shop.DinhDangTien(tien.Field<decimal>("DaHoan"))
                + "   ·   Điều chỉnh " + Shop.DinhDangTien(tien.Field<decimal>("DieuChinh"));
        }

        private void XemThongTinKhac()
        {
            using (var dialog = new Form())
            {
                Ui.ThietLapHopThoai(dialog, "Thông tin khác", 740, 490);
                var layout = Ui.TaoBoCucDoc();
                var choices = Ui.TaoDanhSachChon(240);
                choices.Items.AddRange(new object[] { "Mẫu dưới 2 lượt thuê", "Mẫu nhập từ 365 ngày" });
                choices.SelectedIndex = 0;
                var grid = Ui.TaoLuoi();
                var empty = Ui.TaoNhan("Không có mẫu áo trong danh sách này");
                empty.Dock = DockStyle.Top;
                empty.Height = 52;
                empty.TextAlign = ContentAlignment.MiddleCenter;
                var results = new Panel { Margin = Padding.Empty, BackColor = Color.White, Controls = { grid, empty } };
                var close = Ui.TaoNut("Đóng", (s, e) => dialog.Close());
                Ui.ThemHang(layout, Ui.TaoTieuDe("Thông tin khác"));
                Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(Ui.TaoNhan("Danh sách"), choices));
                Ui.ThemHang(layout, results, true);
                Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(close));
                dialog.Controls.Add(layout);
                dialog.CancelButton = close;
                Action load = () => HienThiDanhSachCanhBao(grid, empty,
                    choices.SelectedIndex == 0 ? catalog.LayMauItLuotThue() : catalog.LayMauNhapLau());
                load();
                choices.SelectedIndexChanged += (s, e) => Ui.ThucHienAnToan(load);
                dialog.ShowDialog(this);
            }
        }

        private static void HienThiDanhSachCanhBao(DataGridView grid, Label empty, DataTable data)
        {
            grid.DataSource = data;
            Ui.DatTieuDeCot(grid, "MaAo", "Mã áo");
            Ui.DatTieuDeCot(grid, "SoLanThue", "Lượt thuê");
            Ui.DatTieuDeCot(grid, "NgayNhap", "Ngày nhập", "dd/MM/yyyy");
            grid.Visible = data.Rows.Count > 0;
            empty.Visible = data.Rows.Count == 0;
        }
    }
}
