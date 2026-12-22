using System.Drawing;
using System.Windows.Forms;
using OriERP.Models;

namespace OriERP.Forms
{
    internal sealed partial class FrmTraAo
    {
        private DateTimePicker actual;
        private NumericUpDown fee;
        private Label balance, timing;
        private DataGridView grid;
        private Button submit;

        private void KhoiTaoGiaoDien()
        {
            Ui.ThietLapHopThoai(this, "Nhận trả áo", 900, 638);
            var layout = Ui.TaoBoCucDoc();
            Ui.ThemHang(layout, Ui.TaoTieuDe("Trả áo · " + rental["MaPhieu"]));
            var fields = Ui.TaoBangNhap();
            actual = Ui.TaoOChonNgay(true);
            fee = Ui.TaoONhapSo(Shop.MaxMoney, tien: true);
            timing = Ui.TaoNhan("");
            Ui.ThemTruongNhap(fields, "Khách hàng", Ui.TaoNhan((string)rental["HoTen"]));
            Ui.ThemTruongNhap(fields, "Hạn trả", Ui.TaoNhan(((System.DateTime)rental["NgayTraDuKien"]).ToString("dd/MM/yyyy HH:mm")));
            Ui.ThemTruongNhap(fields, "Trả thực tế", Ui.TaoNhomDieuKhien(actual, timing));
            var tienThue = Shop.DinhDangTien((decimal)rental["TongTienThue"]);
            if ((decimal)rental["TienGiam"] > 0)
                tienThue += " · đã giảm " + Shop.DinhDangTien((decimal)rental["TienGiam"]);
            Ui.ThemTruongNhap(fields, "Tiền thuê", Ui.TaoNhan(tienThue));
            Ui.ThemTruongNhap(fields, "Đã nhận cọc", Ui.TaoNhan(Shop.DinhDangTien((decimal)rental["TienCoc"])));
            Ui.ThemTruongNhap(fields, "Phí trả trễ khi quyết toán", fee);
            Ui.ThemHang(layout, fields);
            grid = Ui.TaoLuoi();
            grid.ReadOnly = false;
            grid.AutoGenerateColumns = false;
            var columns = new[] { "MaAo", "SizeCode", "ConLai", "TraBinhThuong", "Mat", "Hong", "PhiHongMat", "GhiChu" };
            var headings = new[] { "Mã áo", "Cỡ", "Còn lại", "Trả thường", "Mất", "Hỏng", "Phí mất/hỏng", "Lý do mất/hỏng" };
            for (int i = 0; i < columns.Length; i++)
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = columns[i], DataPropertyName = columns[i],
                    HeaderText = headings[i], ReadOnly = i < 3, FillWeight = i >= 6 ? 145 : 85 });
            grid.DataSource = lines.DefaultView;
            grid.CellEndEdit += (s, e) =>
            {
                if (IsHandleCreated)
                    BeginInvoke((System.Action)(() => { if (!IsDisposed) CapNhatTienThanhToan(); }));
            };
            grid.CellValidating += (s, e) =>
            {
                if (e.ColumnIndex < 0 || e.RowIndex < 0) return;
                var column = grid.Columns[e.ColumnIndex];
                var row = grid.Rows[e.RowIndex];
                row.ErrorText = "";
                if (column.ReadOnly || !grid.IsCurrentCellInEditMode || column.Name == "GhiChu") return;
                bool money = column.Name == "PhiHongMat";
                string input = System.Convert.ToString(e.FormattedValue);
                decimal amount;
                int quantity;
                bool valid = money
                    ? decimal.TryParse(input, out amount) && amount >= 0 && amount == decimal.Truncate(amount) && amount <= Shop.MaxMoney
                    : int.TryParse(input, out quantity) && quantity >= 0;
                if (!valid)
                {
                    row.ErrorText = "Nhập số nguyên không âm.";
                    e.Cancel = true;
                }
            };
            Ui.ThemHang(layout, grid, true);
            balance = Ui.TaoNhan("");
            balance.ForeColor = Ui.Accent;
            balance.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            Ui.ThemHang(layout, balance);
            var laundryNote = Ui.TaoNhan("Áo trả bình thường chuyển sang giặt. Áo mất hoặc hỏng được trừ khỏi tồn cho thuê.");
            laundryNote.ForeColor = Ui.Muted;
            Ui.ThemHang(layout, laundryNote);
            submit = Ui.TaoNut("Ghi nhận lần trả", (s, e) => Ui.ThucHienAnToan(XacNhanTraAo));
            var close = Ui.TaoNut("Đóng", (s, e) => Close());
            close.CausesValidation = false;
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(
                Ui.TaoNut("Trả hết", (s, e) => DienSoAoTra(true)),
                Ui.TaoNut("Trả một phần", (s, e) => DienSoAoTra(false)), submit, close));
            Controls.Add(layout);
            AcceptButton = submit;
            CancelButton = close;
            fee.TextChanged += (s, e) => CapNhatTienThanhToan();
            actual.ValueChanged += (s, e) => CapNhatTienThanhToan();
        }
    }
}
