using System;
using System.Data;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Models;

namespace OriERP.Forms
{
    internal sealed partial class FrmDangThue : Form
    {
        private readonly RentalRepository rentals;
        private bool updatingList;
        private bool refreshQueued;
        private bool selectionQueued;
        public FrmDangThue(RentalRepository rentals)
        {
            this.rentals = rentals;
            KhoiTaoGiaoDien();
            CapNhatPhieuDangChon();
            Shown += (s, e) => Ui.ThucHienAnToan(LamMoiDanhSachPhieu);
        }

        private void LamMoiDanhSachPhieu()
        {
            if (status.SelectedIndex < 0) return;
            var data = rentals.LayDanhSachPhieu((byte)status.SelectedIndex);
            updatingList = true;
            try
            {
                grid.Columns["NgayTraThucTe"].Visible = status.SelectedIndex == 1;
                grid.Columns["PhiPhat"].Visible = status.SelectedIndex == 1;
                grid.Columns["SoTienConLai"].Visible = status.SelectedIndex == 0 || status.SelectedIndex == 3;
                grid.DataSource = data;
            }
            finally { updatingList = false; }
            CapNhatPhieuDangChon();
        }

        private void TaiLaiSauThaoTac()
        {
            if (refreshQueued || !IsHandleCreated) return;
            refreshQueued = true;
            BeginInvoke((Action)(() =>
            {
                refreshQueued = false;
                if (!IsDisposed) Ui.ThucHienAnToan(LamMoiDanhSachPhieu);
            }));
        }

        private void DatTieuDeDanhSach()
        {
            Ui.DatTieuDeCot(grid, "MaPhieu", "Mã phiếu");
            Ui.DatTieuDeCot(grid, "HoTen", "Khách hàng");
            Ui.DatTieuDeCot(grid, "NgayThue", "Ngày thuê", "dd/MM/yyyy HH:mm");
            Ui.DatTieuDeCot(grid, "NgayTraDuKien", "Hạn trả", "dd/MM/yyyy HH:mm");
            Ui.DatTieuDeCot(grid, "NgayTraThucTe", "Ngày trả thực tế", "dd/MM/yyyy HH:mm");
            Ui.DatTieuDeCot(grid, "TienCoc", "Tiền cọc (VNĐ)", "N0");
            Ui.DatTieuDeCot(grid, "TongTienThue", "Tiền thuê (VNĐ)", "N0");
            Ui.DatTieuDeCot(grid, "PhiPhat", "Phí phạt (VNĐ)", "N0");
            Ui.DatTieuDeCot(grid, "SoTienConLai", "Còn phải thu / tiền thừa");
        }

        private void CapNhatSauKhiChonPhieu()
        {
            if (updatingList || selectionQueued || !IsHandleCreated) return;
            selectionQueued = true;
            BeginInvoke((Action)(() =>
            {
                selectionQueued = false;
                if (!IsDisposed) CapNhatPhieuDangChon();
            }));
        }

        private void HienThiSoDu(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (grid.Columns[e.ColumnIndex].Name == "SoTienConLai" && e.Value is decimal)
            {
                e.Value = Shop.MoTaSoDu((decimal)e.Value);
                e.FormattingApplied = true;
            }
        }

        private void CapNhatPhieuDangChon()
        {
            if (grid == null || balance == null) return;
            var selected = Ui.LayDongDangChon(grid);
            bool active = status.SelectedIndex == 0;
            bool booked = status.SelectedIndex == 3;
            settle.Visible = active;
            handover.Visible = booked;
            exportPdf.Visible = reschedule.Visible = cancel.Visible = active || booked;
            settle.Enabled = active && selected != null;
            handover.Enabled = booked && selected != null;
            returnHistory.Visible = active || status.SelectedIndex == 1;
            returnHistory.Enabled = selected != null;
            exportPdf.Enabled = reschedule.Enabled = cancel.Enabled = (active || booked) && selected != null;
            balance.Text = (active || booked) && selected != null ? Shop.MoTaSoDu((decimal)selected["SoTienConLai"]) : "";
        }

        private DataRow LayPhieuDangThue()
        {
            return status.SelectedIndex == 0 || status.SelectedIndex == 3 ? Ui.LayDongDangChon(grid) : null;
        }

        private void GiaoAoDaDat()
        {
            var row = LayPhieuDangThue();
            if (row == null || status.SelectedIndex != 3) return;
            if (!Ui.HoiXacNhan("Xác nhận đã giao áo cho phiếu " + row["MaPhieu"] + "?")) return;
            rentals.GiaoAoDaDat(row);
            status.SelectedIndex = 0;
        }

        private void ThanhToanVaTraAo()
        {
            var row = LayPhieuDangThue();
            if (row == null || status.SelectedIndex != 0) return;
            using (var dialog = new FrmTraAo(rentals, row))
                if (dialog.ShowDialog(this) == DialogResult.OK) TaiLaiSauThaoTac();
        }

        private void XemLichSuTra()
        {
            var row = Ui.LayDongDangChon(grid);
            if (row == null) return;
            using (var dialog = new Form())
            {
                Ui.ThietLapHopThoai(dialog, "Lịch sử trả áo", 900, 485);
                var layout = Ui.TaoBoCucDoc();
                Ui.ThemHang(layout, Ui.TaoTieuDe("Lịch sử trả áo · " + row["MaPhieu"]));
                var history = Ui.TaoLuoi();
                Ui.ThemHang(layout, history, true);
                var close = Ui.TaoNut("Đóng", (s, e) => dialog.Close());
                Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(close));
                dialog.CancelButton = close;
                dialog.Controls.Add(layout);
                dialog.Load += (s, e) =>
                {
                    history.DataSource = rentals.LayLichSuTraAo((int)row["PhieuThueID"]);
                    Ui.DatTieuDeCot(history, "NgayTra", "Lần trả", "dd/MM/yyyy HH:mm");
                    Ui.DatTieuDeCot(history, "MaAo", "Mã áo");
                    Ui.DatTieuDeCot(history, "SizeCode", "Cỡ");
                    Ui.DatTieuDeCot(history, "TraBinhThuong", "Trả thường");
                    Ui.DatTieuDeCot(history, "Mat", "Mất");
                    Ui.DatTieuDeCot(history, "Hong", "Hỏng");
                    Ui.DatTieuDeCot(history, "PhiHongMat", "Phí mất/hỏng", "N0");
                    Ui.DatTieuDeCot(history, "GhiChu", "Lý do");
                };
                dialog.ShowDialog(this);
            }
        }

        private void DoiHanTra()
        {
            var row = LayPhieuDangThue();
            if (row == null) return;
            using (var dialog = new Form())
            {
                Ui.ThietLapHopThoai(dialog, "Đổi hạn trả", 475, 215);
                var layout = Ui.TaoBoCucDoc();
                var date = Ui.TaoOChonNgay(true);
                var batDau = (DateTime)row["NgayThue"];
                var hanCu = (DateTime)row["NgayTraDuKien"];
                var somNhat = DateTime.Now.AddMinutes(1);
                somNhat = somNhat.AddTicks(-(somNhat.Ticks % TimeSpan.TicksPerMinute));
                date.Value = hanCu < somNhat ? (batDau > somNhat ? batDau : somNhat) : hanCu;
                var kyDaLuu = row.Field<int?>("SoKyTinhTien");
                decimal tienCu = (decimal)row["TongTienThue"];
                decimal giaGocCu = tienCu + (decimal)row["TienGiam"];
                var preview = Ui.TaoNhan("");
                Action capNhat = () =>
                {
                    var hanMoi = date.Value.AddTicks(-(date.Value.Ticks % TimeSpan.TicksPerMinute));
                    int soKy = Shop.SoKyThue(batDau, hanMoi);
                    var giaGocMoi = kyDaLuu.HasValue ? giaGocCu / kyDaLuu.Value * soKy : giaGocCu;
                    var mucGiam = row.Field<decimal?>("GiaTri");
                    decimal giamMoi = mucGiam.HasValue
                        ? Shop.TinhGiamVoucher(giaGocMoi, row.Field<bool>("TheoPhanTram"), mucGiam.Value) : 0;
                    preview.Text = soKy == 0 ? "Hạn trả phải từ thời điểm thuê." :
                        giaGocMoi > Shop.MaxMoney ? "Tổng tiền thuê vượt giới hạn." :
                        (kyDaLuu.HasValue ? soKy + " kỳ 24h · " : "") +
                        "Tiền thuê: " + Shop.DinhDangTien(giaGocMoi - giamMoi) +
                        (giamMoi > 0 ? " · Giảm " + Shop.DinhDangTien(giamMoi) : "");
                };
                date.ValueChanged += (s, e) => capNhat();
                capNhat();
                var save = Ui.TaoNut("Lưu hạn trả", (s, e) => Ui.ThucHienAnToan(() =>
                {
                    var hanMoi = date.Value.AddTicks(-(date.Value.Ticks % TimeSpan.TicksPerMinute));
                    if (hanMoi < batDau) throw new InvalidOperationException("Hạn trả phải từ thời điểm thuê.");
                    if (hanMoi < DateTime.Now) throw new InvalidOperationException("Chọn hạn trả mới sau thời điểm hiện tại.");
                    rentals.DoiHanTra((int)row["PhieuThueID"], hanMoi, row.Field<byte[]>("PhienBanGiaoDich"));
                    dialog.DialogResult = DialogResult.OK;
                }));
                Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(Ui.TaoNhan("Hạn trả mới"), date));
                Ui.ThemHang(layout, preview);
                Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(save));
                dialog.Controls.Add(layout);
                dialog.AcceptButton = save;
                if (dialog.ShowDialog(this) == DialogResult.OK) TaiLaiSauThaoTac();
            }
        }

        private void HuyPhieuThue()
        {
            var row = LayPhieuDangThue();
            if (row == null) return;
            var message = "Hủy phiếu " + row["MaPhieu"] + " và đưa áo về kho?";
            if ((decimal)row["TienCoc"] > 0)
                message += Environment.NewLine + "Hoàn cọc cho khách: " + Shop.DinhDangTien((decimal)row["TienCoc"]) + ".";
            if (!Ui.HoiXacNhan(message)) return;
            rentals.DongPhieuThue((int)row["PhieuThueID"], true, null, 0);
            TaiLaiSauThaoTac();
        }

        private void XuatPdfHopDong()
        {
            var row = LayPhieuDangThue();
            if (row != null)
                using (var preview = new FrmHopDong(rentals, row.Field<int>("PhieuThueID")))
                    preview.ShowDialog(this);
        }
    }
}

