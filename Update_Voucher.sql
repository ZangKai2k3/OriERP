-- Run after Update_Operations.sql.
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
IF OBJECT_ID('dbo.Voucher','U') IS NULL
BEGIN
    CREATE TABLE dbo.Voucher (
        MaVoucher varchar(24) COLLATE Latin1_General_100_BIN2 PRIMARY KEY
            CHECK (LEN(MaVoucher)>0 AND MaVoucher NOT LIKE '%[^A-Z0-9_-]%'),
        TenCTKM nvarchar(80) NOT NULL CHECK (LEN(LTRIM(RTRIM(TenCTKM)))>0),
        TheoPhanTram bit NOT NULL,
        GiaTri decimal(18,0) NOT NULL,
        TuNgay date NOT NULL,
        DenNgay date NOT NULL,
        LuotToiDa int NULL CHECK (LuotToiDa>0),
        HoatDong bit NOT NULL DEFAULT 1,
        CONSTRAINT CK_Voucher_GiaTri CHECK (GiaTri>0 AND (TheoPhanTram=0 OR GiaTri<=100)),
        CONSTRAINT CK_Voucher_ThoiHan CHECK (DenNgay>=TuNgay)
    );
END;
IF COL_LENGTH('dbo.PhieuThue','MaVoucher') IS NULL
BEGIN
    ALTER TABLE dbo.PhieuThue ADD
        MaVoucher varchar(24) COLLATE Latin1_General_100_BIN2 NULL REFERENCES dbo.Voucher(MaVoucher),
        TienGiam decimal(18,0) NOT NULL CONSTRAINT DF_PhieuThue_TienGiam DEFAULT 0,
        CONSTRAINT CK_PhieuThue_TienGiam CHECK (TienGiam>=0 AND (MaVoucher IS NOT NULL OR TienGiam=0));
END;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.PhieuThue') AND name='IX_PhieuThue_MaVoucher')
    CREATE INDEX IX_PhieuThue_MaVoucher ON dbo.PhieuThue(MaVoucher,TrangThai);
GO
CREATE OR ALTER FUNCTION dbo.TinhGiamVoucher(
    @Tong decimal(18,0),@TheoPhanTram bit,@GiaTri decimal(18,0)
) RETURNS decimal(18,0)
AS
BEGIN
    RETURN CASE WHEN @GiaTri IS NULL THEN 0
                WHEN @TheoPhanTram=1 THEN ROUND(@Tong*@GiaTri/100,0)
                WHEN @GiaTri>@Tong THEN @Tong ELSE @GiaTri END;
END;
GO
CREATE OR ALTER VIEW dbo.vVoucher AS
SELECT v.MaVoucher,v.TenCTKM,v.TheoPhanTram,v.GiaTri,v.TuNgay,v.DenNgay,v.LuotToiDa,v.HoatDong,
       l.DaDung, CONVERT(bit,CASE WHEN v.HoatDong=1 AND CONVERT(date,GETDATE()) BETWEEN v.TuNgay AND v.DenNgay
             AND (v.LuotToiDa IS NULL OR l.DaDung<v.LuotToiDa) THEN 1 ELSE 0 END) AS DungDuoc
FROM dbo.Voucher v
CROSS APPLY (SELECT COUNT_BIG(*) AS DaDung FROM dbo.PhieuThue p WHERE p.MaVoucher=v.MaVoucher AND p.TrangThai<>2) l;
GO
CREATE OR ALTER PROCEDURE dbo.TaoVoucher
    @MaVoucher varchar(24),@TenCTKM nvarchar(80),@TheoPhanTram bit,@GiaTri decimal(18,0),
    @TuNgay date,@DenNgay date,@LuotToiDa int=NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @MaVoucher=UPPER(LTRIM(RTRIM(@MaVoucher)));
    IF @MaVoucher IS NULL OR LEN(@MaVoucher)=0 OR @MaVoucher COLLATE Latin1_General_100_BIN2 LIKE '%[^A-Z0-9_-]%'
        THROW 51200,N'Mã voucher chỉ gồm chữ A-Z, số, dấu gạch ngang hoặc gạch dưới.',1;
    IF @TenCTKM IS NULL OR LEN(LTRIM(RTRIM(@TenCTKM)))=0 OR @TuNgay IS NULL OR @DenNgay IS NULL
        OR @TuNgay>@DenNgay OR @GiaTri IS NULL OR @GiaTri<=0 OR (@TheoPhanTram=1 AND @GiaTri>100)
        OR @TheoPhanTram IS NULL OR @LuotToiDa<=0
        THROW 51201,N'Kiểm tra tên, thời hạn, mức giảm và số lượt dùng voucher.',1;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    IF EXISTS(SELECT 1 FROM dbo.Voucher WHERE MaVoucher=@MaVoucher)
        THROW 51202,N'Mã voucher đã tồn tại.',1;
    INSERT dbo.Voucher(MaVoucher,TenCTKM,TheoPhanTram,GiaTri,TuNgay,DenNgay,LuotToiDa)
    VALUES(@MaVoucher,LTRIM(RTRIM(@TenCTKM)),@TheoPhanTram,@GiaTri,@TuNgay,@DenNgay,@LuotToiDa);
    COMMIT;
END;
GO
CREATE OR ALTER PROCEDURE dbo.DatTrangThaiVoucher @MaVoucher varchar(24),@HoatDong bit
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    UPDATE dbo.Voucher SET HoatDong=@HoatDong WHERE MaVoucher=@MaVoucher;
    IF @@ROWCOUNT<>1 THROW 51203,N'Không tìm thấy voucher.',1;
    COMMIT;
END;
GO
GRANT SELECT ON dbo.vVoucher TO OriERP_Operator;
GRANT EXECUTE ON dbo.TaoVoucher TO OriERP_Operator;
GRANT EXECUTE ON dbo.DatTrangThaiVoucher TO OriERP_Operator;
GO
ALTER PROCEDURE dbo.TaoPhieuThue
    @CCCD varchar(12),@HoTen nvarchar(100),@SoDienThoai varchar(15),
    @MatTruoc nvarchar(500),@MatSau nvarchar(500),
    @NgayThue datetime2(0),@NgayTraDuKien datetime2(0),@TienCoc decimal(18,0),@RequestId uniqueidentifier,
    @ChiTiet nvarchar(max),@DatTruoc bit=0,@MaVoucher varchar(24)=NULL,@GiamDuKien decimal(18,0)=NULL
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
    DECLARE @now datetime2(0)=SYSDATETIME();
    IF @NgayTraDuKien<@now OR (@DatTruoc=1 AND @NgayThue<=@now) OR (@DatTruoc=0 AND @NgayThue>@now)
        THROW 51111,N'Kiểm tra ngày thuê, hạn trả và tùy chọn đặt trước.',1;
    IF EXISTS (
        SELECT 1 FROM @lines l LEFT JOIN dbo.KhaDungTheoLich(@NgayThue,@NgayTraDuKien,@now,0) s
          ON s.AoDaiID=l.AoDaiID AND s.SizeCode=l.SizeCode
        WHERE s.AoDaiID IS NULL OR s.KhaDung<l.SoLuong OR s.GiaThue<>l.DonGiaThue
           OR (@DatTruoc=0 AND s.TonHienTai<l.SoLuong)
    ) THROW 51006,N'Giá thuê hoặc tồn theo lịch đã thay đổi. Vui lòng kiểm tra lại các dòng thuê.',1;
    DECLARE @periods int = dbo.SoKyThue24Gio(@NgayThue,@NgayTraDuKien);
    IF @periods IS NULL OR @periods=0 THROW 51012,N'Hạn trả phải từ thời điểm thuê.',1;
    DECLARE @base decimal(38,0) = (SELECT SUM(DonGiaThue*SoLuong) FROM @lines);
    IF @base > CONVERT(bigint,999999999999999999)/@periods
        THROW 51013,N'Tổng tiền thuê vượt giới hạn.',1;
    DECLARE @gross decimal(18,0)=@base*@periods,@discount decimal(18,0)=0,@percent bit,@value decimal(18,0);
    SET @MaVoucher=NULLIF(UPPER(LTRIM(RTRIM(@MaVoucher))),'');
    IF @MaVoucher IS NOT NULL
    BEGIN
        SELECT @percent=TheoPhanTram,@value=GiaTri FROM dbo.vVoucher WHERE MaVoucher=@MaVoucher AND DungDuoc=1;
        IF @value IS NULL THROW 51204,N'Voucher không khả dụng. Kiểm tra thời hạn, trạng thái và số lượt còn lại.',1;
        SET @discount=dbo.TinhGiamVoucher(@gross,@percent,@value);
        IF @discount=0 THROW 51205,N'Voucher không tạo khoản giảm cho phiếu này.',1;
        IF @GiamDuKien IS NULL OR @GiamDuKien<>@discount
            THROW 51206,N'Khoản giảm đã thay đổi. Vui lòng áp dụng lại voucher.',1;
    END;
    UPDATE dbo.KhachHang SET HoTen=@HoTen,SoDienThoai=@SoDienThoai,
           AnhCCCD_MatTruoc=COALESCE(@MatTruoc,AnhCCCD_MatTruoc),
           AnhCCCD_MatSau=COALESCE(@MatSau,AnhCCCD_MatSau)
        WHERE CCCD=@CCCD;
    IF @@ROWCOUNT=0 INSERT dbo.KhachHang VALUES (@CCCD,@HoTen,@SoDienThoai,@MatTruoc,@MatSau);
    INSERT dbo.PhieuThue (CCCD,NgayThue,NgayTraDuKien,TienCoc,TongTienThue,RequestId,SoKyTinhTien,DaGiao,MaVoucher,TienGiam)
        VALUES (@CCCD,@NgayThue,@NgayTraDuKien,@TienCoc,@gross-@discount,@RequestId,@periods,IIF(@DatTruoc=1,0,1),@MaVoucher,@discount);
    DECLARE @id int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.ChiTietPhieuThue (PhieuThueID,AoDaiID,SizeCode,SoLuong,DonGiaThue)
        SELECT @id,AoDaiID,SizeCode,SoLuong,DonGiaThue FROM @lines;
    IF @DatTruoc=0 UPDATE s SET DangThue=s.DangThue+l.SoLuong FROM dbo.AoDai_Size s
        JOIN @lines l ON l.AoDaiID=s.AoDaiID AND l.SizeCode=s.SizeCode;
    SELECT MaPhieu FROM dbo.PhieuThue WHERE PhieuThueID=@id;
    COMMIT;
END;
GO
ALTER PROCEDURE dbo.DoiHanTra @PhieuThueID int,@NgayTraDuKien datetime2(0) AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    DECLARE @start datetime2(0), @periods int, @total decimal(18,0),@discount decimal(18,0),@code varchar(24);
    SELECT @start=NgayThue,@periods=SoKyTinhTien,@total=TongTienThue,@discount=TienGiam,@code=MaVoucher
    FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID AND TrangThai=0;
    IF @start IS NULL THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
    DECLARE @newPeriods int=dbo.SoKyThue24Gio(@start,@NgayTraDuKien);
    IF @newPeriods IS NULL OR @newPeriods=0 THROW 51012,N'Hạn trả phải từ thời điểm thuê.',1;
    DECLARE @now datetime2(0)=SYSDATETIME();
    IF @NgayTraDuKien<@now THROW 51111,N'Hạn trả mới phải từ thời điểm hiện tại.',1;
    IF EXISTS (
        SELECT 1 FROM dbo.vDongThueTheoLich c LEFT JOIN dbo.KhaDungTheoLich(@start,@NgayTraDuKien,@now,@PhieuThueID) s
          ON s.AoDaiID=c.AoDaiID AND s.SizeCode=c.SizeCode
        WHERE c.PhieuThueID=@PhieuThueID AND c.ConLai>0 AND (s.AoDaiID IS NULL OR s.KhaDung<c.ConLai)
    ) THROW 51112,N'Hạn trả mới bị trùng lịch giữ áo.',1;
    IF @periods IS NOT NULL
    BEGIN
        DECLARE @base bigint=CONVERT(bigint,@total+@discount)/@periods;
        IF @base > CONVERT(bigint,999999999999999999)/@newPeriods
            THROW 51013,N'Tổng tiền thuê vượt giới hạn.',1;
        DECLARE @gross decimal(18,0)=@base*@newPeriods;
        DECLARE @percent bit,@value decimal(18,0);
        SELECT @percent=TheoPhanTram,@value=GiaTri FROM dbo.Voucher WHERE MaVoucher=@code;
        SET @discount=dbo.TinhGiamVoucher(@gross,@percent,@value);
        SET @total=@gross-@discount;
        SET @periods=@newPeriods;
    END;
    UPDATE dbo.PhieuThue SET NgayTraDuKien=@NgayTraDuKien,TongTienThue=@total,SoKyTinhTien=@periods,TienGiam=@discount
    WHERE PhieuThueID=@PhieuThueID;
    COMMIT;
END;
GO
CREATE OR ALTER VIEW dbo.vPhieuThue AS
SELECT p.PhieuThueID,p.MaPhieu,k.HoTen,p.CCCD,p.NgayThue,p.NgayTraDuKien,p.NgayTraThucTe,
       p.TienCoc,p.TongTienThue,p.PhiPhat,
       CONVERT(tinyint,CASE WHEN p.TrangThai=0 AND p.DaGiao=0 THEN 3 ELSE p.TrangThai END) AS TrangThai,
       p.SoKyTinhTien,p.PhienBanGiaoDich,COALESCE(f.Phi,0) AS PhiHongMat,
       p.TongTienThue+CASE WHEN p.TrangThai=0 THEN COALESCE(f.Phi,0) ELSE p.PhiPhat END-p.TienCoc AS SoTienConLai, p.MaVoucher,p.TienGiam,v.TheoPhanTram,v.GiaTri
FROM dbo.PhieuThue p JOIN dbo.KhachHang k ON k.CCCD=p.CCCD
LEFT JOIN dbo.Voucher v ON v.MaVoucher=p.MaVoucher
OUTER APPLY (SELECT SUM(c.PhiHongMat) AS Phi FROM dbo.vDongThueTheoLich c WHERE c.PhieuThueID=p.PhieuThueID) f;
GO
ALTER PROCEDURE dbo.DocHopDong @PhieuThueID int AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT=0 THROW 51010,N'Cần giao dịch khi in hợp đồng.',1;
    EXEC dbo.KhoaNghiepVu;
    IF NOT EXISTS (SELECT 1 FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID AND TrangThai=0)
        THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
    SELECT p.MaPhieu,k.HoTen,k.CCCD,a.MaAo,c.SizeCode AS Size,c.SoLuong,
        CONVERT(decimal(18,0),c.DonGiaThue*COALESCE(p.SoKyTinhTien,1)) AS DonGiaThue,
        p.NgayThue,p.NgayTraDuKien AS NgayTra,p.TienCoc,p.TongTienThue,
        p.TongTienThue-p.TienCoc AS SoTienConLai,p.MaVoucher,p.TienGiam,
        k.AnhCCCD_MatTruoc AS CCCDFrontPath,k.AnhCCCD_MatSau AS CCCDBackPath
    FROM dbo.PhieuThue p JOIN dbo.KhachHang k ON k.CCCD=p.CCCD
    JOIN dbo.ChiTietPhieuThue c ON c.PhieuThueID=p.PhieuThueID
    JOIN dbo.AoDai a ON a.AoDaiID=c.AoDaiID
    JOIN dbo.DM_Size s ON s.SizeCode=c.SizeCode
    WHERE p.PhieuThueID=@PhieuThueID ORDER BY a.MaAo,s.SortOrder;
END;
GO
COMMIT TRANSACTION;
GO
