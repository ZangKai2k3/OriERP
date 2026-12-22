using System;
using System.Data;
using OriERP.Models;

namespace OriERP.DataAccess
{
    internal sealed class BaoCaoRepository
    {
        private const string DieuKienNgay = @" WHERE (@tu IS NULL OR ThoiGian>=@tu)
AND (@den IS NULL OR ThoiGian<DATEADD(day,1,@den))";
        private readonly DbHelper db;

        public BaoCaoRepository(DbHelper db) { this.db = db; }

        public DateTime LayNgayMayChu()
        {
            return db.DocDuLieu("SELECT CONVERT(date,SYSDATETIME()) AS HomNay").Rows[0].Field<DateTime>("HomNay");
        }

        public DataTable LayDoanhThu(DateTime? tu, DateTime? den, long boQua, int soDong)
        {
            return db.DocDuLieu(@"SELECT Ngay,SoPhieu,DoanhThu FROM dbo.vDoanhThu
WHERE (@tu IS NULL OR Ngay>=@tu) AND (@den IS NULL OR Ngay<=@den)
ORDER BY Ngay DESC OFFSET @boQua ROWS FETCH NEXT @soDong ROWS ONLY",
                DbHelper.TaoThamSo("@tu", SqlDbType.Date, tu), DbHelper.TaoThamSo("@den", SqlDbType.Date, den),
                DbHelper.TaoThamSo("@boQua", SqlDbType.BigInt, boQua), DbHelper.TaoThamSo("@soDong", SqlDbType.Int, soDong));
        }

        public decimal TongDoanhThu(DateTime? tu, DateTime? den)
        {
            return db.DocDuLieu(@"SELECT COALESCE(SUM(DoanhThu),0) AS Tong FROM dbo.vDoanhThu
WHERE (@tu IS NULL OR Ngay>=@tu) AND (@den IS NULL OR Ngay<=@den)",
                DbHelper.TaoThamSo("@tu", SqlDbType.Date, tu), DbHelper.TaoThamSo("@den", SqlDbType.Date, den))
                .Rows[0].Field<decimal>("Tong");
        }

        public DataRow TongDongTien(DateTime? tu, DateTime? den)
        {
            return db.DocDuLieu(@"SELECT
COALESCE(SUM(CASE WHEN DieuChinhID=0 AND Loai='COC' THEN SoTien ELSE 0 END),0) AS ThuCoc,
COALESCE(SUM(CASE WHEN DieuChinhID=0 AND Loai='THU' THEN SoTien ELSE 0 END),0) AS ThuThem,
COALESCE(SUM(CASE WHEN DieuChinhID=0 AND Loai='HOAN' THEN SoTien ELSE 0 END),0) AS DaHoan,
COALESCE(SUM(CASE WHEN DieuChinhID<>0 THEN CASE WHEN Loai='HOAN' THEN -SoTien ELSE SoTien END ELSE 0 END),0) AS DieuChinh
FROM dbo.vDongTien" + DieuKienNgay,
                DbHelper.TaoThamSo("@tu", SqlDbType.Date, tu), DbHelper.TaoThamSo("@den", SqlDbType.Date, den)).Rows[0];
        }

        public DataTable LayDongTien(DateTime? tu, DateTime? den, long boQua, int soDong)
        {
            return db.DocDuLieu(@"SELECT GiaoDichID,DieuChinhID,ThoiGian,MaPhieu,
CASE WHEN DieuChinhID<>0 THEN N'Điều chỉnh · ' ELSE N'' END +
CASE Loai WHEN 'COC' THEN N'Thu cọc' WHEN 'THU' THEN N'Thu thêm' ELSE N'Hoàn tiền' END AS TenLoai,
CASE WHEN Loai='HOAN' THEN -SoTien ELSE SoTien END AS DongTien,
SoTienHieuLuc,LyDo,NguoiThucHien
FROM dbo.vDongTien" + DieuKienNgay + @"
ORDER BY ThoiGian DESC,DieuChinhID DESC,GiaoDichID DESC OFFSET @boQua ROWS FETCH NEXT @soDong ROWS ONLY",
                DbHelper.TaoThamSo("@tu", SqlDbType.Date, tu), DbHelper.TaoThamSo("@den", SqlDbType.Date, den),
                DbHelper.TaoThamSo("@boQua", SqlDbType.BigInt, boQua), DbHelper.TaoThamSo("@soDong", SqlDbType.Int, soDong));
        }

        public void SuaGiaoDich(DataRow giaoDich, decimal soTienMoi, string lyDo)
        {
            db.GoiThuTuc("dbo.SuaGiaoDichTien",
                DbHelper.TaoThamSo("@GiaoDichID", SqlDbType.BigInt, giaoDich["GiaoDichID"]),
                DbHelper.TaoThamSo("@SoTienCu", SqlDbType.Decimal, giaoDich["SoTienHieuLuc"]),
                DbHelper.TaoThamSo("@SoTienMoi", SqlDbType.Decimal, soTienMoi),
                DbHelper.TaoThamSo("@LyDo", SqlDbType.NVarChar, lyDo, 250));
        }

        public static decimal TinhThucNhan(DataRow dong)
        {
            return dong.Field<decimal>("ThuCoc") + dong.Field<decimal>("ThuThem")
                - dong.Field<decimal>("DaHoan") + dong.Field<decimal>("DieuChinh");
        }
    }
}
