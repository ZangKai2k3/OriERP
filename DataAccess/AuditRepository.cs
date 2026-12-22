using System;
using System.Data;

namespace OriERP.DataAccess
{
    internal sealed class AuditRepository
    {
        private readonly DbHelper db;

        public AuditRepository(DbHelper db) { this.db = db; }

        public DataTable TraCuuLichSu(DateTime? from, DateTime? through, string action, string table, long boQua, int soDong)
        {
            return db.DocDuLieu(@"SELECT LogID,ThoiGian,BangTacDong,MaBanGhi,HanhDong,NguoiThucHien,NoiDungCu,NoiDungMoi
FROM dbo.AuditLog WHERE (@start IS NULL OR ThoiGian>=@start) AND (@end IS NULL OR ThoiGian<DATEADD(day,1,@end))
AND (@action IS NULL OR HanhDong=@action) AND (@table IS NULL OR BangTacDong=@table)
ORDER BY ThoiGian DESC,LogID DESC OFFSET @boQua ROWS FETCH NEXT @soDong ROWS ONLY",
                DbHelper.TaoThamSo("@start", SqlDbType.Date, from),
                DbHelper.TaoThamSo("@end", SqlDbType.Date, through),
                DbHelper.TaoThamSo("@action", SqlDbType.VarChar, action, 20),
                DbHelper.TaoThamSo("@table", SqlDbType.VarChar, table, 50),
                DbHelper.TaoThamSo("@boQua", SqlDbType.BigInt, boQua),
                DbHelper.TaoThamSo("@soDong", SqlDbType.Int, soDong));
        }
    }
}
