using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Models;

namespace OriERP.Forms
{
    internal sealed class FrmDoanhThu : Form
    {
        private const int SoDongMoiTrang = 100;
        private readonly BaoCaoRepository reports;
        private readonly ComboBox period, report;
        private readonly DateTimePicker from, through;
        private readonly Label summary, pageLabel, throughLabel;
        private readonly Button previous, next, adjust;
        private readonly DataGridView grid;
        private DateTime? tuNgay, denNgay;
        private bool xemSoTien;
        private int trang;

        public FrmDoanhThu(BaoCaoRepository reports)
        {
            this.reports = reports;
            Ui.ThietLapHopThoai(this, "Sổ thu/hoàn và doanh thu", 1000, 610);
            var layout = Ui.TaoBoCucDoc();
            report = Ui.TaoDanhSachChon(220);
            report.Items.AddRange(new object[] { "Sổ thu/hoàn", "Doanh thu phiếu đã đóng" });
            report.SelectedIndex = 0;
            period = Ui.TaoDanhSachChon(140);
            period.Items.AddRange(new object[] { "Theo ngày", "Theo tuần", "Theo quý", "Theo năm", "Theo giai đoạn", "Tất cả thời gian" });
            period.SelectedIndex = 0;
            var homNay = reports.LayNgayMayChu();
            from = Ui.TaoOChonNgay(false);
            through = Ui.TaoOChonNgay(false);
            from.Value = through.Value = homNay;
            throughLabel = Ui.TaoNhan("Đến");
            summary = Ui.TaoNhan("");
            summary.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            summary.MaximumSize = new Size(900, 0);
            grid = Ui.TaoLuoi();
            grid.SelectionChanged += (s, e) =>
            {
                if (IsHandleCreated) BeginInvoke((Action)(() => { if (!IsDisposed) CapNhatNutDieuChinh(); }));
            };
            previous = Ui.TaoNut("Trang trước", (s, e) => Ui.ThucHienAnToan(() => HienThiTrang(trang - 1)));
            next = Ui.TaoNut("Trang sau", (s, e) => Ui.ThucHienAnToan(() => HienThiTrang(trang + 1)));
            pageLabel = Ui.TaoNhan("");
            adjust = Ui.TaoNut("Điều chỉnh giao dịch…", (s, e) => Ui.ThucHienAnToan(DieuChinhGiaoDich));
            adjust.Enabled = false;

            Ui.ThemHang(layout, Ui.TaoTieuDe("Sổ thu/hoàn và doanh thu"));
            var filter = Ui.TaoNut("Áp dụng", (s, e) => Ui.ThucHienAnToan(LamMoi));
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(report, period, from, throughLabel, through, filter));
            Ui.ThemHang(layout, summary);
            Ui.ThemHang(layout, grid, true);
            var close = Ui.TaoNut("Đóng", (s, e) => Close());
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(previous, next, pageLabel, adjust, close));
            Controls.Add(layout);
            CancelButton = close;
            report.SelectedIndexChanged += (s, e) => Ui.ThucHienAnToan(LamMoi);
            period.SelectedIndexChanged += (s, e) => Ui.ThucHienAnToan(LamMoi);
            Shown += (s, e) => Ui.ThucHienAnToan(LamMoi);
        }

        private void LamMoi()
        {
            bool giaiDoan = period.SelectedIndex == 4;
            bool tatCa = period.SelectedIndex == 5;
            from.Visible = !tatCa;
            throughLabel.Visible = through.Visible = giaiDoan;
            DateTime tu = from.Value.Date;
            DateTime den = tu;
            switch (period.SelectedIndex)
            {
                case 1:
                    tu = tu.AddDays(-(((int)tu.DayOfWeek + 6) % 7));
                    den = tu.AddDays(6);
                    break;
                case 2:
                    tu = new DateTime(tu.Year, ((tu.Month - 1) / 3) * 3 + 1, 1);
                    den = tu.AddMonths(3).AddDays(-1);
                    break;
                case 3:
                    den = new DateTime(tu.Year, 12, 31);
                    tu = new DateTime(tu.Year, 1, 1);
                    break;
                case 4:
                    den = through.Value.Date;
                    break;
            }
            if (den < tu) throw new InvalidOperationException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");

            xemSoTien = report.SelectedIndex == 0;
            adjust.Visible = xemSoTien;
            tuNgay = tatCa ? (DateTime?)null : tu;
            denNgay = tatCa ? (DateTime?)null : den;
            string ky = tatCa ? "Tất cả thời gian" : String.Format("{0:dd/MM/yyyy} – {1:dd/MM/yyyy}", tu, den);
            if (xemSoTien)
            {
                var tong = reports.TongDongTien(tuNgay, denNgay);
                summary.Text = ky + "   ·   Thực nhận " + Shop.DinhDangTien(BaoCaoRepository.TinhThucNhan(tong)) + "\r\n"
                    + "Thu cọc " + Shop.DinhDangTien(tong.Field<decimal>("ThuCoc"))
                    + "   ·   Thu thêm " + Shop.DinhDangTien(tong.Field<decimal>("ThuThem"))
                    + "   ·   Đã hoàn " + Shop.DinhDangTien(tong.Field<decimal>("DaHoan"))
                    + "   ·   Điều chỉnh " + Shop.DinhDangTien(tong.Field<decimal>("DieuChinh"));
            }
            else
            {
                summary.Text = ky + "   ·   Doanh thu phiếu đã đóng "
                    + Shop.DinhDangTien(reports.TongDoanhThu(tuNgay, denNgay));
            }
            HienThiTrang(0);
        }

        private void HienThiTrang(int trangMoi)
        {
            long boQua = (long)trangMoi * SoDongMoiTrang;
            var data = xemSoTien
                ? reports.LayDongTien(tuNgay, denNgay, boQua, SoDongMoiTrang + 1)
                : reports.LayDoanhThu(tuNgay, denNgay, boQua, SoDongMoiTrang + 1);
            bool conTrang = data.Rows.Count > SoDongMoiTrang;
            if (conTrang) data.Rows.RemoveAt(SoDongMoiTrang);
            trang = trangMoi;
            grid.DataSource = data;
            if (xemSoTien)
            {
                Ui.AnCot(grid, "GiaoDichID", "DieuChinhID", "SoTienHieuLuc");
                Ui.DatTieuDeCot(grid, "ThoiGian", "Thời gian ghi", "dd/MM/yyyy HH:mm");
                Ui.DatTieuDeCot(grid, "MaPhieu", "Mã phiếu");
                Ui.DatTieuDeCot(grid, "TenLoai", "Giao dịch");
                Ui.DatTieuDeCot(grid, "DongTien", "Ảnh hưởng quỹ (VNĐ)", "+#,##0;-#,##0;0");
                Ui.DatTieuDeCot(grid, "LyDo", "Lý do điều chỉnh");
                Ui.DatTieuDeCot(grid, "NguoiThucHien", "Người ghi");
                grid.Columns["TenLoai"].FillWeight = 145;
                grid.Columns["MaPhieu"].FillWeight = 64;
                grid.Columns["DongTien"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            else
            {
                Ui.DatTieuDeCot(grid, "Ngay", "Ngày trả áo", "dd/MM/yyyy");
                Ui.DatTieuDeCot(grid, "SoPhieu", "Số phiếu đã đóng", "N0");
                Ui.DatTieuDeCot(grid, "DoanhThu", "Doanh thu (VNĐ)", "N0");
            }
            previous.Enabled = trang > 0;
            next.Enabled = conTrang;
            pageLabel.Text = data.Rows.Count == 0 ? "Không có giao dịch" : "Trang " + (trang + 1);
            CapNhatNutDieuChinh();
        }

        private void CapNhatNutDieuChinh()
        {
            if (adjust == null) return;
            var row = Ui.LayDongDangChon(grid);
            adjust.Enabled = xemSoTien && row != null && row.Table.Columns.Contains("DieuChinhID")
                && row.Field<long>("DieuChinhID") == 0;
        }

        private void DieuChinhGiaoDich()
        {
            var row = Ui.LayDongDangChon(grid);
            if (row == null || !xemSoTien || row.Field<long>("DieuChinhID") != 0) return;
            using (var dialog = new Form())
            {
                Ui.ThietLapHopThoai(dialog, "Điều chỉnh giao dịch", 620, 380);
                var layout = Ui.TaoBoCucDoc();
                var fields = Ui.TaoBangNhap();
                decimal hienTai = row.Field<decimal>("SoTienHieuLuc");
                var amount = Ui.TaoONhapSo(Shop.MaxMoney, 215, tien: true);
                amount.Value = hienTai;
                var reason = Ui.TaoONhapChu(320, 250);
                Ui.ThemHang(layout, Ui.TaoTieuDe("Điều chỉnh giao dịch"));
                Ui.ThemHang(layout, Ui.TaoNhan(row["MaPhieu"] + " · " + row["TenLoai"]));
                Ui.ThemTruongNhap(fields, "Số tiền hiện tại", Ui.TaoNhan(Shop.DinhDangTien(hienTai)));
                Ui.ThemTruongNhap(fields, "Số tiền đúng (VNĐ)", amount);
                Ui.ThemTruongNhap(fields, "Lý do", reason);
                Ui.ThemHang(layout, fields);
                Ui.ThemHang(layout, Ui.TaoNhan("Chênh lệch sẽ được ghi vào sổ hôm nay."));
                var save = Ui.TaoNut("Lưu điều chỉnh", (s, e) => Ui.ThucHienAnToan(() =>
                {
                    decimal? soTien = Ui.DocSoDangNhap(amount);
                    if (!soTien.HasValue || String.IsNullOrWhiteSpace(reason.Text))
                        throw new InvalidOperationException("Nhập số tiền đúng và lý do điều chỉnh.");
                    if (soTien.Value == hienTai) throw new InvalidOperationException("Số tiền mới trùng số tiền hiện tại.");
                    if (!Ui.HoiXacNhan("Ghi điều chỉnh từ " + Shop.DinhDangTien(hienTai) + " thành " + Shop.DinhDangTien(soTien.Value) + "?")) return;
                    reports.SuaGiaoDich(row, soTien.Value, reason.Text.Trim());
                    dialog.DialogResult = DialogResult.OK;
                }));
                var close = Ui.TaoNut("Đóng", (s, e) => dialog.Close());
                Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(save, close));
                dialog.Controls.Add(layout);
                dialog.AcceptButton = save;
                dialog.CancelButton = close;
                if (dialog.ShowDialog(this) == DialogResult.OK) LamMoi();
            }
        }
    }
}
