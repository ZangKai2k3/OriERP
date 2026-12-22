using System;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Models;

namespace OriERP.Forms
{
    internal sealed class FrmVoucher : Form
    {
        private readonly RentalRepository rentals;
        private readonly DataGridView grid;
        private readonly Button toggle;

        public FrmVoucher(RentalRepository rentals)
        {
            this.rentals = rentals;
            var layout = Ui.TaoBoCucDoc();
            layout.BackColor = Ui.Blush;
            Ui.ThemHang(layout, Ui.TaoTieuDe("Thiết lập CTKM"));
            var create = Ui.TaoNut("Tạo voucher", (s, e) => Ui.ThucHienAnToan(TaoVoucher));
            toggle = Ui.TaoNut("Tạm dừng", (s, e) => Ui.ThucHienAnToan(DoiTrangThai));
            var refresh = Ui.TaoNut("Làm mới", (s, e) => Ui.ThucHienAnToan(LamMoi));
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(create, toggle, refresh));
            grid = Ui.TaoLuoi();
            grid.SelectionChanged += (s, e) => CapNhatNut();
            Ui.ThemHang(layout, grid, true);
            Controls.Add(layout);
            CapNhatNut();
            Shown += (s, e) => Ui.ThucHienAnToan(LamMoi);
        }

        private void LamMoi()
        {
            grid.DataSource = rentals.DanhSachVoucher();
            grid.Columns["HoatDong"].Visible = false;
            Ui.DatTieuDeCot(grid, "MaVoucher", "Mã voucher");
            Ui.DatTieuDeCot(grid, "TenCTKM", "Chương trình");
            Ui.DatTieuDeCot(grid, "MucGiam", "Mức giảm");
            Ui.DatTieuDeCot(grid, "TuNgay", "Từ ngày", "dd/MM/yyyy");
            Ui.DatTieuDeCot(grid, "DenNgay", "Đến ngày", "dd/MM/yyyy");
            Ui.DatTieuDeCot(grid, "DaDung", "Đã dùng");
            Ui.DatTieuDeCot(grid, "LuotToiDa", "Tối đa");
            grid.Columns["LuotToiDa"].DefaultCellStyle.NullValue = "Không giới hạn";
            Ui.DatTieuDeCot(grid, "TrangThai", "Trạng thái");
            CapNhatNut();
        }

        private void CapNhatNut()
        {
            var row = Ui.LayDongDangChon(grid);
            toggle.Enabled = row != null;
            toggle.Text = row != null && !(bool)row["HoatDong"] ? "Bật lại" : "Tạm dừng";
        }

        private void DoiTrangThai()
        {
            var row = Ui.LayDongDangChon(grid);
            if (row == null) return;
            rentals.DatTrangThaiVoucher((string)row["MaVoucher"], !(bool)row["HoatDong"]);
            LamMoi();
        }

        private void TaoVoucher()
        {
            using (var dialog = new Form())
            {
                Ui.ThietLapHopThoai(dialog, "Tạo voucher", 520, 440);
                var layout = Ui.TaoBoCucDoc();
                var fields = Ui.TaoBangNhap();
                var code = Ui.TaoONhapChu(220, 24);
                code.CharacterCasing = CharacterCasing.Upper;
                var name = Ui.TaoONhapChu(270, 80);
                var kind = Ui.TaoDanhSachChon(175);
                kind.Items.AddRange(new object[] { "Giảm theo phần trăm", "Giảm số tiền (VNĐ)" });
                kind.SelectedIndex = 0;
                var value = Ui.TaoONhapSo(100, 140, tien: true);
                value.Value = 10;
                kind.SelectedIndexChanged += (s, e) => value.Maximum = kind.SelectedIndex == 0 ? 100 : Shop.MaxMoney;
                var from = Ui.TaoOChonNgay(false);
                var through = Ui.TaoOChonNgay(false);
                from.Value = DateTime.Today;
                through.Value = DateTime.Today.AddDays(30);
                var limit = Ui.TaoONhapSo(int.MaxValue);
                Ui.ThemTruongNhap(fields, "Mã voucher", code);
                Ui.ThemTruongNhap(fields, "Tên chương trình", name);
                Ui.ThemTruongNhap(fields, "Kiểu giảm", kind);
                Ui.ThemTruongNhap(fields, "Mức giảm", value);
                Ui.ThemTruongNhap(fields, "Từ ngày", from);
                Ui.ThemTruongNhap(fields, "Đến hết ngày", through);
                Ui.ThemTruongNhap(fields, "Lượt tối đa (0 = không giới hạn)", limit);
                Ui.ThemHang(layout, Ui.TaoTieuDe("Tạo voucher"));
                Ui.ThemHang(layout, fields);
                var save = Ui.TaoNut("Lưu voucher", (s, e) => Ui.ThucHienAnToan(() =>
                {
                    decimal? mucGiam = Ui.DocSoDangNhap(value);
                    decimal? luot = Ui.DocSoDangNhap(limit);
                    if (!mucGiam.HasValue || mucGiam.Value <= 0 || !luot.HasValue)
                        throw new InvalidOperationException("Kiểm tra mức giảm và số lượt tối đa.");
                    rentals.TaoVoucher(code.Text.Trim(), name.Text.Trim(), kind.SelectedIndex == 0, mucGiam.Value,
                        from.Value.Date, through.Value.Date, luot.Value == 0 ? (int?)null : (int)luot.Value);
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
