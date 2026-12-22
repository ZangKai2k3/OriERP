using System;
using System.Data;
using System.Linq;
using System.Web.Script.Serialization;
using OriERP.Models;

namespace OriERP.DataAccess
{
    internal sealed class RentalRepository
    {
        private readonly DbHelper db;

        public RentalRepository(DbHelper db) { this.db = db; }

        public Customer TraCuuKhachHang(string cccd)
        {
            var table = db.DocDuLieu(@"SELECT CCCD,HoTen,SoDienThoai,AnhCCCD_MatTruoc,AnhCCCD_MatSau
FROM dbo.KhachHang WHERE CCCD=@CCCD", DbHelper.TaoThamSo("@CCCD", SqlDbType.VarChar, cccd, 12));
            if (table.Rows.Count == 0) return null;
            var row = table.Rows[0];
            return new Customer
            {
                CCCD = cccd, HoTen = (string)row["HoTen"], SoDienThoai = row.Field<string>("SoDienThoai"),
                FrontPath = row.Field<string>("AnhCCCD_MatTruoc"), BackPath = row.Field<string>("AnhCCCD_MatSau")
            };
        }

        public DataTable LayTonTheoLich(DateTime batDau, DateTime hanTra, bool datTruoc)
        {
            return db.GoiThuTuc("dbo.XemTonTheoLich",
                DbHelper.TaoThamSo("@NgayThue", SqlDbType.DateTime2, batDau),
                DbHelper.TaoThamSo("@HanTra", SqlDbType.DateTime2, hanTra),
                DbHelper.TaoThamSo("@DatTruoc", SqlDbType.Bit, datTruoc));
        }

        public DataTable DanhSachVoucher()
        {
            return db.DocDuLieu(@"SELECT MaVoucher,TenCTKM,
CASE WHEN TheoPhanTram=1 THEN CONVERT(varchar(25),GiaTri)+' %' ELSE FORMAT(GiaTri,'N0','vi-VN')+N' VNĐ' END AS MucGiam,
TuNgay,DenNgay,DaDung,LuotToiDa,
CASE WHEN HoatDong=0 THEN N'Tạm dừng' WHEN DungDuoc=1 THEN N'Dùng được'
     WHEN TuNgay>CONVERT(date,GETDATE()) THEN N'Chưa bắt đầu'
     WHEN DenNgay<CONVERT(date,GETDATE()) THEN N'Hết hạn' ELSE N'Hết lượt' END AS TrangThai,HoatDong
FROM dbo.vVoucher ORDER BY TuNgay DESC,MaVoucher");
        }

        public DataRow TimVoucherKhaDung(string ma)
        {
            return db.DocDuLieu("SELECT MaVoucher,TheoPhanTram,GiaTri FROM dbo.vVoucher WHERE MaVoucher=@ma AND DungDuoc=1",
                DbHelper.TaoThamSo("@ma", SqlDbType.VarChar, ma, 24)).AsEnumerable().SingleOrDefault();
        }

        public void TaoVoucher(string ma, string ten, bool phanTram, decimal giaTri, DateTime tu, DateTime den, int? luot)
        {
            db.GoiThuTuc("dbo.TaoVoucher",
                DbHelper.TaoThamSo("@MaVoucher", SqlDbType.VarChar, ma, 24),
                DbHelper.TaoThamSo("@TenCTKM", SqlDbType.NVarChar, ten, 80),
                DbHelper.TaoThamSo("@TheoPhanTram", SqlDbType.Bit, phanTram),
                DbHelper.TaoThamSo("@GiaTri", SqlDbType.Decimal, giaTri),
                DbHelper.TaoThamSo("@TuNgay", SqlDbType.Date, tu),
                DbHelper.TaoThamSo("@DenNgay", SqlDbType.Date, den),
                DbHelper.TaoThamSo("@LuotToiDa", SqlDbType.Int, luot));
        }

        public void DatTrangThaiVoucher(string ma, bool hoatDong)
        {
            db.GoiThuTuc("dbo.DatTrangThaiVoucher",
                DbHelper.TaoThamSo("@MaVoucher", SqlDbType.VarChar, ma, 24),
                DbHelper.TaoThamSo("@HoatDong", SqlDbType.Bit, hoatDong));
        }

        public string TaoPhieuThue(RentalDraft draft, bool datTruoc, string voucher = null, decimal? tienGiam = null,
            bool batBuocCccd = true)
        {
            var customer = draft.Customer;
            var details = new JavaScriptSerializer().Serialize(draft.Lines.Select(l =>
                new { l.AoDaiID, l.SizeCode, l.SoLuong, l.DonGiaThue }).ToArray());
            return (string)db.ThucHienGiaoDich((connection, transaction) =>
                DbHelper.GoiThuTuc(connection, transaction, "dbo.TaoPhieuThue",
                DbHelper.TaoThamSo("@CCCD", SqlDbType.VarChar, customer.CCCD, 12),
                DbHelper.TaoThamSo("@HoTen", SqlDbType.NVarChar, customer.HoTen, 100),
                DbHelper.TaoThamSo("@SoDienThoai", SqlDbType.VarChar, Shop.ChuanHoaDienThoai(customer.SoDienThoai), 15),
                DbHelper.TaoThamSo("@MatTruoc", SqlDbType.NVarChar, customer.FrontPath, 500),
                DbHelper.TaoThamSo("@MatSau", SqlDbType.NVarChar, customer.BackPath, 500),
                DbHelper.TaoThamSo("@NgayThue", SqlDbType.DateTime2, draft.NgayThue),
                DbHelper.TaoThamSo("@NgayTraDuKien", SqlDbType.DateTime2, draft.NgayTraDuKien),
                DbHelper.TaoThamSo("@TienCoc", SqlDbType.Decimal, draft.TienCoc),
                DbHelper.TaoThamSo("@RequestId", SqlDbType.UniqueIdentifier, draft.RequestId),
                DbHelper.TaoThamSo("@ChiTiet", SqlDbType.NVarChar, details, -1),
                DbHelper.TaoThamSo("@DatTruoc", SqlDbType.Bit, datTruoc),
                DbHelper.TaoThamSo("@MaVoucher", SqlDbType.VarChar, voucher, 24),
                DbHelper.TaoThamSo("@GiamDuKien", SqlDbType.Decimal, tienGiam),
                DbHelper.TaoThamSo("@BatBuocCCCD", SqlDbType.Bit, batBuocCccd)).Rows[0]["MaPhieu"]);
        }

        public DataTable LayDanhSachPhieu(byte status)
        {
            return db.DocDuLieu(@"SELECT PhieuThueID,MaPhieu,HoTen,NgayThue,NgayTraDuKien,NgayTraThucTe,
TienCoc,TongTienThue,PhiPhat,SoTienConLai,SoKyTinhTien,PhiHongMat,PhienBanGiaoDich,MaVoucher,TienGiam,TheoPhanTram,GiaTri
FROM dbo.vPhieuThue WHERE TrangThai=@status ORDER BY PhieuThueID DESC",
                DbHelper.TaoThamSo("@status", SqlDbType.TinyInt, status));
        }

        public void DoiHanTra(int id, DateTime due, byte[] phienBan)
        {
            db.GoiThuTuc("dbo.DoiHanTra", DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, id),
                DbHelper.TaoThamSo("@NgayTraDuKien", SqlDbType.DateTime2, due),
                DbHelper.TaoThamSo("@PhienBan", SqlDbType.Binary, phienBan, 8));
        }

        public void DongPhieuThue(int id, bool cancel, DateTime? returned, decimal fee)
        {
            db.GoiThuTuc("dbo.DongPhieuThue",
                DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, id),
                DbHelper.TaoThamSo("@Huy", SqlDbType.Bit, cancel),
                DbHelper.TaoThamSo("@NgayTraThucTe", SqlDbType.DateTime2, returned),
                DbHelper.TaoThamSo("@PhiPhat", SqlDbType.Decimal, fee));
        }

        public void GiaoAoDaDat(DataRow phieu)
        {
            db.GoiThuTuc("dbo.GiaoAoDaDat",
                DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, phieu["PhieuThueID"]),
                DbHelper.TaoThamSo("@PhienBan", SqlDbType.Binary, phieu["PhienBanGiaoDich"], 8));
        }

        public DataTable LayDongTraAo(int id)
        {
            return db.GoiThuTuc("dbo.DocDongTraAo", DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, id));
        }

        public DataTable LayLichSuTraAo(int id)
        {
            return db.GoiThuTuc("dbo.DocLichSuTraAo", DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, id));
        }

        public void NhanTraAo(DataRow phieu, DateTime ngayTra, decimal phiTre, decimal? soDu, object[] dongTra)
        {
            var expected = DbHelper.TaoThamSo("@SoDuXacNhan", SqlDbType.Decimal, soDu);
            expected.Precision = 19;
            db.GoiThuTuc("dbo.NhanTraAo",
                DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, phieu["PhieuThueID"]),
                DbHelper.TaoThamSo("@PhienBan", SqlDbType.Binary, phieu["PhienBanGiaoDich"], 8),
                DbHelper.TaoThamSo("@NgayTra", SqlDbType.DateTime2, ngayTra),
                DbHelper.TaoThamSo("@PhiTre", SqlDbType.Decimal, phiTre), expected,
                DbHelper.TaoThamSo("@ChiTiet", SqlDbType.NVarChar, new JavaScriptSerializer().Serialize(dongTra), -1));
        }

        public DataTable DocHopDong(int id)
        {
            return db.ThucHienGiaoDich((connection, transaction) =>
            {
                var report = DbHelper.GoiThuTuc(connection, transaction, "dbo.DocHopDong",
                    DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, id));
                if (report.Rows.Count == 0) throw new InvalidOperationException("Phiếu không có dòng thuê.");
                return report;
            });
        }

        public void XuatHopDong(int id, DataTable banXem, string dich, Action xuat)
        {
            db.ThucHienGiaoDich((connection, transaction) =>
            {
                var report = DbHelper.GoiThuTuc(connection, transaction, "dbo.DocHopDong",
                    DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, id));
                if (!report.AsEnumerable().SequenceEqual(banXem.AsEnumerable(), DataRowComparer.Default))
                    throw new InvalidOperationException("Phiếu đã thay đổi. Đóng và mở lại hợp đồng trước khi in.");
                DbHelper.GoiThuTuc(connection, transaction, "dbo.GhiNhanIn",
                    DbHelper.TaoThamSo("@PhieuThueID", SqlDbType.Int, id),
                    DbHelper.TaoThamSo("@Mau", SqlDbType.NVarChar, "Hợp đồng A4", 260),
                    DbHelper.TaoThamSo("@MayIn", SqlDbType.NVarChar, dich, 260));
                xuat();
                return true;
            });
        }
    }
}
