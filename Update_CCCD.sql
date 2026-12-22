-- Run after Update_Voucher.sql.
USE [OriERP];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
IF COL_LENGTH('dbo.PhieuThue','HoTenKhachLe') IS NULL
BEGIN
    ALTER TABLE dbo.PhieuThue ALTER COLUMN CCCD varchar(12) NULL;
    ALTER TABLE dbo.PhieuThue ADD HoTenKhachLe nvarchar(100) NULL, DienThoaiKhachLe varchar(15) NULL,
        BatBuocCCCD bit NOT NULL CONSTRAINT DF_PhieuThue_BatBuocCCCD DEFAULT 1;
END;
GO
IF OBJECT_ID('dbo.CK_PhieuThue_KhachLe','C') IS NULL
    ALTER TABLE dbo.PhieuThue ADD CONSTRAINT CK_PhieuThue_KhachLe CHECK (
        CCCD IS NOT NULL OR (BatBuocCCCD=0 AND HoTenKhachLe IS NOT NULL AND LEN(LTRIM(RTRIM(HoTenKhachLe)))>0)
    );
GO
ALTER PROCEDURE dbo.TaoPhieuThue
    @CCCD varchar(12),@HoTen nvarchar(100),@SoDienThoai varchar(15),
    @MatTruoc nvarchar(500),@MatSau nvarchar(500),
    @NgayThue datetime2(0),@NgayTraDuKien datetime2(0),@TienCoc decimal(18,0),@RequestId uniqueidentifier,
    @ChiTiet nvarchar(max),@DatTruoc bit=0,@MaVoucher varchar(24)=NULL,@GiamDuKien decimal(18,0)=NULL,@BatBuocCCCD bit=1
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
    SET @CCCD=NULLIF(LTRIM(RTRIM(@CCCD)),'');
    IF @BatBuocCCCD IS NULL OR (@BatBuocCCCD=1 AND @CCCD IS NULL)
        THROW 51300,N'Phiếu này bắt buộc nhập CCCD.',1;
    IF @CCCD IS NOT NULL AND (LEN(@CCCD)<>12 OR @CCCD COLLATE Latin1_General_100_BIN2 LIKE '%[^0-9]%')
        THROW 51301,N'CCCD phải có đúng 12 chữ số.',1;
    IF @HoTen IS NULL OR LEN(LTRIM(RTRIM(@HoTen)))=0
        THROW 51302,N'Nhập họ tên khách hàng.',1;
    IF @CCCD IS NULL AND (@MatTruoc IS NOT NULL OR @MatSau IS NOT NULL)
        THROW 51303,N'Nhập số CCCD trước khi lưu ảnh căn cước.',1;
    IF @CCCD IS NOT NULL
    BEGIN
        UPDATE dbo.KhachHang SET HoTen=@HoTen,SoDienThoai=@SoDienThoai,
               AnhCCCD_MatTruoc=COALESCE(@MatTruoc,AnhCCCD_MatTruoc),
               AnhCCCD_MatSau=COALESCE(@MatSau,AnhCCCD_MatSau)
        WHERE CCCD=@CCCD;
        IF @@ROWCOUNT=0 INSERT dbo.KhachHang (CCCD,HoTen,SoDienThoai,AnhCCCD_MatTruoc,AnhCCCD_MatSau)
            VALUES (@CCCD,@HoTen,@SoDienThoai,@MatTruoc,@MatSau);
    END;
    INSERT dbo.PhieuThue (CCCD,NgayThue,NgayTraDuKien,TienCoc,TongTienThue,RequestId,SoKyTinhTien,DaGiao,
        MaVoucher,TienGiam,HoTenKhachLe,DienThoaiKhachLe,BatBuocCCCD)
    VALUES (@CCCD,@NgayThue,@NgayTraDuKien,@TienCoc,@gross-@discount,@RequestId,@periods,IIF(@DatTruoc=1,0,1),
        @MaVoucher,@discount,IIF(@CCCD IS NULL,@HoTen,NULL),IIF(@CCCD IS NULL,@SoDienThoai,NULL),@BatBuocCCCD);
        DECLARE @id int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.ChiTietPhieuThue (PhieuThueID,AoDaiID,SizeCode,SoLuong,DonGiaThue)
        SELECT @id,AoDaiID,SizeCode,SoLuong,DonGiaThue FROM @lines;
    IF @DatTruoc=0 UPDATE s SET DangThue=s.DangThue+l.SoLuong FROM dbo.AoDai_Size s
        JOIN @lines l ON l.AoDaiID=s.AoDaiID AND l.SizeCode=s.SizeCode;
    SELECT MaPhieu FROM dbo.PhieuThue WHERE PhieuThueID=@id;
    COMMIT;
END;
GO
CREATE OR ALTER VIEW dbo.vPhieuThue AS
SELECT p.PhieuThueID,p.MaPhieu,COALESCE(k.HoTen,p.HoTenKhachLe) AS HoTen,p.CCCD,p.NgayThue,p.NgayTraDuKien,p.NgayTraThucTe,
       p.TienCoc,p.TongTienThue,p.PhiPhat,
       CONVERT(tinyint,CASE WHEN p.TrangThai=0 AND p.DaGiao=0 THEN 3 ELSE p.TrangThai END) AS TrangThai,
       p.SoKyTinhTien,p.PhienBanGiaoDich,COALESCE(f.Phi,0) AS PhiHongMat,
       p.TongTienThue+CASE WHEN p.TrangThai=0 THEN COALESCE(f.Phi,0) ELSE p.PhiPhat END-p.TienCoc AS SoTienConLai, p.MaVoucher,p.TienGiam,v.TheoPhanTram,v.GiaTri
FROM dbo.PhieuThue p LEFT JOIN dbo.KhachHang k ON k.CCCD=p.CCCD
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
    SELECT p.MaPhieu,COALESCE(k.HoTen,p.HoTenKhachLe) AS HoTen,p.CCCD,a.MaAo,c.SizeCode AS Size,c.SoLuong,
        CONVERT(decimal(18,0),c.DonGiaThue*COALESCE(p.SoKyTinhTien,1)) AS DonGiaThue,
        p.NgayThue,p.NgayTraDuKien AS NgayTra,p.TienCoc,p.TongTienThue,
        p.TongTienThue-p.TienCoc AS SoTienConLai,p.MaVoucher,p.TienGiam,
        k.AnhCCCD_MatTruoc AS CCCDFrontPath,k.AnhCCCD_MatSau AS CCCDBackPath
    FROM dbo.PhieuThue p LEFT JOIN dbo.KhachHang k ON k.CCCD=p.CCCD
    JOIN dbo.ChiTietPhieuThue c ON c.PhieuThueID=p.PhieuThueID
    JOIN dbo.AoDai a ON a.AoDaiID=c.AoDaiID
    JOIN dbo.DM_Size s ON s.SizeCode=c.SizeCode
    WHERE p.PhieuThueID=@PhieuThueID ORDER BY a.MaAo,s.SortOrder;
END;
GO
COMMIT TRANSACTION;
GO
