using System.Drawing;
using System;
using System.Windows.Forms;
using OriERP.Models;

namespace OriERP.Forms
{
    internal sealed partial class FrmTaoPhieuThue
    {
        private TextBox cccd, customerName, phone;
        private Label customerStatus, totals, available;
        private PictureBox front, back;
        private ComboBox garments, sizes;
        private NumericUpDown quantity, deposit;
        private DateTimePicker rented, due;
        private CheckBox booking;
        private CheckBox requireCccd;
        private TextBox voucherCode;
        private Label voucherStatus;
        private DataGridView grid;

        private void KhoiTaoGiaoDien()
        {
            var layout = Ui.TaoBoCucDoc();
            layout.BackColor = Ui.Blush;
            Ui.ThemHang(layout, Ui.TaoTieuDe("Tạo phiếu thuê"));

            cccd = Ui.TaoONhapChu(146, 12);
            customerName = Ui.TaoONhapChu(205, 100);
            phone = Ui.TaoONhapChu(127, 32);
            customerStatus = Ui.TaoNhan("");
            customerStatus.ForeColor = Ui.Accent;
            customerStatus.Visible = false;
            customerStatus.TextChanged += (s, e) => customerStatus.Visible = customerStatus.Text.Length > 0;
            cccd.TextChanged += (s, e) => Ui.ThucHienAnToan(TraCuuCanCuoc);
            front = Ui.TaoKhungAnh(120, 73);
            back = Ui.TaoKhungAnh(120, 73);
            var customer = new TableLayoutPanel { AutoSize = true, ColumnCount = 9, RowCount = 2, Margin = new Padding(0, 0, 0, 12) };
            var fields = new Control[] { Ui.TaoNhan("CCCD"), cccd, Ui.TaoNhan("Họ tên"), customerName,
                Ui.TaoNhan("Điện thoại"), phone,
                Ui.TaoNut("Mặt trước…", (s, e) => Ui.ThucHienAnToan(() => ChonAnhCanCuoc(true))),
                Ui.TaoNut("Mặt sau…", (s, e) => Ui.ThucHienAnToan(() => ChonAnhCanCuoc(false))) };
            for (int i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                var input = field as TextBox;
                if (input != null)
                {
                    customer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, input.Width + input.Margin.Horizontal));
                    input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                }
                else customer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                customer.Controls.Add(field, i, 0);
            }
            customer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            customer.Controls.Add(front, 6, 1);
            customer.Controls.Add(back, 7, 1);

            rented = Ui.TaoOChonNgay(true);
            due = Ui.TaoOChonNgay(true);
            rented.Width = due.Width = 150;
            deposit = Ui.TaoONhapSo(Shop.MaxMoney, 115, tien: true);
            deposit.TextChanged += (s, e) => CapNhatTienThue();
            booking = new CheckBox { AutoSize = true, Text = "Đặt trước theo lịch", Margin = new Padding(0, 6, 12, 0) };

            garments = Ui.TaoDanhSachChon(136);
            garments.DisplayMember = "MaAo";
            garments.ValueMember = "AoDaiID";
            garments.SelectedIndexChanged += (s, e) => { if (!loadingStock) Ui.ThucHienAnToan(CapNhatCoAo); };
            sizes = Ui.TaoDanhSachChon(65);
            sizes.DisplayMember = "SizeCode";
            sizes.SelectedIndexChanged += (s, e) => CapNhatSoLuong();
            quantity = Ui.TaoONhapSo(int.MaxValue, 68);
            available = Ui.TaoNhan("");
            var details = Ui.TaoBoCucDoc();
            details.AutoSize = true;
            details.Padding = Padding.Empty;
            details.BackColor = Ui.Blush;
            details.Dock = DockStyle.Top;
            Ui.ThemHang(details, Ui.TaoNhomDieuKhien(
                Ui.TaoNhomDieuKhien(Ui.TaoNhan("Ngày thuê"), rented),
                Ui.TaoNhomDieuKhien(Ui.TaoNhan("Hạn trả"), due),
                Ui.TaoNhomDieuKhien(Ui.TaoNhan("Tiền cọc (VNĐ)"), deposit)));
            Ui.ThemHang(details, Ui.TaoNhomDieuKhien(
                Ui.TaoNhomDieuKhien(Ui.TaoNhan("Mẫu áo"), garments),
                Ui.TaoNhomDieuKhien(Ui.TaoNhan("Cỡ"), sizes),
                Ui.TaoNhomDieuKhien(Ui.TaoNhan("Số lượng"), quantity),
                Ui.TaoNut("Thêm", (s, e) => Ui.ThucHienAnToan(ThemDongThue)),
                Ui.TaoNut("Kiểm tra tồn theo lịch", (s, e) => Ui.ThucHienAnToan(LamMoiTonKho)),
                available));
            Ui.ThemHang(details, Ui.TaoNhomDieuKhien(booking, Ui.TaoNhan("Dự kiến giặt 24 giờ sau hạn trả")));
            Ui.ThemHang(details, customerStatus);
            customer.Controls.Add(details, 0, 1);
            customer.SetColumnSpan(details, 6);
            Ui.ThemHang(layout, customer);
            requireCccd = new CheckBox { AutoSize = true, Text = "Bắt buộc nhập CCCD",
                Margin = new Padding(0, 5, 0, 8) };
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(requireCccd));
            voucherCode = Ui.TaoONhapChu(146, 24);
            voucherCode.CharacterCasing = CharacterCasing.Upper;
            voucherStatus = Ui.TaoNhan("");
            voucherCode.TextChanged += (s, e) =>
            {
                voucher = null;
                CapNhatTienThue();
            };
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(Ui.TaoNhan("Mã voucher"), voucherCode,
                Ui.TaoNut("Áp dụng", (s, e) => Ui.ThucHienAnToan(ApDungVoucher)),
                Ui.TaoNut("Bỏ mã", (s, e) => voucherCode.Clear()), voucherStatus));
            layout.ClientSizeChanged += (s, e) =>
            {
                int frontWidth = Math.Max(front.Width + front.Margin.Horizontal, fields[6].PreferredSize.Width + fields[6].Margin.Horizontal);
                int backWidth = Math.Max(back.Width + back.Margin.Horizontal, fields[7].PreferredSize.Width + fields[7].Margin.Horizontal);
                int formWidth = Math.Min(990, layout.ClientSize.Width - layout.Padding.Horizontal);
                int detailsWidth = Math.Max(1, formWidth - frontWidth - backWidth - 4);
                int labelWidth = 0;
                for (int column = 0; column < 6; column += 2)
                    labelWidth += fields[column].PreferredSize.Width + fields[column].Margin.Horizontal;
                int inputWidth = Math.Max(0, detailsWidth - labelWidth);
                customer.SuspendLayout();
                details.MaximumSize = new Size(detailsWidth, 0);
                customer.ColumnStyles[1].Width = Math.Min(154, inputWidth * 32 / 100);
                customer.ColumnStyles[3].Width = Math.Min(213, inputWidth * 42 / 100);
                customer.ColumnStyles[5].Width = Math.Min(135, inputWidth * 26 / 100);
                customer.MaximumSize = new Size(Math.Max(1, formWidth), 0);
                customer.ResumeLayout();
            };

            grid = Ui.TaoLuoi();
            grid.AutoGenerateColumns = false;
            Ui.ThemCotAnhAo(grid, files, item =>
            {
                var line = item as RentalLine;
                return line == null ? null : line.HinhAnhPath;
            });
            foreach (var column in new[] { "MaAo", "SizeCode", "SoLuong", "DonGiaThue", "ThanhTien" })
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = column, DataPropertyName = column, MinimumWidth = 85 });
            Ui.DatTieuDeCot(grid, "MaAo", "Mã áo");
            Ui.DatTieuDeCot(grid, "SizeCode", "Kích cỡ");
            Ui.DatTieuDeCot(grid, "SoLuong", "Số lượng");
            Ui.DatTieuDeCot(grid, "DonGiaThue", "Giá 24h (VNĐ)", "N0");
            Ui.DatTieuDeCot(grid, "ThanhTien", "Thành tiền (VNĐ)", "N0");
            grid.Columns.Add(new DataGridViewButtonColumn
            {
                Name = "XoaDong", HeaderText = "Thao tác", Text = "Xóa", UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Width = 76,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = { BackColor = Ui.Accent, ForeColor = Color.White,
                    SelectionBackColor = Ui.Accent, SelectionForeColor = Color.White, Padding = new Padding(5, 32, 5, 32) }
            });
            grid.CellContentClick += (s, e) => Ui.ThucHienAnToan(() => XoaDongThue(s, e));
            Ui.ThemHang(layout, grid, true);

            totals = Ui.TaoNhan("");
            totals.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            totals.ForeColor = Ui.Accent;
            Ui.ThemHang(layout, totals);
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(Ui.TaoNut("Lưu phiếu thuê", (s, e) => Ui.ThucHienAnToan(LuuPhieuThue))));
            Controls.Add(layout);
        }
    }
}
