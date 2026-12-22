using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Models;

namespace OriERP.Forms
{
    internal sealed partial class FrmTraAo : Form
    {
        private readonly RentalRepository rentals;
        private readonly DataRow rental;
        private readonly DataTable lines;

        public FrmTraAo(RentalRepository rentals, DataRow rental)
        {
            this.rentals = rentals;
            this.rental = rental;
            lines = rentals.LayDongTraAo((int)rental["PhieuThueID"]);
            lines.DefaultView.RowFilter = "ConLai > 0";
            lines.Columns.Add("TraBinhThuong", typeof(int)).DefaultValue = 0;
            lines.Columns.Add("Mat", typeof(int)).DefaultValue = 0;
            lines.Columns.Add("Hong", typeof(int)).DefaultValue = 0;
            lines.Columns.Add("PhiHongMat", typeof(decimal)).DefaultValue = 0m;
            lines.Columns.Add("GhiChu", typeof(string)).MaxLength = 200;
            foreach (DataRow line in lines.Rows)
            {
                line["TraBinhThuong"] = line["Mat"] = line["Hong"] = 0;
                line["PhiHongMat"] = 0m;
                line["GhiChu"] = "";
            }
            KhoiTaoGiaoDien();
            var now = DateTime.Now;
            var minute = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute));
            actual.Value = minute < (DateTime)rental["NgayThue"] ? (DateTime)rental["NgayThue"] : minute;
            DienSoAoTra(true);
        }

        private void CapNhatTienThanhToan()
        {
            var phi = Ui.DocSoDangNhap(fee);
            long conLai = lines.DefaultView.Cast<DataRowView>().Sum(line => (long)line.Row.Field<int>("ConLai"));
            long xuLy = lines.DefaultView.Cast<DataRowView>().Sum(line => SoDaXuLy(line.Row));
            bool tatCa = lines.DefaultView.Count > 0 && lines.DefaultView.Cast<DataRowView>()
                .All(line => SoDaXuLy(line.Row) == line.Row.Field<int>("ConLai"));
            fee.Enabled = tatCa;
            decimal phiHongMat = (decimal)rental["PhiHongMat"] + lines.AsEnumerable().Sum(line => line.Field<decimal?>("PhiHongMat") ?? 0);
            balance.Text = tatCa
                ? (phi.HasValue ? Shop.MoTaSoDu(TinhSoDu(phiHongMat + phi.Value)) : "Nhập phí trả trễ hợp lệ.")
                : "Đã chọn " + xuLy + "/" + conLai + " áo · Quyết toán ở lần trả cuối";
            submit.Text = tatCa ? "Quyết toán và trả áo" : "Lưu lần trả";
            submit.Enabled = xuLy > 0;
            var due = (DateTime)rental["NgayTraDuKien"];
            timing.Text = actual.Value < due ? "Trả sớm" : actual.Value > due ? "Trả trễ" : "Đúng hạn";
        }

        private decimal TinhSoDu(decimal phi)
        {
            return (decimal)rental["TongTienThue"] + phi - (decimal)rental["TienCoc"];
        }

        private static long SoDaXuLy(DataRow line)
        {
            return (long)line.Field<int>("TraBinhThuong") + line.Field<int>("Mat") + line.Field<int>("Hong");
        }

        private void DienSoAoTra(bool traHet)
        {
            if (!grid.EndEdit()) return;
            foreach (DataRowView view in lines.DefaultView)
            {
                var line = view.Row;
                long loi = (long)line.Field<int>("Mat") + line.Field<int>("Hong");
                line["TraBinhThuong"] = traHet ? (int)Math.Max(0, line.Field<int>("ConLai") - loi) : 0;
            }
            CapNhatTienThanhToan();
        }

        private void XacNhanTraAo()
        {
            if (!grid.EndEdit()) return;
            var ngayTra = actual.Value;
            if (ngayTra < (DateTime)rental["NgayThue"] || ngayTra > DateTime.Now)
                throw new InvalidOperationException("Ngày trả phải nằm trong khoảng từ lúc thuê đến hiện tại.");
            var remaining = lines.DefaultView.Cast<DataRowView>().Select(view => view.Row).ToArray();
            if (remaining.Any(line => SoDaXuLy(line) > line.Field<int>("ConLai")))
                throw new InvalidOperationException("Tổng trả thường, mất và hỏng trên mỗi dòng phải nằm trong số áo còn lại.");
            var changed = remaining.Where(line => SoDaXuLy(line) > 0).ToArray();
            if (changed.Length == 0) throw new InvalidOperationException("Nhập số lượng áo cần xử lý.");
            foreach (var line in remaining)
            {
                bool lostOrDamaged = line.Field<int>("Mat") > 0 || line.Field<int>("Hong") > 0;
                if (lostOrDamaged && String.IsNullOrWhiteSpace(line.Field<string>("GhiChu")))
                    throw new InvalidOperationException("Nhập lý do cho mỗi dòng mất hoặc hỏng.");
                if (!lostOrDamaged && line.Field<decimal>("PhiHongMat") > 0)
                    throw new InvalidOperationException("Chỉ nhập phí mất/hỏng khi có áo mất hoặc hỏng.");
            }
            bool tatCa = changed.Length == remaining.Length && changed.All(line => SoDaXuLy(line) == line.Field<int>("ConLai"));
            decimal? phiTre = tatCa ? Ui.DocSoDangNhap(fee) : 0m;
            if (!phiTre.HasValue) throw new InvalidOperationException("Nhập phí trả trễ hợp lệ.");
            decimal? soDu = null;
            if (tatCa)
            {
                decimal phi = phiTre.Value + (decimal)rental["PhiHongMat"] + changed.Sum(line => line.Field<decimal>("PhiHongMat"));
                if ((decimal)rental["TongTienThue"] + phi > Shop.MaxMoney)
                    throw new InvalidOperationException("Tổng tiền phải thu vượt giới hạn.");
                soDu = TinhSoDu(phi);
                string xacNhan = soDu.Value > 0 ? "Đã thu thêm " + Shop.DinhDangTien(soDu.Value) + "?"
                    : soDu.Value < 0 ? "Đã hoàn cho khách " + Shop.DinhDangTien(-soDu.Value) + "?"
                    : "Xác nhận trả áo và chốt phiếu với số dư 0 VNĐ?";
                if (!Ui.HoiXacNhan(xacNhan)) return;
            }
            var details = changed.Select(line => new
            {
                ChiTietID = line.Field<int>("ChiTietID"), TraBinhThuong = line.Field<int>("TraBinhThuong"),
                Mat = line.Field<int>("Mat"), Hong = line.Field<int>("Hong"),
                PhiHongMat = line.Field<decimal>("PhiHongMat"), GhiChu = line.Field<string>("GhiChu")
            }).Cast<object>().ToArray();
            rentals.NhanTraAo(rental, ngayTra, phiTre.Value, soDu, details);
            DialogResult = DialogResult.OK;
        }
    }
}
