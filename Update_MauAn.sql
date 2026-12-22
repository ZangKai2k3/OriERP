-- Run after Update_ChotQuy.sql.
USE [OriERP];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
CREATE OR ALTER VIEW dbo.vDanhMucTatCa AS
SELECT a.AoDaiID,a.MaAo,a.GiaThue,a.NgayNhap,a.HinhAnhPath,a.[Version],
       COALESCE(stock.TongKho,0) AS TongKho,COALESCE(stock.DangThue,0) AS DangThue,
       COALESCE(stock.DangGiat,0) AS DangGiat,COALESCE(stock.KhaDung,0) AS KhaDung,
       COALESCE(r.SoLanThue,0) AS SoLanThue,
       stock.S,stock.M,stock.L,stock.XL,stock.[2XL],stock.[3XL],stock.[4XL],stock.[5XL],a.IsDeleted
FROM dbo.AoDai a
OUTER APPLY (
    SELECT SUM(CONVERT(bigint,s.TongSoLuong)) AS TongKho,SUM(CONVERT(bigint,s.DangThue)) AS DangThue,
           SUM(CONVERT(bigint,s.DangGiat)) AS DangGiat,SUM(CONVERT(bigint,s.KhaDung)) AS KhaDung,
           MAX(CASE WHEN s.SizeCode='S' THEN s.TongSoLuong END) AS S,
           MAX(CASE WHEN s.SizeCode='M' THEN s.TongSoLuong END) AS M,
           MAX(CASE WHEN s.SizeCode='L' THEN s.TongSoLuong END) AS L,
           MAX(CASE WHEN s.SizeCode='XL' THEN s.TongSoLuong END) AS XL,
           MAX(CASE WHEN s.SizeCode='2XL' THEN s.TongSoLuong END) AS [2XL],
           MAX(CASE WHEN s.SizeCode='3XL' THEN s.TongSoLuong END) AS [3XL],
           MAX(CASE WHEN s.SizeCode='4XL' THEN s.TongSoLuong END) AS [4XL],
           MAX(CASE WHEN s.SizeCode='5XL' THEN s.TongSoLuong END) AS [5XL]
    FROM dbo.AoDai_Size s WHERE s.AoDaiID=a.AoDaiID
) stock
OUTER APPLY (
    SELECT COUNT_BIG(DISTINCT c.PhieuThueID) AS SoLanThue
    FROM dbo.ChiTietPhieuThue c JOIN dbo.PhieuThue p ON p.PhieuThueID=c.PhieuThueID
    WHERE c.AoDaiID=a.AoDaiID AND p.TrangThai IN (0,1)
) r;
GO
ALTER VIEW dbo.vDanhMuc AS
SELECT AoDaiID,MaAo,GiaThue,NgayNhap,HinhAnhPath,[Version],
       TongKho,DangThue,DangGiat,KhaDung,SoLanThue,S,M,L,XL,[2XL],[3XL],[4XL],[5XL]
FROM dbo.vDanhMucTatCa WHERE IsDeleted=0;
GO
CREATE OR ALTER PROCEDURE dbo.KhoiPhucMauAo @AoDaiID int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    EXEC dbo.KhoaNghiepVu;
    UPDATE dbo.AoDai SET IsDeleted=0 WHERE AoDaiID=@AoDaiID AND IsDeleted=1;
    IF @@ROWCOUNT<>1 THROW 51601,N'Mẫu áo không còn trong danh sách đã ẩn. Vui lòng làm mới.',1;
    COMMIT TRANSACTION;
END;
GO
GRANT SELECT ON dbo.vDanhMucTatCa TO OriERP_Operator;
GRANT EXECUTE ON dbo.KhoiPhucMauAo TO OriERP_Operator;
GO
COMMIT TRANSACTION;
GO
