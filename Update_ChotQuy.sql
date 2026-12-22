-- Run after Update_Validation.sql.
USE [OriERP];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
IF OBJECT_ID('dbo.DieuChinhDongTien','U') IS NULL
BEGIN
    CREATE TABLE dbo.DieuChinhDongTien (
        DieuChinhID bigint IDENTITY PRIMARY KEY,
        GiaoDichID bigint NOT NULL REFERENCES dbo.GiaoDichTien(GiaoDichID),
        SoTienCu decimal(18,0) NOT NULL CHECK(SoTienCu>=0),
        SoTienMoi decimal(18,0) NOT NULL CHECK(SoTienMoi>=0),
        LyDo nvarchar(250) NOT NULL CHECK(LEN(LTRIM(RTRIM(LyDo)))>0),
        ThoiGian datetime2(0) NOT NULL DEFAULT SYSDATETIME(),
        NguoiThucHien nvarchar(128) NOT NULL DEFAULT ORIGINAL_LOGIN(),
        CONSTRAINT CK_DieuChinhDongTien_ThayDoi CHECK(SoTienCu<>SoTienMoi)
    );
    CREATE INDEX IX_DieuChinhDongTien_GiaoDich ON dbo.DieuChinhDongTien(GiaoDichID,DieuChinhID DESC) INCLUDE(SoTienMoi);
    CREATE INDEX IX_DieuChinhDongTien_ThoiGian ON dbo.DieuChinhDongTien(ThoiGian,DieuChinhID);
END;
GO
CREATE OR ALTER VIEW dbo.vDongTien AS
SELECT g.GiaoDichID,p.MaPhieu,g.Loai,g.SoTien,g.ThoiGian,g.NguoiThucHien,
       CONVERT(bigint,0) AS DieuChinhID, CONVERT(nvarchar(250),NULL) AS LyDo,
       COALESCE(d.SoTienMoi,g.SoTien) AS SoTienHieuLuc
FROM dbo.GiaoDichTien g JOIN dbo.PhieuThue p ON p.PhieuThueID=g.PhieuThueID
OUTER APPLY (SELECT TOP (1) SoTienMoi FROM dbo.DieuChinhDongTien
             WHERE GiaoDichID=g.GiaoDichID ORDER BY DieuChinhID DESC) d
UNION ALL
SELECT g.GiaoDichID,p.MaPhieu,g.Loai,d.SoTienMoi-d.SoTienCu,d.ThoiGian,d.NguoiThucHien,
       d.DieuChinhID,d.LyDo,d.SoTienMoi
FROM dbo.DieuChinhDongTien d JOIN dbo.GiaoDichTien g ON g.GiaoDichID=d.GiaoDichID
JOIN dbo.PhieuThue p ON p.PhieuThueID=g.PhieuThueID;
GO
CREATE OR ALTER PROCEDURE dbo.SuaGiaoDichTien
    @GiaoDichID bigint, @SoTienCu decimal(18,0), @SoTienMoi decimal(18,0), @LyDo nvarchar(250)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @SoTienMoi IS NULL OR @SoTienMoi<0 OR @LyDo IS NULL OR LEN(LTRIM(RTRIM(@LyDo)))=0
        THROW 51501,N'Nhập số tiền đúng và lý do điều chỉnh.',1;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    DECLARE @id int,@loai varchar(8),@amount decimal(18,0),@status tinyint;
    SELECT @id=g.PhieuThueID,@loai=g.Loai,@amount=g.SoTien,@status=p.TrangThai
    FROM dbo.GiaoDichTien g JOIN dbo.PhieuThue p ON p.PhieuThueID=g.PhieuThueID
    WHERE g.GiaoDichID=@GiaoDichID;
    IF @id IS NULL THROW 51502,N'Không tìm thấy giao dịch cần điều chỉnh.',1;
    SELECT TOP (1) @amount=SoTienMoi FROM dbo.DieuChinhDongTien
    WHERE GiaoDichID=@GiaoDichID ORDER BY DieuChinhID DESC;
    IF @SoTienCu IS NULL OR @SoTienCu<>@amount
        THROW 51503,N'Số tiền đã thay đổi. Làm mới sổ trước khi điều chỉnh.',1;
    IF @SoTienMoi=@amount THROW 51504,N'Số tiền mới trùng với số tiền hiện tại.',1;
    INSERT dbo.DieuChinhDongTien (GiaoDichID,SoTienCu,SoTienMoi,LyDo)
    VALUES(@GiaoDichID,@amount,@SoTienMoi,LTRIM(RTRIM(@LyDo)));
    INSERT dbo.AuditLog (BangTacDong,MaBanGhi,HanhDong,NoiDungCu,NoiDungMoi)
    SELECT 'GiaoDichTien',MaPhieu,'UPDATE',
        (SELECT @GiaoDichID AS GiaoDichID,@loai AS Loai,@amount AS SoTien FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),
        (SELECT @GiaoDichID AS GiaoDichID,@loai AS Loai,@SoTienMoi AS SoTien,@LyDo AS LyDo FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
    FROM dbo.PhieuThue WHERE PhieuThueID=@id;
    IF @loai='COC' AND @status=0
        UPDATE dbo.PhieuThue SET TienCoc=@SoTienMoi WHERE PhieuThueID=@id;
    COMMIT;
END;
GO
GRANT EXECUTE ON dbo.SuaGiaoDichTien TO OriERP_Operator;
GO
COMMIT TRANSACTION;
GO
