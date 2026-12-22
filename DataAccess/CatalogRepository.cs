using System;
using System.Data;
using System.Linq;
using System.Web.Script.Serialization;
using OriERP.Models;
using OriERP.Services;

namespace OriERP.DataAccess
{
    internal sealed class CatalogRepository
    {
        private readonly DbHelper db;
        private readonly FileStorageService files;

        public CatalogRepository(DbHelper db, FileStorageService files)
        {
            this.db = db;
            this.files = files;
        }

        public DataTable LayDanhMuc()
        {
            return db.DocDuLieu("SELECT * FROM dbo.vDanhMuc ORDER BY MaAo");
        }

        public DataTable LayMauDaAn()
        {
            return db.DocDuLieu("SELECT * FROM dbo.vDanhMucTatCa WHERE IsDeleted=1 ORDER BY MaAo");
        }

        public void KhoiPhucMauAo(int id)
        {
            db.GoiThuTuc("dbo.KhoiPhucMauAo", DbHelper.TaoThamSo("@AoDaiID", SqlDbType.Int, id));
        }

        public DataTable LayMauItLuotThue()
        {
            return db.DocDuLieu("SELECT MaAo,SoLanThue,NgayNhap FROM dbo.vDanhMuc WHERE SoLanThue<2 ORDER BY SoLanThue,MaAo");
        }

        public DataTable LayMauNhapLau()
        {
            return db.DocDuLieu(@"SELECT MaAo,SoLanThue,NgayNhap FROM dbo.vDanhMuc
WHERE DATEDIFF(day,NgayNhap,GETDATE())>=365 ORDER BY NgayNhap,MaAo");
        }

        public DataRow LaySoLieuTongQuan()
        {
            return db.DocDuLieu(@"SELECT COALESCE(SUM(TongKho),0) AS TongKho,COALESCE(SUM(DangThue),0) AS DangThue,
COALESCE(SUM(DangGiat),0) AS DangGiat,COALESCE(SUM(KhaDung),0) AS KhaDung FROM dbo.vDanhMuc").Rows[0];
        }

        public string XemMaAoTiepTheo()
        {
            return Convert.ToString(db.GoiThuTuc("dbo.XemMaAoTiepTheo").Rows[0]["MaAo"]);
        }

        public Garment DocMauAo(DataRow row)
        {
            var garment = new Garment
            {
                AoDaiID = (int)row["AoDaiID"], Version = (byte[])row["Version"],
                MaAo = (string)row["MaAo"],
                GiaThue = (decimal)row["GiaThue"], NgayNhap = (DateTime)row["NgayNhap"],
                HinhAnhPath = row.Field<string>("HinhAnhPath")
            };
            garment.Stock.AddRange(Shop.Sizes.Select(s => new SizeStock
            {
                SizeCode = s, SoLuong = row.Field<int?>(s) ?? 0
            }));
            return garment;
        }

        public string LuuMauAo(Garment garment, string sourceImage)
        {
            var stock = new JavaScriptSerializer().Serialize(garment.Stock);
            return db.ThucHienGiaoDich((connection, transaction) =>
            {
                var saved = DbHelper.GoiThuTuc(connection, transaction, "dbo.LuuAoDai",
                    DbHelper.TaoThamSo("@AoDaiID", SqlDbType.Int, garment.AoDaiID),
                    DbHelper.TaoThamSo("@Version", SqlDbType.Timestamp, garment.Version, 8),
                    DbHelper.TaoThamSo("@GiaThue", SqlDbType.Decimal, garment.GiaThue),
                    DbHelper.TaoThamSo("@NgayNhap", SqlDbType.Date, garment.NgayNhap.Date),
                    DbHelper.TaoThamSo("@TonKho", SqlDbType.NVarChar, stock, -1)).Rows[0];
                var code = (string)saved["MaAo"];
                if (sourceImage != null)
                {
                    var path = files.LuuAnhAo(sourceImage, code);
                    DbHelper.GoiThuTuc(connection, transaction, "dbo.GanAnhAo",
                        DbHelper.TaoThamSo("@AoDaiID", SqlDbType.Int, saved["AoDaiID"]),
                        DbHelper.TaoThamSo("@HinhAnhPath", SqlDbType.NVarChar, path, 500));
                }
                return code;
            });
        }

        public void AnMauAo(int id)
        {
            db.GoiThuTuc("dbo.AnAoDai", DbHelper.TaoThamSo("@AoDaiID", SqlDbType.Int, id));
        }

        public DataTable LayAoDangGiat()
        {
            return db.DocDuLieu("SELECT SizeID,MaAo,SizeCode,DangGiat FROM dbo.vKichCo WHERE DangGiat>0 ORDER BY MaAo,SortOrder");
        }

        public void XacNhanGiatXong(int sizeId, int quantity)
        {
            db.GoiThuTuc("dbo.XongGiat", DbHelper.TaoThamSo("@SizeID", SqlDbType.Int, sizeId),
                DbHelper.TaoThamSo("@SoLuong", SqlDbType.Int, quantity));
        }
    }
}
