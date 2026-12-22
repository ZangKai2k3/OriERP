using System;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Models;
using OriERP.Services;

namespace OriERP.Forms
{
    internal sealed partial class FrmTaoPhieuThue : Form
    {
        private readonly RentalRepository rentals;
        private readonly FileStorageService files;
        private readonly BindingList<RentalLine> lines = new BindingList<RentalLine>();
        private string frontSource, backSource;
        private bool loadingStock;
        private DataTable stock;
        private DataRow voucher;
        private Guid requestId = Guid.NewGuid();
        private DateTime ngayThueBanDau, hanTraBanDau;

        public bool CoPhieuChuaLuu
        {
            get
            {
                return lines.Count > 0 || cccd.TextLength > 0 || customerName.TextLength > 0 || phone.TextLength > 0 ||
                    frontSource != null || backSource != null || booking.Checked || requireCccd.Checked || voucherCode.TextLength > 0 ||
                    Ui.DocSoDangNhap(deposit) != 0m ||
                    BoGiay(rented.Value) != ngayThueBanDau || BoGiay(due.Value) != hanTraBanDau;
            }
        }

        public FrmTaoPhieuThue(RentalRepository rentals, FileStorageService files)
        {
            this.rentals = rentals;
            this.files = files;
            KhoiTaoGiaoDien();
            grid.DataSource = lines;
            rented.Value = BoGiay(DateTime.Now);
            due.Value = rented.Value.AddDays(1);
            ngayThueBanDau = rented.Value;
            hanTraBanDau = due.Value;
            rented.ValueChanged += (s, e) => CapNhatTienThue();
            due.ValueChanged += (s, e) => CapNhatTienThue();
            rented.Validated += (s, e) => Ui.ThucHienAnToan(LamMoiTonKho);
            due.Validated += (s, e) => Ui.ThucHienAnToan(LamMoiTonKho);
            booking.CheckedChanged += (s, e) => Ui.ThucHienAnToan(LamMoiTonKho);
            CapNhatTienThue();
            Shown += (s, e) => Ui.ThucHienAnToan(LamMoiTonKho);
            Disposed += (s, e) => { Ui.ThayAnh(front, null); Ui.ThayAnh(back, null); };
        }

        private static DateTime BoGiay(DateTime date)
        {
            return date.AddTicks(-(date.Ticks % TimeSpan.TicksPerMinute));
        }

        private void TraCuuCanCuoc()
        {
            customerName.Clear();
            phone.Clear();
            customerStatus.Text = "";
            frontSource = backSource = null;
            Ui.ThayAnh(front, null);
            Ui.ThayAnh(back, null);
            if (!Regex.IsMatch(cccd.Text, @"\A[0-9]{12}\z")) return;
            var customer = rentals.TraCuuKhachHang(cccd.Text);
            customerStatus.Text = customer == null ? "Khách mới" : "Khách đã lưu";
            if (customer == null) return;
            customerName.Text = customer.HoTen;
            phone.Text = customer.SoDienThoai;
            Ui.ThayAnh(front, FileStorageService.TaoAnhXemTruoc(files.LayDuongDanAnh(customer.FrontPath), 120, 73));
            Ui.ThayAnh(back, FileStorageService.TaoAnhXemTruoc(files.LayDuongDanAnh(customer.BackPath), 120, 73));
        }

        private void ChonAnhCanCuoc(bool isFront)
        {
            if (!Regex.IsMatch(cccd.Text, @"\A[0-9]{12}\z"))
                throw new InvalidOperationException("Nhập CCCD gồm 12 chữ số trước khi chọn ảnh.");
            var selected = Ui.ChonTepAnh(this);
            if (selected == null) return;
            var preview = FileStorageService.TaoAnhXemTruoc(selected, 120, 73);
            if (preview == null) throw new InvalidOperationException("Không tìm thấy ảnh.");
            Ui.ThayAnh(isFront ? front : back, preview);
            if (isFront) frontSource = selected;
            else backSource = selected;
        }

        private void LamMoiTonKho()
        {
            var previous = garments.SelectedValue;
            loadingStock = true;
            try
            {
                stock = SoKyDangThue() > 0
                    ? rentals.LayTonTheoLich(BoGiay(rented.Value), BoGiay(due.Value), booking.Checked)
                    : null;
                if (stock != null) stock.DefaultView.RowFilter = "KhaDung > 0 AND GiaThue > 0";
                garments.DataSource = stock == null ? null : stock.DefaultView.ToTable(true, "AoDaiID", "MaAo", "HinhAnhPath");
                if (previous is int) garments.SelectedValue = previous;
                if (garments.SelectedIndex < 0 && garments.Items.Count > 0) garments.SelectedIndex = 0;
            }
            finally { loadingStock = false; }
            CapNhatCoAo();
        }

        private void CapNhatCoAo()
        {
            var picked = garments.SelectedValue;
            var previous = sizes.Text;
            var choices = picked is int && stock != null ? stock.Clone() : null;
            if (choices != null)
            {
                foreach (var row in stock.Select("AoDaiID = " + (int)picked)) choices.ImportRow(row);
                choices.Columns["KhaDung"].ReadOnly = false;
                foreach (DataRow row in choices.Rows)
                    row["KhaDung"] = (int)row["KhaDung"] - lines.Where(l => l.AoDaiID == (int)picked &&
                        l.SizeCode == (string)row["SizeCode"]).Sum(l => l.SoLuong);
                choices.DefaultView.RowFilter = "KhaDung > 0 AND GiaThue > 0";
            }
            sizes.DataSource = choices == null ? null : choices.DefaultView;
            var index = String.IsNullOrEmpty(previous) ? -1 : sizes.FindStringExact(previous);
            if (index >= 0) sizes.SelectedIndex = index;
            CapNhatSoLuong();
        }

        private void CapNhatSoLuong()
        {
            var size = sizes.SelectedItem as DataRowView;
            var left = size == null ? 0 : (int)size["KhaDung"];
            quantity.Maximum = left;
            quantity.Minimum = left == 0 ? 0 : 1;
            quantity.Value = quantity.Minimum;
            quantity.Enabled = left > 0;
            available.Text = left == 0 ? "Hết cỡ khả dụng" :
                String.Format("Còn {0} · {1}/24h", left, Shop.DinhDangTien((decimal)size["GiaThue"]));
        }

        private void ThemDongThue()
        {
            var size = sizes.SelectedItem as DataRowView;
            if (size == null || quantity.Value < 1) throw new InvalidOperationException("Chọn mẫu và kích cỡ còn hàng.");
            var id = (int)size["AoDaiID"];
            var code = (string)size["SizeCode"];
            var price = (decimal)size["GiaThue"];
            int soKy = SoKyDangThue();
            if (soKy == 0) throw new InvalidOperationException("Hạn trả phải từ thời điểm thuê.");
            if ((TinhTienMotKy() + price * quantity.Value) * soKy > Shop.MaxMoney)
                throw new InvalidOperationException("Tổng tiền thuê vượt giới hạn.");
            var existing = lines.FirstOrDefault(l => l.AoDaiID == id && l.SizeCode == code);
            if (existing == null)
            {
                var garment = (DataRowView)garments.SelectedItem;
                lines.Add(new RentalLine { AoDaiID = id, MaAo = (string)size["MaAo"], SizeCode = code,
                    HinhAnhPath = garment["HinhAnhPath"] as string, SoLuong = (int)quantity.Value,
                    DonGiaThue = price, SoKyTinhTien = soKy });
            }
            else
            {
                if (existing.DonGiaThue != price)
                    throw new InvalidOperationException("Giá đã thay đổi. Bỏ dòng cũ và thêm lại.");
                existing.SoLuong += (int)quantity.Value;
                lines.ResetItem(lines.IndexOf(existing));
            }
            CapNhatTienThue();
            CapNhatCoAo();
        }

        private void XoaDongThue(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != grid.Columns["XoaDong"].Index) return;
            var line = grid.Rows[e.RowIndex].DataBoundItem as RentalLine;
            if (line == null) return;
            BeginInvoke((Action)(() => Ui.ThucHienAnToan(() =>
            {
                if (IsDisposed || !lines.Remove(line)) return;
                CapNhatTienThue();
                CapNhatCoAo();
            })));
        }

        private int SoKyDangThue()
        {
            return Shop.SoKyThue(BoGiay(rented.Value), BoGiay(due.Value));
        }

        private decimal TinhTienMotKy()
        {
            return lines.Sum(line => line.DonGiaThue * line.SoLuong);
        }

        private void ApDungVoucher()
        {
            string ma = voucherCode.Text.Trim();
            if (!Regex.IsMatch(ma, @"\A[A-Z0-9_-]{1,24}\z"))
                throw new InvalidOperationException("Nhập mã voucher hợp lệ.");
            voucher = rentals.TimVoucherKhaDung(ma);
            CapNhatTienThue();
            if (voucher == null)
                throw new InvalidOperationException("Voucher không khả dụng. Kiểm tra thời hạn, trạng thái và số lượt còn lại.");
        }

        private decimal TinhTienGiam(decimal giaGoc)
        {
            return voucher == null ? 0 : Shop.TinhGiamVoucher(giaGoc,
                voucher.Field<bool>("TheoPhanTram"), voucher.Field<decimal>("GiaTri"));
        }

        private void CapNhatTienThue()
        {
            if (totals == null) return;
            voucherStatus.Text = voucher == null
                ? (voucherCode.TextLength == 0 ? "" : "Chưa áp dụng")
                : "Đã áp dụng " + voucher["MaVoucher"];
            int soKy = SoKyDangThue();
            if (lines.Any(line => line.SoKyTinhTien != soKy))
            {
                foreach (var line in lines) line.SoKyTinhTien = soKy;
                lines.ResetBindings();
            }
            if (soKy == 0)
            {
                totals.Text = "Hạn trả phải từ thời điểm thuê.";
                return;
            }
            var tienThue = TinhTienMotKy() * soKy;
            if (tienThue > Shop.MaxMoney)
            {
                totals.Text = "Tổng tiền thuê vượt giới hạn.";
                return;
            }
            var tienCoc = Ui.DocSoDangNhap(deposit);
            var giam = TinhTienGiam(tienThue);
            var conLai = tienThue - giam;
            totals.Text = soKy + " kỳ 24h     ·     " +
                (giam == 0 ? "" : "Giảm " + Shop.DinhDangTien(giam) + "     ·     ") +
                "Tiền thuê: " + Shop.DinhDangTien(conLai) + "     ·     " +
                (tienCoc.HasValue ? Shop.MoTaSoDu(conLai - tienCoc.Value) : "Nhập tiền cọc hợp lệ.");
        }

        private void LuuPhieuThue()
        {
            string soCccd = cccd.Text.Trim();
            if (requireCccd.Checked && soCccd.Length == 0)
            {
                cccd.Focus();
                throw new InvalidOperationException("Phiếu này bắt buộc nhập CCCD.");
            }
            if (soCccd.Length > 0 && !Regex.IsMatch(soCccd, @"\A[0-9]{12}\z"))
            {
                cccd.Focus();
                throw new InvalidOperationException("CCCD phải có đúng 12 chữ số.");
            }
            if (String.IsNullOrWhiteSpace(customerName.Text)) throw new InvalidOperationException("Nhập họ tên khách hàng.");
            string dienThoai;
            try { dienThoai = Shop.ChuanHoaDienThoai(phone.Text); }
            catch (ArgumentException) { phone.Focus(); throw; }
            if (lines.Count == 0) throw new InvalidOperationException("Thêm ít nhất một dòng thuê.");
            int soKy = SoKyDangThue();
            if (soKy == 0) throw new InvalidOperationException("Hạn trả phải từ thời điểm thuê.");
            decimal giaGoc = TinhTienMotKy() * soKy;
            if (giaGoc > Shop.MaxMoney)
                throw new InvalidOperationException("Tổng tiền thuê vượt giới hạn.");
            if (voucherCode.TextLength > 0 && voucher == null)
                throw new InvalidOperationException("Bấm Áp dụng để kiểm tra voucher, hoặc bấm Bỏ mã.");
            decimal giam = TinhTienGiam(giaGoc);
            if (voucher != null && giam == 0)
                throw new InvalidOperationException("Voucher không tạo khoản giảm cho phiếu này.");
            var tienCoc = Ui.DocSoDangNhap(deposit);
            if (!tienCoc.HasValue) throw new InvalidOperationException("Nhập tiền cọc hợp lệ.");
            bool datTruoc = booking.Checked;
            if (datTruoc && BoGiay(rented.Value) <= DateTime.Now)
                throw new InvalidOperationException("Phiếu đặt trước cần có ngày thuê trong tương lai.");
            if (!datTruoc && BoGiay(rented.Value) > DateTime.Now)
                throw new InvalidOperationException("Nếu ngày thuê ở tương lai, hãy chọn Đặt trước theo lịch.");
            if (tienCoc.Value > 0 && !Ui.HoiXacNhan("Xác nhận đã nhận cọc " + Shop.DinhDangTien(tienCoc.Value) + "?"))
                return;
            var draft = new RentalDraft
            {
                RequestId = requestId,
                Customer = new Customer
                {
                    CCCD = soCccd.Length == 0 ? null : soCccd, HoTen = customerName.Text.Trim(), SoDienThoai = dienThoai,
                    FrontPath = frontSource == null ? null : files.LuuAnhCanCuoc(frontSource, soCccd, true),
                    BackPath = backSource == null ? null : files.LuuAnhCanCuoc(backSource, soCccd, false)
                },
                Lines = lines, NgayThue = BoGiay(rented.Value), NgayTraDuKien = BoGiay(due.Value), TienCoc = tienCoc.Value
            };
            var code = rentals.TaoPhieuThue(draft, datTruoc, voucher == null ? null : (string)voucher["MaVoucher"], giam,
                requireCccd.Checked);
            requestId = Guid.NewGuid();
            lines.Clear();
            cccd.Clear();
            customerName.Clear();
            phone.Clear();
            requireCccd.Checked = false;
            deposit.Value = 0;
            deposit.Text = "0";
            voucherCode.Clear();
            if (datTruoc)
            {
                rented.Value = BoGiay(DateTime.Now);
                due.Value = rented.Value.AddDays(1);
                booking.Checked = false;
            }
            ngayThueBanDau = BoGiay(rented.Value);
            hanTraBanDau = BoGiay(due.Value);
            CapNhatTienThue();
            Ui.ThongBao((datTruoc ? "Đã đặt trước theo phiếu " : "Đã tạo phiếu ") + code + ".");
            LamMoiTonKho();
        }
    }
}
