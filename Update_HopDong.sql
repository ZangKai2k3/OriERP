-- Run after Update_CCCD.sql.
USE [OriERP];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
ALTER PROCEDURE dbo.DocHopDong @PhieuThueID int AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT=0 THROW 51010,N'Cần giao dịch khi xuất hợp đồng.',1;
    EXEC dbo.KhoaNghiepVu;
    IF NOT EXISTS (SELECT 1 FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID AND TrangThai=0)
        THROW 51007,N'Phiếu không còn ở trạng thái đang thuê hoặc đặt trước.',1;
    SELECT p.MaPhieu,COALESCE(k.HoTen,p.HoTenKhachLe) AS HoTen,
        COALESCE(k.SoDienThoai,p.DienThoaiKhachLe) AS SoDienThoai,p.CCCD,a.MaAo,c.SizeCode AS Size,c.SoLuong,
        CONVERT(decimal(18,0),c.DonGiaThue*COALESCE(p.SoKyTinhTien,1)) AS DonGiaThue,
        p.SoKyTinhTien,p.NgayThue,p.NgayTraDuKien AS NgayTra,p.TienCoc,p.TongTienThue,
        p.TongTienThue-p.TienCoc AS SoTienConLai,p.MaVoucher,p.TienGiam
    FROM dbo.PhieuThue p LEFT JOIN dbo.KhachHang k ON k.CCCD=p.CCCD
    JOIN dbo.ChiTietPhieuThue c ON c.PhieuThueID=p.PhieuThueID
    JOIN dbo.AoDai a ON a.AoDaiID=c.AoDaiID
    JOIN dbo.DM_Size s ON s.SizeCode=c.SizeCode
    WHERE p.PhieuThueID=@PhieuThueID ORDER BY a.MaAo,s.SortOrder;
END;
GO
