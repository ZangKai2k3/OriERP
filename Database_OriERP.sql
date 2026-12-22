-- Triển khai một lần trên SQL Server 2022. Dừng khi gặp lỗi đầu tiên (sqlcmd -b).
USE [master];
GO
IF DB_ID(N'OriERP') IS NULL CREATE DATABASE [OriERP];
GO
USE [OriERP];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
CREATE TABLE dbo.DM_Size (
    SizeCode varchar(10) NOT NULL PRIMARY KEY,
    SortOrder int NOT NULL UNIQUE,
    CONSTRAINT CK_DM_Size_Value CHECK (
        (SizeCode='S' AND SortOrder=1) OR (SizeCode='M' AND SortOrder=2) OR
        (SizeCode='L' AND SortOrder=3) OR (SizeCode='XL' AND SortOrder=4) OR
        (SizeCode='2XL' AND SortOrder=5) OR (SizeCode='3XL' AND SortOrder=6) OR
        (SizeCode='4XL' AND SortOrder=7) OR (SizeCode='5XL' AND SortOrder=8))
);
INSERT dbo.DM_Size VALUES ('S',1),('M',2),('L',3),('XL',4),('2XL',5),('3XL',6),('4XL',7),('5XL',8);

CREATE TABLE dbo.AoDai (
    AoDaiID int IDENTITY(1,1) PRIMARY KEY CHECK (AoDaiID BETWEEN 1 AND 9999),
    MaAo AS ('ORI' + RIGHT('0000' + CAST(AoDaiID AS varchar(4)), 4)) PERSISTED UNIQUE,
    GiaThue decimal(18,0) NOT NULL CHECK (GiaThue >= 0),
    NgayNhap date NOT NULL DEFAULT CAST(GETDATE() AS date),
    HinhAnhPath nvarchar(500) NULL,
    [Version] rowversion NOT NULL,
    IsDeleted bit NOT NULL DEFAULT 0
);
CREATE TABLE dbo.AoDai_Size (
    SizeID int IDENTITY(1,1) PRIMARY KEY,
    AoDaiID int NOT NULL REFERENCES dbo.AoDai(AoDaiID),
    SizeCode varchar(10) NOT NULL REFERENCES dbo.DM_Size(SizeCode),
    TongSoLuong int NOT NULL DEFAULT 0 CHECK (TongSoLuong >= 0),
    DangThue int NOT NULL DEFAULT 0 CHECK (DangThue >= 0),
    DangGiat int NOT NULL DEFAULT 0 CHECK (DangGiat >= 0),
    KhaDung AS (TongSoLuong - DangThue - DangGiat),
    CONSTRAINT UQ_AoDai_Size UNIQUE (AoDaiID, SizeCode),
    CONSTRAINT CK_AoDai_Size_Stock CHECK (CONVERT(bigint,DangThue) + DangGiat <= TongSoLuong)
);
CREATE TABLE dbo.KhachHang (
    CCCD varchar(12) NOT NULL PRIMARY KEY CHECK (LEN(CCCD)=12 AND CCCD COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
    HoTen nvarchar(100) NOT NULL CHECK (LEN(LTRIM(RTRIM(HoTen))) > 0),
    SoDienThoai varchar(15) NULL,
    AnhCCCD_MatTruoc nvarchar(500) NULL,
    AnhCCCD_MatSau nvarchar(500) NULL
);
CREATE TABLE dbo.PhieuThue (
    PhieuThueID int IDENTITY(1,1) PRIMARY KEY CHECK (PhieuThueID BETWEEN 1 AND 99999),
    MaPhieu AS ('PT' + RIGHT('00000' + CAST(PhieuThueID AS varchar(5)), 5)) PERSISTED UNIQUE,
    CCCD varchar(12) NOT NULL REFERENCES dbo.KhachHang(CCCD),
    RequestId uniqueidentifier NOT NULL UNIQUE DEFAULT NEWID(),
    NgayThue datetime2(0) NOT NULL,
    NgayTraDuKien datetime2(0) NOT NULL,
    NgayTraThucTe datetime2(0) NULL,
    TienCoc decimal(18,0) NOT NULL CHECK (TienCoc >= 0),
    TongTienThue decimal(18,0) NOT NULL CHECK (TongTienThue >= 0),
    SoKyTinhTien int NULL CONSTRAINT CK_PhieuThue_SoKyTinhTien CHECK (SoKyTinhTien > 0),
    PhiPhat decimal(18,0) NOT NULL DEFAULT 0 CHECK (PhiPhat >= 0),
    TrangThai tinyint NOT NULL DEFAULT 0 CHECK (TrangThai IN (0,1,2)),
    CONSTRAINT CK_PhieuThue_Dates CHECK (NgayTraDuKien >= NgayThue AND
        ((TrangThai=1 AND NgayTraThucTe IS NOT NULL AND NgayTraThucTe >= NgayThue) OR
        (TrangThai<>1 AND NgayTraThucTe IS NULL))),
    CONSTRAINT CK_PhieuThue_PhiPhat CHECK (TrangThai=1 OR PhiPhat=0)
);
CREATE TABLE dbo.ChiTietPhieuThue (
    ChiTietID int IDENTITY(1,1) PRIMARY KEY,
    PhieuThueID int NOT NULL REFERENCES dbo.PhieuThue(PhieuThueID),
    AoDaiID int NOT NULL REFERENCES dbo.AoDai(AoDaiID),
    SizeCode varchar(10) NOT NULL REFERENCES dbo.DM_Size(SizeCode),
    SoLuong int NOT NULL CHECK (SoLuong > 0),
    DonGiaThue decimal(18,0) NOT NULL CHECK (DonGiaThue >= 0),
    CONSTRAINT FK_ChiTiet_Size FOREIGN KEY (AoDaiID,SizeCode) REFERENCES dbo.AoDai_Size(AoDaiID,SizeCode),
    CONSTRAINT UQ_ChiTiet_Line UNIQUE (PhieuThueID,AoDaiID,SizeCode)
);
CREATE TABLE dbo.AuditLog (
    LogID int IDENTITY(1,1) PRIMARY KEY,
    BangTacDong varchar(50) NOT NULL,
    MaBanGhi varchar(50) NOT NULL,
    HanhDong varchar(20) NOT NULL CHECK (HanhDong IN ('INSERT','UPDATE','DELETE','RETURN','PRINT')),
    NoiDungCu nvarchar(max) NULL,
    NoiDungMoi nvarchar(max) NULL,
    ThoiGian datetime2(3) NOT NULL DEFAULT SYSDATETIME(),
    NguoiThucHien nvarchar(100) NOT NULL DEFAULT LEFT(ORIGINAL_LOGIN(),100)
);
CREATE INDEX IX_AuditLog_ThoiGian ON dbo.AuditLog (ThoiGian DESC,LogID DESC);
CREATE INDEX IX_PhieuThue_Status ON dbo.PhieuThue (TrangThai,NgayTraThucTe);
CREATE INDEX IX_ChiTiet_AoDai ON dbo.ChiTietPhieuThue (AoDaiID,SizeCode) INCLUDE (PhieuThueID,SoLuong);
GO

CREATE TRIGGER dbo.TR_AoDai_Audit ON dbo.AoDai AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.AuditLog (BangTacDong,MaBanGhi,HanhDong,NoiDungCu,NoiDungMoi)
    SELECT 'AoDai',COALESCE(i.MaAo,d.MaAo),
        CASE WHEN d.AoDaiID IS NULL THEN 'INSERT' WHEN i.AoDaiID IS NULL THEN 'DELETE' ELSE 'UPDATE' END,
        CASE WHEN d.AoDaiID IS NOT NULL THEN (SELECT d.AoDaiID AS AoDaiID,d.MaAo AS MaAo,d.GiaThue AS GiaThue,d.NgayNhap AS NgayNhap,d.HinhAnhPath AS HinhAnhPath,d.IsDeleted AS IsDeleted FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) END,
        CASE WHEN i.AoDaiID IS NOT NULL THEN (SELECT i.AoDaiID AS AoDaiID,i.MaAo AS MaAo,i.GiaThue AS GiaThue,i.NgayNhap AS NgayNhap,i.HinhAnhPath AS HinhAnhPath,i.IsDeleted AS IsDeleted FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) END
    FROM inserted i FULL JOIN deleted d ON i.AoDaiID=d.AoDaiID;
END;
GO
CREATE TRIGGER dbo.TR_AoDai_Size_Audit ON dbo.AoDai_Size AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.AuditLog (BangTacDong,MaBanGhi,HanhDong,NoiDungCu,NoiDungMoi)
    SELECT 'AoDai_Size',CONCAT(a.MaAo,'/',COALESCE(i.SizeCode,d.SizeCode)),
        CASE WHEN d.SizeID IS NULL THEN 'INSERT' WHEN i.SizeID IS NULL THEN 'DELETE' ELSE 'UPDATE' END,
        CASE WHEN d.SizeID IS NOT NULL THEN (SELECT d.SizeID AS SizeID,d.AoDaiID AS AoDaiID,d.SizeCode AS SizeCode,d.TongSoLuong AS TongSoLuong,d.DangThue AS DangThue,d.DangGiat AS DangGiat,d.KhaDung AS KhaDung FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) END,
        CASE WHEN i.SizeID IS NOT NULL THEN (SELECT i.SizeID AS SizeID,i.AoDaiID AS AoDaiID,i.SizeCode AS SizeCode,i.TongSoLuong AS TongSoLuong,i.DangThue AS DangThue,i.DangGiat AS DangGiat,i.KhaDung AS KhaDung FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) END
    FROM inserted i FULL JOIN deleted d ON i.SizeID=d.SizeID
    LEFT JOIN dbo.AoDai a ON a.AoDaiID=COALESCE(i.AoDaiID,d.AoDaiID);
END;
GO
CREATE TRIGGER dbo.TR_PhieuThue_Audit ON dbo.PhieuThue AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.AuditLog (BangTacDong,MaBanGhi,HanhDong,NoiDungCu,NoiDungMoi)
    SELECT 'PhieuThue',COALESCE(i.MaPhieu,d.MaPhieu),
        CASE WHEN d.PhieuThueID IS NULL THEN 'INSERT' WHEN i.PhieuThueID IS NULL THEN 'DELETE' ELSE 'UPDATE' END,
        CASE WHEN d.PhieuThueID IS NOT NULL THEN (SELECT d.PhieuThueID AS PhieuThueID,d.MaPhieu AS MaPhieu,d.CCCD AS CCCD,d.NgayThue AS NgayThue,d.NgayTraDuKien AS NgayTraDuKien,d.NgayTraThucTe AS NgayTraThucTe,d.TienCoc AS TienCoc,d.TongTienThue AS TongTienThue,d.PhiPhat AS PhiPhat,d.TrangThai AS TrangThai FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) END,
        CASE WHEN i.PhieuThueID IS NOT NULL THEN (SELECT i.PhieuThueID AS PhieuThueID,i.MaPhieu AS MaPhieu,i.CCCD AS CCCD,i.NgayThue AS NgayThue,i.NgayTraDuKien AS NgayTraDuKien,i.NgayTraThucTe AS NgayTraThucTe,i.TienCoc AS TienCoc,i.TongTienThue AS TongTienThue,i.PhiPhat AS PhiPhat,i.TrangThai AS TrangThai FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) END
    FROM inserted i FULL JOIN deleted d ON i.PhieuThueID=d.PhieuThueID;
END;
GO

CREATE VIEW dbo.vDanhMuc AS
SELECT a.AoDaiID,a.MaAo,a.GiaThue,a.NgayNhap,a.HinhAnhPath,a.[Version],
       COALESCE(stock.TongKho,0) AS TongKho,COALESCE(stock.DangThue,0) AS DangThue,
       COALESCE(stock.DangGiat,0) AS DangGiat,COALESCE(stock.KhaDung,0) AS KhaDung,
       COALESCE(r.SoLanThue,0) AS SoLanThue,
       stock.S,stock.M,stock.L,stock.XL,stock.[2XL],stock.[3XL],stock.[4XL],stock.[5XL]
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
) r
WHERE a.IsDeleted=0;
GO
CREATE VIEW dbo.vKichCo AS
SELECT s.SizeID,s.AoDaiID,a.MaAo,a.GiaThue,s.SizeCode,d.SortOrder,
       s.TongSoLuong,s.DangThue,s.DangGiat,s.KhaDung
FROM dbo.AoDai_Size s
JOIN dbo.DM_Size d ON d.SizeCode=s.SizeCode
JOIN dbo.AoDai a ON a.AoDaiID=s.AoDaiID AND a.IsDeleted=0;
GO
CREATE VIEW dbo.vPhieuThue AS
SELECT p.PhieuThueID,p.MaPhieu,k.HoTen,p.CCCD,p.NgayThue,p.NgayTraDuKien,p.NgayTraThucTe,
       p.TienCoc,p.TongTienThue,p.PhiPhat,p.TrangThai,p.SoKyTinhTien,
       p.TongTienThue + p.PhiPhat - p.TienCoc AS SoTienConLai
FROM dbo.PhieuThue p JOIN dbo.KhachHang k ON k.CCCD=p.CCCD;
GO
CREATE VIEW dbo.vDoanhThu AS
SELECT CONVERT(date,NgayTraThucTe) AS Ngay,COUNT_BIG(*) AS SoPhieu,
       SUM(TongTienThue + PhiPhat) AS DoanhThu
FROM dbo.PhieuThue WHERE TrangThai=1
GROUP BY CONVERT(date,NgayTraThucTe);
GO

-- Dùng khóa theo giao dịch khi thay đổi phiếu thuê và tồn kho.
CREATE PROCEDURE dbo.KhoaNghiepVu AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @result int;
    EXEC @result=sys.sp_getapplock @Resource='OriERP.InventoryAndRentals',@LockMode='Exclusive',
        @LockOwner='Transaction',@LockTimeout=10000;
    IF @result<0 THROW 51000,N'Hệ thống đang xử lý giao dịch khác. Vui lòng thử lại.',1;
END;
GO
CREATE PROCEDURE dbo.LuuAoDai
    @AoDaiID int NULL, @Version binary(8), @GiaThue decimal(18,0),
    @NgayNhap date, @TonKho nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @sizes TABLE (SizeCode varchar(10) PRIMARY KEY, SoLuong int NOT NULL CHECK (SoLuong>=0));
    INSERT @sizes SELECT SizeCode,SoLuong FROM OPENJSON(@TonKho)
        WITH (SizeCode varchar(10),SoLuong int);
    IF (SELECT COUNT(*) FROM @sizes)<>8 OR EXISTS (
        SELECT SizeCode FROM dbo.DM_Size EXCEPT SELECT SizeCode FROM @sizes)
        THROW 51001,N'Cần nhập đủ tám kích cỡ.',1;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    IF @AoDaiID IS NULL
    BEGIN
        INSERT dbo.AoDai (GiaThue,NgayNhap) VALUES (@GiaThue,@NgayNhap);
        SET @AoDaiID=CONVERT(int,SCOPE_IDENTITY());
        INSERT dbo.AoDai_Size (AoDaiID,SizeCode,TongSoLuong) SELECT @AoDaiID,SizeCode,SoLuong FROM @sizes;
    END
    ELSE
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.AoDai WHERE AoDaiID=@AoDaiID AND IsDeleted=0)
            THROW 51002,N'Mẫu áo không còn trong danh mục.',1;
        IF @Version IS NULL OR NOT EXISTS (
            SELECT 1 FROM dbo.AoDai WHERE AoDaiID=@AoDaiID AND [Version]=@Version)
            THROW 51011,N'Mẫu áo đã được cập nhật. Vui lòng mở lại mẫu áo.',1;
        IF EXISTS (SELECT 1 FROM dbo.AoDai_Size s JOIN @sizes v ON v.SizeCode=s.SizeCode
                   WHERE s.AoDaiID=@AoDaiID AND v.SoLuong<CONVERT(bigint,s.DangThue)+s.DangGiat)
            THROW 51003,N'Tổng số lượng phải đủ cho áo đang thuê và đang giặt.',1;
        UPDATE dbo.AoDai SET GiaThue=@GiaThue,NgayNhap=@NgayNhap
            WHERE AoDaiID=@AoDaiID;
        UPDATE s SET TongSoLuong=v.SoLuong FROM dbo.AoDai_Size s JOIN @sizes v ON v.SizeCode=s.SizeCode
            WHERE s.AoDaiID=@AoDaiID AND s.TongSoLuong<>v.SoLuong;
    END;
    SELECT AoDaiID,MaAo FROM dbo.AoDai WHERE AoDaiID=@AoDaiID;
    COMMIT;
END;
GO
CREATE PROCEDURE dbo.GanAnhAo @AoDaiID int,@HinhAnhPath nvarchar(500) AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.AoDai SET HinhAnhPath=@HinhAnhPath WHERE AoDaiID=@AoDaiID AND IsDeleted=0;
    IF @@ROWCOUNT<>1 THROW 51002,N'Mẫu áo không còn trong danh mục.',1;
END;
GO
CREATE PROCEDURE dbo.AnAoDai @AoDaiID int AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    IF EXISTS (SELECT 1 FROM dbo.AoDai_Size WHERE AoDaiID=@AoDaiID AND (DangThue>0 OR DangGiat>0))
        THROW 51004,N'Còn áo đang thuê hoặc đang giặt.',1;
    UPDATE dbo.AoDai SET IsDeleted=1 WHERE AoDaiID=@AoDaiID AND IsDeleted=0;
    IF @@ROWCOUNT<>1 THROW 51002,N'Mẫu áo không còn trong danh mục.',1;
    COMMIT;
END;
GO

CREATE FUNCTION dbo.SoKyThue24Gio(@NgayThue datetime2(0), @HanTra datetime2(0))
RETURNS int
AS
BEGIN
    IF @HanTra < @NgayThue RETURN 0;
    DECLARE @seconds bigint = DATEDIFF_BIG(second,@NgayThue,@HanTra);
    RETURN CASE WHEN @seconds=0 THEN 1 ELSE CONVERT(int,(@seconds+86399)/86400) END;
END;
GO
CREATE PROCEDURE dbo.TaoPhieuThue
    @CCCD varchar(12),@HoTen nvarchar(100),@SoDienThoai varchar(15),
    @MatTruoc nvarchar(500),@MatSau nvarchar(500),
    @NgayThue datetime2(0),@NgayTraDuKien datetime2(0),@TienCoc decimal(18,0),@RequestId uniqueidentifier,
    @ChiTiet nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @lines TABLE (AoDaiID int,SizeCode varchar(10),SoLuong int NOT NULL CHECK(SoLuong>0),
                         DonGiaThue decimal(18,0) NOT NULL CHECK(DonGiaThue>=0),PRIMARY KEY(AoDaiID,SizeCode));
    INSERT @lines SELECT AoDaiID,SizeCode,SoLuong,DonGiaThue FROM OPENJSON(@ChiTiet)
        WITH (AoDaiID int,SizeCode varchar(10),SoLuong int,DonGiaThue decimal(18,0));
    IF NOT EXISTS (SELECT 1 FROM @lines) THROW 51005,N'Cần chọn ít nhất một áo.',1;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    IF EXISTS (SELECT 1 FROM dbo.PhieuThue WHERE RequestId=@RequestId)
    BEGIN
        SELECT MaPhieu FROM dbo.PhieuThue WHERE RequestId=@RequestId;
        COMMIT;
        RETURN;
    END;
    IF EXISTS (SELECT 1 FROM @lines l LEFT JOIN dbo.vKichCo s
               ON s.AoDaiID=l.AoDaiID AND s.SizeCode=l.SizeCode
               WHERE s.SizeID IS NULL OR s.KhaDung<l.SoLuong OR s.GiaThue<>l.DonGiaThue)
        THROW 51006,N'Giá thuê hoặc tồn kho đã thay đổi. Vui lòng kiểm tra lại các dòng thuê.',1;
    DECLARE @periods int = dbo.SoKyThue24Gio(@NgayThue,@NgayTraDuKien);
    IF @periods IS NULL OR @periods=0 THROW 51012,N'Hạn trả phải từ thời điểm thuê.',1;
    DECLARE @base decimal(38,0) = (SELECT SUM(DonGiaThue*SoLuong) FROM @lines);
    IF @base > CONVERT(bigint,999999999999999999)/@periods
        THROW 51013,N'Tổng tiền thuê vượt giới hạn.',1;
    UPDATE dbo.KhachHang SET HoTen=@HoTen,SoDienThoai=@SoDienThoai,
           AnhCCCD_MatTruoc=COALESCE(@MatTruoc,AnhCCCD_MatTruoc),
           AnhCCCD_MatSau=COALESCE(@MatSau,AnhCCCD_MatSau)
        WHERE CCCD=@CCCD;
    IF @@ROWCOUNT=0 INSERT dbo.KhachHang VALUES (@CCCD,@HoTen,@SoDienThoai,@MatTruoc,@MatSau);
    INSERT dbo.PhieuThue (CCCD,NgayThue,NgayTraDuKien,TienCoc,TongTienThue,RequestId,SoKyTinhTien)
        VALUES (@CCCD,@NgayThue,@NgayTraDuKien,@TienCoc,@base*@periods,@RequestId,@periods);
    DECLARE @id int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.ChiTietPhieuThue (PhieuThueID,AoDaiID,SizeCode,SoLuong,DonGiaThue)
        SELECT @id,AoDaiID,SizeCode,SoLuong,DonGiaThue FROM @lines;
    UPDATE s SET DangThue=s.DangThue+l.SoLuong FROM dbo.AoDai_Size s
        JOIN @lines l ON l.AoDaiID=s.AoDaiID AND l.SizeCode=s.SizeCode;
    SELECT MaPhieu FROM dbo.PhieuThue WHERE PhieuThueID=@id;
    COMMIT;
END;
GO
CREATE PROCEDURE dbo.DoiHanTra @PhieuThueID int,@NgayTraDuKien datetime2(0) AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    DECLARE @start datetime2(0), @periods int, @total decimal(18,0);
    SELECT @start=NgayThue,@periods=SoKyTinhTien,@total=TongTienThue
    FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID AND TrangThai=0;
    IF @start IS NULL THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
    DECLARE @newPeriods int=dbo.SoKyThue24Gio(@start,@NgayTraDuKien);
    IF @newPeriods IS NULL OR @newPeriods=0 THROW 51012,N'Hạn trả phải từ thời điểm thuê.',1;
    IF @periods IS NOT NULL
    BEGIN
        DECLARE @base bigint=CONVERT(bigint,@total)/@periods;
        IF @base > CONVERT(bigint,999999999999999999)/@newPeriods
            THROW 51013,N'Tổng tiền thuê vượt giới hạn.',1;
        SET @total=@base*@newPeriods;
        SET @periods=@newPeriods;
    END;
    UPDATE dbo.PhieuThue SET NgayTraDuKien=@NgayTraDuKien,TongTienThue=@total,SoKyTinhTien=@periods
    WHERE PhieuThueID=@PhieuThueID;
    COMMIT;
END;
GO
CREATE PROCEDURE dbo.DongPhieuThue
    @PhieuThueID int,@Huy bit,@NgayTraThucTe datetime2(0),@PhiPhat decimal(18,0),@ChuyenGiat bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    UPDATE dbo.PhieuThue
    SET TrangThai=CASE WHEN @Huy=1 THEN 2 ELSE 1 END,
        NgayTraThucTe=CASE WHEN @Huy=0 THEN @NgayTraThucTe END,
        PhiPhat=CASE WHEN @Huy=0 THEN @PhiPhat ELSE 0 END
    WHERE PhieuThueID=@PhieuThueID AND TrangThai=0;
    IF @@ROWCOUNT<>1 THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
    SET @ChuyenGiat=CASE WHEN @Huy=0 THEN 1 ELSE 0 END;
    UPDATE s SET DangThue=s.DangThue-c.SoLuong,
        DangGiat=s.DangGiat+CASE WHEN @ChuyenGiat=1 THEN c.SoLuong ELSE 0 END
    FROM dbo.ChiTietPhieuThue c JOIN dbo.AoDai_Size s ON s.AoDaiID=c.AoDaiID AND s.SizeCode=c.SizeCode
    WHERE c.PhieuThueID=@PhieuThueID;
    IF @Huy=0 INSERT dbo.AuditLog (BangTacDong,MaBanGhi,HanhDong,NoiDungMoi)
        SELECT 'PhieuThue',p.MaPhieu,'RETURN',
          (SELECT p.NgayTraDuKien,p.NgayTraThucTe,p.PhiPhat,@ChuyenGiat AS ChuyenGiat
           FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
        FROM dbo.PhieuThue p WHERE p.PhieuThueID=@PhieuThueID;
    COMMIT;
END;
GO
CREATE PROCEDURE dbo.XongGiat @SizeID int,@SoLuong int AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @SoLuong IS NULL OR @SoLuong<=0 THROW 51008,N'Số áo giặt xong phải lớn hơn 0.',1;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    UPDATE dbo.AoDai_Size SET DangGiat=DangGiat-@SoLuong WHERE SizeID=@SizeID AND DangGiat>=@SoLuong;
    IF @@ROWCOUNT<>1 THROW 51009,N'Số áo đang giặt đã thay đổi. Vui lòng làm mới danh sách.',1;
    COMMIT;
END;
GO

CREATE PROCEDURE dbo.DocHopDong @PhieuThueID int AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT=0 THROW 51010,N'Cần giao dịch khi in hợp đồng.',1;
    EXEC dbo.KhoaNghiepVu;
    IF NOT EXISTS (SELECT 1 FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID AND TrangThai=0)
        THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
    SELECT p.MaPhieu,k.HoTen,k.CCCD,a.MaAo,c.SizeCode AS Size,c.SoLuong,
        CONVERT(decimal(18,0),c.DonGiaThue*COALESCE(p.SoKyTinhTien,1)) AS DonGiaThue,
        p.NgayThue,p.NgayTraDuKien AS NgayTra,p.TienCoc,p.TongTienThue,
        p.TongTienThue-p.TienCoc AS SoTienConLai,
        k.AnhCCCD_MatTruoc AS CCCDFrontPath,k.AnhCCCD_MatSau AS CCCDBackPath
    FROM dbo.PhieuThue p JOIN dbo.KhachHang k ON k.CCCD=p.CCCD
    JOIN dbo.ChiTietPhieuThue c ON c.PhieuThueID=p.PhieuThueID
    JOIN dbo.AoDai a ON a.AoDaiID=c.AoDaiID
    JOIN dbo.DM_Size s ON s.SizeCode=c.SizeCode
    WHERE p.PhieuThueID=@PhieuThueID ORDER BY a.MaAo,s.SortOrder;
END;
GO
CREATE PROCEDURE dbo.GhiNhanIn @PhieuThueID int,@Mau nvarchar(260),@MayIn nvarchar(260) AS
BEGIN
    SET NOCOUNT ON;
    IF ISNULL(APPLOCK_MODE('public','OriERP.InventoryAndRentals','Transaction'),'NoLock')<>'Exclusive'
        THROW 51010,N'Cần giao dịch khi in hợp đồng.',1;
    INSERT dbo.AuditLog (BangTacDong,MaBanGhi,HanhDong,NoiDungMoi)
    SELECT 'PhieuThue',p.MaPhieu,'PRINT',
        (SELECT @Mau AS Mau,@MayIn AS MayIn FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
    FROM dbo.PhieuThue p WHERE p.PhieuThueID=@PhieuThueID AND p.TrangThai=0;
    IF @@ROWCOUNT<>1 THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
END;
GO

CREATE PROCEDURE dbo.XemMaAoTiepTheo WITH EXECUTE AS OWNER AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @next bigint=(SELECT COALESCE(CONVERT(bigint,last_value)+1,1)
        FROM sys.identity_columns WHERE object_id=OBJECT_ID(N'dbo.AoDai'));
    SELECT CASE WHEN @next BETWEEN 1 AND 9999
        THEN 'ORI' + RIGHT('0000' + CONVERT(varchar(4),@next),4) ELSE '---' END AS MaAo;
END;
GO
CREATE ROLE OriERP_Operator;
GRANT EXECUTE ON dbo.XemMaAoTiepTheo TO OriERP_Operator;
GRANT SELECT ON dbo.vDanhMuc TO OriERP_Operator;
GRANT SELECT ON dbo.vKichCo TO OriERP_Operator;
GRANT SELECT ON dbo.vPhieuThue TO OriERP_Operator;
GRANT SELECT ON dbo.vDoanhThu TO OriERP_Operator;
GRANT SELECT ON dbo.KhachHang TO OriERP_Operator;
GRANT SELECT ON dbo.AuditLog TO OriERP_Operator;
GRANT EXECUTE ON dbo.LuuAoDai TO OriERP_Operator;
GRANT EXECUTE ON dbo.GanAnhAo TO OriERP_Operator;
GRANT EXECUTE ON dbo.AnAoDai TO OriERP_Operator;
GRANT EXECUTE ON dbo.TaoPhieuThue TO OriERP_Operator;
GRANT EXECUTE ON dbo.DoiHanTra TO OriERP_Operator;
GRANT EXECUTE ON dbo.DongPhieuThue TO OriERP_Operator;
GRANT EXECUTE ON dbo.XongGiat TO OriERP_Operator;
GRANT EXECUTE ON dbo.DocHopDong TO OriERP_Operator;
GRANT EXECUTE ON dbo.GhiNhanIn TO OriERP_Operator;
COMMIT;
GO
