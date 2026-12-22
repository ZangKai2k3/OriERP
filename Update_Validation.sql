-- Run after Update_HopDong.sql.
USE [OriERP];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
ALTER PROCEDURE dbo.LuuAoDai
    @AoDaiID int NULL, @Version binary(8), @GiaThue decimal(18,0),
    @NgayNhap date, @TonKho nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @GiaThue IS NULL OR @GiaThue<=0
        THROW 51401,N'Nhập giá thuê lớn hơn 0 trước khi lưu mẫu áo.',1;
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
        WHERE s.AoDaiID IS NULL OR s.KhaDung<l.SoLuong OR s.GiaThue<>l.DonGiaThue OR s.GiaThue<=0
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
    SET @SoDienThoai=NULLIF(LTRIM(RTRIM(@SoDienThoai)),'');
    IF @SoDienThoai IS NOT NULL AND
       (@SoDienThoai COLLATE Latin1_General_100_BIN2 LIKE '%[^0-9]%' OR
        NOT ((LEN(@SoDienThoai)=10 AND LEFT(@SoDienThoai,2) IN ('03','05','07','08','09')) OR
             (LEN(@SoDienThoai)=11 AND LEFT(@SoDienThoai,2)='02')))
        THROW 51402,N'Số điện thoại phải là số di động Việt Nam 10 chữ số hoặc số cố định 11 chữ số.',1;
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
ALTER PROCEDURE dbo.DoiHanTra @PhieuThueID int,@NgayTraDuKien datetime2(0),@PhienBan binary(8)=NULL AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    DECLARE @start datetime2(0), @periods int, @total decimal(18,0),@discount decimal(18,0),@code varchar(24),@oldDue datetime2(0),@version binary(8);
    SELECT @start=NgayThue,@periods=SoKyTinhTien,@total=TongTienThue,@discount=TienGiam,@code=MaVoucher,@oldDue=NgayTraDuKien,@version=PhienBanGiaoDich
    FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID AND TrangThai=0;
    IF @start IS NULL THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
    IF @PhienBan IS NOT NULL AND @PhienBan<>@version
        THROW 51101,N'Phiếu đã thay đổi. Vui lòng làm mới danh sách.',1;
    DECLARE @newPeriods int=dbo.SoKyThue24Gio(@start,@NgayTraDuKien);
    IF @newPeriods IS NULL OR @newPeriods=0 THROW 51012,N'Hạn trả phải từ thời điểm thuê.',1;
    DECLARE @now datetime2(0)=SYSDATETIME();
    IF @NgayTraDuKien<@now THROW 51111,N'Hạn trả mới phải từ thời điểm hiện tại.',1;
    IF @NgayTraDuKien>@oldDue AND EXISTS (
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
COMMIT TRANSACTION;
GO
