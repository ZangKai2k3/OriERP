using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using OriERP.DataAccess;

namespace OriERP.Forms
{
    internal sealed partial class FrmLichSuThayDoi : Form
    {
        private static readonly KeyValuePair<string, string>[] HanhDong =
        {
            new KeyValuePair<string, string>(null, "Tất cả"),
            new KeyValuePair<string, string>("INSERT", "Thêm mới"),
            new KeyValuePair<string, string>("UPDATE", "Cập nhật"),
            new KeyValuePair<string, string>("DELETE", "Xóa"),
            new KeyValuePair<string, string>("RETURN", "Trả áo"),
            new KeyValuePair<string, string>("PRINT", "In / xuất hợp đồng")
        };

        private static readonly KeyValuePair<string, string>[] BangDuLieu =
        {
            new KeyValuePair<string, string>(null, "Tất cả"),
            new KeyValuePair<string, string>("AoDai", "Mẫu áo"),
            new KeyValuePair<string, string>("AoDai_Size", "Tồn kho theo cỡ"),
            new KeyValuePair<string, string>("PhieuThue", "Phiếu thuê"),
            new KeyValuePair<string, string>("GiaoDichTien", "Điều chỉnh dòng tiền")
        };

        private readonly AuditRepository audit;
        private const int SoDongMoiTrang = 100;
        private int trang;
        private DateTime? tuNgay, denNgay;
        private string locHanhDong, locBang;

        public FrmLichSuThayDoi(AuditRepository audit)
        {
            this.audit = audit;
            KhoiTaoGiaoDien();
            from.Value = DateTime.Today.AddDays(-7);
            through.Value = DateTime.Today;
            Shown += (s, e) => Ui.ThucHienAnToan(LamMoiLichSu);
        }

        private void LamMoiLichSu()
        {
            if (!allTime.Checked && from.Value.Date > through.Value.Date)
                throw new InvalidOperationException("Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
            locHanhDong = ((KeyValuePair<string, string>)action.SelectedItem).Key;
            locBang = ((KeyValuePair<string, string>)table.SelectedItem).Key;
            tuNgay = allTime.Checked ? (DateTime?)null : from.Value.Date;
            denNgay = allTime.Checked ? (DateTime?)null : through.Value.Date;
            HienThiTrang(0);
        }

        private void HienThiTrang(int trangMoi)
        {
            var data = audit.TraCuuLichSu(tuNgay, denNgay, locHanhDong, locBang,
                (long)trangMoi * SoDongMoiTrang, SoDongMoiTrang + 1);
            bool conTrang = data.Rows.Count > SoDongMoiTrang;
            if (conTrang) data.Rows.RemoveAt(SoDongMoiTrang);
            trang = trangMoi;
            grid.DataSource = data;
            Ui.AnCot(grid, "NoiDungCu", "NoiDungMoi");
            Ui.DatTieuDeCot(grid, "LogID", "Mã nhật ký");
            Ui.DatTieuDeCot(grid, "ThoiGian", "Thời gian", "dd/MM/yyyy HH:mm:ss.fff");
            Ui.DatTieuDeCot(grid, "BangTacDong", "Bảng dữ liệu");
            Ui.DatTieuDeCot(grid, "MaBanGhi", "Mã bản ghi");
            Ui.DatTieuDeCot(grid, "HanhDong", "Hành động");
            Ui.DatTieuDeCot(grid, "NguoiThucHien", "Người thực hiện");
            grid.Columns["ThoiGian"].MinimumWidth = 158;
            grid.Columns["ThoiGian"].FillWeight = 145;
            grid.Columns["NguoiThucHien"].MinimumWidth = 145;
            grid.Columns["NguoiThucHien"].FillWeight = 200;
            previous.Enabled = trang > 0;
            next.Enabled = conTrang;
            result.Text = data.Rows.Count == 0 ? "Không có bản ghi" : "Trang " + (trang + 1) + " · " + data.Rows.Count + " bản ghi";
            HienThiChiTiet();
        }

        private void HienThiTenTrongNhatKy(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var ma = e.Value as string;
            if (ma == null) return;
            KeyValuePair<string, string>[] danhSach;
            switch (grid.Columns[e.ColumnIndex].Name)
            {
                case "HanhDong": danhSach = HanhDong; break;
                case "BangTacDong": danhSach = BangDuLieu; break;
                default: return;
            }
            e.Value = danhSach.FirstOrDefault(muc => muc.Key == ma).Value ?? ma;
            e.FormattingApplied = true;
        }

        private void HienThiChiTiet()
        {
            if (before == null || after == null) return;
            var selected = Ui.LayDongDangChon(grid);
            before.Text = selected == null ? "" : selected.Field<string>("NoiDungCu");
            after.Text = selected == null ? "" : selected.Field<string>("NoiDungMoi");
        }
    }
}
